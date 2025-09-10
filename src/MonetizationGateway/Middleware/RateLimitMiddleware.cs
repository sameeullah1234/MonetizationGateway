using System.Net;
using Microsoft.AspNetCore.Http;
using MonetizationGateway.Services;
using MonetizationGateway.Models;
using MonetizationGateway.Data;

namespace MonetizationGateway.Middleware
{
    public class RateLimitMiddleware : IMiddleware
    {
        private Func<HttpContext, (string customerId, string tierName)> _resolver = ctx =>
        {
            var customerId = ctx.Request.Headers["X-Customer-Id"].FirstOrDefault() ?? "anonymous";
            return (customerId, "Free");
        };

        private readonly ITierProvider _tiers;
        private readonly IRateLimiter _rateLimiter;
        private readonly AppDbContext _db;

        public RateLimitMiddleware(ITierProvider tiers, IRateLimiter limiter, AppDbContext db)
        {
            _tiers = tiers;
            _rateLimiter = limiter;
            _db = db;
        }

        public void SetCustomerTierResolver(Func<HttpContext, (string customerId, string tierName)> resolver)
            => _resolver = resolver;

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            // Allow non-API routes (swagger, health, etc.)
            if (!context.Request.Path.StartsWithSegments("/api"))
            {
                await next(context);
                return;
            }

            var (customerId, tierName) = _resolver(context);

            TierConfig cfg;
            try
            {
                cfg = _tiers.GetTier(tierName);
            }
            catch
            {
                cfg = _tiers.GetTier("Free");
            }

            // Apply rate limit rules
            RateLimitContext.Set(cfg.PerSecondRate, cfg.MonthlyQuota);
            try
            {
                var decision = await _rateLimiter.CheckAsync(customerId, tierName, context.Request.Path);
                if (!decision.Allowed)
                {
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    if (decision.RetryAfterSeconds.HasValue)
                        context.Response.Headers["Retry-After"] = decision.RetryAfterSeconds.Value.ToString();

                    await context.Response.WriteAsJsonAsync(new
                    {
                        error = "rate_limited",
                        reason = decision.Reason,
                        tier = tierName
                    });
                    return;
                }

                // Log usage in DB
                _db.ApiRequestLogs.Add(new Entities.ApiRequestLog
                {
                    CustomerId = customerId,
                    UserId = context.Request.Headers["X-User-Id"].FirstOrDefault() ?? "anonymous",
                    Endpoint = context.Request.Path,
                    TimestampUtc = DateTimeOffset.UtcNow,
                    Success = true
                });
                await _db.SaveChangesAsync();

                await next(context);
            }
            finally
            {
                RateLimitContext.Clear();
            }
        }
    }
}

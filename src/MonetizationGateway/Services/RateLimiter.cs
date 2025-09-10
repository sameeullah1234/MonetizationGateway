using Microsoft.Extensions.Caching.Memory;
using MonetizationGateway.Data;
using Microsoft.EntityFrameworkCore;

namespace MonetizationGateway.Services
{
    public class RateLimiter : IRateLimiter
    {
        private readonly IMemoryCache _cache;
        private readonly AppDbContext _db;

        public RateLimiter(IMemoryCache cache, AppDbContext db)
        {
            _cache = cache;
            _db = db;
        }

        public async Task<RateLimitDecision> CheckAsync(string customerId, string tierName, string endpoint, CancellationToken ct = default)
        {
            var perSecondKey = $"rl:sec:{customerId}:{DateTimeOffset.UtcNow:yyyyMMddHHmmss}";
            var count = _cache.GetOrCreate<int>(perSecondKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(1);
                return 0;
            });

            var limit = RateLimitContext.CurrentPerSecondLimit ?? 2;
            if (count + 1 > limit)
            {
                return new RateLimitDecision(false, "Per-second rate limit exceeded", 1);
            }
            _cache.Set(perSecondKey, count + 1);

            
            var now = DateTimeOffset.UtcNow;
            var monthStart = new DateTimeOffset(new DateTime(now.Year, now.Month, 1), TimeSpan.Zero);
            var successCount = await _db.ApiRequestLogs
                .Where(x => x.CustomerId == customerId && x.Success && x.TimestampUtc >= monthStart)
                .CountAsync(ct);

            var monthlyLimit = RateLimitContext.CurrentMonthlyQuota ?? 100;
            if (successCount >= monthlyLimit)
            {
                return new RateLimitDecision(false, "Monthly quota exceeded", null);
            }

            return new RateLimitDecision(true, null, null);
        }

    }

    
    public static class RateLimitContext
    {
        private static readonly AsyncLocal<(int? perSec, int? monthly)> _current = new();
        public static int? CurrentPerSecondLimit => _current.Value.perSec;
        public static int? CurrentMonthlyQuota => _current.Value.monthly;
        public static void Set(int perSec, int monthly) => _current.Value = (perSec, monthly);
        public static void Clear() => _current.Value = (null, null);
    }
}
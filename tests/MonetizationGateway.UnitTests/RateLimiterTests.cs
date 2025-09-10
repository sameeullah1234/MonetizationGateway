using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Services;
using MonetizationGateway.Data;
using MonetizationGateway.Entities;
using Xunit;

namespace MonetizationGateway.UnitTests
{
    public class RateLimiterTests
    {
        private AppDbContext CreateDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public async Task Allows_under_per_second_limit()
        {
            using var db = CreateDb();
            var cache = new MemoryCache(new MemoryCacheOptions());
            var limiter = new RateLimiter(cache, db);

            RateLimitContext.Set(perSec: 2, monthly: 100);
            var d1 = await limiter.CheckAsync("customerA", "Free", "/api/hello");
            var d2 = await limiter.CheckAsync("customerA", "Free", "/api/hello");

            d1.Allowed.Should().BeTrue();
            d2.Allowed.Should().BeTrue();
        }

        [Fact]
        public async Task Blocks_over_per_second_limit()
        {
            using var db = CreateDb();
            var cache = new MemoryCache(new MemoryCacheOptions());
            var limiter = new RateLimiter(cache, db);

            RateLimitContext.Set(perSec: 1, monthly: 100);
            var d1 = await limiter.CheckAsync("customerA", "Free", "/api/hello");
            var d2 = await limiter.CheckAsync("customerA", "Free", "/api/hello");

            d1.Allowed.Should().BeTrue();
            d2.Allowed.Should().BeFalse();
            d2.RetryAfterSeconds.Should().Be(1);
        }

        [Fact]
        public async Task Blocks_when_monthly_quota_exceeded()
        {
            using var db = CreateDb();
            var cache = new MemoryCache(new MemoryCacheOptions());
            var limiter = new RateLimiter(cache, db);

            for (int i = 0; i < 100; i++)
            {
                db.ApiRequestLogs.Add(new ApiRequestLog
                {
                    CustomerId = "customerA",
                    UserId = "user1",
                    Endpoint = "/api/hello",
                    TimestampUtc = DateTimeOffset.UtcNow,
                    Success = true
                });
            }
            db.SaveChanges();

            RateLimitContext.Set(perSec: 10, monthly: 100);
            var d = await limiter.CheckAsync("customerA", "Free", "/api/hello");

            d.Allowed.Should().BeFalse();
            d.Reason.Should().Contain("Monthly quota");
        }
    }
}
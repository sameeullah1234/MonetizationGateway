using MonetizationGateway.Data;
using MonetizationGateway.Entities;
using Microsoft.EntityFrameworkCore;

namespace MonetizationGateway.Services
{
    public class UsageLogger : IUsageLogger
    {
        private readonly AppDbContext _db;
        public UsageLogger(AppDbContext db) => _db = db;

        public async Task LogSuccessAsync(string customerId, string userId, string endpoint, DateTimeOffset tsUtc, System.Threading.CancellationToken ct = default)
        {
            _db.ApiRequestLogs.Add(new ApiRequestLog
            {
                CustomerId = customerId,
                UserId = userId,
                Endpoint = endpoint,
                TimestampUtc = tsUtc,
                Success = true
            });
            await _db.SaveChangesAsync(ct);
        }

        public async Task<int> GetCurrentMonthSuccessCountAsync(string customerId, System.Threading.CancellationToken ct = default)
        {
            var now = DateTimeOffset.UtcNow;
            var monthStart = new DateTimeOffset(new DateTime(now.Year, now.Month, 1), TimeSpan.Zero);
            return await _db.ApiRequestLogs
                .Where(x => x.CustomerId == customerId && x.Success && x.TimestampUtc >= monthStart)
                .CountAsync(ct);
        }
    }
}
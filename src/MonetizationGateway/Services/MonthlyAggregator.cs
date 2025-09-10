using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MonetizationGateway.Data;
using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Entities;

namespace MonetizationGateway.Services
{
    public class MonthlyAggregator : BackgroundService
    {
        private readonly ILogger<MonthlyAggregator> _logger;
        private readonly IServiceScopeFactory _scopeFactory;

        public MonthlyAggregator(ILogger<MonthlyAggregator> logger, IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
            do
            {
                try
                {
                    await AggregateCurrentMonthAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Aggregation error");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task AggregateCurrentMonthAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var _db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var now = DateTimeOffset.UtcNow;
            var start = new DateTimeOffset(new DateTime(now.Year, now.Month, 1), TimeSpan.Zero);

            var logs = await _db.ApiRequestLogs
                .Where(x => x.TimestampUtc >= start && x.Success)
                .ToListAsync(ct);

            var grouped = logs
                .GroupBy(l => new { l.CustomerId, l.Endpoint })
                .Select(g => new { g.Key.CustomerId, g.Key.Endpoint, Count = g.Count() })
                .ToList();

            foreach (var grp in grouped)
            {
                var existing = await _db.MonthlyUsages
                    .FirstOrDefaultAsync(m =>
                        m.CustomerId == grp.CustomerId &&
                        m.Year == now.Year &&
                        m.Month == now.Month &&
                        m.Endpoint == grp.Endpoint, ct);

                if (existing is null)
                {
                    existing = new MonthlyUsage
                    {
                        CustomerId = grp.CustomerId,
                        Year = now.Year,
                        Month = now.Month,
                        Endpoint = grp.Endpoint,
                        RequestCount = grp.Count,
                        Price = 0,
                        Tier = "Free",
                        GeneratedAtUtc = DateTimeOffset.UtcNow
                    };
                    _db.MonthlyUsages.Add(existing);
                }
                else
                {
                    existing.RequestCount = grp.Count;
                    existing.GeneratedAtUtc = DateTimeOffset.UtcNow;
                }
            }

            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Aggregated monthly usage for {Month}/{Year}", now.Month, now.Year);
        }
    }
}

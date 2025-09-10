using MonetizationGateway.Models;

namespace MonetizationGateway.Services
{
    public interface ITierProvider
    {
        TierConfig GetTier(string name);
        IReadOnlyDictionary<string, TierConfig> GetAll();
    }

    public interface IRateLimiter
    {
        Task<RateLimitDecision> CheckAsync(string customerId, string tierName, string endpoint, CancellationToken ct = default);
    }

    public record RateLimitDecision(bool Allowed, string? Reason, int? RetryAfterSeconds = null);

    public interface IUsageLogger
    {
        Task LogSuccessAsync(string customerId, string userId, string endpoint, DateTimeOffset tsUtc, CancellationToken ct = default);
        Task<int> GetCurrentMonthSuccessCountAsync(string customerId, CancellationToken ct = default);
    }
}
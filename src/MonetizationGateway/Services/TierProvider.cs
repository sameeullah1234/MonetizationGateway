using Microsoft.Extensions.Options;
using MonetizationGateway.Models;

namespace MonetizationGateway.Services
{
    public class TierProvider : ITierProvider
    {
        private readonly IOptionsMonitor<TierConfigMap> _options;
        public TierProvider(IOptionsMonitor<TierConfigMap> options) => _options = options;

        public TierConfig GetTier(string name)
        {
            var map = _options.CurrentValue;
            if (!map.TryGetValue(name, out var cfg))
                throw new KeyNotFoundException($"Tier '{name}' not found");
            return cfg;
        }

        public IReadOnlyDictionary<string, TierConfig> GetAll() => _options.CurrentValue;
    }
}
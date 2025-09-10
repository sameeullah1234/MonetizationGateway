namespace MonetizationGateway.Models
{

    public class TierConfigMap : Dictionary<string, TierConfig> { }
    public class TierConfig
    {
        public int MonthlyQuota { get; set; }
        public int PerSecondRate { get; set; }
        public decimal PricePerMonth { get; set; }
    }

    
}

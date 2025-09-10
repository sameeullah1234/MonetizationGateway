namespace MonetizationGateway.Entities
{
    public class MonthlyUsage
    {
        public int Id { get; set; }
        public string CustomerId { get; set; } = default!;
        public int Year { get; set; }
        public int Month { get; set; }
        public string Endpoint { get; set; } = default!;
        public int RequestCount { get; set; }
        public decimal Price { get; set; }
        public string Tier { get; set; } = "Free";
        public DateTimeOffset GeneratedAtUtc { get; set; }
    }
}
namespace MonetizationGateway.Entities
{
    public class ApiRequestLog
    {
        public int Id { get; set; }
        public string CustomerId { get; set; } = default!;
        public string UserId { get; set; } = default!;
        public string Endpoint { get; set; } = default!;
        public DateTimeOffset TimestampUtc { get; set; }
        public bool Success { get; set; }
    }
}
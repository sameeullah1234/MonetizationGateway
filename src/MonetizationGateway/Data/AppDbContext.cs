using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Entities;

namespace MonetizationGateway.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<ApiRequestLog> ApiRequestLogs => Set<ApiRequestLog>();
        public DbSet<MonthlyUsage> MonthlyUsages => Set<MonthlyUsage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ApiRequestLog>().HasIndex(x => x.CustomerId);
            modelBuilder.Entity<ApiRequestLog>().HasIndex(x => x.TimestampUtc);
            modelBuilder.Entity<MonthlyUsage>().HasIndex(x => new { x.CustomerId, x.Year, x.Month, x.Endpoint }).IsUnique();
        }
    }
}
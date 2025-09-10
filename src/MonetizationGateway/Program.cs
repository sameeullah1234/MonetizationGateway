using Microsoft.EntityFrameworkCore;
using MonetizationGateway.Data;
using MonetizationGateway.Middleware;
using MonetizationGateway.Models;
using MonetizationGateway.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("MonetizationDb"));

builder.Services.Configure<TierConfigMap>(
    builder.Configuration.GetSection("TierConfigMap"));
builder.Services.AddSingleton<ITierProvider, TierProvider>();

builder.Services.AddScoped<ITierProvider, TierProvider>();
builder.Services.AddScoped<IRateLimiter, RateLimiter>();
builder.Services.AddScoped<IUsageLogger, UsageLogger>();
builder.Services.AddMemoryCache();
builder.Services.AddTransient<RateLimitMiddleware>();

builder.Services.AddHostedService<MonthlyAggregator>();

var customerTiers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

builder.Services.AddSingleton<Func<HttpContext, (string, string)>>(
    _ => (ctx) =>
    {
        var customerId = ctx.Request.Headers["X-Customer-Id"].FirstOrDefault() ?? "anonymous";
        var tier = customerTiers.TryGetValue(customerId, out var t) ? t : "Free";
        return (customerId, tier);
    });

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Monetization Gateway API V1");
    c.RoutePrefix = string.Empty;
});

app.UseMiddleware<RateLimitMiddleware>();

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", () => "Monetization");

app.Run();

public partial class Program { }
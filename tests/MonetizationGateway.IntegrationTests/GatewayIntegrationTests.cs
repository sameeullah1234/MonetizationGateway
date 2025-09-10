
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Threading.Tasks;
using Xunit;

namespace MonetizationGateway.IntegrationTests
{
    public class GatewayIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        public GatewayIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Return429()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add("X-Customer-Id", "customer_rate");
            client.DefaultRequestHeaders.Add("X-User-Id", "user1");

            var r1 = await client.GetAsync("/api/hello");
            var r2 = await client.GetAsync("/api/hello");
            var r3 = await client.GetAsync("/api/hello");

            r1.StatusCode.Should().Be(HttpStatusCode.OK);
            r2.StatusCode.Should().Be(HttpStatusCode.OK);
            r3.StatusCode.Should().Be((HttpStatusCode)429);
            r3.Headers.Contains("Retry-After").Should().BeTrue();
        }
    }
}
using System.Net;
using AppCoiffure.Infrastructure;

namespace AppCoiffure.Tests;

/// <summary>Sonde du HEALTHCHECK Docker : tests unitaires, sans MySQL.</summary>
public class HealthProbeTests
{
    [Theory]
    [InlineData(null, "http://localhost:8080/health/ready")]
    [InlineData("", "http://localhost:8080/health/ready")]
    [InlineData("5000", "http://localhost:5000/health/ready")]
    [InlineData("8080;8081", "http://localhost:8080/health/ready")]
    public void Ready_url_uses_the_first_http_port(string ports, string expected)
    {
        Assert.Equal(new Uri(expected), HealthProbe.ReadyUrl(ports));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, 0)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 1)]
    public async Task Exit_code_follows_the_health_status(HttpStatusCode status, int expected)
    {
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(status)));
        Assert.Equal(expected, await HealthProbe.RunAsync(client, HealthProbe.ReadyUrl("8080")));
    }

    [Fact]
    public async Task Unreachable_application_is_reported_unhealthy()
    {
        using var client = new HttpClient(new StubHandler(_ => throw new HttpRequestException("connexion refusée")));
        Assert.Equal(1, await HealthProbe.RunAsync(client, HealthProbe.ReadyUrl("8080")));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}

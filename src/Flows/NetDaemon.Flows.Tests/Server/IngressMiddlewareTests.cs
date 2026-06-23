using System.Net;
using System.Net.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Server;

namespace NetDaemon.Flows.Tests.Server;

public sealed class IngressMiddlewareTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        _app = builder.Build();

        _app.UseFlowsIngressPathBase();
        _app.UseRouting();
        _app.MapGet("/api/health", (HttpContext ctx) =>
            Results.Ok(new { status = "ok", pathBase = ctx.Request.PathBase.Value }));

        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    [Fact]
    public async Task RoutesUnderIngressPrefixWhenHeaderPresent()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/hassio_ingress/abc/api/health");
        request.Headers.Add(IngressMiddleware.IngressHeader, "/hassio_ingress/abc");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Contain("/hassio_ingress/abc");
    }

    [Fact]
    public async Task RoutesNormallyWithoutHeader()
    {
        (await _client.GetAsync("/api/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }
}

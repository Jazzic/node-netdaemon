using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace NetDaemon.Flows.Server;

/// <summary>
/// Honors the Home Assistant ingress path prefix. HA forwards requests with the ingress prefix in the
/// path and an <c>X-Ingress-Path</c> header; this strips the prefix into <see cref="HttpRequest.PathBase"/>
/// so the absolute <c>/api</c> and <c>/hubs</c> routes match, while the SPA's relative asset URLs
/// resolve under the prefix in the browser.
/// </summary>
public static class IngressMiddleware
{
    /// <summary>The Home Assistant ingress path header.</summary>
    public const string IngressHeader = "X-Ingress-Path";

    /// <summary>Adds the ingress path-base middleware. Call before routing/static files.</summary>
    /// <param name="app">The application builder.</param>
    public static IApplicationBuilder UseFlowsIngressPathBase(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.Use(async (context, next) =>
        {
            var ingressPath = context.Request.Headers[IngressHeader].FirstOrDefault();
            if (!string.IsNullOrEmpty(ingressPath)
                && context.Request.Path.StartsWithSegments(ingressPath, out var remainder))
            {
                context.Request.PathBase = context.Request.PathBase.Add(ingressPath);
                context.Request.Path = remainder;
            }

            await next().ConfigureAwait(false);
        });
    }
}

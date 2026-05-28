using CampusHub.ConfigCenter.Models;
using Microsoft.Extensions.Options;

namespace CampusHub.ConfigCenter.Middleware;

public class PortalHeaderMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IOptions<PortalOptions> _options;

    public PortalHeaderMiddleware(RequestDelegate next, IOptions<PortalOptions> options)
    {
        _next = next;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var portal = _options.Value;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Portal-Title"] = portal.Title;
            context.Response.Headers["X-Portal-Semester"] = portal.Semester;
            return Task.CompletedTask;
        });

        await _next(context);
    }
}
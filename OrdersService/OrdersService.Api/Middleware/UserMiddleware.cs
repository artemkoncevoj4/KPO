using OrdersService.Api.Extensions;

namespace OrdersService.Api.Middleware;

public sealed class UserIdMiddleware
{
    private const string HeaderName = "X-User-Id";
    private readonly RequestDelegate _next;

    public UserIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        if (ctx.Request.Path.StartsWithSegments("/health") ||
            ctx.Request.Path.StartsWithSegments("/swagger"))
        {
            await _next(ctx);
            return;
        }

        var raw = ctx.Request.Headers[HeaderName].FirstOrDefault();

        if (!Guid.TryParse(raw, out var userId))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsJsonAsync(new
            {
                error = "X-User-Id header must be a valid GUID"
            });
            return;
        }

        ctx.SetUserId(userId);
        await _next(ctx);
    }
}
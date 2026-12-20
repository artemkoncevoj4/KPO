using Microsoft.AspNetCore.Mvc;
using OrdersService.Domain.Exceptions;

namespace OrdersService.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _log;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> log)
    {
        _next = next;
        _log = log;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            await HandleAsync(ctx, ex);
        }
    }

    private async Task HandleAsync(HttpContext ctx, Exception ex)
    {
        var (status, title) = ex switch
        {
            UserIdRequiredException          => (400, "user_id is required"),
            InvalidAmountException           => (400, "amount must be positive"),
            OrderNotFoundException           => (404, "order not found"),
            InvalidStatusTransitionException => (409, "invalid status transition"),
            StatusConflictException          => (409, "conflicting order status"),
            _                                => (500, "internal server error")
        };

        if (status == 500)
            _log.LogError(ex, "Unhandled exception");
        else
            _log.LogWarning(ex, "Handled domain exception: {Title}", title);

        if (ctx.Response.HasStarted) return;

        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/problem+json";

        await ctx.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title  = title,
            Type   = ex.GetType().Name
        });
    }
}
namespace OrdersService.Api.Extensions;

public static class HttpContextExtensions
{
    private const string Key = "user_id";

    public static void SetUserId(this HttpContext ctx, Guid userId)
        => ctx.Items[Key] = userId;

    public static Guid GetUserId(this HttpContext ctx)
    {
        if (ctx.Items.TryGetValue(Key, out var value) && value is Guid g)
            return g;

        throw new InvalidOperationException("user_id is not set.");
    }
}
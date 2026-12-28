using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AdminWebApp.Models;

public sealed class LastActivityMiddleware(
    RequestDelegate next,
    IMemoryCache cache,
    ILogger<LastActivityMiddleware> logger)
{
    private static readonly TimeSpan ThrottleWindow = TimeSpan.FromMinutes(2);

    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        await next(context);

        if (context.User.Identity?.IsAuthenticated != true)
            return;

        var userIdRaw = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdRaw, out var userId))
            return;

        var cacheKey = $"last-activity:{userId}";
        if (cache.TryGetValue(cacheKey, out _))
            return;

        var now = DateTime.UtcNow;

        cache.Set(cacheKey, now, ThrottleWindow);

        try
        {
            await dbContext.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(u => u.TimeOfLastActivity, now),
                    context.RequestAborted);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            cache.Remove(cacheKey);
            logger.LogWarning(ex, "Failed to update TimeOfLastActivity for user {UserId}", userId);
        }
    }
}
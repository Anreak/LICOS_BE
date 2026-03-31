using licos_be.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace licos_be.Middleware;

/// <summary>
/// Lightweight middleware that bumps Session.LastSeenAt for the current user.
/// Throttled to once every 5 minutes per session to avoid excessive DB writes.
/// </summary>
public class LastSeenMiddleware
{
    private readonly RequestDelegate _next;

    public LastSeenMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, LicosDbContext db)
    {
        // Execute the request first
        await _next(context);

        // Only update for authenticated API requests
        if (!context.User.Identity?.IsAuthenticated ?? true)
            return;

        var userIdStr = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdStr, out var userId))
            return;

        try
        {
            var now = DateTime.UtcNow;
            var threshold = now.AddMinutes(-5); // Only update if last seen > 5 min ago

            // Find the most recent active session for this user
            var session = await db.Sessions
                .Where(s => s.UserId == userId
                            && s.RevokedAt == null
                            && s.ExpiresAt > now
                            && s.LastSeenAt < threshold)
                .OrderByDescending(s => s.LastSeenAt)
                .FirstOrDefaultAsync();

            if (session != null)
            {
                session.LastSeenAt = now;
                await db.SaveChangesAsync();
            }
        }
        catch
        {
            // Never let session tracking break the request pipeline
        }
    }
}

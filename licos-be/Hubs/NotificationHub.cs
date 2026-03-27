using licos_be.Models;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace licos_be.Hubs
{
    public class NotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            try
            {
                var userId = GetUserId();

                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    $"user_{userId}"
                );
            }
            catch
            {
                Context.Abort(); 
            }

            await base.OnConnectedAsync();
        }

        private Guid GetUserId()
        {
            var userIdClaim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
                throw new UnauthorizedAccessException();

            return Guid.Parse(userIdClaim);
        }
    }
}
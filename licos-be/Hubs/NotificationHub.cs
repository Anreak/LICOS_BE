using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace licos_be.Hubs
{
    public class NotificationHub : Hub
    {
        private const string UserGroupPrefix = "user_";
        private const string CompetitionGroupPrefix = "competition:";

        public static string GetCompetitionGroupName(Guid competitionId)
        {
            return $"{CompetitionGroupPrefix}{competitionId:D}";
        }

        public override async Task OnConnectedAsync()
        {
            var userId = TryGetUserId();
            if (userId.HasValue)
            {
                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    $"{UserGroupPrefix}{userId.Value:D}");
            }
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

        public async Task JoinCompetitionGroup(string competitionId)
        {
            if (!Guid.TryParse(competitionId, out var parsedCompetitionId))
            {
                throw new HubException("Invalid competition id.");
            }

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                GetCompetitionGroupName(parsedCompetitionId));
        }

        public async Task LeaveCompetitionGroup(string competitionId)
        {
            if (!Guid.TryParse(competitionId, out var parsedCompetitionId))
            {
                throw new HubException("Invalid competition id.");
            }

            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                GetCompetitionGroupName(parsedCompetitionId));
        }

        private Guid? TryGetUserId()
        {
            var userIdClaim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim))
            {
                return null;
            }

            return Guid.TryParse(userIdClaim, out var userId)
                ? userId
                : null;
        }
    }
}

using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace licos_be.Hubs
{
    public class ChatHub : Hub
    {
        private static readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> _connections
            = new();

        private static readonly ConcurrentDictionary<string, DateTime> _typingTracker
            = new();

        private readonly IChatRepository _chatRepository;
        private readonly IChatService _chatService;

        public ChatHub(IChatRepository chatRepository, IChatService chatService)
        {
            _chatRepository = chatRepository;
            _chatService = chatService;
        }

        // =========================
        // CONNECTION
        // =========================
        public override async Task OnConnectedAsync()
        {
            var userId = GetUserId();

            if (userId != Guid.Empty)
            {
                var userConnections = _connections.GetOrAdd(userId, _ => new ConcurrentDictionary<string, byte>());
                userConnections.TryAdd(Context.ConnectionId, 0);

                await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");

                await Clients.Others.SendAsync("UserOnline", new
                {
                    userId,
                    isOnline = true
                });
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = GetUserId();

            if (_connections.TryGetValue(userId, out var connections))
            {
                connections.TryRemove(Context.ConnectionId, out _);

                if (connections.IsEmpty)
                {
                    _connections.TryRemove(userId, out _);

                    await Clients.Others.SendAsync("UserOffline", new
                    {
                        userId,
                        isOnline = false
                    });
                }
            }

            await base.OnDisconnectedAsync(exception);
        }

        // =========================
        // GROUP MANAGEMENT
        // =========================
        public async Task JoinConversation(string conversationId)
        {
            var userId = GetUserId();

            if (!Guid.TryParse(conversationId, out var convId))
                throw new HubException("Invalid conversationId");

            var participant = await _chatRepository.GetParticipantAsync(convId, userId);

            if (participant == null || !participant.IsActive)
                throw new HubException("No permission to join this conversation");

            await Groups.AddToGroupAsync(Context.ConnectionId, conversationId);
        }

        public async Task LeaveConversation(string conversationId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, conversationId);
        }

        // =========================
        // TYPING EVENT (ANTI-SPAM)
        // =========================
        public async Task SendTyping(Guid conversationId, bool isTyping)
        {
            var userId = GetUserId();

            var key = $"{userId}_{conversationId}";
            var now = DateTime.UtcNow;

            if (_typingTracker.TryGetValue(key, out var lastTime))
            {
                if ((now - lastTime).TotalMilliseconds < 500)
                    return;
            }

            _typingTracker[key] = now;

            await Clients.OthersInGroup(conversationId.ToString())
                .SendAsync("UserTyping", new
                {
                    conversationId,
                    userId,
                    isTyping
                });
        }

        public async Task RestrictChat(string conversationId, string targetUserId, int durationMinutes)
        {
            var organizerId = GetUserId();

            if (!Guid.TryParse(conversationId, out var convId))
                throw new HubException("Invalid conversationId");

            if (!Guid.TryParse(targetUserId, out var targetId))
                throw new HubException("Invalid targetUserId");

            // call service
            await _chatService.RestrictChatAsync(convId, organizerId, targetId, durationMinutes);
        }

        // =========================
        // HELPER
        // =========================
        private Guid GetUserId()
        {
            var user = Context.User;

            var claim = user?.Claims.FirstOrDefault(c =>
                c.Type == "sub" ||
                c.Type == ClaimTypes.NameIdentifier ||
                c.Type == "nameidentifier"
            );

            return claim != null ? Guid.Parse(claim.Value) : Guid.Empty;
        }

        // =========================
        // CHECK ONLINE (FOR SERVICE)
        // =========================
        public static bool IsUserOnline(Guid userId)
        {
            return _connections.ContainsKey(userId);
        }
    }
}
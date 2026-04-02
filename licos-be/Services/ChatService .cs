using licos_be.DTOs.Chat;
using licos_be.Hubs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using Microsoft.AspNetCore.SignalR;

namespace licos_be.Services
{
    public class ChatService : IChatService
    {
        private readonly IChatRepository _repo;
        private readonly IHubContext<ChatHub> _hub;

        public ChatService(IChatRepository repo, IHubContext<ChatHub> hub)
        {
            _repo = repo;
            _hub = hub;
        }

        // =====================================================
        // QUERY
        // =====================================================
        // List conversations
        public async Task<List<ConversationDto>> GetConversationsAsync(Guid userId)
        {
            var conversations = await _repo.GetUserConversationsAsync(userId);

            return conversations.Select(c => new ConversationDto
            {
                ConversationId = c.ConversationId,
                Title = c.Title,
                LastMessage = c.Messages
                    .OrderByDescending(m => m.SentAt)
                    .Select(m => m.Body)
                    .FirstOrDefault(),

                LastMessageTime = c.Messages
                    .OrderByDescending(m => m.SentAt)
                    .Select(m => m.SentAt)
                    .FirstOrDefault()
            }).ToList();
        }

        // Get messages
        public async Task<List<MessageResponseDto>> GetMessagesAsync(Guid conversationId, Guid userId, int pageSize, DateTime? before)
        {
            var conversation = await _repo.GetByIdAsync(conversationId);

            if (conversation == null)
                throw new Exception("Conversation not found");

            var isParticipant = conversation.ConversationParticipants
                .Any(p => p.UserId == userId);

            if (!isParticipant)
                throw new Exception("No permission");

            var query = conversation.Messages.AsQueryable();

            // 🔥 load tin cũ hơn
            if (before.HasValue)
            {
                query = query.Where(m => m.SentAt < before.Value);
            }

            return query
                .OrderByDescending(m => m.SentAt)
                .Take(pageSize)
                .OrderBy(m => m.SentAt)
                .Select(m => new MessageResponseDto
                {
                    MessageId = m.MessageId,
                    SenderUserId = m.SenderUserId,
                    SenderName = m.SenderUser != null ? m.SenderUser.FullName : "Unknown",
                    SenderAvatar = m.SenderUser != null ? m.SenderUser.AvatarUrl : null,
                    Body = m.Body,
                    CreatedAt = m.SentAt
                })
                .ToList();
        }

        // =====================================================
        // COMMAND
        // =====================================================
        // Send message
        public async Task<MessageResponseDto> SendMessageAsync(Guid conversationId, Guid senderId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                throw new Exception("Message cannot be empty.");

            if (content.Length > 1000)
                throw new Exception("Message exceeds 1000 characters.");

            var conversation = await _repo.GetByIdAsync(conversationId);

            if (conversation == null)
                throw new Exception("Conversation not found");

            var isParticipant = conversation.ConversationParticipants
                .Any(p => p.UserId == senderId);

            if (!isParticipant)
                throw new Exception("You are not allowed in this conversation");

            var message = new Message
            {
                MessageId = Guid.NewGuid(),
                ConversationId = conversationId,
                SenderUserId = senderId,
                Body = content,
                SentAt = DateTime.UtcNow
            };

            await _repo.AddMessageAsync(message);

            conversation.LastMessageAt = DateTime.UtcNow;
            conversation.UpdatedAt = DateTime.UtcNow;

            await _repo.SaveChangesAsync();

            var sender = await _repo.GetUserByIdAsync(senderId);

            var dto = new MessageResponseDto
            {
                MessageId = message.MessageId,
                SenderUserId = senderId,
                SenderName = sender?.FullName ?? "Unknown",
                SenderAvatar = sender?.AvatarUrl,
                Body = message.Body,
                CreatedAt = message.SentAt.ToUniversalTime()
            };

            // Realtime theo conversation
            await _hub.Clients.Group(conversationId.ToString())
                .SendAsync("ReceiveMessage", dto);

            return dto;
        }
    }
}
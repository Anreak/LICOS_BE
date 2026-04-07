using licos_be.Constants;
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
        private readonly IChatRepository _chatRepository;
        private readonly ICompetitionRepository _competitionRepository;
        private readonly IHubContext<ChatHub> _hub;
        private readonly INotificationService _notificationService;

        public ChatService(IChatRepository chatRepository, ICompetitionRepository competitionRepository,IHubContext<ChatHub> hub, INotificationService notificationService)
        {
            _chatRepository = chatRepository;
            _competitionRepository = competitionRepository;
            _hub = hub;
            _notificationService = notificationService;
        }

        // =====================================================
        // QUERY
        // =====================================================
        // List conversations
        public async Task<List<ConversationDto>> GetConversationsAsync(Guid userId)
        {
            var conversations = await _chatRepository.GetUserConversationsAsync(userId);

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
            var conversation = await _chatRepository.GetByIdAsync(conversationId);

            if (conversation == null)
                throw new Exception("Conversation not found");

            var isParticipant = conversation.ConversationParticipants
                .Any(p => p.UserId == userId);

            if (!isParticipant)
                throw new Exception("No permission");

            var query = conversation.Messages.AsQueryable();

            // load tin cũ hơn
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

            var conversation = await _chatRepository.GetByIdAsync(conversationId);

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

            await _chatRepository.AddMessageAsync(message);

            conversation.LastMessageAt = DateTime.UtcNow;
            conversation.UpdatedAt = DateTime.UtcNow;

            await _chatRepository.SaveChangesAsync();

            var sender = await _chatRepository.GetUserByIdAsync(senderId);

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

            // NOTIFICATION
            var receivers = conversation.ConversationParticipants
                .Where(p => p.UserId != senderId && p.IsActive)
                .Select(p => p.UserId)
                .Distinct()
                .ToList();

            if (receivers.Any())
            {
                var payloads = receivers.Select(userId => (
                    userId,
                    new Dictionary<string, string>
                    {
                        ["title"] = "Tin nhắn mới",
                        ["message"] = $"{sender?.FullName ?? "Someone"}: {content}",
                        ["ConversationId"] = conversationId.ToString()
                    }
                )).ToList();

                await _notificationService.NotifyBulkAsync(
                    payloads,
                    "NEW_MESSAGE",
                    sendEmail: false 
                );
            }
            return dto;
        }

        public async Task<Guid> GetOrCreatePrivateChatAsync(Guid competitionId, Guid memberId)
        {
            var competition = await _competitionRepository.GetByIdAsync(competitionId);
            if (competition == null)
                throw new Exception("Competition not found");

            var organizerId = competition.CreatedByUserId;

            // A5 - Unauthorized
            var isMember = await _competitionRepository.IsUserRegisteredAsync(competitionId, memberId);
            if (!isMember)
                throw new Exception("You are not allowed to chat in this competition.");

            var existing = await _chatRepository
                .GetPrivateChatAsync(competitionId, memberId, organizerId);

            if (existing != null)
                return existing.ConversationId;

            // A1 - Create new conversation
            var conversation = new Conversation
            {
                ConversationId = Guid.NewGuid(),
                CompetitionId = competitionId,
                ConversationTypeCode = ConversationTypeCode.PRIVATE,
                Title = "Chat with Organizer",
                CreatedByUserId = memberId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _chatRepository.AddConversationAsync(conversation);

            await _chatRepository.AddConversationParticipantAsync(new ConversationParticipant
            {
                ConversationParticipantId = Guid.NewGuid(),
                ConversationId = conversation.ConversationId,
                UserId = memberId,
                ParticipantRoleCode = "MEMBER",
                IsActive = true,
                JoinedAt = DateTime.UtcNow
            });

            await _chatRepository.AddConversationParticipantAsync(new ConversationParticipant
            {
                ConversationParticipantId = Guid.NewGuid(),
                ConversationId = conversation.ConversationId,
                UserId = organizerId,
                ParticipantRoleCode = "ORGANIZER",
                IsActive = true,
                JoinedAt = DateTime.UtcNow
            });

            await _chatRepository.SaveChangesAsync();

            return conversation.ConversationId;
        }

        public async Task AutoJoinCompetitionChatAsync(Guid competitionId, Guid userId)
        {
            // 1. Lấy group chat
            var conversation = await _chatRepository.GetCompetitionGroupChatAsync(competitionId);

            // 2. Nếu chưa có → tạo mới
            if (conversation == null)
            {
                var competition = await _competitionRepository.GetByIdAsync(competitionId);

                if (competition == null)
                    throw new Exception("Competition not found");

                var title = $"[{competition.CompetitionCode}] {competition.Title}";

                conversation = new Conversation
                {
                    ConversationId = Guid.NewGuid(),
                    CompetitionId = competitionId,
                    ConversationTypeCode = ConversationTypeCode.GROUP,
                    Title = title, 
                    CreatedByUserId = userId,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsClosed = false
                };

                await _chatRepository.AddConversationAsync(conversation);
                await _chatRepository.SaveChangesAsync();
            }

            // 3. Check đã join chưa
            var existed = conversation.ConversationParticipants
                .Any(p => p.UserId == userId);

            if (existed) return;

            // 4. Add participant
            var participant = new ConversationParticipant
            {
                ConversationParticipantId = Guid.NewGuid(),
                ConversationId = conversation.ConversationId,
                UserId = userId,
                ParticipantRoleCode = "MEMBER",
                IsActive = true,
                JoinedAt = DateTime.UtcNow
            };

            await _chatRepository.AddConversationParticipantAsync(participant);
            await _chatRepository.SaveChangesAsync();
        }

        public async Task AutoJoinTeamAsync(Guid competitionId, List<Guid> teamMemberIds)
        {
            foreach (var userId in teamMemberIds)
            {
                await AutoJoinCompetitionChatAsync(competitionId, userId);
            }
        }

        public async Task RemoveUserFromCompetitionChatAsync(Guid competitionId, Guid userId)
        {
            var conversation = await _chatRepository.GetCompetitionGroupChatAsync(competitionId);

            if (conversation == null) return;

            var participant = conversation.ConversationParticipants
                .FirstOrDefault(p => p.UserId == userId);

            if (participant == null) return;

            participant.IsActive = false;

            await _chatRepository.SaveChangesAsync();

            // realtime notify
            await _hub.Clients.Group(conversation.ConversationId.ToString())
                .SendAsync("UserLeft", new
                {
                    userId,
                    conversationId = conversation.ConversationId
                });
        }
    }
}
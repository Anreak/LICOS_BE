using licos_be.Constants;
using licos_be.DTOs.Chat;
using licos_be.Hubs;
using licos_be.Interfaces.IRepositories;
using licos_be.Interfaces.IServices;
using licos_be.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace licos_be.Services
{
    public class ChatService : IChatService
    {
        private static readonly ConcurrentDictionary<Guid, List<DateTime>> _messageLogs = new();

        private const int RATE_LIMIT = 5;
        private static readonly TimeSpan RATE_WINDOW = TimeSpan.FromSeconds(10);

        private readonly IChatRepository _chatRepository;
        private readonly ICompetitionRepository _competitionRepository;
        private readonly IHubContext<ChatHub> _hub;
        private readonly INotificationService _notificationService;
        private readonly LicosDbContext _context;

        public ChatService(IChatRepository chatRepository, ICompetitionRepository competitionRepository,IHubContext<ChatHub> hub, INotificationService notificationService,LicosDbContext context)
        {
            _chatRepository = chatRepository;
            _competitionRepository = competitionRepository;
            _hub = hub;
            _notificationService = notificationService;
            _context = context;
        }

        // =====================================================
        // Query
        // =====================================================
        // List conversations
        public async Task<List<ConversationDto>> GetConversationsAsync(Guid userId)
        {
            return await _chatRepository.GetUserConversationsAsync(userId);
        }

        // Get messages
        public async Task<List<MessageResponseDto>> GetMessagesAsync(Guid conversationId, Guid userId, int pageSize, DateTime? before)
        {
            var conversation = await _chatRepository.GetByIdAsync(conversationId);

            if (conversation == null)
                throw new Exception("Không tìm thấy cuộc trò chuyện");

            if (conversation.IsClosed)
                throw new Exception("Cuộc trò chuyện đã bị đóng");

            var isParticipant = conversation.ConversationParticipants
                .Any(p => p.UserId == userId && p.IsActive);

            if (!isParticipant)
                throw new Exception("Không được phép");

            var query = _context.Messages
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId);

            // load tin cũ hơn
            if (before.HasValue)
            {
                query = query.Where(m => m.SentAt < before.Value);
            }

            return await query
                .OrderByDescending(m => m.SentAt)
                .Take(pageSize)
                .OrderBy(m => m.SentAt)
                .Select(m => new MessageResponseDto
                {
                    MessageId = m.MessageId,
                    SenderUserId = m.SenderUserId,
                    SenderName = m.SenderUser.FullName,
                    SenderAvatar = m.SenderUser.AvatarUrl,
                    Body = m.DeletedAt != null ? "Tin nhắn đã bị xoá" : m.Body,
                    CreatedAt = m.SentAt,
                    EditedAt = m.EditedAt,
                    IsDeleted = m.DeletedAt != null
                })
                .ToListAsync();
        }

        public async Task<List<ParticipantDto>> GetParticipantsAsync(Guid conversationId, Guid userId)
        {
            var conversation = await _chatRepository.GetByIdAsync(conversationId);

            if (conversation == null)
                throw new Exception("Không tìm thấy cuộc trò chuyện");

            var participants = conversation.ConversationParticipants?
                .Where(p => p.IsActive)
                .ToList() ?? new List<ConversationParticipant>();

            var isMember = participants
                .Any(p => p.UserId == userId);

            if (!isMember)
                throw new Exception("Không có quyền");

            var userIds = participants
                .Select(p => p.UserId)
                .Distinct()
                .ToList();

            var onlineUserIds = await _context.Sessions
                 .Where(s =>
                     userIds.Contains(s.UserId) &&
                     s.RevokedAt == null &&
                     s.ExpiresAt > DateTime.UtcNow &&
                     s.LastSeenAt >= DateTime.UtcNow.AddMinutes(-15))
                 .Select(s => s.UserId)
                 .Distinct()
                 .ToListAsync();

            return participants
                .Select(p => new ParticipantDto
                {
                    UserId = p.UserId,
                    FullName = p.User?.FullName ?? "Không xác định",
                    AvatarUrl = p.User?.AvatarUrl,
                    Role = p.ParticipantRoleCode switch
                    {
                        "ORGANIZER" => "organizer",
                        "ADMIN" => "admin",
                        "MENTOR" => "mentor",
                        _ => "member"
                    },
                    IsActive = p.IsActive,
                    ChatRestrictedUntil = p.ChatRestrictedUntil,
                    IsOnline = onlineUserIds.Contains(p.UserId)
                })
                .ToList();
        }

        public async Task<object> GetMyStatusAsync(Guid conversationId, Guid userId)
        {
            var participant = await _chatRepository.GetParticipantAsync(conversationId, userId);

            if (participant == null || !participant.IsActive)
                throw new Exception("Không có quyền");

            var isRestricted = participant.ChatRestrictedUntil.HasValue &&
                               participant.ChatRestrictedUntil > DateTime.UtcNow;

            return new
            {
                isRestricted,
                restrictedUntil = participant.ChatRestrictedUntil
            };
        }
        // =====================================================
        // Command
        // =====================================================
        // Send message
        public async Task<MessageResponseDto> SendMessageAsync(Guid conversationId, Guid senderId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                throw new Exception("Tin nhắn không được để trống.");

            if (content.Length > 1000)
                throw new Exception("Tin nhắn vượt quá 1000 ký tự.");

            if (!IsAllowedToSendMessage(senderId))
                throw new Exception("Bạn đang gửi tin nhắn quá nhanh. Vui lòng thử lại sau.");

            var conversation = await _chatRepository.GetByIdAsync(conversationId);

            if (conversation == null)
                throw new Exception("Không tìm thấy cuộc trò chuyện");

            if (conversation.IsClosed)
                throw new Exception("Cuộc trò chuyện đã bị đóng");

            var participant = conversation.ConversationParticipants
                .FirstOrDefault(p => p.UserId == senderId && p.IsActive);

            if (participant == null)
                throw new Exception("Bạn không được phép tham gia cuộc trò chuyện này.");

            if (participant.ChatRestrictedUntil.HasValue && participant.ChatRestrictedUntil > DateTime.UtcNow)
            {
                throw new Exception($"Bạn đang bị mute đến {participant.ChatRestrictedUntil:HH:mm dd/MM}");
            }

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
                SenderName = sender?.FullName ?? "Không xác định",
                SenderAvatar = sender?.AvatarUrl,
                Body = message.Body,
                CreatedAt = message.SentAt,
                EditedAt = null,
                IsDeleted = false
            };

            await _hub.Clients.Group(conversationId.ToString())
                .SendAsync("ReceiveMessage", dto);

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
                        ["message"] = $"Bạn có tin nhắn mới từ {sender?.FullName ?? "một người dùng"}",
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
                throw new Exception("Không tìm thấy cuộc thi");

            if (competition.StatusCode == CompetitionStatusCode.Closed)
                throw new InvalidOperationException("Cuộc thi đã đóng");

            var organizerId = competition.CreatedByUserId;

            // A5 - Unauthorized
            var isMember = await _competitionRepository.IsUserRegisteredAsync(competitionId, memberId);
            if (!isMember)
                throw new Exception("Bạn không được phép trò chuyện trong cuộc thi này.");

            var existing = await _chatRepository
                .GetPrivateChatAsync(competitionId, memberId, organizerId);

            if (existing != null)
                return existing.ConversationId;

            var member = await _chatRepository.GetUserByIdAsync(memberId);
            var organizer = await _chatRepository.GetUserByIdAsync(organizerId);

            var memberName = member?.FullName ?? member?.Email ?? "User";
            var organizerName = organizer?.FullName ?? organizer?.Email ?? "Organizer";

            var conversation = new Conversation
            {
                ConversationId = Guid.NewGuid(),
                CompetitionId = competitionId,
                ConversationTypeCode = ConversationTypeCode.PRIVATE, 
                Title = $"{memberName} - {organizerName}",

                InitiatorUserId = memberId, 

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

            try
            {
                await _chatRepository.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // nếu 2 request cùng tạo → lấy lại cái đã tồn tại
                var retry = await _chatRepository
                    .GetPrivateChatAsync(competitionId, memberId, organizerId);

                if (retry != null)
                    return retry.ConversationId;

                throw;
            }

            return conversation.ConversationId;
        }

        public async Task AutoJoinCompetitionChatAsync(Guid competitionId, Guid userId)
        {

            var competition = await _competitionRepository.GetByIdAsync(competitionId);
            if (competition == null)
                throw new Exception("Không tìm thấy cuộc thi");

            var organizerId = competition.CreatedByUserId;

            var conversation = await _chatRepository.GetCompetitionGroupChatAsync(competitionId);

            // Nếu chưa có → tạo mới
            if (conversation == null)
            {
                var title = $"{competition.CompetitionCode}-{competition.Title}";

                conversation = new Conversation
                {
                    ConversationId = Guid.NewGuid(),
                    CompetitionId = competitionId,
                    ConversationTypeCode = ConversationTypeCode.GROUP,
                    Title = title,
                    CreatedByUserId = organizerId, 
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsClosed = false
                };

                await _chatRepository.AddConversationAsync(conversation);

                // thêm organizer từ đầu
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
            }

            // Đảm bảo organizer luôn tồn tại 
            var hasOrganizer = await _chatRepository
                .GetUserConversationsAsync(organizerId);

            var existsOrganizer = await _context.ConversationParticipants
                .AnyAsync(p => p.ConversationId == conversation.ConversationId && p.UserId == organizerId);

            if (!existsOrganizer)
            {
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
            }
 
            var existed = await _context.ConversationParticipants
                .AnyAsync(p => p.ConversationId == conversation.ConversationId && p.UserId == userId);

            if (existed) return;

            await _chatRepository.AddConversationParticipantAsync(new ConversationParticipant
            {
                ConversationParticipantId = Guid.NewGuid(),
                ConversationId = conversation.ConversationId,
                UserId = userId,
                ParticipantRoleCode = "MEMBER",
                IsActive = true,
                JoinedAt = DateTime.UtcNow
            });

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

            await _hub.Clients.Group(conversation.ConversationId.ToString())
                .SendAsync("UserLeft", new
                {
                    userId,
                    conversationId = conversation.ConversationId
                });
        }

        // =========================
        // Read / Unread 
        // =========================
        public async Task<ConversationReadDto> MarkAsReadAsync(Guid conversationId, Guid userId)
        {
            var participant = await _chatRepository.GetParticipantAsync(conversationId, userId);

            if (participant == null || !participant.IsActive)
                throw new Exception("Không có quyền");

            var conversation = await _chatRepository.GetByIdAsync(conversationId);
            if (conversation == null)
                throw new Exception("Cuộc trò chuyện không tồn tại");

            if (conversation.IsClosed)
                throw new Exception("Cuộc trò chuyện đã bị đóng");

            var now = DateTime.UtcNow;

            await _chatRepository.UpsertLastReadAsync(conversationId, userId, now);
            await _chatRepository.SaveChangesAsync();

            var unreadCount = await _chatRepository.CountUnreadMessagesAsync(conversationId, now);

            await _hub.Clients.Group(conversationId.ToString())
                .SendAsync("MessageRead", new
                {
                    conversationId,
                    userId,
                    lastReadAt = now
                });

            return new ConversationReadDto
            {
                ConversationId = conversationId,
                LastReadAt = now,
                UnreadCount = unreadCount
            };
        }

        // =========================
        // Edit / Delete Message
        // =========================
        public async Task<MessageResponseDto> EditMessageAsync(Guid messageId, Guid userId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                throw new Exception("Nội dung không được trống");

            var message = await _chatRepository.GetMessageByIdAsync(messageId);

            if (message == null)
                throw new Exception("Tin nhắn không tồn tại");

            if (message.SenderUserId != userId)
                throw new Exception("Bạn không có quyền sửa tin nhắn này");

            if (message.DeletedAt != null)
                throw new Exception("Không thể sửa tin nhắn đã xoá");

            message.Body = content;
            message.EditedAt = DateTime.UtcNow;

            await _chatRepository.SaveChangesAsync();

            var sender = await _chatRepository.GetUserByIdAsync(userId);
            var dto = BuildMessageDto(message, sender);

            await _hub.Clients.Group(message.ConversationId.ToString())
                .SendAsync("MessageEdited", dto);

            return dto;
        }

        public async Task DeleteMessageAsync(Guid messageId, Guid userId)
        {
            var message = await _chatRepository.GetMessageByIdAsync(messageId);

            if (message == null)
                throw new Exception("Tin nhắn không tồn tại");

            // ONLY SENDER
            if (message.SenderUserId != userId)
                throw new Exception("Bạn không có quyền xoá");

            if (message.DeletedAt != null)
                return; 

            message.DeletedAt = DateTime.UtcNow;

            await _chatRepository.SaveChangesAsync();

            // REALTIME EVENT
            await _hub.Clients.Group(message.ConversationId.ToString())
                .SendAsync("MessageDeleted", new
                {
                    messageId = message.MessageId,
                    conversationId = message.ConversationId
                });
        }

        // =========================
        // UC-50: Moderator Group - Restrict Chat
        // =========================
        public async Task RestrictChatAsync(Guid conversationId, Guid organizerId, Guid targetUserId, int durationMinutes)
        {
            if (durationMinutes <= 0 || durationMinutes > 1440)
                throw new Exception("Thời gian hạn chế chat không hợp lệ");

            var conversation = await _chatRepository.GetByIdAsync(conversationId);
            if (conversation == null)
                throw new Exception("Không tìm thấy cuộc trò chuyện");

            var organizer = conversation.ConversationParticipants
                .FirstOrDefault(p => p.UserId == organizerId && p.IsActive);

            if (organizer == null || organizer.ParticipantRoleCode != "ORGANIZER")
                throw new Exception("Bạn không có quyền thực hiện hành động này");

            if (organizerId == targetUserId)
                throw new Exception("Bạn không thể tự hạn chế chính mình");

            var target = conversation.ConversationParticipants
                .FirstOrDefault(p => p.UserId == targetUserId && p.IsActive);

            if (target == null)
                throw new Exception("Không tìm thấy thành viên");

            if (target.ParticipantRoleCode == "ORGANIZER")
                throw new Exception("Không thể hạn chế ban tổ chức");

            var restrictedUntil = DateTime.UtcNow.AddMinutes(durationMinutes);
            target.ChatRestrictedUntil = restrictedUntil;

            await _chatRepository.SaveChangesAsync();

            await _hub.Clients.Group(conversationId.ToString())
                .SendAsync("UserRestricted", new
                {
                    conversationId,
                    targetUserId,
                    restrictedUntil
                });

            await _notificationService.NotifyAsync(
                targetUserId,
                NotificationTypes.RestrictChat,
                new Dictionary<string, string>
                {
                    ["title"] = "Bạn đã bị hạn chế chat",
                    ["message"] = $"Bạn không thể gửi tin nhắn đến {restrictedUntil:HH:mm dd/MM}"
                },
                sendEmail: false
            );
        }

        public async Task UnrestrictChatAsync(Guid conversationId, Guid organizerId, Guid targetUserId)
        {
            var conversation = await _chatRepository.GetByIdAsync(conversationId);
            if (conversation == null)
                throw new Exception("Không tìm thấy cuộc trò chuyện");

            var organizer = conversation.ConversationParticipants
                .FirstOrDefault(p => p.UserId == organizerId && p.IsActive);

            if (organizer == null || organizer.ParticipantRoleCode != "ORGANIZER")
                throw new Exception("Bạn không có quyền");

            var target = conversation.ConversationParticipants
                .FirstOrDefault(p => p.UserId == targetUserId && p.IsActive);

            if (target == null)
                throw new Exception("Không tìm thấy thành viên");

            target.ChatRestrictedUntil = null;

            await _chatRepository.SaveChangesAsync();

            await _hub.Clients.Group(conversationId.ToString())
                .SendAsync("UserUnrestricted", new
                {
                    conversationId,
                    targetUserId
                });
        }

        // =========================
        // Other Actions
        // =========================
        public async Task LeaveConversationAsync(Guid conversationId, Guid userId)
        {
            var participant = await _chatRepository.GetParticipantAsync(conversationId, userId);

            if (participant == null || !participant.IsActive)
                throw new Exception("Bạn không thuộc cuộc trò chuyện");

            participant.IsActive = false;
            participant.LeftAt = DateTime.UtcNow;

            await _chatRepository.SaveChangesAsync();

            await _hub.Clients.Group(conversationId.ToString())
                .SendAsync("UserLeft", new
                {
                    conversationId,
                    userId
                });
        }

        public async Task KickMemberAsync(Guid conversationId, Guid organizerId, Guid targetUserId)
        {
            var conversation = await _chatRepository.GetByIdAsync(conversationId);

            if (conversation == null)
                throw new Exception("Không tìm thấy cuộc trò chuyện");

            var organizer = conversation.ConversationParticipants
                .FirstOrDefault(p => p.UserId == organizerId && p.IsActive);

            if (organizer == null || organizer.ParticipantRoleCode != "ORGANIZER")
                throw new Exception("Bạn không có quyền");

            var target = conversation.ConversationParticipants
                .FirstOrDefault(p => p.UserId == targetUserId && p.IsActive);

            if (target == null)
                throw new Exception("Không tìm thấy thành viên");

            if (target.ParticipantRoleCode == "ORGANIZER")
                throw new Exception("Không thể xóa ban tổ chức khỏi cuộc trò chuyện");

            target.IsActive = false;
            target.LeftAt = DateTime.UtcNow;

            await _chatRepository.SaveChangesAsync();

            await _hub.Clients.Group(conversationId.ToString())
                .SendAsync("UserKicked", new
                {
                    conversationId,
                    targetUserId
                });
        }
        // =========================
        // HELPER
        // =========================
        private bool IsAllowedToSendMessage(Guid userId)
        {
            var now = DateTime.UtcNow;

            var timestamps = _messageLogs.GetOrAdd(userId, _ => new List<DateTime>());

            lock (timestamps) 
            {
                // Xóa message cũ ngoài window
                timestamps.RemoveAll(t => now - t > RATE_WINDOW);

                if (timestamps.Count >= RATE_LIMIT)
                    return false;

                timestamps.Add(now);
            }

            return true;
        }
        private MessageResponseDto BuildMessageDto(Message m, User? sender)
        {
            return new MessageResponseDto
            {
                MessageId = m.MessageId,
                SenderUserId = m.SenderUserId,
                SenderName = sender?.FullName ?? "Không xác định",
                SenderAvatar = sender?.AvatarUrl,
                Body = m.DeletedAt != null ? "Tin nhắn đã bị xoá" : m.Body,
                CreatedAt = m.SentAt,
                EditedAt = m.EditedAt,
                IsDeleted = m.DeletedAt != null
            };
        }

        private bool IsOrganizer(Conversation conversation, Guid userId)
        {
            return conversation.ConversationParticipants
                .Any(p =>
                    p.UserId == userId &&
                    p.IsActive &&
                    p.ParticipantRoleCode == "ORGANIZER");
        }
    }
}
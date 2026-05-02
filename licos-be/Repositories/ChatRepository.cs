using licos_be.Constants;
using licos_be.DTOs.Chat;
using licos_be.Interfaces.IRepositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories
{
    public class ChatRepository : IChatRepository
    {
        private readonly LicosDbContext _context;

        public ChatRepository(LicosDbContext context)
        {
            _context = context;
        }

        // =========================
        // QUERY
        // =========================
        public async Task<List<ConversationDto>> GetUserConversationsAsync(Guid userId)
        {        
            return await _context.Conversations
                .AsNoTracking()
                .Where(c => c.ConversationParticipants
                    .Any(p => p.UserId == userId && p.IsActive))
                .OrderByDescending(c => c.LastMessageAt)
                .Select(c => new ConversationDto
                {
                    ConversationId = c.ConversationId,
                    Title = c.Title,
                    TitleDisplayName = c.ConversationTypeCode == ConversationTypeCode.PRIVATE
                        ? c.ConversationParticipants
                            .Where(p => p.UserId != userId)
                            .Select(p => p.User.FullName)
                            .FirstOrDefault()
                        : c.Title,

                    LastMessage = c.Messages
                        .OrderByDescending(m => m.SentAt)
                        .Select(m => m.Body)
                        .FirstOrDefault(),

                    LastMessageTime = c.LastMessageAt,

                    LastSenderName = c.Messages
                        .OrderByDescending(m => m.SentAt)
                        .Select(m => m.SenderUser.FullName)
                        .FirstOrDefault(),

                    UnreadCount = c.Messages.Count(m =>
                        m.SentAt >
                        c.ConversationParticipants
                            .Where(p => p.UserId == userId)
                            .Select(p => p.LastReadAt)
                            .FirstOrDefault()
                    )
                })
                .ToListAsync();
        }

        public async Task<Conversation?> GetByIdAsync(Guid conversationId)
        {
            return await _context.Conversations
                .Include(c => c.Messages)
                     .ThenInclude(m => m.SenderUser)
                .Include(c => c.ConversationParticipants)
                        .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(c => c.ConversationId == conversationId);
        }
        public async Task<User?> GetUserByIdAsync(Guid userId)
        {
            return await _context.Users.FindAsync(userId);
        }

        public async Task<Conversation?> GetPrivateChatAsync(Guid competitionId, Guid memberId, Guid organizerId)
        {
            return await _context.Conversations
                .Include(c => c.ConversationParticipants)
                .FirstOrDefaultAsync(c =>
                    c.CompetitionId == competitionId &&
                    c.ConversationTypeCode == ConversationTypeCode.PRIVATE &&
                    c.ConversationParticipants.Any(p => p.UserId == memberId) &&
                    c.ConversationParticipants.Any(p => p.UserId == organizerId));
        }

        public async Task<Conversation?> GetCompetitionGroupChatAsync(Guid competitionId)
        {
            return await _context.Conversations
                .Include(c => c.ConversationParticipants)
                .FirstOrDefaultAsync(c =>
                    c.CompetitionId == competitionId &&
                    c.ConversationTypeCode == ConversationTypeCode.GROUP);
        }

        public async Task<Message?> GetMessageByIdAsync(Guid messageId)
        {
            return await _context.Messages
                .Include(m => m.Conversation)
                .FirstOrDefaultAsync(m => m.MessageId == messageId);
        }
        // =========================
        // COMMAND
        // =========================
        public async Task AddMessageAsync(Message message)
        {
            await _context.Messages.AddAsync(message);
        }

        public async Task AddConversationAsync(Conversation conversation)
        {
            await _context.Conversations.AddAsync(conversation);
        }

        public async Task AddConversationParticipantAsync(ConversationParticipant participant)
        {
            await _context.ConversationParticipants.AddAsync(participant);
        }

        // =========================
        // READ / UNREAD
        // =========================
        public async Task<ConversationParticipant?> GetParticipantAsync(Guid conversationId, Guid userId)
        {
            return await _context.ConversationParticipants
                .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId);
        }

        public async Task<int> CountUnreadMessagesAsync(Guid conversationId, DateTime? lastReadAt)
        {
            var query = _context.Messages
                .Where(m => m.ConversationId == conversationId);

            if (lastReadAt.HasValue)
            {
                query = query.Where(m => m.SentAt > lastReadAt.Value);
            }

            return await query.CountAsync();
        }

        public async Task UpsertLastReadAsync(Guid conversationId, Guid userId, DateTime readAt)
        {
            var participant = await _context.ConversationParticipants
                .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId);

            if (participant == null)
                throw new Exception("Participant not found");

            if (!participant.LastReadAt.HasValue || participant.LastReadAt < readAt)
            {
                participant.LastReadAt = readAt;
            }
        }
      
        // =========================
        // UNIT OF WORK
        // =========================
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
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
        public async Task<List<Conversation>> GetUserConversationsAsync(Guid userId)
        {
            return await _context.Conversations
                .Include(c => c.ConversationParticipants)
                .Include(c => c.Messages
                        .OrderByDescending(m => m.SentAt)
                        .Take(1))
                    .ThenInclude(m => m.SenderUser)               
                .Where(c => c.ConversationParticipants.Any(p => p.UserId == userId))
                .OrderByDescending(c => c.LastMessageAt)
                .ToListAsync();
        }

        public async Task<Conversation?> GetByIdAsync(Guid conversationId)
        {
            return await _context.Conversations
                .Include(c => c.Messages)
                     .ThenInclude(m => m.SenderUser)
                .Include(c => c.ConversationParticipants)
                .FirstOrDefaultAsync(c => c.ConversationId == conversationId);
        }
        public async Task<User?> GetUserByIdAsync(Guid userId)
        {
            return await _context.Users.FindAsync(userId);
        }

        // =========================
        // COMMAND
        // =========================
        public async Task AddMessageAsync(Message message)
        {
            await _context.Messages.AddAsync(message);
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
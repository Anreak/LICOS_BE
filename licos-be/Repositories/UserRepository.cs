using licos_be.Interfaces.Repositories;
using licos_be.Models;
using Microsoft.EntityFrameworkCore;

namespace licos_be.Repositories;

public class UserRepository : IUserRepository
{
    private readonly LicosDbContext _context;

    public UserRepository(LicosDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetUserByIdAsync(Guid userId)
    {
        return await _context.Users.FindAsync(userId);
    }

    public async Task<IEnumerable<User>> SearchUsersAsync(string query, int take)
    {
        return await _context.Users
            .Where(u => u.FullName.Contains(query) || u.Email.Contains(query))
            .Take(take)
            .ToListAsync();
    }

    //UC-46: Notify Admins for Pending Access Requests
    public async Task<List<Guid>> GetAdminIdsAsync()
    {
        return await _context.UserSystemRoles
            .Where(ur => ur.IsActive && ur.Role.RoleCode == "ADMIN")
            .Select(ur => ur.UserId)
            .Distinct()
            .ToListAsync();
    }
}

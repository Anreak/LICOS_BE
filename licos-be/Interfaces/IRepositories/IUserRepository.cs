using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetUserByIdAsync(Guid userId);
    Task<IEnumerable<User>> SearchUsersAsync(string query, int take);

    Task<User?> GetUserWithRolesAsync(Guid userId);
    Task UpdateUserAsync(User user);

    //UC-46: Notify Admins for Pending Access Requests
    Task<List<Guid>> GetAdminIdsAsync();
}

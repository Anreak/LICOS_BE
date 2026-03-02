using licos_be.Models;

namespace licos_be.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetUserByIdAsync(Guid userId);
    Task<IEnumerable<User>> SearchUsersAsync(string query, int take);
}

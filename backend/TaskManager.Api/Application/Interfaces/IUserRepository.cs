using TaskManager.Api.Domain.Entities;

namespace TaskManager.Api.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<long> CreateAsync(User user, CancellationToken cancellationToken = default);
}

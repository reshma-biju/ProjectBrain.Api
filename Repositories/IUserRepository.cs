using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Repositories;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(
        string email,
        CancellationToken cancellationToken);

    Task<User?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    void Add(User user);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
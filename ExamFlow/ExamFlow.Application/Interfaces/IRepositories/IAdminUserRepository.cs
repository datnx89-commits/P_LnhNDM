using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IAdminUserRepository
{
    Task<(List<AdminUserDto> Items, int TotalItems)> SearchAsync(
        AdminUserQueryDto query,
        CancellationToken cancellationToken = default);

    Task<User?> GetByIdReadOnlyAsync(long id, CancellationToken cancellationToken = default);

    Task<User?> GetByIdForUpdateAsync(long id, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default);

    Task<bool> HasBlockingReferencesAsync(long userId, CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);

    void Remove(User user);
}

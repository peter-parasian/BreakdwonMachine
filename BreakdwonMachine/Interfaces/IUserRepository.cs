using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Users;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Interfaces;

public interface IUserRepository
{
    Task<PagedResponse<UserResponse>> GetPagedAsync(UserFilterRequest filter, CancellationToken cancellationToken = default);

    Task<PagedResponse<TechnicianResponse>> GetTechniciansPagedAsync(TechnicianFilterRequest filter, CancellationToken cancellationToken = default);

    Task<UserResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<TechnicianResponse?> GetTechnicianByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> GetUsersByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);

    Task<User?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<User?> GetTrackedByUserNameAsync(string userName, CancellationToken cancellationToken = default);

    Task<bool> ExistsByUserNameAsync(string userName, CancellationToken cancellationToken = default);

    Task<bool> HasKytReportsAsync(int technicianId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> GetVerifiedRepairCompletionRecipientIdsByDepartmentAsync(
        int departmentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);

    Task UpdateAsync(User user, CancellationToken cancellationToken = default);

    Task UpdateApprovalAsync(User user, bool revokeAllTokens, DateTime utcNow, CancellationToken cancellationToken = default);

    Task DeleteAsync(User user, CancellationToken cancellationToken = default);
}
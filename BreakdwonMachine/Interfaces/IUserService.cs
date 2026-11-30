using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Users;

namespace BreakdwonMachine.Interfaces;

public interface IUserService
{
    Task<PagedResponse<UserResponse>> GetPagedAsync(UserFilterRequest filter, CancellationToken cancellationToken = default);

    Task<UserResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default);

    Task<UserResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task UpdateProfileAsync(int id, UpdateUserProfileRequest request, CancellationToken cancellationToken = default);

    Task UpdateApprovalAsync(int id, ApproveUserRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<PagedResponse<TechnicianResponse>> GetTechniciansPagedAsync(
        TechnicianFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<TechnicianResponse> GetTechnicianByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<TechnicianResponse> CreateTechnicianAsync(
        CreateTechnicianRequest request,
        CancellationToken cancellationToken = default);

    Task UpdateTechnicianAsync(
        int id,
        UpdateTechnicianRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteTechnicianAsync(int id, CancellationToken cancellationToken = default);
}
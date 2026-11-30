using System.Linq.Expressions;
using BreakdwonMachine.Dtos.Users;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class UserMappings
{
    public static readonly Expression<Func<User, UserResponse>> ToResponseExpression =
        user => new UserResponse
        {
            Id = user.Id,
            Name = user.Name,
            UserName = user.UserName,
            AvatarUrl = user.AvatarUrl,
            Phone = user.Phone,
            Role = user.Role,
            IsVerified = user.IsVerified,
            DepartmentId = user.DepartmentId,
            DepartmentName = user.Department != null ? user.Department.Name : null,
            LineId = user.LineId,
            LineName = user.Line != null ? user.Line.Name : null,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };

    public static readonly Expression<Func<User, TechnicianResponse>> ToTechnicianResponseExpression =
        user => new TechnicianResponse
        {
            Id = user.Id,
            Name = user.Name,
            Role = user.Role,
            DepartmentId = user.DepartmentId ?? 0,
            DepartmentName = user.Department != null ? user.Department.Name : string.Empty,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };

    private static readonly Func<User, UserResponse> CompiledToResponse = ToResponseExpression.Compile();

    private static readonly Func<User, TechnicianResponse> CompiledToTechnicianResponse = ToTechnicianResponseExpression.Compile();

    public static UserResponse ToResponse(this User user)
        => CompiledToResponse(user);

    public static TechnicianResponse ToTechnicianResponse(this User user)
        => CompiledToTechnicianResponse(user);
}
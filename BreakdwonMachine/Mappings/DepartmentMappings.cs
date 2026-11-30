using System.Linq.Expressions;
using BreakdwonMachine.Dtos.Departments;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class DepartmentMappings
{
    public static readonly Expression<Func<Department, DepartmentResponse>> ToResponseExpression =
        department => new DepartmentResponse
        {
            Id = department.Id,
            Name = department.Name,
            CreatedAt = department.CreatedAt,
            UpdatedAt = department.UpdatedAt
        };

    private static readonly Func<Department, DepartmentResponse> CompiledToResponse = ToResponseExpression.Compile();

    public static DepartmentResponse ToResponse(this Department department)
        => CompiledToResponse(department);
}
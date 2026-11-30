using System.Linq.Expressions;
using BreakdwonMachine.Dtos.Lines;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class LineMappings
{
    public static readonly Expression<Func<Line, LineResponse>> ToResponseExpression =
        line => new LineResponse
        {
            Id = line.Id,
            Name = line.Name,
            DepartmentId = line.DepartmentId,
            DepartmentName = line.Department.Name,
            CreatedAt = line.CreatedAt,
            UpdatedAt = line.UpdatedAt
        };

    private static readonly Func<Line, LineResponse> CompiledToResponse = ToResponseExpression.Compile();

    public static LineResponse ToResponse(this Line line)
        => CompiledToResponse(line);
}
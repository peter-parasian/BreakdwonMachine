using System.Linq.Expressions;
using BreakdwonMachine.Dtos.Machines;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class MachineMappings
{
    public static readonly Expression<Func<Machine, MachineResponse>> ToResponseExpression =
        machine => new MachineResponse
        {
            Id = machine.Id,
            Name = machine.Name,
            Status = machine.Status,
            CreatedAt = machine.CreatedAt,
            UpdatedAt = machine.UpdatedAt,
            Assignments = machine.MachineLines
                .OrderBy(ml => ml.Line.Department.Name)
                .ThenBy(ml => ml.Line.Name)
                .Select(ml => new MachineAssignmentResponse
                {
                    DepartmentId = ml.Line.DepartmentId,
                    DepartmentName = ml.Line.Department.Name,
                    LineId = ml.LineId,
                    LineName = ml.Line.Name
                })
                .ToList()
        };

    public static readonly Expression<Func<Machine, MachineResponse>> ToHeaderResponseExpression =
        machine => new MachineResponse
        {
            Id = machine.Id,
            Name = machine.Name,
            Status = machine.Status,
            CreatedAt = machine.CreatedAt,
            UpdatedAt = machine.UpdatedAt
        };

    private static readonly Func<Machine, MachineResponse> CompiledToResponse = ToResponseExpression.Compile();

    public static MachineResponse ToResponse(this Machine machine)
        => CompiledToResponse(machine);

    public static MachineResponse WithAssignments(
        this MachineResponse response,
        IReadOnlyList<MachineAssignmentResponse> assignments)
        => new()
        {
            Id = response.Id,
            Name = response.Name,
            Status = response.Status,
            CreatedAt = response.CreatedAt,
            UpdatedAt = response.UpdatedAt,
            Assignments = assignments
        };
}
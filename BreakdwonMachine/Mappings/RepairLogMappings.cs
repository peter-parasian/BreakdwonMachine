using System.Linq.Expressions;
using BreakdwonMachine.Dtos.RepairLogs;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class RepairLogMappings
{
    public static readonly Expression<Func<RepairLog, RepairLogResponse>> ToResponseExpression =
        log => new RepairLogResponse
        {
            LogId = log.LogId,
            ReportId = log.ReportId,
            MachineId = log.DamageReport.MachineId,
            MachineName = log.DamageReport.Machine.Name,
            MachineStatus = log.DamageReport.Machine.Status,
            DepartmentId = log.DamageReport.DepartmentId,
            DepartmentName = log.DamageReport.Department.Name,
            LineId = log.DamageReport.LineId,
            LineName = log.DamageReport.Line.Name,
            KytApprovalTime = log.KytApprovalTime,
            RepairCompletionTime = log.RepairCompletionTime,
            ApprovalStatus = log.ApprovalStatus
        };

    private static readonly Func<RepairLog, RepairLogResponse> CompiledToResponse = ToResponseExpression.Compile();

    public static RepairLogResponse ToResponse(this RepairLog log)
        => CompiledToResponse(log);
}
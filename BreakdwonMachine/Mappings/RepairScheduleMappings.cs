using System.Linq.Expressions;
using BreakdwonMachine.Dtos.RepairSchedules;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class RepairScheduleMappings
{
    public static readonly Expression<Func<RepairSchedule, RepairScheduleResponse>> ToResponseExpression =
        schedule => new RepairScheduleResponse
        {
            ScheduleId = schedule.ScheduleId,
            ReportId = schedule.ReportId,
            MachineId = schedule.DamageReport.MachineId,
            MachineName = schedule.DamageReport.Machine.Name,
            MachineStatus = schedule.DamageReport.Machine.Status,
            DepartmentId = schedule.DamageReport.DepartmentId,
            DepartmentName = schedule.DamageReport.Department.Name,
            LineId = schedule.DamageReport.LineId,
            LineName = schedule.DamageReport.Line.Name,
            CreatedById = schedule.CreatedById,
            CreatedByName = schedule.Creator.Name,
            CreatedAt = schedule.CreatedAt,
            ScheduleDate = schedule.ScheduleDate,
            ApprovalStatus = schedule.ApprovalStatus,
            Description = schedule.Description,
            HasKytReport = schedule.KYTReports.Any(k => k.ApprovalStatus != false)
        };

    private static readonly Func<RepairSchedule, RepairScheduleResponse> CompiledToResponse = ToResponseExpression.Compile();

    public static RepairScheduleResponse ToResponse(this RepairSchedule schedule)
        => CompiledToResponse(schedule);
}
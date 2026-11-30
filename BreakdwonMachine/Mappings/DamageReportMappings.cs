using System.Linq.Expressions;
using BreakdwonMachine.Dtos.DamageReports;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class DamageReportMappings
{
    public static readonly Expression<Func<DamageReport, DamageReportResponse>> ToResponseExpression =
        report => new DamageReportResponse
        {
            ReportId = report.ReportId,
            MachineId = report.MachineId,
            MachineName = report.Machine.Name,
            MachineStatus = report.Machine.Status,
            DepartmentId = report.DepartmentId,
            DepartmentName = report.Department.Name,
            LineId = report.LineId,
            LineName = report.Line.Name,
            ReportedById = report.ReportedById,
            ReportedByName = report.Reporter.Name,
            ReportedAt = report.ReportedAt,
            Status = report.Status,
            Description = report.Description
        };

    private static readonly Func<DamageReport, DamageReportResponse> CompiledToResponse = ToResponseExpression.Compile();

    public static DamageReportResponse ToResponse(this DamageReport report)
        => CompiledToResponse(report);
}
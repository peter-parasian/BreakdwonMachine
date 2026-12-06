using System.Linq.Expressions;
using BreakdwonMachine.Dtos.KytReports;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class KytReportMappings
{
    public static readonly Expression<Func<KYTReport, KytReportResponse>> ToResponseExpression =
        kyt => new KytReportResponse
        {
            KytId = kyt.KytId,
            ScheduleId = kyt.ScheduleId,
            ReportId = kyt.RepairSchedule.ReportId,
            MachineId = kyt.RepairSchedule.DamageReport.MachineId,
            MachineName = kyt.RepairSchedule.DamageReport.Machine.Name,
            MachineStatus = kyt.RepairSchedule.DamageReport.Machine.Status,
            DepartmentId = kyt.RepairSchedule.DamageReport.DepartmentId,
            DepartmentName = kyt.RepairSchedule.DamageReport.Department.Name,
            CreatedById = kyt.CreatedById,
            CreatedByName = kyt.Creator.Name,
            CreatedAt = kyt.CreatedAt,
            ApprovalStatus = kyt.ApprovalStatus,
            DangerousMode = kyt.DangerousMode,
            PrepareProcess = kyt.PrepareProcess,
            PreparePrediction = kyt.PreparePrediction,
            PrepareControl = kyt.PrepareControl,
            MainProcess = kyt.MainProcess,
            MainPrediction = kyt.MainPrediction,
            MainControl = kyt.MainControl,
            ConfirmProcess = kyt.ConfirmProcess,
            ConfirmPrediction = kyt.ConfirmPrediction,
            ConfirmControl = kyt.ConfirmControl,
            Analysis = kyt.Analysis,
            Description = kyt.Description,
            Action = kyt.Action,
            ReviewedById = kyt.ReviewedById,
            ReviewedByName = kyt.Reviewer != null ? kyt.Reviewer.Name : null,
            Technicians = kyt.KYTReportTechnicians
                .OrderBy(kt => kt.Technician.Name)
                .ThenBy(kt => kt.TechnicianId)
                .Select(kt => new KytTechnicianResponse
                {
                    Id = kt.TechnicianId,
                    Name = kt.Technician.Name,
                    DepartmentId = kt.Technician.DepartmentId ?? 0,
                    DepartmentName = kt.Technician.Department != null ? kt.Technician.Department.Name : string.Empty
                })
                .ToList()
        };

    public static readonly Expression<Func<KYTReport, KytReportResponse>> ToHeaderResponseExpression =
        kyt => new KytReportResponse
        {
            KytId = kyt.KytId,
            ScheduleId = kyt.ScheduleId,
            ReportId = kyt.RepairSchedule.ReportId,
            MachineId = kyt.RepairSchedule.DamageReport.MachineId,
            MachineName = kyt.RepairSchedule.DamageReport.Machine.Name,
            MachineStatus = kyt.RepairSchedule.DamageReport.Machine.Status,
            DepartmentId = kyt.RepairSchedule.DamageReport.DepartmentId,
            DepartmentName = kyt.RepairSchedule.DamageReport.Department.Name,
            CreatedById = kyt.CreatedById,
            CreatedByName = kyt.Creator.Name,
            CreatedAt = kyt.CreatedAt,
            ApprovalStatus = kyt.ApprovalStatus,
            DangerousMode = kyt.DangerousMode,
            PrepareProcess = kyt.PrepareProcess,
            PreparePrediction = kyt.PreparePrediction,
            PrepareControl = kyt.PrepareControl,
            MainProcess = kyt.MainProcess,
            MainPrediction = kyt.MainPrediction,
            MainControl = kyt.MainControl,
            ConfirmProcess = kyt.ConfirmProcess,
            ConfirmPrediction = kyt.ConfirmPrediction,
            ConfirmControl = kyt.ConfirmControl,
            Analysis = kyt.Analysis,
            Description = kyt.Description,
            Action = kyt.Action,
            ReviewedById = kyt.ReviewedById,
            ReviewedByName = kyt.Reviewer != null ? kyt.Reviewer.Name : null
        };

    public static readonly Expression<Func<KYTReportTechnician, KytTechnicianResponse>> ToTechnicianResponseExpression =
        kt => new KytTechnicianResponse
        {
            Id = kt.TechnicianId,
            Name = kt.Technician.Name,
            DepartmentId = kt.Technician.DepartmentId ?? 0,
            DepartmentName = kt.Technician.Department != null ? kt.Technician.Department.Name : string.Empty
        };

    private static readonly Func<KYTReport, KytReportResponse> CompiledToResponse = ToResponseExpression.Compile();

    public static KytReportResponse ToResponse(this KYTReport kyt)
        => CompiledToResponse(kyt);

    public static KytReportResponse WithTechnicians(
        this KytReportResponse response,
        IReadOnlyList<KytTechnicianResponse> technicians)
        => new()
        {
            KytId = response.KytId,
            ScheduleId = response.ScheduleId,
            ReportId = response.ReportId,
            MachineId = response.MachineId,
            MachineName = response.MachineName,
            MachineStatus = response.MachineStatus,
            DepartmentId = response.DepartmentId,
            DepartmentName = response.DepartmentName,
            CreatedById = response.CreatedById,
            CreatedByName = response.CreatedByName,
            CreatedAt = response.CreatedAt,
            ApprovalStatus = response.ApprovalStatus,
            DangerousMode = response.DangerousMode,
            PrepareProcess = response.PrepareProcess,
            PreparePrediction = response.PreparePrediction,
            PrepareControl = response.PrepareControl,
            MainProcess = response.MainProcess,
            MainPrediction = response.MainPrediction,
            MainControl = response.MainControl,
            ConfirmProcess = response.ConfirmProcess,
            ConfirmPrediction = response.ConfirmPrediction,
            ConfirmControl = response.ConfirmControl,
            Analysis = response.Analysis,
            Description = response.Description,
            Action = response.Action,
            ReviewedById = response.ReviewedById,
            ReviewedByName = response.ReviewedByName,
            Technicians = technicians
        };
}
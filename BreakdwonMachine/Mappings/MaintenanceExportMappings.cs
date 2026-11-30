using BreakdwonMachine.Dtos.MaintenanceExports;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class MaintenanceExportMappings
{
    public static IQueryable<MaintenanceExportCandidateRow> ProjectCandidateRows(this IQueryable<KYTReport> query)
        => query
            .Select(kyt => new
            {
                Kyt = kyt,
                LatestValidLog = kyt.RepairSchedule.DamageReport.RepairLogs
                    .Where(rl => rl.ApprovalStatus == true &&
                                 rl.KytApprovalTime != null &&
                                 rl.RepairCompletionTime != null)
                    .OrderByDescending(rl => rl.LogId)
                    .Select(rl => new
                    {
                        rl.KytApprovalTime,
                        rl.RepairCompletionTime
                    })
                    .FirstOrDefault()
            })
            .Where(x => x.LatestValidLog != null)
            .OrderBy(x => x.Kyt.RepairSchedule.DamageReport.ReportedAt)
            .ThenBy(x => x.Kyt.KytId)
            .Select(x => new MaintenanceExportCandidateRow
            {
                KytId = x.Kyt.KytId,
                ReportId = x.Kyt.RepairSchedule.ReportId,
                LineName = x.Kyt.RepairSchedule.DamageReport.Line.Name,
                MachineName = x.Kyt.RepairSchedule.DamageReport.Machine.Name,
                ReporterName = x.Kyt.RepairSchedule.DamageReport.Reporter.Name,
                ReportedAt = x.Kyt.RepairSchedule.DamageReport.ReportedAt,
                KytCreatedAt = x.Kyt.CreatedAt,
                KytApprovalTime = x.LatestValidLog!.KytApprovalTime,
                RepairCompletionTime = x.LatestValidLog!.RepairCompletionTime,
                ReviewerName = x.Kyt.Reviewer != null ? x.Kyt.Reviewer.Name : null,
                Analysis = x.Kyt.Analysis,
                DamageDescription = x.Kyt.RepairSchedule.DamageReport.Description,
                Action = x.Kyt.Action,
                PrepareProcess = x.Kyt.PrepareProcess,
                PreparePrediction = x.Kyt.PreparePrediction,
                PrepareControl = x.Kyt.PrepareControl,
                MainProcess = x.Kyt.MainProcess,
                MainPrediction = x.Kyt.MainPrediction,
                MainControl = x.Kyt.MainControl,
                ConfirmProcess = x.Kyt.ConfirmProcess,
                ConfirmPrediction = x.Kyt.ConfirmPrediction,
                ConfirmControl = x.Kyt.ConfirmControl
            });
}
using BreakdwonMachine.Dtos.DamageReportTracking;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Services;

public static class TrackingTimelineBuilder
{
    public static IReadOnlyList<TrackingEventResponse> Build(DamageReport report, string currentStage)
    {
        var events = new List<TrackingEventResponse>
        {
            Create(TrackingEventCodes.ReportCreated, "Laporan kerusakan dibuat",
                TrackingEventStates.Done, report.ReportedAt, report.Reporter, report.Description)
        };

        var schedules = report.RepairSchedules
            .OrderBy(s => s.CreatedAt)
            .ThenBy(s => s.ScheduleId)
            .ToList();

        var kytApprovalTime = report.RepairLogs
            .OrderBy(l => l.LogId)
            .Select(l => l.KytApprovalTime)
            .FirstOrDefault(t => t.HasValue);

        if (report.Status == false)
        {
            // Waktu & alasan penolakan tidak disimpan di DamageReport
            events.Add(Create(TrackingEventCodes.ReportRejected, "Laporan ditolak ManagerProduction",
                TrackingEventStates.Rejected, null, null, null));
        }
        else if (report.Status == true && schedules.Count > 0)
        {
            // Validasi laporan terjadi bersamaan dengan pembuatan jadwal pertama
            events.Add(Create(TrackingEventCodes.ReportValidated, "Laporan divalidasi ManagerProduction",
                TrackingEventStates.Done, schedules[0].CreatedAt, schedules[0].Creator, null));
        }

        foreach (var schedule in schedules)
        {
            events.Add(Create(TrackingEventCodes.ScheduleCreated, "Jadwal perbaikan dibuat",
                TrackingEventStates.Done, schedule.CreatedAt, schedule.Creator, schedule.Description));

            foreach (var kyt in schedule.KYTReports.OrderBy(k => k.CreatedAt).ThenBy(k => k.KytId))
            {
                var technicians = string.Join(", ", kyt.KYTReportTechnicians.Select(t => t.Technician.Name));
                events.Add(Create(TrackingEventCodes.KytSubmitted, "Form KYT diisi",
                    TrackingEventStates.Done, kyt.CreatedAt, kyt.Creator,
                    technicians.Length > 0 ? $"Teknisi: {technicians}" : null));

                if (kyt.ApprovalStatus == true)
                {
                    events.Add(Create(TrackingEventCodes.KytApproved, "Form KYT disetujui, perbaikan dimulai",
                        TrackingEventStates.Done, kytApprovalTime, kyt.Reviewer, null));
                }
                else if (kyt.ApprovalStatus == false)
                {
                    events.Add(Create(TrackingEventCodes.KytRejected, "Form KYT ditolak ManagerMaintenance",
                        TrackingEventStates.Rejected, null, kyt.Reviewer, null));
                }
            }

            if (schedule.ApprovalStatus == false)
            {
                events.Add(Create(TrackingEventCodes.ScheduleRejected, "Jadwal perbaikan ditolak LeaderMaintenance",
                    TrackingEventStates.Rejected, null, null, null));
            }
        }

        foreach (var log in report.RepairLogs.Where(l => l.RepairCompletionTime.HasValue).OrderBy(l => l.LogId))
        {
            events.Add(Create(TrackingEventCodes.RepairCompleted, "Perbaikan selesai, mesin kembali operasional",
                TrackingEventStates.Done, log.RepairCompletionTime, null, null));
        }

        var info = TrackingStages.Describe(currentStage);
        if (!info.IsClosed)
        {
            events.Add(new TrackingEventResponse
            {
                Code = TrackingEventCodes.Waiting,
                Title = info.Label,
                State = TrackingEventStates.Waiting,
                ActorRole = info.WaitingForRole
            });
        }

        return events;
    }

    private static TrackingEventResponse Create(
        string code,
        string title,
        string state,
        DateTime? occurredAt,
        User? actor,
        string? notes)
        => new()
        {
            Code = code,
            Title = title,
            State = state,
            OccurredAt = occurredAt,
            ActorName = actor?.Name,
            ActorRole = actor?.Role,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes
        };
}
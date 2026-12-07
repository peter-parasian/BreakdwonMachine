using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public sealed class RepairLogGenerator
{
    private const int MaxRowsPerSqlCommand = 450; // 4 parameter/baris -> 1.800 parameter (< batas 2.100 SQL Server)

    public async Task<int> GenerateAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        IReadOnlyList<GeneratedKytReportRef> approvedKyts,
        Random random,
        CancellationToken cancellationToken = default)
    {
        if (approvedKyts.Count == 0)
        {
            return 0;
        }

        var nowUtc = DateTime.UtcNow;
        var plannedLogs = new List<RepairLog>(approvedKyts.Count + (approvedKyts.Count / 10));

        foreach (var kyt in approvedKyts)
        {
            var timing = DummyScenarioCatalog.GetTimingBudget(kyt.Severity, random);
            var startAt = DummyScenarioCatalog.ClampTimestamp(
                kyt.KytApprovedAt,
                kyt.KytCreatedAt,
                nowUtc.AddMinutes(-10));

            if (kyt.Lifecycle == BreakdownLifecycle.InProgressRepair)
            {
                plannedLogs.Add(new RepairLog
                {
                    ReportId = kyt.ReportId,
                    KytApprovalTime = startAt,
                    RepairCompletionTime = null,
                    ApprovalStatus = true
                });
                continue;
            }

            var ceiling = kyt.MaxCycleEndUtc < nowUtc ? kyt.MaxCycleEndUtc : nowUtc;
            var availableMinutes = Math.Max(15, (int)(ceiling - startAt).TotalMinutes);

            if (kyt.Lifecycle == BreakdownLifecycle.CompletedWithReworkLog && availableMinutes >= 40)
            {
                // 1. Percobaan perbaikan pertama gagal verifikasi (ApprovalStatus = false)
                var firstWorkMinutes = Math.Min(
                    Math.Max(15, timing.RepairWorkMinutes / 2),
                    Math.Max(15, availableMinutes / 2 - 5));

                var firstCompletion = startAt.AddMinutes(firstWorkMinutes);
                plannedLogs.Add(new RepairLog
                {
                    ReportId = kyt.ReportId,
                    KytApprovalTime = startAt,
                    RepairCompletionTime = firstCompletion,
                    ApprovalStatus = false
                });

                // 2. Perbaikan ulang (rework) berhasil disetujui (ApprovalStatus = true)
                var reworkStart = DummyScenarioCatalog.ClampTimestamp(
                    firstCompletion.AddMinutes(random.Next(5, 25)),
                    firstCompletion.AddMinutes(2),
                    ceiling.AddMinutes(-10));

                var remainingMinutes = Math.Max(10, (int)(ceiling - reworkStart).TotalMinutes);
                var secondWorkMinutes = Math.Min(
                    Math.Max(15, (int)(timing.RepairWorkMinutes * 0.7)),
                    remainingMinutes);

                plannedLogs.Add(new RepairLog
                {
                    ReportId = kyt.ReportId,
                    KytApprovalTime = reworkStart,
                    RepairCompletionTime = reworkStart.AddMinutes(secondWorkMinutes),
                    ApprovalStatus = true
                });
            }
            else
            {
                var workMinutes = Math.Min(timing.RepairWorkMinutes, availableMinutes);
                workMinutes = Math.Max(10, workMinutes);

                var completionTime = DummyScenarioCatalog.ClampTimestamp(
                    startAt.AddMinutes(workMinutes),
                    startAt.AddMinutes(5),
                    nowUtc);

                plannedLogs.Add(new RepairLog
                {
                    ReportId = kyt.ReportId,
                    KytApprovalTime = startAt,
                    RepairCompletionTime = completionTime,
                    ApprovalStatus = true
                });
            }
        }

        var effectiveBatchSize = Math.Min(options.BatchSize, MaxRowsPerSqlCommand);
        var totalInserted = 0;

        for (var offset = 0; offset < plannedLogs.Count; offset += effectiveBatchSize)
        {
            var currentBatchSize = Math.Min(effectiveBatchSize, plannedLogs.Count - offset);
            var batch = plannedLogs.GetRange(offset, currentBatchSize);

            context.RepairLogs.AddRange(batch);
            await context.SaveChangesAsync(cancellationToken);

            totalInserted += batch.Count;
            context.ChangeTracker.Clear();
        }

        return totalInserted;
    }
}
using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public sealed class RepairLogGenerator
{
    private const int MaxRowsPerSqlCommand = 450; // 4 parameter/baris -> 1.800 parameter (< batas 2.100 SQL Server)

    public async Task<int> GenerateAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        IReadOnlyList<GeneratedDamageReportRef> damageReports,
        Random random,
        CancellationToken cancellationToken = default)
    {
        if (options.RepairLogCount <= 0)
        {
            return 0;
        }

        if (damageReports.Count == 0)
        {
            throw new InvalidOperationException("Tidak ada data DamageReport dummy yang tersedia untuk membuat RepairLog.");
        }

        var approvedReports = damageReports.Where(r => r.Status == true).ToList();
        var candidateReports = approvedReports.Count > 0 ? approvedReports : damageReports;

        var nowUtc = DateTime.UtcNow;
        var effectiveBatchSize = Math.Min(options.BatchSize, MaxRowsPerSqlCommand);
        var totalInserted = 0;

        for (var offset = 0; offset < options.RepairLogCount; offset += effectiveBatchSize)
        {
            var currentBatchSize = Math.Min(effectiveBatchSize, options.RepairLogCount - offset);
            var batch = new List<RepairLog>(currentBatchSize);

            for (var i = 0; i < currentBatchSize; i++)
            {
                var report = (offset + i) < candidateReports.Count
                    ? candidateReports[offset + i]
                    : candidateReports[random.Next(candidateReports.Count)];

                var kytApprovalTime = ClampToNow(
                    report.ReportedAt.AddMinutes(random.Next(15, 240)),
                    nowUtc.AddMinutes(-15));

                var isCompleted = random.Next(100) < 85;
                DateTime? repairCompletionTime = isCompleted
                    ? ClampToNow(kytApprovalTime.AddMinutes(random.Next(30, 480)), nowUtc)
                    : null;

                batch.Add(new RepairLog
                {
                    ReportId = report.ReportId,
                    KytApprovalTime = kytApprovalTime,
                    RepairCompletionTime = repairCompletionTime,
                    ApprovalStatus = true
                });
            }

            context.RepairLogs.AddRange(batch);
            await context.SaveChangesAsync(cancellationToken);

            totalInserted += batch.Count;
            context.ChangeTracker.Clear();
        }

        return totalInserted;
    }

    private static DateTime ClampToNow(DateTime candidate, DateTime maxUtc)
        => candidate > maxUtc ? maxUtc : candidate;
}
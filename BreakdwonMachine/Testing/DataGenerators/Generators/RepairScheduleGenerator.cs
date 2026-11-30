using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public sealed record GeneratedRepairScheduleRef(
    int ScheduleId,
    int ReportId,
    int DepartmentId,
    DateTime CreatedAt,
    bool? ApprovalStatus);

public sealed class RepairScheduleGenerator
{
    private const int MaxRowsPerSqlCommand = 300; // 6 parameter/baris -> 1.800 parameter (< batas 2.100 SQL Server)

    private static readonly string[] SampleScheduleDescriptions =
    [
        "Jadwal penggantian komponen mekanik dan kalibrasi ulang.",
        "Jadwal inspeksi sistem hidrolik dan penggantian seal.",
        "Jadwal perbaikan panel kelistrikan dan pengecekan sensor.",
        "Jadwal pembongkaran unit penggerak dan pelumasan bearing.",
        "Jadwal penyelarasan sumbu mesin serta uji fungsi tanpa beban."
    ];

    public async Task<IReadOnlyList<GeneratedRepairScheduleRef>> GenerateAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        IReadOnlyList<GeneratedDamageReportRef> damageReports,
        IReadOnlyDictionary<int, IReadOnlyList<int>> schedulersByDepartment,
        IReadOnlyList<int> fallbackUserIds,
        Random random,
        CancellationToken cancellationToken = default)
    {
        if (options.RepairScheduleCount <= 0)
        {
            return [];
        }

        if (damageReports.Count == 0)
        {
            throw new InvalidOperationException("Tidak ada data DamageReport dummy yang tersedia untuk membuat RepairSchedule.");
        }

        var approvedReports = damageReports.Where(r => r.Status == true).ToList();
        var candidateReports = approvedReports.Count > 0 ? approvedReports : damageReports;

        var nowUtc = DateTime.UtcNow;
        var effectiveBatchSize = Math.Min(options.BatchSize, MaxRowsPerSqlCommand);
        var generatedRefs = new List<GeneratedRepairScheduleRef>(options.RepairScheduleCount);

        for (var offset = 0; offset < options.RepairScheduleCount; offset += effectiveBatchSize)
        {
            var currentBatchSize = Math.Min(effectiveBatchSize, options.RepairScheduleCount - offset);
            var batch = new List<RepairSchedule>(currentBatchSize);

            for (var i = 0; i < currentBatchSize; i++)
            {
                var sequence = offset + i + 1;
                var report = (offset + i) < candidateReports.Count
                    ? candidateReports[offset + i]
                    : candidateReports[random.Next(candidateReports.Count)];

                var creatorId = PickUserId(schedulersByDepartment, report.DepartmentId, fallbackUserIds, random);
                var createdAt = ClampToNow(report.ReportedAt.AddMinutes(random.Next(5, 120)), nowUtc);
                var scheduleDate = createdAt.AddMinutes(random.Next(30, 720));
                var approvalStatus = PickApprovalStatus(random);
                var baseDesc = SampleScheduleDescriptions[random.Next(SampleScheduleDescriptions.Length)];

                batch.Add(new RepairSchedule
                {
                    ReportId = report.ReportId,
                    CreatedById = creatorId,
                    CreatedAt = createdAt,
                    ScheduleDate = scheduleDate,
                    ApprovalStatus = approvalStatus,
                    Description = $"{options.DummyMarker} [RS-{sequence:D6}] {baseDesc}"
                });
            }

            context.RepairSchedules.AddRange(batch);
            await context.SaveChangesAsync(cancellationToken);

            foreach (var item in batch)
            {
                var deptId = candidateReports.First(r => r.ReportId == item.ReportId).DepartmentId;
                generatedRefs.Add(new GeneratedRepairScheduleRef(
                    item.ScheduleId,
                    item.ReportId,
                    deptId,
                    item.CreatedAt,
                    item.ApprovalStatus));
            }

            context.ChangeTracker.Clear();
        }

        return generatedRefs;
    }

    public async Task<IReadOnlyList<GeneratedRepairScheduleRef>> LoadExistingDummySchedulesAsync(
        AppDbContext context,
        string dummyMarker,
        CancellationToken cancellationToken = default)
        => await context.RepairSchedules
            .AsNoTracking()
            .Where(rs => rs.Description.StartsWith(dummyMarker) || rs.DamageReport.Description.StartsWith(dummyMarker))
            .Select(rs => new GeneratedRepairScheduleRef(
                rs.ScheduleId,
                rs.ReportId,
                rs.DamageReport.DepartmentId,
                rs.CreatedAt,
                rs.ApprovalStatus))
            .ToListAsync(cancellationToken);

    private static DateTime ClampToNow(DateTime candidate, DateTime nowUtc)
        => candidate > nowUtc ? nowUtc : candidate;

    private static bool? PickApprovalStatus(Random random)
    {
        var roll = random.Next(100);
        return roll switch
        {
            < 80 => true,
            < 92 => null,
            _ => false
        };
    }

    private static int PickUserId(
        IReadOnlyDictionary<int, IReadOnlyList<int>> usersByDepartment,
        int departmentId,
        IReadOnlyList<int> fallbackUserIds,
        Random random)
    {
        if (usersByDepartment.TryGetValue(departmentId, out var deptUsers) && deptUsers.Count > 0)
        {
            return deptUsers[random.Next(deptUsers.Count)];
        }

        return fallbackUserIds[random.Next(fallbackUserIds.Count)];
    }
}
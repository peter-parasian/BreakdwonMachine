using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public sealed class RepairScheduleGenerator
{
    private const int MaxRowsPerSqlCommand = 300; // 6 parameter/baris -> 1.800 parameter (< batas 2.100 SQL Server)
    private const int MaxDescriptionLength = 1000;

    private static readonly string[] RescheduleRejectionReasons =
    [
        "Jadwal awal ditolak: suku cadang pengganti masih dalam proses pengiriman gudang.",
        "Jadwal awal ditolak: bentrok dengan target produksi prioritas tinggi pada lini terkait.",
        "Jadwal awal ditolak: personel teknisi spesialis sedang menangani breakdown kritis lain."
    ];

    public async Task<IReadOnlyList<GeneratedRepairScheduleRef>> GenerateAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        IReadOnlyList<GeneratedDamageReportRef> damageReports,
        IReadOnlyList<int> departmentSchedulers,
        IReadOnlyList<int> fallbackUserIds,
        Random random,
        CancellationToken cancellationToken = default)
    {
        var eligibleReports = damageReports
            .Where(r => r.Status == true)
            .ToList();

        if (eligibleReports.Count == 0)
        {
            return [];
        }

        var nowUtc = DateTime.UtcNow;
        var plannedSchedules = new List<PlannedSchedule>(eligibleReports.Count + (eligibleReports.Count / 6));
        var sequence = 0;

        foreach (var report in eligibleReports)
        {
            var template = DummyScenarioCatalog.Scenarios[report.ScenarioIndex];
            var timing = DummyScenarioCatalog.GetTimingBudget(report.Severity, random);
            var creatorId = PickUserId(departmentSchedulers, fallbackUserIds, random);

            if (report.Lifecycle == BreakdownLifecycle.CompletedWithReschedule)
            {
                // 1. Jadwal pertama ditolak
                sequence++;
                var firstCreatedAt = DummyScenarioCatalog.ClampTimestamp(
                    report.ReportedAt.AddMinutes(timing.ScheduleCreateDelayMinutes),
                    report.ReportedAt.AddMinutes(2),
                    report.MaxCycleEndUtc.AddMinutes(-25));

                var firstScheduleDate = DummyScenarioCatalog.ClampTimestamp(
                    firstCreatedAt.AddMinutes(Math.Max(15, timing.ScheduleLeadMinutes / 2)),
                    firstCreatedAt.AddMinutes(5),
                    nowUtc.AddDays(3));

                var rejectionNote = RescheduleRejectionReasons[random.Next(RescheduleRejectionReasons.Length)];
                plannedSchedules.Add(new PlannedSchedule(
                    Report: report,
                    CreatorId: creatorId,
                    CreatedAt: firstCreatedAt,
                    ScheduleDate: firstScheduleDate,
                    ApprovalStatus: false,
                    IsFinalSchedule: false,
                    Description: DummyScenarioCatalog.Truncate(
                        $"{options.DummyMarker} [RS-{sequence:D6}] [REVISI-1] {template.ScheduleWorkPlan} ({rejectionNote})",
                        MaxDescriptionLength)));

                // 2. Jadwal revisi disetujui
                sequence++;
                var secondCreatedAt = DummyScenarioCatalog.ClampTimestamp(
                    firstCreatedAt.AddMinutes(random.Next(20, 90)),
                    firstCreatedAt.AddMinutes(5),
                    report.MaxCycleEndUtc.AddMinutes(-15));

                var secondScheduleDate = DummyScenarioCatalog.ClampTimestamp(
                    secondCreatedAt.AddMinutes(random.Next(15, 90)),
                    secondCreatedAt.AddMinutes(5),
                    nowUtc.AddDays(3));

                plannedSchedules.Add(new PlannedSchedule(
                    Report: report,
                    CreatorId: creatorId,
                    CreatedAt: secondCreatedAt,
                    ScheduleDate: secondScheduleDate,
                    ApprovalStatus: true,
                    IsFinalSchedule: true,
                    Description: DummyScenarioCatalog.Truncate(
                        $"{options.DummyMarker} [RS-{sequence:D6}] [RESCHEDULE][{report.Severity}] {template.ScheduleWorkPlan}",
                        MaxDescriptionLength)));
            }
            else
            {
                sequence++;
                var createdAt = DummyScenarioCatalog.ClampTimestamp(
                    report.ReportedAt.AddMinutes(timing.ScheduleCreateDelayMinutes),
                    report.ReportedAt.AddMinutes(2),
                    report.MaxCycleEndUtc.AddMinutes(-15));

                var scheduleDate = report.Lifecycle == BreakdownLifecycle.PendingSchedule
                    ? createdAt.AddMinutes(random.Next(60, 480))
                    : DummyScenarioCatalog.ClampTimestamp(
                        createdAt.AddMinutes(timing.ScheduleLeadMinutes),
                        createdAt.AddMinutes(5),
                        nowUtc.AddDays(2));

                bool? approvalStatus = report.Lifecycle switch
                {
                    BreakdownLifecycle.PendingSchedule => null,
                    BreakdownLifecycle.RejectedSchedule => false,
                    _ => true
                };

                plannedSchedules.Add(new PlannedSchedule(
                    Report: report,
                    CreatorId: creatorId,
                    CreatedAt: createdAt,
                    ScheduleDate: scheduleDate,
                    ApprovalStatus: approvalStatus,
                    IsFinalSchedule: true,
                    Description: DummyScenarioCatalog.Truncate(
                        $"{options.DummyMarker} [RS-{sequence:D6}] [{report.Severity}] {template.ScheduleWorkPlan}",
                        MaxDescriptionLength)));
            }
        }

        var effectiveBatchSize = Math.Min(options.BatchSize, MaxRowsPerSqlCommand);
        var generatedRefs = new List<GeneratedRepairScheduleRef>(plannedSchedules.Count);

        for (var offset = 0; offset < plannedSchedules.Count; offset += effectiveBatchSize)
        {
            var currentBatchSize = Math.Min(effectiveBatchSize, plannedSchedules.Count - offset);
            var batch = new List<RepairSchedule>(currentBatchSize);

            for (var i = 0; i < currentBatchSize; i++)
            {
                var plan = plannedSchedules[offset + i];
                batch.Add(new RepairSchedule
                {
                    ReportId = plan.Report.ReportId,
                    CreatedById = plan.CreatorId,
                    CreatedAt = plan.CreatedAt,
                    ScheduleDate = plan.ScheduleDate,
                    ApprovalStatus = plan.ApprovalStatus,
                    Description = plan.Description
                });
            }

            context.RepairSchedules.AddRange(batch);
            await context.SaveChangesAsync(cancellationToken);

            for (var i = 0; i < batch.Count; i++)
            {
                var entity = batch[i];
                var plan = plannedSchedules[offset + i];

                generatedRefs.Add(new GeneratedRepairScheduleRef(
                    ScheduleId: entity.ScheduleId,
                    ReportId: entity.ReportId,
                    MachineId: plan.Report.MachineId,
                    DepartmentId: plan.Report.DepartmentId,
                    CreatedAt: entity.CreatedAt,
                    ScheduleDate: entity.ScheduleDate ?? entity.CreatedAt,
                    ApprovalStatus: entity.ApprovalStatus,
                    Category: plan.Report.Category,
                    Severity: plan.Report.Severity,
                    ScenarioIndex: plan.Report.ScenarioIndex,
                    Lifecycle: plan.Report.Lifecycle,
                    IsFinalSchedule: plan.IsFinalSchedule,
                    MaxCycleEndUtc: plan.Report.MaxCycleEndUtc));
            }

            context.ChangeTracker.Clear();
        }

        return generatedRefs;
    }

    private static int PickUserId(
        IReadOnlyList<int> departmentUsers,
        IReadOnlyList<int> fallbackUserIds,
        Random random)
        => departmentUsers.Count > 0
            ? departmentUsers[random.Next(departmentUsers.Count)]
            : fallbackUserIds[random.Next(fallbackUserIds.Count)];

    private sealed record PlannedSchedule(
        GeneratedDamageReportRef Report,
        int CreatorId,
        DateTime CreatedAt,
        DateTime ScheduleDate,
        bool? ApprovalStatus,
        bool IsFinalSchedule,
        string Description);
}
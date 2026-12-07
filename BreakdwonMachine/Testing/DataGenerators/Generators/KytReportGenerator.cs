using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public sealed class KytReportGenerator
{
    private const int MaxRowsPerSqlCommand = 100; // 18 parameter/baris -> 1.800 parameter (< batas 2.100 SQL Server)
    private const int MaxTextLength = 1000;

    public async Task<KytGenerationResult> GenerateAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        IReadOnlyList<GeneratedRepairScheduleRef> schedules,
        IReadOnlyList<int> departmentCreators,
        IReadOnlyList<int> departmentReviewers,
        IReadOnlyList<int> departmentTechnicians,
        IReadOnlyList<int> fallbackUserIds,
        Random random,
        CancellationToken cancellationToken = default)
    {
        var eligibleSchedules = schedules
            .Where(s => s.ApprovalStatus == true && s.IsFinalSchedule)
            .ToList();

        if (eligibleSchedules.Count == 0)
        {
            return new KytGenerationResult([], 0, 0);
        }

        var plannedKyts = new List<PlannedKyt>(eligibleSchedules.Count + (eligibleSchedules.Count / 8));
        var sequence = 0;

        foreach (var schedule in eligibleSchedules)
        {
            var template = DummyScenarioCatalog.Scenarios[schedule.ScenarioIndex];
            var timing = DummyScenarioCatalog.GetTimingBudget(schedule.Severity, random);
            var creatorId = PickUserId(departmentCreators, fallbackUserIds, random);
            var reviewerId = PickUserId(departmentReviewers, fallbackUserIds, random);

            if (schedule.Lifecycle == BreakdownLifecycle.CompletedWithKytRevision)
            {
                // 1. KYT awal ditolak karena kontrol risiko perlu dilengkapi
                sequence++;
                var firstCreatedAt = DummyScenarioCatalog.ClampTimestamp(
                    schedule.CreatedAt.AddMinutes(timing.KytCreateDelayMinutes),
                    schedule.CreatedAt.AddMinutes(3),
                    schedule.MaxCycleEndUtc.AddMinutes(-20));

                plannedKyts.Add(new PlannedKyt(
                    Schedule: schedule,
                    Template: template,
                    CreatorId: creatorId,
                    ReviewerId: reviewerId,
                    CreatedAt: firstCreatedAt,
                    ApprovedAt: firstCreatedAt,
                    ApprovalStatus: false,
                    IsApprovedFinal: false,
                    Description: DummyScenarioCatalog.Truncate(
                        $"{options.DummyMarker} [KYT-{sequence:D6}] [REVISI-1][{schedule.Category}] Identifikasi bahaya awal (perlu penambahan mitigasi LOTO).",
                        MaxTextLength)));

                // 2. KYT revisi disetujui
                sequence++;
                var secondCreatedAt = DummyScenarioCatalog.ClampTimestamp(
                    firstCreatedAt.AddMinutes(random.Next(15, 60)),
                    firstCreatedAt.AddMinutes(4),
                    schedule.MaxCycleEndUtc.AddMinutes(-12));

                var approvedAt = DummyScenarioCatalog.ClampTimestamp(
                    secondCreatedAt.AddMinutes(timing.KytReviewDelayMinutes),
                    secondCreatedAt.AddMinutes(2),
                    schedule.MaxCycleEndUtc.AddMinutes(-8));

                plannedKyts.Add(new PlannedKyt(
                    Schedule: schedule,
                    Template: template,
                    CreatorId: creatorId,
                    ReviewerId: reviewerId,
                    CreatedAt: secondCreatedAt,
                    ApprovedAt: approvedAt,
                    ApprovalStatus: true,
                    IsApprovedFinal: true,
                    Description: DummyScenarioCatalog.Truncate(
                        $"{options.DummyMarker} [KYT-{sequence:D6}] [REVISI-OK][{schedule.Category}] Analisis keselamatan kerja terverifikasi untuk perbaikan {schedule.Severity}.",
                        MaxTextLength)));
            }
            else
            {
                sequence++;
                var createdAt = DummyScenarioCatalog.ClampTimestamp(
                    schedule.CreatedAt.AddMinutes(timing.KytCreateDelayMinutes),
                    schedule.CreatedAt.AddMinutes(3),
                    schedule.MaxCycleEndUtc.AddMinutes(-12));

                bool? approvalStatus = schedule.Lifecycle switch
                {
                    BreakdownLifecycle.PendingKyt => null,
                    BreakdownLifecycle.RejectedKyt => false,
                    _ => true
                };

                int? effectiveReviewerId = approvalStatus.HasValue ? reviewerId : null;
                var approvedAt = approvalStatus == true
                    ? DummyScenarioCatalog.ClampTimestamp(
                        createdAt.AddMinutes(timing.KytReviewDelayMinutes),
                        createdAt.AddMinutes(2),
                        schedule.MaxCycleEndUtc.AddMinutes(-8))
                    : createdAt;

                plannedKyts.Add(new PlannedKyt(
                    Schedule: schedule,
                    Template: template,
                    CreatorId: creatorId,
                    ReviewerId: effectiveReviewerId,
                    CreatedAt: createdAt,
                    ApprovedAt: approvedAt,
                    ApprovalStatus: approvalStatus,
                    IsApprovedFinal: approvalStatus == true,
                    Description: DummyScenarioCatalog.Truncate(
                        $"{options.DummyMarker} [KYT-{sequence:D6}] [{schedule.Category}][{schedule.Severity}] Pemeriksaan keselamatan kerja pra-eksekusi perbaikan.",
                        MaxTextLength)));
            }
        }

        var effectiveBatchSize = Math.Min(options.BatchSize, MaxRowsPerSqlCommand);
        var approvedKyts = new List<GeneratedKytReportRef>();
        var totalKytInserted = 0;
        var totalTechLinksInserted = 0;

        for (var offset = 0; offset < plannedKyts.Count; offset += effectiveBatchSize)
        {
            var currentBatchSize = Math.Min(effectiveBatchSize, plannedKyts.Count - offset);
            var batch = new List<KYTReport>(currentBatchSize);

            for (var i = 0; i < currentBatchSize; i++)
            {
                var plan = plannedKyts[offset + i];
                var t = plan.Template;

                batch.Add(new KYTReport
                {
                    ScheduleId = plan.Schedule.ScheduleId,
                    CreatedById = plan.CreatorId,
                    CreatedAt = plan.CreatedAt,
                    ApprovalStatus = plan.ApprovalStatus,
                    DangerousMode = (int)plan.Schedule.Severity,
                    PrepareProcess = DummyScenarioCatalog.Truncate(t.PrepareProcess, MaxTextLength),
                    PreparePrediction = DummyScenarioCatalog.Truncate(t.PreparePrediction, MaxTextLength),
                    PrepareControl = DummyScenarioCatalog.Truncate(t.PrepareControl, MaxTextLength),
                    MainProcess = DummyScenarioCatalog.Truncate(t.MainProcess, MaxTextLength),
                    MainPrediction = DummyScenarioCatalog.Truncate(t.MainPrediction, MaxTextLength),
                    MainControl = DummyScenarioCatalog.Truncate(t.MainControl, MaxTextLength),
                    ConfirmProcess = DummyScenarioCatalog.Truncate(t.ConfirmProcess, MaxTextLength),
                    ConfirmPrediction = DummyScenarioCatalog.Truncate(t.ConfirmPrediction, MaxTextLength),
                    ConfirmControl = DummyScenarioCatalog.Truncate(t.ConfirmControl, MaxTextLength),
                    Analysis = DummyScenarioCatalog.Truncate(t.RootCauseAnalysis, MaxTextLength),
                    Description = plan.Description,
                    Action = DummyScenarioCatalog.Truncate(t.CorrectiveAction, MaxTextLength),
                    ReviewedById = plan.ReviewerId
                });
            }

            context.KYTReports.AddRange(batch);
            await context.SaveChangesAsync(cancellationToken);

            var technicianLinks = new List<KYTReportTechnician>(batch.Count * 2);

            for (var i = 0; i < batch.Count; i++)
            {
                var entity = batch[i];
                var plan = plannedKyts[offset + i];

                if (departmentTechnicians.Count > 0)
                {
                    var assignedTechIds = PickDistinctTechnicians(
                        departmentTechnicians,
                        plan.Schedule.Severity,
                        random);

                    foreach (var techId in assignedTechIds)
                    {
                        technicianLinks.Add(new KYTReportTechnician
                        {
                            KytId = entity.KytId,
                            TechnicianId = techId
                        });
                    }
                }

                if (plan.IsApprovedFinal)
                {
                    approvedKyts.Add(new GeneratedKytReportRef(
                        KytId: entity.KytId,
                        ScheduleId: plan.Schedule.ScheduleId,
                        ReportId: plan.Schedule.ReportId,
                        MachineId: plan.Schedule.MachineId,
                        DepartmentId: plan.Schedule.DepartmentId,
                        KytCreatedAt: entity.CreatedAt,
                        KytApprovedAt: plan.ApprovedAt,
                        Severity: plan.Schedule.Severity,
                        Lifecycle: plan.Schedule.Lifecycle,
                        MaxCycleEndUtc: plan.Schedule.MaxCycleEndUtc));
                }
            }

            if (technicianLinks.Count > 0)
            {
                context.KYTReportTechnicians.AddRange(technicianLinks);
                await context.SaveChangesAsync(cancellationToken);
                totalTechLinksInserted += technicianLinks.Count;
            }

            totalKytInserted += batch.Count;
            context.ChangeTracker.Clear();
        }

        return new KytGenerationResult(
            ApprovedKyts: approvedKyts,
            TotalKytReportsInserted: totalKytInserted,
            TotalKytTechniciansInserted: totalTechLinksInserted);
    }

    private static List<int> PickDistinctTechnicians(
        IReadOnlyList<int> departmentTechnicians,
        FailureSeverity severity,
        Random random)
    {
        var desiredCount = severity switch
        {
            FailureSeverity.Ringan => 1,
            FailureSeverity.Sedang => random.Next(100) < 60 ? 1 : 2,
            FailureSeverity.Berat => random.Next(100) < 75 ? 2 : 3,
            _ => random.Next(100) < 40 ? 2 : 3
        };

        var count = Math.Min(desiredCount, departmentTechnicians.Count);
        var pool = departmentTechnicians.ToArray();

        // Partial Fisher-Yates shuffle agar tidak ada duplikasi TechnicianId
        for (var i = 0; i < count; i++)
        {
            var swapIndex = random.Next(i, pool.Length);
            (pool[i], pool[swapIndex]) = (pool[swapIndex], pool[i]);
        }

        var selected = new List<int>(count);
        for (var i = 0; i < count; i++)
        {
            selected.Add(pool[i]);
        }

        return selected;
    }

    private static int PickUserId(
        IReadOnlyList<int> departmentUsers,
        IReadOnlyList<int> fallbackUserIds,
        Random random)
        => departmentUsers.Count > 0
            ? departmentUsers[random.Next(departmentUsers.Count)]
            : fallbackUserIds[random.Next(fallbackUserIds.Count)];

    private sealed record PlannedKyt(
        GeneratedRepairScheduleRef Schedule,
        DamageScenarioTemplate Template,
        int CreatorId,
        int? ReviewerId,
        DateTime CreatedAt,
        DateTime ApprovedAt,
        bool? ApprovalStatus,
        bool IsApprovedFinal,
        string Description);
}
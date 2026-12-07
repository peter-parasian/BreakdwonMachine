using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public sealed class DamageReportGenerator
{
    private const int MaxRowsPerSqlCommand = 250; // 7 parameter/baris -> 1.750 parameter (< batas 2.100 SQL Server)
    private const int MaxDescriptionLength = 1000;

    private static readonly string[] FalseAlarmDescriptions =
    [
        "Alarm indikator palsu akibat tombol emergency stop tersenggol saat pergantian operator.",
        "Peringatan interlock pintu pengaman muncul karena sensor belum tertutup rapat, mesin normal.",
        "Notifikasi peringatan overload sesaat akibat salah input parameter batch, tidak ada kerusakan fisik.",
        "Indikator tekanan sempat berkedip saat pemanasan awal shift, hasil verifikasi lapangan normal."
    ];

    public async Task<IReadOnlyList<GeneratedDamageReportRef>> GenerateAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        IReadOnlyList<MachinePlacementRef> placements,
        IReadOnlyDictionary<int, IReadOnlyList<int>> reportersByLine,
        IReadOnlyList<int> departmentReporters,
        IReadOnlyList<int> fallbackUserIds,
        Random random,
        CancellationToken cancellationToken = default)
    {
        if (options.DamageReportCount <= 0)
        {
            return [];
        }

        if (placements.Count == 0)
        {
            throw new InvalidOperationException(
                "Tidak ada data relasi Mesin-Lini pada departemen target untuk generate DamageReport.");
        }

        // Kelompokkan placement per MachineId agar mesin multi-lini tetap dihitung 1 mesin unik
        var placementsByMachine = placements
            .GroupBy(p => p.MachineId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var machineIds = placementsByMachine.Keys.OrderBy(id => id).ToList();
        var countsPerMachine = AllocateReportsPerMachine(
            machineIds,
            placementsByMachine,
            options.DamageReportCount,
            random);

        // Pilih ~45% mesin (min 4 jika tersedia >= 6 mesin) untuk memiliki 1 laporan terbaru berstatus aktif
        var activeLifecycleByMachine = AssignActiveMachineLifecycles(machineIds, random);

        var nowUtc = DateTime.UtcNow;
        var plans = BuildChronologicalPlans(
            machineIds,
            placementsByMachine,
            countsPerMachine,
            activeLifecycleByMachine,
            options.HistoryDays,
            nowUtc,
            random);

        // Urutkan global berdasarkan waktu lapor agar sequence ID mencerminkan urutan historis
        plans.Sort((a, b) => a.ReportedAtUtc.CompareTo(b.ReportedAtUtc));

        var effectiveBatchSize = Math.Min(options.BatchSize, MaxRowsPerSqlCommand);
        var generatedRefs = new List<GeneratedDamageReportRef>(plans.Count);

        for (var offset = 0; offset < plans.Count; offset += effectiveBatchSize)
        {
            var currentBatchSize = Math.Min(effectiveBatchSize, plans.Count - offset);
            var batch = new List<DamageReport>(currentBatchSize);
            var batchPlans = new List<PlannedDamageReport>(currentBatchSize);

            for (var i = 0; i < currentBatchSize; i++)
            {
                var sequence = offset + i + 1;
                var plan = plans[offset + i];
                var reporterId = PickReporterId(plan.Placement.LineId, reportersByLine, departmentReporters, fallbackUserIds, random);
                var status = MapLifecycleToReportStatus(plan.Lifecycle);
                var description = BuildDescription(options.DummyMarker, sequence, plan, random);

                batch.Add(new DamageReport
                {
                    MachineId = plan.Placement.MachineId,
                    DepartmentId = plan.Placement.DepartmentId,
                    LineId = plan.Placement.LineId,
                    ReportedById = reporterId,
                    ReportedAt = plan.ReportedAtUtc,
                    Status = status,
                    Description = description
                });
                batchPlans.Add(plan);
            }

            context.DamageReports.AddRange(batch);
            await context.SaveChangesAsync(cancellationToken);

            for (var i = 0; i < batch.Count; i++)
            {
                var entity = batch[i];
                var plan = batchPlans[i];
                generatedRefs.Add(new GeneratedDamageReportRef(
                    ReportId: entity.ReportId,
                    MachineId: entity.MachineId,
                    DepartmentId: entity.DepartmentId,
                    LineId: entity.LineId,
                    ReportedAt: entity.ReportedAt,
                    Status: entity.Status,
                    Category: plan.Category,
                    Severity: plan.Severity,
                    ScenarioIndex: plan.ScenarioIndex,
                    Lifecycle: plan.Lifecycle,
                    MaxCycleEndUtc: plan.MaxCycleEndUtc));
            }

            context.ChangeTracker.Clear();
        }

        return generatedRefs;
    }

    private static Dictionary<int, int> AllocateReportsPerMachine(
        IReadOnlyList<int> machineIds,
        IReadOnlyDictionary<int, List<MachinePlacementRef>> placementsByMachine,
        int totalCount,
        Random random)
    {
        var allocation = machineIds.ToDictionary(id => id, _ => 0);

        // Pastikan tiap mesin mendapat porsi minimum yang wajar agar tidak ada mesin kosong
        var minPerMachine = Math.Min(15, Math.Max(1, totalCount / (machineIds.Count * 3)));
        var remaining = totalCount;

        foreach (var machineId in machineIds)
        {
            var grant = Math.Min(minPerMachine, remaining);
            allocation[machineId] = grant;
            remaining -= grant;
        }

        if (remaining <= 0)
        {
            return allocation;
        }

        // Bobot Pareto + jitter acak per mesin
        var weights = machineIds.Select(id =>
        {
            var baseWeight = placementsByMachine[id][0].BreakdownWeight;
            var jitter = 0.8 + (random.NextDouble() * 0.45);
            return baseWeight * jitter;
        }).ToArray();

        var totalWeight = weights.Sum();
        var cumulative = new double[weights.Length];
        var running = 0.0;
        for (var i = 0; i < weights.Length; i++)
        {
            running += weights[i] / totalWeight;
            cumulative[i] = running;
        }
        cumulative[^1] = 1.0;

        for (var i = 0; i < remaining; i++)
        {
            var roll = random.NextDouble();
            var idx = Array.BinarySearch(cumulative, roll);
            if (idx < 0)
            {
                idx = ~idx;
            }
            if (idx >= machineIds.Count)
            {
                idx = machineIds.Count - 1;
            }

            allocation[machineIds[idx]]++;
        }

        return allocation;
    }

    private static Dictionary<int, BreakdownLifecycle> AssignActiveMachineLifecycles(
        IReadOnlyList<int> machineIds,
        Random random)
    {
        var result = new Dictionary<int, BreakdownLifecycle>();
        if (machineIds.Count < 2)
        {
            return result;
        }

        BreakdownLifecycle[] activeStates =
        [
            BreakdownLifecycle.OpenReport,
            BreakdownLifecycle.PendingSchedule,
            BreakdownLifecycle.PendingKyt,
            BreakdownLifecycle.InProgressRepair
        ];

        var shuffled = machineIds.OrderBy(_ => random.Next()).ToList();
        var targetActiveCount = machineIds.Count >= 6
            ? Math.Max(4, (int)Math.Round(machineIds.Count * 0.42))
            : Math.Max(1, machineIds.Count / 2);

        targetActiveCount = Math.Min(targetActiveCount, machineIds.Count - 1);

        for (var i = 0; i < targetActiveCount; i++)
        {
            // Pastikan keempat status aktif (Rusak, Pending, Pemeriksaan, Perbaikan) terwakili
            var state = i < activeStates.Length
                ? activeStates[i]
                : activeStates[random.Next(activeStates.Length)];

            result[shuffled[i]] = state;
        }

        return result;
    }

    private static List<PlannedDamageReport> BuildChronologicalPlans(
        IReadOnlyList<int> machineIds,
        IReadOnlyDictionary<int, List<MachinePlacementRef>> placementsByMachine,
        IReadOnlyDictionary<int, int> countsPerMachine,
        IReadOnlyDictionary<int, BreakdownLifecycle> activeLifecycleByMachine,
        int historyDays,
        DateTime nowUtc,
        Random random)
    {
        var allPlans = new List<PlannedDamageReport>();
        var totalWindowMinutes = Math.Max(24 * 60, historyDays * 24 * 60);

        foreach (var machineId in machineIds)
        {
            var count = countsPerMachine[machineId];
            if (count <= 0)
            {
                continue;
            }

            var machinePlacements = placementsByMachine[machineId];
            var hasActiveLatest = activeLifecycleByMachine.TryGetValue(machineId, out var activeLifecycle);
            var historicalCount = hasActiveLatest ? count - 1 : count;

            var timestamps = GenerateMachineTimestamps(
                historicalCount,
                hasActiveLatest,
                totalWindowMinutes,
                nowUtc,
                random);

            for (var i = 0; i < timestamps.Count; i++)
            {
                var isLatestActive = hasActiveLatest && i == timestamps.Count - 1;
                var placement = machinePlacements[random.Next(machinePlacements.Count)];
                var (scenarioIndex, template, severity) = DummyScenarioCatalog.PickScenario(placement, random);
                var lifecycle = isLatestActive
                    ? activeLifecycle
                    : PickHistoricalLifecycle(random);

                var reportedAt = timestamps[i];
                var maxCycleEnd = (i + 1) < timestamps.Count
                    ? timestamps[i + 1].AddMinutes(-20)
                    : nowUtc.AddMinutes(-5);

                if (maxCycleEnd < reportedAt.AddMinutes(30))
                {
                    maxCycleEnd = DummyScenarioCatalog.ClampTimestamp(
                        reportedAt.AddMinutes(30),
                        reportedAt,
                        nowUtc);
                }

                allPlans.Add(new PlannedDamageReport(
                    Placement: placement,
                    ReportedAtUtc: reportedAt,
                    MaxCycleEndUtc: maxCycleEnd,
                    Category: template.Category,
                    Severity: severity,
                    ScenarioIndex: scenarioIndex,
                    Lifecycle: lifecycle));
            }
        }

        return allPlans;
    }

    private static List<DateTime> GenerateMachineTimestamps(
        int historicalCount,
        bool includeRecentActive,
        int totalWindowMinutes,
        DateTime nowUtc,
        Random random)
    {
        var timestamps = new List<DateTime>(historicalCount + (includeRecentActive ? 1 : 0));

        // 25% data historis ditempatkan pada 30 hari terakhir agar tren dashboard mingguan/bulanan kaya
        var recentHistoryBoundMinutes = Math.Min(totalWindowMinutes, 30 * 24 * 60);
        var minHistoricalAgeMinutes = includeRecentActive ? 36 * 60 : 4 * 60;

        for (var i = 0; i < historicalCount; i++)
        {
            var isRecentBucket = random.Next(100) < 25 && recentHistoryBoundMinutes > minHistoricalAgeMinutes;
            var upperBound = isRecentBucket ? recentHistoryBoundMinutes : totalWindowMinutes;
            var lowerBound = Math.Min(minHistoricalAgeMinutes, Math.Max(60, upperBound - 60));

            var minutesAgo = random.Next(lowerBound, Math.Max(lowerBound + 1, upperBound));
            var candidate = ApplyRealisticShiftBias(nowUtc.AddMinutes(-minutesAgo), nowUtc.AddMinutes(-lowerBound), random);
            timestamps.Add(candidate);
        }

        timestamps.Sort();

        // Pastikan jarak antar laporan pada mesin yang sama memadai (anti tumpang tindih)
        var minGapMinutes = historicalCount > 0
            ? Math.Min(180, Math.Max(45, (totalWindowMinutes - minHistoricalAgeMinutes) / Math.Max(1, historicalCount * 2)))
            : 60;

        for (var i = 1; i < timestamps.Count; i++)
        {
            var earliestAllowed = timestamps[i - 1].AddMinutes(minGapMinutes);
            if (timestamps[i] < earliestAllowed)
            {
                timestamps[i] = earliestAllowed;
            }
        }

        // Clamp mundur jika dorongan gap melampaui batas aman sebelum laporan aktif
        var historicalCeiling = nowUtc.AddMinutes(-minHistoricalAgeMinutes);
        if (timestamps.Count > 0 && timestamps[^1] > historicalCeiling)
        {
            var shiftBack = timestamps[^1] - historicalCeiling;
            for (var i = 0; i < timestamps.Count; i++)
            {
                timestamps[i] = timestamps[i] - shiftBack;
            }
        }

        if (includeRecentActive)
        {
            var recentMinutesAgo = random.Next(45, 24 * 60);
            var activeTime = nowUtc.AddMinutes(-recentMinutesAgo);
            if (timestamps.Count > 0 && activeTime <= timestamps[^1].AddMinutes(60))
            {
                activeTime = DummyScenarioCatalog.ClampTimestamp(
                    timestamps[^1].AddMinutes(60),
                    timestamps[^1].AddMinutes(15),
                    nowUtc.AddMinutes(-30));
            }

            timestamps.Add(activeTime);
        }

        return timestamps;
    }

    private static DateTime ApplyRealisticShiftBias(DateTime candidateUtc, DateTime maxUtc, Random random)
    {
        // Mayoritas laporan muncul pada Shift 1 (07-15 WIB) dan Shift 2 (15-23 WIB)
        var roll = random.Next(100);
        var wibHour = roll switch
        {
            < 48 => random.Next(7, 15),
            < 84 => random.Next(15, 23),
            _ => (23 + random.Next(0, 8)) % 24
        };

        var wibDate = candidateUtc.AddHours(7).Date;
        var biasedUtc = wibDate
            .AddHours(wibHour - 7)
            .AddMinutes(random.Next(0, 60));

        return biasedUtc > maxUtc ? candidateUtc : biasedUtc;
    }

    private static BreakdownLifecycle PickHistoricalLifecycle(Random random)
    {
        var roll = random.Next(100);
        return roll switch
        {
            < 58 => BreakdownLifecycle.CompletedStandard,
            < 70 => BreakdownLifecycle.CompletedWithReschedule,
            < 80 => BreakdownLifecycle.CompletedWithKytRevision,
            < 87 => BreakdownLifecycle.CompletedWithReworkLog,
            < 95 => BreakdownLifecycle.RejectedReport,
            < 98 => BreakdownLifecycle.RejectedSchedule,
            _ => BreakdownLifecycle.RejectedKyt
        };
    }

    private static bool? MapLifecycleToReportStatus(BreakdownLifecycle lifecycle)
        => lifecycle switch
        {
            BreakdownLifecycle.OpenReport => null,
            BreakdownLifecycle.RejectedReport => false,
            _ => true
        };

    private static string BuildDescription(
        string dummyMarker,
        int sequence,
        PlannedDamageReport plan,
        Random random)
    {
        var shift = DummyScenarioCatalog.GetShiftLabel(plan.ReportedAtUtc);
        var detail = plan.Lifecycle == BreakdownLifecycle.RejectedReport
            ? FalseAlarmDescriptions[random.Next(FalseAlarmDescriptions.Length)]
            : DummyScenarioCatalog.Scenarios[plan.ScenarioIndex].Symptom;

        var raw = $"{dummyMarker} [DR-{sequence:D6}] [{plan.Severity.ToString().ToUpperInvariant()}][{plan.Category}] ({shift} - {plan.Placement.LineName}) {detail}";
        return DummyScenarioCatalog.Truncate(raw, MaxDescriptionLength);
    }

    private static int PickReporterId(
        int lineId,
        IReadOnlyDictionary<int, IReadOnlyList<int>> reportersByLine,
        IReadOnlyList<int> departmentReporters,
        IReadOnlyList<int> fallbackUserIds,
        Random random)
    {
        if (reportersByLine.TryGetValue(lineId, out var lineReporters) && lineReporters.Count > 0)
        {
            return lineReporters[random.Next(lineReporters.Count)];
        }

        if (departmentReporters.Count > 0)
        {
            return departmentReporters[random.Next(departmentReporters.Count)];
        }

        return fallbackUserIds[random.Next(fallbackUserIds.Count)];
    }

    private sealed record PlannedDamageReport(
        MachinePlacementRef Placement,
        DateTime ReportedAtUtc,
        DateTime MaxCycleEndUtc,
        FailureCategory Category,
        FailureSeverity Severity,
        int ScenarioIndex,
        BreakdownLifecycle Lifecycle);
}
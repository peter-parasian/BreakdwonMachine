using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public sealed record GeneratedDamageReportRef(
    int ReportId,
    int DepartmentId,
    DateTime ReportedAt,
    bool? Status);

public sealed record MachinePlacementRef(
    int MachineId,
    int DepartmentId,
    int LineId);

public sealed class DamageReportGenerator
{
    private const int MaxRowsPerSqlCommand = 250; // 7 parameter/baris -> 1.750 parameter (< batas 2.100 SQL Server)

    private static readonly string[] SampleDescriptions =
    [
        "Tekanan hidrolik utama turun di bawah ambang batas operasional.",
        "Motor penggerak konveyor mengalami overheat saat beban penuh.",
        "Sensor proximity posisi home tidak terbaca oleh PLC.",
        "Kebocoran oli pelumas pada seal silinder aktuator.",
        "Vibrasi abnormal terdeteksi pada bearing spindel utama.",
        "Katup solenoid pneumatik macet pada posisi terbuka.",
        "Panel kontrol menampilkan alarm overload inverter.",
        "Sabuk penggerak (V-belt) mengalami keausan dan selip.",
        "Heater zona pemanas tidak mencapai temperatur target.",
        "Encoder sumbu kerja kehilangan sinkronisasi pulsa."
    ];

    public async Task<IReadOnlyList<GeneratedDamageReportRef>> GenerateAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        IReadOnlyList<MachinePlacementRef> placements,
        IReadOnlyDictionary<int, IReadOnlyList<int>> reportersByDepartment,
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
            throw new InvalidOperationException("Tidak ada data relasi Mesin-Lini-Departemen yang tersedia untuk generate DamageReport.");
        }

        var nowUtc = DateTime.UtcNow;
        var maxHistoryMinutes = options.HistoryDays * 24 * 60;
        var effectiveBatchSize = Math.Min(options.BatchSize, MaxRowsPerSqlCommand);
        var generatedRefs = new List<GeneratedDamageReportRef>(options.DamageReportCount);

        for (var offset = 0; offset < options.DamageReportCount; offset += effectiveBatchSize)
        {
            var currentBatchSize = Math.Min(effectiveBatchSize, options.DamageReportCount - offset);
            var batch = new List<DamageReport>(currentBatchSize);

            for (var i = 0; i < currentBatchSize; i++)
            {
                var sequence = offset + i + 1;
                var placement = placements[random.Next(placements.Count)];
                var reporterId = PickUserId(reportersByDepartment, placement.DepartmentId, fallbackUserIds, random);

                var minutesAgo = random.Next(60, Math.Max(120, maxHistoryMinutes));
                var reportedAt = nowUtc.AddMinutes(-minutesAgo);
                var status = PickReportStatus(random);
                var baseDesc = SampleDescriptions[random.Next(SampleDescriptions.Length)];

                batch.Add(new DamageReport
                {
                    MachineId = placement.MachineId,
                    DepartmentId = placement.DepartmentId,
                    LineId = placement.LineId,
                    ReportedById = reporterId,
                    ReportedAt = reportedAt,
                    Status = status,
                    Description = $"{options.DummyMarker} [DR-{sequence:D6}] {baseDesc}"
                });
            }

            context.DamageReports.AddRange(batch);
            await context.SaveChangesAsync(cancellationToken);

            foreach (var item in batch)
            {
                generatedRefs.Add(new GeneratedDamageReportRef(
                    item.ReportId,
                    item.DepartmentId,
                    item.ReportedAt,
                    item.Status));
            }

            context.ChangeTracker.Clear();
        }

        return generatedRefs;
    }

    public async Task<IReadOnlyList<GeneratedDamageReportRef>> LoadExistingDummyReportsAsync(
        AppDbContext context,
        string dummyMarker,
        CancellationToken cancellationToken = default)
        => await context.DamageReports
            .AsNoTracking()
            .Where(dr => dr.Description.StartsWith(dummyMarker))
            .Select(dr => new GeneratedDamageReportRef(
                dr.ReportId,
                dr.DepartmentId,
                dr.ReportedAt,
                dr.Status))
            .ToListAsync(cancellationToken);

    private static bool? PickReportStatus(Random random)
    {
        var roll = random.Next(100);
        return roll switch
        {
            < 78 => true,   // Disetujui / dijadwalkan
            < 90 => null,   // Menunggu tinjauan
            _ => false      // Ditolak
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
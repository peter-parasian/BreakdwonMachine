using System.Diagnostics;
using System.Globalization;
using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Testing.DataGenerators;

public sealed record TestDataCleanupResult(
    int RepairLogsDeleted,
    int KytReportTechniciansDeleted,
    int KytReportsDeleted,
    int RepairSchedulesDeleted,
    int DamageReportsDeleted,
    TimeSpan Elapsed)
{
    public int TotalDeleted =>
        RepairLogsDeleted +
        KytReportTechniciansDeleted +
        KytReportsDeleted +
        RepairSchedulesDeleted +
        DamageReportsDeleted;
}

public sealed class TestDataCleanupService(
    IOptions<DatabaseOptions> databaseOptions,
    IOptions<TestDataGeneratorOptions> generatorOptions,
    IHostEnvironment environment,
    ILogger<TestDataCleanupService> logger)
{
    private readonly string _connectionString = databaseOptions.Value.ConnectionString;
    private readonly string _defaultMarker = generatorOptions.Value.DummyMarker;

    /// <summary>
    /// Menghapus seluruh data dummy berdasarkan marker identitas generator
    /// sesuai urutan Foreign Key (Child -> Parent) tanpa menyentuh data asli,
    /// lalu menyinkronkan kembali status mesin yang terdampak.
    /// </summary>
    public async Task<TestDataCleanupResult> CleanupAsync(
        string? dummyMarkerOverride = null,
        CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException(
                $"KEAMANAN: TestDataCleanupService hanya boleh dijalankan pada environment Development atau Testing (environment saat ini: '{environment.EnvironmentName}').");
        }

        var marker = string.IsNullOrWhiteSpace(dummyMarkerOverride)
            ? _defaultMarker
            : dummyMarkerOverride.Trim();

        if (marker.Length < 5)
        {
            throw new ArgumentException("Dummy marker minimal 5 karakter demi keamanan penghapusan data.", nameof(dummyMarkerOverride));
        }

        var stopwatch = Stopwatch.StartNew();

        await using var context = CreateSilentDbContext();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var affectedMachineIds = await context.DamageReports
            .AsNoTracking()
            .Where(dr => dr.Description.StartsWith(marker))
            .Select(dr => dr.MachineId)
            .Distinct()
            .ToListAsync(cancellationToken);

        // Urutan penghapusan mengikuti hierarki Foreign Key (Child -> Parent):
        var deletedRepairLogs = await context.RepairLogs
            .Where(rl => rl.DamageReport.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        var deletedKytTechnicians = await context.KYTReportTechnicians
            .Where(kt =>
                kt.KYTReport.Description.StartsWith(marker) ||
                kt.KYTReport.RepairSchedule.Description.StartsWith(marker) ||
                kt.KYTReport.RepairSchedule.DamageReport.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        var deletedKytReports = await context.KYTReports
            .Where(k =>
                k.Description.StartsWith(marker) ||
                k.RepairSchedule.Description.StartsWith(marker) ||
                k.RepairSchedule.DamageReport.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        var deletedRepairSchedules = await context.RepairSchedules
            .Where(rs =>
                rs.Description.StartsWith(marker) ||
                rs.DamageReport.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        var deletedDamageReports = await context.DamageReports
            .Where(dr => dr.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        if (affectedMachineIds.Count > 0)
        {
            await RestoreAffectedMachineStatusesAsync(context, affectedMachineIds, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        stopwatch.Stop();

        var result = new TestDataCleanupResult(
            RepairLogsDeleted: deletedRepairLogs,
            KytReportTechniciansDeleted: deletedKytTechnicians,
            KytReportsDeleted: deletedKytReports,
            RepairSchedulesDeleted: deletedRepairSchedules,
            DamageReportsDeleted: deletedDamageReports,
            Elapsed: stopwatch.Elapsed);

        PrintCleanupReport(result, marker);
        logger.LogInformation(
            "Cleanup data dummy (Marker: {Marker}) selesai: {TotalDeleted} record dihapus dalam {ElapsedSeconds:F2} detik.",
            marker,
            result.TotalDeleted,
            stopwatch.Elapsed.TotalSeconds);

        return result;
    }

    private static async Task RestoreAffectedMachineStatusesAsync(
        AppDbContext context,
        IReadOnlyList<int> machineIds,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        foreach (var machineId in machineIds)
        {
            var latestReport = await context.DamageReports
                .AsNoTracking()
                .Where(dr => dr.MachineId == machineId)
                .OrderByDescending(dr => dr.ReportedAt)
                .Select(dr => new
                {
                    dr.Status,
                    HasPendingSchedule = dr.RepairSchedules.Any(rs => rs.ApprovalStatus == null),
                    HasPendingKyt = dr.RepairSchedules.Any(rs => rs.KYTReports.Any(k => k.ApprovalStatus == null)),
                    HasOpenRepairLog = dr.RepairLogs.Any(rl => rl.ApprovalStatus == true && rl.RepairCompletionTime == null)
                })
                .FirstOrDefaultAsync(cancellationToken);

            var restoredStatus = latestReport switch
            {
                null => MachineStatuses.Operasional,
                { Status: null } => MachineStatuses.Rusak,
                { HasOpenRepairLog: true } => MachineStatuses.Perbaikan,
                { HasPendingKyt: true } => MachineStatuses.Pemeriksaan,
                { HasPendingSchedule: true } => MachineStatuses.Pending,
                _ => MachineStatuses.Operasional
            };

            await context.Machines
                .Where(m => m.Id == machineId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(m => m.Status, restoredStatus)
                        .SetProperty(m => m.UpdatedAt, nowUtc),
                    cancellationToken);
        }
    }

    private AppDbContext CreateSilentDbContext()
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString)
            .UseLoggerFactory(NullLoggerFactory.Instance);

        return new AppDbContext(optionsBuilder.Options);
    }

    private static void PrintCleanupReport(TestDataCleanupResult result, string marker)
    {
        var culture = CultureInfo.InvariantCulture;

        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine("       DUMMY DATA CLEANUP REPORT");
        Console.WriteLine("========================================");
        Console.WriteLine($"Marker            : {marker}");
        Console.WriteLine();
        Console.WriteLine($"Repair Logs       : {result.RepairLogsDeleted.ToString("N0", culture),6} deleted");
        Console.WriteLine($"KYT Technicians   : {result.KytReportTechniciansDeleted.ToString("N0", culture),6} deleted");
        Console.WriteLine($"KYT Reports       : {result.KytReportsDeleted.ToString("N0", culture),6} deleted");
        Console.WriteLine($"Repair Schedules  : {result.RepairSchedulesDeleted.ToString("N0", culture),6} deleted");
        Console.WriteLine($"Damage Reports    : {result.DamageReportsDeleted.ToString("N0", culture),6} deleted");
        Console.WriteLine();
        Console.WriteLine("----------------------------------------");
        Console.WriteLine($"Total Deleted     : {result.TotalDeleted.ToString("N0", culture),6} records");
        Console.WriteLine($"Execution Time    : {result.Elapsed.TotalSeconds.ToString("0.00", culture)} seconds");
        Console.WriteLine("Status            : SUCCESS");
        Console.WriteLine("========================================");
        Console.WriteLine();
    }
}
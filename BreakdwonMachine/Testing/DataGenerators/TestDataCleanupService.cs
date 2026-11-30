using System.Diagnostics;
using System.Globalization;
using BreakdwonMachine.Data;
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
    /// sesuai urutan Foreign Key (Child -> Parent) tanpa menyentuh data asli.
    /// Tidak dijalankan otomatis saat startup.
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

        // Urutan penghapusan wajib mengikuti hierarki Foreign Key (Child -> Parent):
        // 1. RepairLogs (FK -> DamageReports, Restrict)
        var deletedRepairLogs = await context.RepairLogs
            .Where(rl => rl.DamageReport.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        // 2. KYTReportTechnicians (FK -> KYTReports)
        var deletedKytTechnicians = await context.KYTReportTechnicians
            .Where(kt =>
                kt.KYTReport.Description.StartsWith(marker) ||
                kt.KYTReport.RepairSchedule.Description.StartsWith(marker) ||
                kt.KYTReport.RepairSchedule.DamageReport.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        // 3. KYTReports (FK -> RepairSchedules, Restrict)
        var deletedKytReports = await context.KYTReports
            .Where(k =>
                k.Description.StartsWith(marker) ||
                k.RepairSchedule.Description.StartsWith(marker) ||
                k.RepairSchedule.DamageReport.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        // 4. RepairSchedules (FK -> DamageReports, Restrict)
        var deletedRepairSchedules = await context.RepairSchedules
            .Where(rs =>
                rs.Description.StartsWith(marker) ||
                rs.DamageReport.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

        // 5. DamageReports (Parent)
        var deletedDamageReports = await context.DamageReports
            .Where(dr => dr.Description.StartsWith(marker))
            .ExecuteDeleteAsync(cancellationToken);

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
using System.Diagnostics;
using System.Globalization;
using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Options;
using BreakdwonMachine.Testing.DataGenerators.Generators;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Testing.DataGenerators;

public sealed record TestDataGenerationReport(
    int RepairLogsGenerated,
    int RepairSchedulesGenerated,
    int KytReportsGenerated,
    int DamageReportsGenerated,
    TimeSpan Elapsed,
    bool IsSuccess,
    string? ErrorMessage = null)
{
    public int TotalGenerated =>
        RepairLogsGenerated +
        RepairSchedulesGenerated +
        KytReportsGenerated +
        DamageReportsGenerated;
}

public sealed class TestDataGeneratorService(
    IOptions<DatabaseOptions> databaseOptions,
    IOptions<TestDataGeneratorOptions> generatorOptions,
    IHostEnvironment environment,
    DamageReportGenerator damageReportGenerator,
    RepairScheduleGenerator repairScheduleGenerator,
    KytReportGenerator kytReportGenerator,
    RepairLogGenerator repairLogGenerator,
    ILogger<TestDataGeneratorService> logger)
{
    private readonly string _connectionString = databaseOptions.Value.ConnectionString;
    private readonly TestDataGeneratorOptions _defaultOptions = generatorOptions.Value;

    public async Task<TestDataGenerationReport> GenerateAsync(
        TestDataGeneratorOptions? overrideOptions = null,
        CancellationToken cancellationToken = default)
    {
        EnsureAllowedEnvironment();

        var options = overrideOptions ?? _defaultOptions;
        var random = options.RandomSeed.HasValue
            ? new Random(options.RandomSeed.Value)
            : Random.Shared;

        var stopwatch = Stopwatch.StartNew();

        var damageReportsCount = 0;
        var repairSchedulesCount = 0;
        var kytReportsCount = 0;
        var repairLogsCount = 0;

        try
        {
            await using var context = CreateSilentDbContext();
            context.ChangeTracker.AutoDetectChangesEnabled = false;

            logger.LogInformation(
                "Memulai Dummy Data Generator pada environment {Environment} (Marker: {Marker})...",
                environment.EnvironmentName,
                options.DummyMarker);

            var referenceData = await LoadReferenceDataAsync(context, cancellationToken);

            // 1. Damage Reports (Parent)
            IReadOnlyList<GeneratedDamageReportRef> damageReports;
            if (options.DamageReportCount > 0)
            {
                damageReports = await damageReportGenerator.GenerateAsync(
                    context,
                    options,
                    referenceData.MachinePlacements,
                    referenceData.LeaderProductionByDept,
                    referenceData.FallbackUserIds,
                    random,
                    cancellationToken);
                damageReportsCount = damageReports.Count;
            }
            else
            {
                damageReports = await damageReportGenerator.LoadExistingDummyReportsAsync(
                    context,
                    options.DummyMarker,
                    cancellationToken);
            }

            // 2. Repair Schedules (Child dari Damage Reports)
            IReadOnlyList<GeneratedRepairScheduleRef> repairSchedules;
            if (options.RepairScheduleCount > 0)
            {
                repairSchedules = await repairScheduleGenerator.GenerateAsync(
                    context,
                    options,
                    damageReports,
                    referenceData.ManagerProductionByDept,
                    referenceData.FallbackUserIds,
                    random,
                    cancellationToken);
                repairSchedulesCount = repairSchedules.Count;
            }
            else
            {
                repairSchedules = await repairScheduleGenerator.LoadExistingDummySchedulesAsync(
                    context,
                    options.DummyMarker,
                    cancellationToken);
            }

            // 3. KYT Reports + KYTReportTechnicians (Child dari Repair Schedules)
            if (options.KytReportCount > 0)
            {
                kytReportsCount = await kytReportGenerator.GenerateAsync(
                    context,
                    options,
                    repairSchedules,
                    referenceData.LeaderMaintenanceByDept,
                    referenceData.ManagerMaintenanceByDept,
                    referenceData.TechniciansByDept,
                    referenceData.FallbackUserIds,
                    random,
                    cancellationToken);
            }

            // 4. Repair Logs (Child dari Damage Reports)
            if (options.RepairLogCount > 0)
            {
                repairLogsCount = await repairLogGenerator.GenerateAsync(
                    context,
                    options,
                    damageReports,
                    random,
                    cancellationToken);
            }

            stopwatch.Stop();

            var successReport = new TestDataGenerationReport(
                RepairLogsGenerated: repairLogsCount,
                RepairSchedulesGenerated: repairSchedulesCount,
                KytReportsGenerated: kytReportsCount,
                DamageReportsGenerated: damageReportsCount,
                Elapsed: stopwatch.Elapsed,
                IsSuccess: true);

            PrintConsoleReport(successReport);
            return successReport;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            var failedReport = new TestDataGenerationReport(
                RepairLogsGenerated: repairLogsCount,
                RepairSchedulesGenerated: repairSchedulesCount,
                KytReportsGenerated: kytReportsCount,
                DamageReportsGenerated: damageReportsCount,
                Elapsed: stopwatch.Elapsed,
                IsSuccess: false,
                ErrorMessage: ex.Message);

            PrintConsoleReport(failedReport);
            logger.LogError(ex, "Dummy Data Generator gagal setelah {ElapsedSeconds:F2} detik.", stopwatch.Elapsed.TotalSeconds);
            throw;
        }
    }

    private void EnsureAllowedEnvironment()
    {
        if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException(
                $"KEAMANAN: Dummy Data Generator hanya boleh dijalankan pada environment Development atau Testing (environment saat ini: '{environment.EnvironmentName}').");
        }
    }

    private AppDbContext CreateSilentDbContext()
    {
        // Menggunakan NullLoggerFactory agar log SQL command EF Core tidak membanjiri Console saat bulk insert
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString)
            .UseLoggerFactory(NullLoggerFactory.Instance);

        return new AppDbContext(optionsBuilder.Options);
    }

    private static async Task<ReferenceDataSnapshot> LoadReferenceDataAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var placements = await context.MachineLines
            .AsNoTracking()
            .Select(ml => new MachinePlacementRef(
                ml.MachineId,
                ml.Line.DepartmentId,
                ml.LineId))
            .ToListAsync(cancellationToken);

        if (placements.Count == 0)
        {
            throw new InvalidOperationException(
                "Master data Mesin/Lini/Departemen belum tersedia. Pastikan DbSeeder telah berjalan terlebih dahulu.");
        }

        var users = await context.Users
            .AsNoTracking()
            .Where(u => u.IsVerified)
            .Select(u => new
            {
                u.Id,
                u.Role,
                u.DepartmentId
            })
            .ToListAsync(cancellationToken);

        var fallbackUserIds = users
            .Where(u => !string.Equals(u.Role, UserRoles.Technician, StringComparison.Ordinal))
            .Select(u => u.Id)
            .ToList();

        if (fallbackUserIds.Count == 0)
        {
            throw new InvalidOperationException(
                "Master data User terverifikasi belum tersedia. Pastikan DbSeeder telah berjalan terlebih dahulu.");
        }

        return new ReferenceDataSnapshot(
            MachinePlacements: placements,
            LeaderProductionByDept: GroupByDeptAndRole(users, UserRoles.LeaderProduction),
            ManagerProductionByDept: GroupByDeptAndRole(users, UserRoles.ManagerProduction),
            LeaderMaintenanceByDept: GroupByDeptAndRole(users, UserRoles.LeaderMaintenance),
            ManagerMaintenanceByDept: GroupByDeptAndRole(users, UserRoles.ManagerMaintenance),
            TechniciansByDept: GroupByDeptAndRole(users, UserRoles.Technician),
            FallbackUserIds: fallbackUserIds);

        static IReadOnlyDictionary<int, IReadOnlyList<int>> GroupByDeptAndRole(
            IEnumerable<dynamic> allUsers,
            string role)
            => allUsers
                .Where(u => u.DepartmentId != null && string.Equals((string)u.Role, role, StringComparison.Ordinal))
                .GroupBy(u => (int)u.DepartmentId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<int>)g.Select(x => (int)x.Id).ToList());
    }

    private static void PrintConsoleReport(TestDataGenerationReport report)
    {
        var culture = CultureInfo.InvariantCulture;

        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine("       DUMMY DATA GENERATOR REPORT");
        Console.WriteLine("========================================");
        Console.WriteLine();
        Console.WriteLine($"Repair Logs       : {report.RepairLogsGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"Repair Schedules  : {report.RepairSchedulesGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"KYT Reports       : {report.KytReportsGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"Damage Reports    : {report.DamageReportsGenerated.ToString("N0", culture),6} records");
        Console.WriteLine();
        Console.WriteLine("----------------------------------------");
        Console.WriteLine($"Total Generated   : {report.TotalGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"Execution Time    : {report.Elapsed.TotalSeconds.ToString("0.00", culture)} seconds");
        Console.WriteLine($"Status            : {(report.IsSuccess ? "SUCCESS" : "FAILED")}");

        if (!report.IsSuccess && !string.IsNullOrWhiteSpace(report.ErrorMessage))
        {
            Console.WriteLine($"Error Details     : {report.ErrorMessage}");
        }

        Console.WriteLine("========================================");
        Console.WriteLine();
    }

    private sealed record ReferenceDataSnapshot(
        IReadOnlyList<MachinePlacementRef> MachinePlacements,
        IReadOnlyDictionary<int, IReadOnlyList<int>> LeaderProductionByDept,
        IReadOnlyDictionary<int, IReadOnlyList<int>> ManagerProductionByDept,
        IReadOnlyDictionary<int, IReadOnlyList<int>> LeaderMaintenanceByDept,
        IReadOnlyDictionary<int, IReadOnlyList<int>> ManagerMaintenanceByDept,
        IReadOnlyDictionary<int, IReadOnlyList<int>> TechniciansByDept,
        IReadOnlyList<int> FallbackUserIds);
}
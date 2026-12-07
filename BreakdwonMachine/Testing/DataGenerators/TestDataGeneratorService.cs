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
    string TargetDepartmentName,
    int TargetDepartmentId,
    int LinesUsed,
    int MachinesUsed,
    int DamageReportsGenerated,
    int RepairSchedulesGenerated,
    int KytReportsGenerated,
    int KytTechniciansGenerated,
    int RepairLogsGenerated,
    IReadOnlyDictionary<string, int> ReportsPerMachine,
    TimeSpan Elapsed,
    bool IsSuccess,
    string? ErrorMessage = null)
{
    public int TotalGenerated =>
        DamageReportsGenerated +
        RepairSchedulesGenerated +
        KytReportsGenerated +
        KytTechniciansGenerated +
        RepairLogsGenerated;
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

    private static readonly (string BaseName, bool MultiLine)[] AdditionalMachineBlueprints =
    [
        ("Vertical Milling", false),
        ("Surface Grinder", false),
        ("Induction Heater", false),
        ("Pneumatic Assembly Rig", false),
        ("Centrifugal Test Bench", false),
        ("Industrial Air Compressor", true),
        ("Automated Conveyor", true),
        ("Ultrasonic Welder", false),
        ("Hydraulic Broaching Press", false),
        ("Dynamic Balancing Unit", false),
        ("CNC Boring Center", false),
        ("Industrial Chiller Unit", true),
        ("Precision Honing Machine", false),
        ("Leak Test Station", false)
    ];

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

        var targetDepartmentName = options.TargetDepartmentName ?? "-";
        var targetDepartmentId = 0;
        var linesUsed = 0;
        var machinesUsed = 0;
        var damageReportsCount = 0;
        var repairSchedulesCount = 0;
        var kytReportsCount = 0;
        var kytTechniciansCount = 0;
        var repairLogsCount = 0;
        IReadOnlyDictionary<string, int> reportsPerMachine = new Dictionary<string, int>();

        try
        {
            await using var context = CreateSilentDbContext();

            logger.LogInformation(
                "Memulai Dummy Data Generator (1 Departemen) pada environment {Environment} (Marker: {Marker}, Target DamageReports: {Count})...",
                environment.EnvironmentName,
                options.DummyMarker,
                options.DamageReportCount);

            // 1. Resolusi 1 departemen target dan pastikan aset lini/mesin/teknisi cukup
            var targetDepartment = await ResolveTargetDepartmentAsync(context, options, cancellationToken);
            targetDepartmentId = targetDepartment.Id;
            targetDepartmentName = targetDepartment.Name;

            if (options.AutoProvisionDepartmentAssets)
            {
                await EnsureDepartmentAssetsAsync(context, targetDepartment, options, cancellationToken);
            }

            // 2. Muat snapshot referensi khusus untuk 1 departemen target
            var referenceData = await LoadSingleDepartmentReferenceDataAsync(context, targetDepartment, cancellationToken);
            linesUsed = referenceData.MachinePlacements.Select(p => p.LineId).Distinct().Count();
            machinesUsed = referenceData.MachinePlacements.Select(p => p.MachineId).Distinct().Count();

            context.ChangeTracker.AutoDetectChangesEnabled = false;

            // 3. Damage Reports (Parent)
            var damageReports = await damageReportGenerator.GenerateAsync(
                context,
                options,
                referenceData.MachinePlacements,
                referenceData.LeaderProductionByLine,
                referenceData.LeaderProductionInDept,
                referenceData.FallbackUserIds,
                random,
                cancellationToken);
            damageReportsCount = damageReports.Count;

            // 4. Repair Schedules (Child dari Damage Reports yang disetujui)
            var repairSchedules = await repairScheduleGenerator.GenerateAsync(
                context,
                options,
                damageReports,
                referenceData.ManagerProductionInDept,
                referenceData.FallbackUserIds,
                random,
                cancellationToken);
            repairSchedulesCount = repairSchedules.Count;

            // 5. KYT Reports + KYTReportTechnicians (Child dari Repair Schedules yang disetujui)
            var kytResult = await kytReportGenerator.GenerateAsync(
                context,
                options,
                repairSchedules,
                referenceData.LeaderMaintenanceInDept,
                referenceData.ManagerMaintenanceInDept,
                referenceData.TechniciansInDept,
                referenceData.FallbackUserIds,
                random,
                cancellationToken);
            kytReportsCount = kytResult.TotalKytReportsInserted;
            kytTechniciansCount = kytResult.TotalKytTechniciansInserted;

            // 6. Repair Logs (Child dari KYT Reports yang disetujui)
            repairLogsCount = await repairLogGenerator.GenerateAsync(
                context,
                options,
                kytResult.ApprovedKyts,
                random,
                cancellationToken);

            // 7. Sinkronisasi Machines.Status dengan kondisi laporan terbaru tiap mesin
            if (options.SyncMachineStatuses && damageReports.Count > 0)
            {
                await SyncMachineStatusesAsync(context, damageReports, cancellationToken);
            }

            var machineNameById = referenceData.MachinePlacements
                .GroupBy(p => p.MachineId)
                .ToDictionary(g => g.Key, g => g.First().MachineName);

            reportsPerMachine = damageReports
                .GroupBy(r => r.MachineId)
                .OrderByDescending(g => g.Count())
                .ToDictionary(
                    g => machineNameById.GetValueOrDefault(g.Key, $"Machine #{g.Key}"),
                    g => g.Count());

            stopwatch.Stop();

            var successReport = new TestDataGenerationReport(
                TargetDepartmentName: targetDepartmentName,
                TargetDepartmentId: targetDepartmentId,
                LinesUsed: linesUsed,
                MachinesUsed: machinesUsed,
                DamageReportsGenerated: damageReportsCount,
                RepairSchedulesGenerated: repairSchedulesCount,
                KytReportsGenerated: kytReportsCount,
                KytTechniciansGenerated: kytTechniciansCount,
                RepairLogsGenerated: repairLogsCount,
                ReportsPerMachine: reportsPerMachine,
                Elapsed: stopwatch.Elapsed,
                IsSuccess: true);

            PrintConsoleReport(successReport);
            return successReport;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            var failedReport = new TestDataGenerationReport(
                TargetDepartmentName: targetDepartmentName,
                TargetDepartmentId: targetDepartmentId,
                LinesUsed: linesUsed,
                MachinesUsed: machinesUsed,
                DamageReportsGenerated: damageReportsCount,
                RepairSchedulesGenerated: repairSchedulesCount,
                KytReportsGenerated: kytReportsCount,
                KytTechniciansGenerated: kytTechniciansCount,
                RepairLogsGenerated: repairLogsCount,
                ReportsPerMachine: reportsPerMachine,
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
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString)
            .UseLoggerFactory(NullLoggerFactory.Instance);

        return new AppDbContext(optionsBuilder.Options);
    }

    private static async Task<Department> ResolveTargetDepartmentAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        CancellationToken cancellationToken)
    {
        Department? department = null;

        if (options.TargetDepartmentId.HasValue)
        {
            department = await context.Departments
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == options.TargetDepartmentId.Value, cancellationToken);

            if (department is null)
            {
                throw new InvalidOperationException(
                    $"Departemen target dengan ID {options.TargetDepartmentId.Value} tidak ditemukan.");
            }

            return department;
        }

        if (!string.IsNullOrWhiteSpace(options.TargetDepartmentName))
        {
            var requestedName = options.TargetDepartmentName.Trim();
            department = await context.Departments
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Name == requestedName, cancellationToken);
        }

        department ??= await context.Departments
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (department is null)
        {
            throw new InvalidOperationException(
                "Belum ada data Departemen di database. Pastikan DbSeeder telah berjalan terlebih dahulu.");
        }

        return department;
    }

    private static async Task EnsureDepartmentAssetsAsync(
        AppDbContext context,
        Department department,
        TestDataGeneratorOptions options,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var shortDeptName = ExtractDepartmentShortName(department.Name);

        // 1. Pastikan jumlah lini di departemen target memadai
        var lines = await context.Lines
            .Where(l => l.DepartmentId == department.Id)
            .OrderBy(l => l.Id)
            .ToListAsync(cancellationToken);

        var lineCounter = lines.Count + 1;
        while (lines.Count < options.MinimumLinesInDepartment)
        {
            var candidateLineName = $"Lini {shortDeptName} {lineCounter}";
            lineCounter++;

            if (lines.Any(l => string.Equals(l.Name, candidateLineName, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var newLine = new Line
            {
                DepartmentId = department.Id,
                Name = DummyScenarioCatalog.Truncate(candidateLineName, 100),
                CreatedAt = nowUtc,
                UpdatedAt = nowUtc
            };

            context.Lines.Add(newLine);
            await context.SaveChangesAsync(cancellationToken);
            lines.Add(newLine);
        }

        // 2. Pastikan jumlah mesin di departemen target memadai dan bervariasi
        var existingDepartmentMachineCount = await context.MachineLines
            .Where(ml => ml.Line.DepartmentId == department.Id)
            .Select(ml => ml.MachineId)
            .Distinct()
            .CountAsync(cancellationToken);

        if (existingDepartmentMachineCount < options.MinimumMachinesInDepartment)
        {
            var existingMachineNames = new HashSet<string>(
                await context.Machines.Select(m => m.Name).ToListAsync(cancellationToken),
                StringComparer.OrdinalIgnoreCase);

            var needed = options.MinimumMachinesInDepartment - existingDepartmentMachineCount;
            var created = 0;
            var blueprintIndex = 0;

            while (created < needed)
            {
                var (baseName, isMultiLine) = AdditionalMachineBlueprints[blueprintIndex % AdditionalMachineBlueprints.Length];
                var suffixNumber = (blueprintIndex / AdditionalMachineBlueprints.Length) + 1;
                var codeLetter = (char)('E' + (blueprintIndex % 22));
                var machineName = DummyScenarioCatalog.Truncate(
                    $"{baseName} {shortDeptName} {codeLetter}{suffixNumber}",
                    100);

                blueprintIndex++;

                if (!existingMachineNames.Add(machineName))
                {
                    continue;
                }

                var primaryLine = lines[created % lines.Count];
                List<int> assignedLineIds = [primaryLine.Id];

                if (isMultiLine && lines.Count > 1)
                {
                    var secondaryLine = lines[(created + 1) % lines.Count];
                    if (secondaryLine.Id != primaryLine.Id)
                    {
                        assignedLineIds.Add(secondaryLine.Id);
                    }
                }

                var newMachine = new Machine
                {
                    Name = machineName,
                    Status = MachineStatuses.Operasional,
                    CreatedAt = nowUtc,
                    UpdatedAt = nowUtc,
                    MachineLines = assignedLineIds.Select(lineId => new MachineLine { LineId = lineId }).ToList()
                };

                context.Machines.Add(newMachine);
                created++;
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        // 3. Pastikan jumlah teknisi di departemen target memadai untuk variasi tim KYT
        var existingTechnicians = await context.Users
            .Where(u => u.Role == UserRoles.Technician && u.DepartmentId == department.Id)
            .Select(u => u.Name)
            .ToListAsync(cancellationToken);

        if (existingTechnicians.Count < options.MinimumTechniciansInDepartment)
        {
            var existingNames = new HashSet<string>(existingTechnicians, StringComparer.OrdinalIgnoreCase);
            var techNumber = existingTechnicians.Count + 1;
            var needed = options.MinimumTechniciansInDepartment - existingTechnicians.Count;
            var created = 0;

            while (created < needed)
            {
                var techName = DummyScenarioCatalog.Truncate($"Teknisi {shortDeptName} {techNumber}", 100);
                techNumber++;

                if (!existingNames.Add(techName))
                {
                    continue;
                }

                context.Users.Add(new User
                {
                    Name = techName,
                    UserName = null,
                    PasswordHash = null,
                    AvatarUrl = null,
                    Phone = null,
                    Role = UserRoles.Technician,
                    IsVerified = true,
                    DepartmentId = department.Id,
                    LineId = null,
                    CreatedAt = nowUtc,
                    UpdatedAt = nowUtc
                });
                created++;
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        context.ChangeTracker.Clear();
    }

    private static async Task<ReferenceDataSnapshot> LoadSingleDepartmentReferenceDataAsync(
        AppDbContext context,
        Department targetDepartment,
        CancellationToken cancellationToken)
    {
        var rawPlacements = await context.MachineLines
            .AsNoTracking()
            .Where(ml => ml.Line.DepartmentId == targetDepartment.Id)
            .Select(ml => new
            {
                ml.MachineId,
                MachineName = ml.Machine.Name,
                ml.Line.DepartmentId,
                ml.LineId,
                LineName = ml.Line.Name
            })
            .ToListAsync(cancellationToken);

        if (rawPlacements.Count == 0)
        {
            throw new InvalidOperationException(
                $"Tidak ada mesin yang terhubung ke lini pada departemen '{targetDepartment.Name}' (ID: {targetDepartment.Id}).");
        }

        var placements = rawPlacements.Select(p =>
        {
            var (weight, preferredCategories) = DummyScenarioCatalog.InferMachineProfile(p.MachineName);
            return new MachinePlacementRef(
                MachineId: p.MachineId,
                MachineName: p.MachineName,
                DepartmentId: p.DepartmentId,
                LineId: p.LineId,
                LineName: p.LineName,
                BreakdownWeight: weight,
                PreferredCategories: preferredCategories);
        }).ToList();

        var deptUsers = await context.Users
            .AsNoTracking()
            .Where(u => u.IsVerified && u.DepartmentId == targetDepartment.Id)
            .Select(u => new
            {
                u.Id,
                u.Role,
                u.LineId
            })
            .ToListAsync(cancellationToken);

        var fallbackUserIds = deptUsers
            .Where(u => !string.Equals(u.Role, UserRoles.Technician, StringComparison.Ordinal))
            .Select(u => u.Id)
            .ToList();

        if (fallbackUserIds.Count == 0)
        {
            fallbackUserIds = await context.Users
                .AsNoTracking()
                .Where(u => u.IsVerified && u.Role != UserRoles.Technician)
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);
        }

        if (fallbackUserIds.Count == 0)
        {
            throw new InvalidOperationException(
                "Master data User terverifikasi belum tersedia. Pastikan DbSeeder telah berjalan terlebih dahulu.");
        }

        var leaderProductionByLine = deptUsers
            .Where(u => u.LineId.HasValue && string.Equals(u.Role, UserRoles.LeaderProduction, StringComparison.Ordinal))
            .GroupBy(u => u.LineId!.Value)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<int>)g.Select(u => u.Id).ToList());

        return new ReferenceDataSnapshot(
            MachinePlacements: placements,
            LeaderProductionByLine: leaderProductionByLine,
            LeaderProductionInDept: FilterRole(deptUsers, UserRoles.LeaderProduction),
            ManagerProductionInDept: FilterRole(deptUsers, UserRoles.ManagerProduction),
            LeaderMaintenanceInDept: FilterRole(deptUsers, UserRoles.LeaderMaintenance),
            ManagerMaintenanceInDept: FilterRole(deptUsers, UserRoles.ManagerMaintenance),
            TechniciansInDept: FilterRole(deptUsers, UserRoles.Technician),
            FallbackUserIds: fallbackUserIds);

        static IReadOnlyList<int> FilterRole(IEnumerable<dynamic> users, string role)
            => users
                .Where(u => string.Equals((string)u.Role, role, StringComparison.Ordinal))
                .Select(u => (int)u.Id)
                .ToList();
    }

    private static async Task SyncMachineStatusesAsync(
        AppDbContext context,
        IReadOnlyList<GeneratedDamageReportRef> damageReports,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var latestByMachine = damageReports
            .GroupBy(r => r.MachineId)
            .Select(g => g.OrderByDescending(r => r.ReportedAt).First())
            .ToList();

        foreach (var latest in latestByMachine)
        {
            var status = DummyScenarioCatalog.MapLifecycleToMachineStatus(latest.Lifecycle);
            await context.Machines
                .Where(m => m.Id == latest.MachineId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(m => m.Status, status)
                        .SetProperty(m => m.UpdatedAt, nowUtc),
                    cancellationToken);
        }
    }

    private static string ExtractDepartmentShortName(string departmentName)
    {
        const string prefix = "Departemen ";
        return departmentName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? departmentName[prefix.Length..].Trim()
            : departmentName.Trim();
    }

    private static void PrintConsoleReport(TestDataGenerationReport report)
    {
        var culture = CultureInfo.InvariantCulture;

        Console.WriteLine();
        Console.WriteLine("====================================================");
        Console.WriteLine("           DUMMY DATA GENERATOR REPORT");
        Console.WriteLine("====================================================");
        Console.WriteLine($"Department         : {report.TargetDepartmentName} (ID: {report.TargetDepartmentId})");
        Console.WriteLine($"Lines / Machines   : {report.LinesUsed} lines / {report.MachinesUsed} machines");
        Console.WriteLine();
        Console.WriteLine($"Damage Reports     : {report.DamageReportsGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"Repair Schedules   : {report.RepairSchedulesGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"KYT Reports        : {report.KytReportsGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"KYT Technicians    : {report.KytTechniciansGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"Repair Logs        : {report.RepairLogsGenerated.ToString("N0", culture),6} records");
        Console.WriteLine();

        if (report.ReportsPerMachine.Count > 0)
        {
            Console.WriteLine("Distribusi Damage Report per Mesin:");
            foreach (var (machineName, count) in report.ReportsPerMachine)
            {
                Console.WriteLine($"  - {machineName,-38} : {count,4} laporan");
            }
            Console.WriteLine();
        }

        Console.WriteLine("----------------------------------------------------");
        Console.WriteLine($"Total Generated    : {report.TotalGenerated.ToString("N0", culture),6} records");
        Console.WriteLine($"Execution Time     : {report.Elapsed.TotalSeconds.ToString("0.00", culture)} seconds");
        Console.WriteLine($"Status             : {(report.IsSuccess ? "SUCCESS" : "FAILED")}");

        if (!report.IsSuccess && !string.IsNullOrWhiteSpace(report.ErrorMessage))
        {
            Console.WriteLine($"Error Details      : {report.ErrorMessage}");
        }

        Console.WriteLine("====================================================");
        Console.WriteLine();
    }

    private sealed record ReferenceDataSnapshot(
        IReadOnlyList<MachinePlacementRef> MachinePlacements,
        IReadOnlyDictionary<int, IReadOnlyList<int>> LeaderProductionByLine,
        IReadOnlyList<int> LeaderProductionInDept,
        IReadOnlyList<int> ManagerProductionInDept,
        IReadOnlyList<int> LeaderMaintenanceInDept,
        IReadOnlyList<int> ManagerMaintenanceInDept,
        IReadOnlyList<int> TechniciansInDept,
        IReadOnlyList<int> FallbackUserIds);
}
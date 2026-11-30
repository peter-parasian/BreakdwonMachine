using BreakdwonMachine.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Data;

public static class DbSeeder
{
    private const int WibOffsetHours = 7;

    public static async Task SeedAsync(
        AppDbContext context,
        IPasswordHasher<User> passwordHasher,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var deptPompa = await EnsureDepartmentAsync(context, "Departemen Pompa", now, cancellationToken);
        var deptKipas = await EnsureDepartmentAsync(context, "Departemen Kipas", now, cancellationToken);

        var linePompa1 = await EnsureLineAsync(context, deptPompa.Id, "Lini Pompa 1", now, cancellationToken);
        var linePompa2 = await EnsureLineAsync(context, deptPompa.Id, "Lini Pompa 2", now, cancellationToken);
        var lineKipas1 = await EnsureLineAsync(context, deptKipas.Id, "Lini Kipas 1", now, cancellationToken);
        var lineKipas2 = await EnsureLineAsync(context, deptKipas.Id, "Lini Kipas 2", now, cancellationToken);

        var machinePompaA1 = await EnsureMachineAsync(context, "Hydraulic Press Pompa A1", MachineStatuses.Operasional, [linePompa1.Id], now, cancellationToken);
        var machinePompaB1 = await EnsureMachineAsync(context, "CNC Lathe Pompa B1", MachineStatuses.Operasional, [linePompa2.Id], now, cancellationToken);
        var machineKipasK1 = await EnsureMachineAsync(context, "Dynamic Balancing Kipas K1", MachineStatuses.Operasional, [lineKipas1.Id], now, cancellationToken);
        var machineKipasK2 = await EnsureMachineAsync(context, "Industrial Chiller Kipas K2", MachineStatuses.Operasional, [lineKipas2.Id], now, cancellationToken);
        var machinePompaC1 = await EnsureMachineAsync(context, "Injection Molding Pompa C1", MachineStatuses.Rusak, [linePompa1.Id], now, cancellationToken);
        var machinePompaD1 = await EnsureMachineAsync(context, "Spot Welder Pompa D1", MachineStatuses.Pending, [linePompa2.Id], now, cancellationToken);
        var machineKipasK3 = await EnsureMachineAsync(context, "Laser Cutter Kipas K3", MachineStatuses.Pemeriksaan, [lineKipas1.Id], now, cancellationToken);
        var machineKipasK4 = await EnsureMachineAsync(context, "Conveyor Assembly Kipas K4", MachineStatuses.Perbaikan, [lineKipas2.Id, lineKipas1.Id], now, cancellationToken);

        if (!await context.Users.AnyAsync(cancellationToken))
        {
            var users = new List<User>
            {
                CreateUser(passwordHasher, "Super Administrator", "superadmin", "081200000001", UserRoles.SuperAdmin, true, null, null, now),
                CreateUser(passwordHasher, "Administrator Sistem", "admin", "081200000002", UserRoles.Admin, true, null, null, now),
                CreateUser(passwordHasher, "Andi Leader Produksi Pompa", "lp.pompa", "081200000011", UserRoles.LeaderProduction, true, deptPompa.Id, linePompa1.Id, now),
                CreateUser(passwordHasher, "Budi Manager Produksi Pompa", "mp.pompa", "081200000012", UserRoles.ManagerProduction, true, deptPompa.Id, null, now),
                CreateUser(passwordHasher, "Citra Leader Maintenance Pompa", "lm.pompa", "081200000013", UserRoles.LeaderMaintenance, true, deptPompa.Id, null, now),
                CreateUser(passwordHasher, "Dedi Manager Maintenance Pompa", "mm.pompa", "081200000014", UserRoles.ManagerMaintenance, true, deptPompa.Id, null, now),
                CreateUser(passwordHasher, "Eka Leader Produksi Kipas", "lp.kipas", "081200000021", UserRoles.LeaderProduction, true, deptKipas.Id, lineKipas1.Id, now),
                CreateUser(passwordHasher, "Fajar Manager Maintenance Kipas", "mm.kipas", "081200000022", UserRoles.ManagerMaintenance, true, deptKipas.Id, null, now),
                CreateUser(passwordHasher, "Gita Manager Produksi Kipas", "mp.kipas", "081200000023", UserRoles.ManagerProduction, true, deptKipas.Id, null, now),
                CreateUser(passwordHasher, "Hadi Leader Maintenance Kipas", "lm.kipas", "081200000024", UserRoles.LeaderMaintenance, true, deptKipas.Id, null, now)
            };

            context.Users.AddRange(users);
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.Users.AnyAsync(u => u.Role == UserRoles.Technician, cancellationToken))
        {
            var technicians = new List<User>
            {
                CreateTechnician("Teknisi Pompa 1", deptPompa.Id, now),
                CreateTechnician("Teknisi Pompa 2", deptPompa.Id, now),
                CreateTechnician("Teknisi Kipas 1", deptKipas.Id, now),
                CreateTechnician("Teknisi Kipas 2", deptKipas.Id, now)
            };

            context.Users.AddRange(technicians);
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.DamageReports.AnyAsync(cancellationToken))
        {
            await SeedDashboardWorkflowDataAsync(
                context,
                now,
                deptPompa,
                deptKipas,
                linePompa1,
                linePompa2,
                lineKipas1,
                lineKipas2,
                machinePompaA1,
                machinePompaB1,
                machineKipasK1,
                machineKipasK2,
                machinePompaC1,
                machinePompaD1,
                machineKipasK3,
                machineKipasK4,
                cancellationToken);
        }
    }

    private static async Task SeedDashboardWorkflowDataAsync(
        AppDbContext context,
        DateTime nowUtc,
        Department deptPompa,
        Department deptKipas,
        Line linePompa1,
        Line linePompa2,
        Line lineKipas1,
        Line lineKipas2,
        Machine machinePompaA1,
        Machine machinePompaB1,
        Machine machineKipasK1,
        Machine machineKipasK2,
        Machine machinePompaC1,
        Machine machinePompaD1,
        Machine machineKipasK3,
        Machine machineKipasK4,
        CancellationToken cancellationToken)
    {
        var usersByUsername = await context.Users
            .Where(u => u.UserName != null)
            .ToDictionaryAsync(u => u.UserName!, u => u.Id, cancellationToken);

        var pompaTechnicianIds = await context.Users
            .Where(u => u.Role == UserRoles.Technician && u.DepartmentId == deptPompa.Id)
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        var kipasTechnicianIds = await context.Users
            .Where(u => u.Role == UserRoles.Technician && u.DepartmentId == deptKipas.Id)
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        var lpPompaId = usersByUsername["lp.pompa"];
        var mpPompaId = usersByUsername["mp.pompa"];
        var lmPompaId = usersByUsername["lm.pompa"];
        var mmPompaId = usersByUsername["mm.pompa"];
        var lpKipasId = usersByUsername["lp.kipas"];
        var mpKipasId = usersByUsername["mp.kipas"];
        var lmKipasId = usersByUsername["lm.kipas"];
        var mmKipasId = usersByUsername["mm.kipas"];

        var offset = TimeSpan.FromHours(WibOffsetHours);
        var nowWib = new DateTimeOffset(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc)).ToOffset(offset);
        var todayWibMidnightUtc = new DateTimeOffset(nowWib.Year, nowWib.Month, nowWib.Day, 0, 0, 0, offset).UtcDateTime;

        var reports = new List<DamageReport>();

        var todayEarlyUtc = todayWibMidnightUtc.AddMinutes(30) <= nowUtc
            ? todayWibMidnightUtc.AddMinutes(30)
            : todayWibMidnightUtc.AddMinutes(1);
        reports.Add(BuildCompletedCycle(
            machinePompaA1.Id, deptPompa.Id, linePompa1.Id, lpPompaId, mpPompaId, lmPompaId, mmPompaId,
            pompaTechnicianIds,
            reportedAtUtc: todayEarlyUtc.AddMinutes(-20) >= todayWibMidnightUtc ? todayEarlyUtc.AddMinutes(-20) : todayEarlyUtc,
            waitBeforeKytApprovalMinutes: 5,
            technicianWorkMinutes: 10,
            description: "Sensor tekanan oli utama fluktuatif saat start shift pagi."));

        var rejectedTimeUtc = todayWibMidnightUtc.AddMinutes(45) <= nowUtc
            ? todayWibMidnightUtc.AddMinutes(45)
            : todayEarlyUtc;
        reports.Add(new DamageReport
        {
            MachineId = machinePompaB1.Id,
            DepartmentId = deptPompa.Id,
            LineId = linePompa2.Id,
            ReportedById = lpPompaId,
            ReportedAt = rejectedTimeUtc,
            Status = false,
            Description = "Alarm indikator palsu akibat tombol emergency tersenggol."
        });

        var yesterdayLateWibUtc = todayWibMidnightUtc.AddMinutes(-30);
        reports.Add(BuildCompletedCycle(
            machinePompaB1.Id, deptPompa.Id, linePompa2.Id, lpPompaId, mpPompaId, lmPompaId, mmPompaId,
            pompaTechnicianIds,
            reportedAtUtc: yesterdayLateWibUtc.AddHours(-3),
            waitBeforeKytApprovalMinutes: 90,
            technicianWorkMinutes: 90,
            description: "Chuck spindel selip pada putaran tinggi."));

        reports.Add(BuildCompletedCycle(
            machinePompaA1.Id, deptPompa.Id, linePompa1.Id, lpPompaId, mpPompaId, lmPompaId, mmPompaId,
            pompaTechnicianIds,
            reportedAtUtc: todayWibMidnightUtc.AddDays(-3).AddHours(9),
            waitBeforeKytApprovalMinutes: 120,
            technicianWorkMinutes: 180,
            description: "Kebocoran seal silinder hidrolik bawah."));

        reports.Add(BuildCompletedCycle(
            machineKipasK1.Id, deptKipas.Id, lineKipas1.Id, lpKipasId, mpKipasId, lmKipasId, mmKipasId,
            kipasTechnicianIds,
            reportedAtUtc: todayWibMidnightUtc.AddDays(-5).AddHours(14),
            waitBeforeKytApprovalMinutes: 60,
            technicianWorkMinutes: 150,
            description: "Vibrasi berlebih pada bearing motor utama."));

        reports.Add(BuildCompletedCycle(
            machinePompaA1.Id, deptPompa.Id, linePompa1.Id, lpPompaId, mpPompaId, lmPompaId, mmPompaId,
            pompaTechnicianIds,
            reportedAtUtc: todayWibMidnightUtc.AddDays(-12).AddHours(8),
            waitBeforeKytApprovalMinutes: 180,
            technicianWorkMinutes: 240,
            description: "Katup solenoid distribusi macet."));

        reports.Add(BuildCompletedCycle(
            machineKipasK2.Id, deptKipas.Id, lineKipas2.Id, lpKipasId, mpKipasId, lmKipasId, mmKipasId,
            kipasTechnicianIds,
            reportedAtUtc: todayWibMidnightUtc.AddDays(-18).AddHours(10),
            waitBeforeKytApprovalMinutes: 90,
            technicianWorkMinutes: 210,
            description: "Suhu evaporator melewati ambang batas."));

        reports.Add(BuildCompletedCycle(
            machinePompaB1.Id, deptPompa.Id, linePompa2.Id, lpPompaId, mpPompaId, lmPompaId, mmPompaId,
            pompaTechnicianIds,
            reportedAtUtc: todayWibMidnightUtc.AddDays(-24).AddHours(11),
            waitBeforeKytApprovalMinutes: 150,
            technicianWorkMinutes: 300,
            description: "Encoder sumbu X kehilangan referensi posisi."));

        int[] historicalDayOffsets = [-45, -62, -78, -155, -172, -210, -245, -280, -320];
        for (var i = 0; i < historicalDayOffsets.Length; i++)
        {
            var isPompa = i % 2 == 0;
            var machineId = isPompa
                ? (i % 4 == 0 ? machinePompaA1.Id : machinePompaB1.Id)
                : (i % 4 == 1 ? machineKipasK1.Id : machineKipasK2.Id);
            var deptId = isPompa ? deptPompa.Id : deptKipas.Id;
            var lineId = isPompa
                ? (i % 4 == 0 ? linePompa1.Id : linePompa2.Id)
                : (i % 4 == 1 ? lineKipas1.Id : lineKipas2.Id);
            var reporterId = isPompa ? lpPompaId : lpKipasId;
            var schedulerId = isPompa ? mpPompaId : mpKipasId;
            var kytCreatorId = isPompa ? lmPompaId : lmKipasId;
            var reviewerId = isPompa ? mmPompaId : mmKipasId;
            var techIds = isPompa ? pompaTechnicianIds : kipasTechnicianIds;

            reports.Add(BuildCompletedCycle(
                machineId, deptId, lineId, reporterId, schedulerId, kytCreatorId, reviewerId,
                techIds,
                reportedAtUtc: todayWibMidnightUtc.AddDays(historicalDayOffsets[i]).AddHours(10),
                waitBeforeKytApprovalMinutes: 60 + (i * 30),
                technicianWorkMinutes: 120 + (i * 45),
                description: $"Kerusakan berkala komponen mekanik seri #{i + 1}."));
        }

        reports.Add(new DamageReport
        {
            MachineId = machinePompaC1.Id,
            DepartmentId = deptPompa.Id,
            LineId = linePompa1.Id,
            ReportedById = lpPompaId,
            ReportedAt = todayEarlyUtc,
            Status = null,
            Description = "Heater barrel zona 2 tidak mencapai suhu kerja."
        });

        var pendingScheduleTime = todayWibMidnightUtc.AddDays(-1).AddHours(13);
        reports.Add(new DamageReport
        {
            MachineId = machinePompaD1.Id,
            DepartmentId = deptPompa.Id,
            LineId = linePompa2.Id,
            ReportedById = lpPompaId,
            ReportedAt = pendingScheduleTime,
            Status = true,
            Description = "Elektroda las titik aus tidak merata.",
            RepairSchedules =
            [
                new RepairSchedule
                {
                    CreatedById = mpPompaId,
                    CreatedAt = pendingScheduleTime.AddMinutes(15),
                    ScheduleDate = pendingScheduleTime.AddHours(4),
                    ApprovalStatus = null,
                    Description = "Jadwal penggantian elektroda dan kalibrasi arus."
                }
            ]
        });

        var inspectionTime = todayWibMidnightUtc.AddDays(-2).AddHours(10);
        reports.Add(new DamageReport
        {
            MachineId = machineKipasK3.Id,
            DepartmentId = deptKipas.Id,
            LineId = lineKipas1.Id,
            ReportedById = lpKipasId,
            ReportedAt = inspectionTime,
            Status = true,
            Description = "Lensa fokus resonator mengalami kontaminasi.",
            RepairSchedules =
            [
                new RepairSchedule
                {
                    CreatedById = mpKipasId,
                    CreatedAt = inspectionTime.AddMinutes(15),
                    ScheduleDate = inspectionTime.AddHours(2),
                    ApprovalStatus = true,
                    Description = "Pembersihan optik dan penyelarasan sinar laser.",
                    KYTReports =
                    [
                        BuildKytReport(lmKipasId, null, null, inspectionTime.AddHours(3), kipasTechnicianIds)
                    ]
                }
            ]
        });

        var activeRepairTime = todayWibMidnightUtc.AddDays(-1).AddHours(8);
        var activeKytApprovedTime = activeRepairTime.AddHours(2);
        reports.Add(new DamageReport
        {
            MachineId = machineKipasK4.Id,
            DepartmentId = deptKipas.Id,
            LineId = lineKipas2.Id,
            ReportedById = lpKipasId,
            ReportedAt = activeRepairTime,
            Status = true,
            Description = "Rantai konveyor utama putus pada sambungan penggerak.",
            RepairSchedules =
            [
                new RepairSchedule
                {
                    CreatedById = mpKipasId,
                    CreatedAt = activeRepairTime.AddMinutes(15),
                    ScheduleDate = activeRepairTime.AddHours(1),
                    ApprovalStatus = true,
                    Description = "Penggantian rantai konveyor dan tensioner.",
                    KYTReports =
                    [
                        BuildKytReport(lmKipasId, mmKipasId, true, activeKytApprovedTime, kipasTechnicianIds)
                    ]
                }
            ],
            RepairLogs =
            [
                new RepairLog
                {
                    KytApprovalTime = activeKytApprovedTime,
                    RepairCompletionTime = null,
                    ApprovalStatus = true
                }
            ]
        });

        machinePompaC1.Status = MachineStatuses.Rusak;
        machinePompaD1.Status = MachineStatuses.Pending;
        machineKipasK3.Status = MachineStatuses.Pemeriksaan;
        machineKipasK4.Status = MachineStatuses.Perbaikan;

        context.DamageReports.AddRange(reports);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static DamageReport BuildCompletedCycle(
        int machineId,
        int departmentId,
        int lineId,
        int reportedById,
        int schedulerId,
        int kytCreatorId,
        int kytReviewerId,
        IReadOnlyCollection<int> technicianIds,
        DateTime reportedAtUtc,
        int waitBeforeKytApprovalMinutes,
        int technicianWorkMinutes,
        string description)
    {
        var kytApprovalTime = reportedAtUtc.AddMinutes(waitBeforeKytApprovalMinutes);
        var repairCompletionTime = kytApprovalTime.AddMinutes(technicianWorkMinutes);

        return new DamageReport
        {
            MachineId = machineId,
            DepartmentId = departmentId,
            LineId = lineId,
            ReportedById = reportedById,
            ReportedAt = reportedAtUtc,
            Status = true,
            Description = description,
            RepairSchedules =
            [
                new RepairSchedule
                {
                    CreatedById = schedulerId,
                    CreatedAt = reportedAtUtc.AddMinutes(5),
                    ScheduleDate = reportedAtUtc.AddMinutes(15),
                    ApprovalStatus = true,
                    Description = $"Jadwal perbaikan: {description}",
                    KYTReports =
                    [
                        BuildKytReport(kytCreatorId, kytReviewerId, true, kytApprovalTime, technicianIds)
                    ]
                }
            ],
            RepairLogs =
            [
                new RepairLog
                {
                    KytApprovalTime = kytApprovalTime,
                    RepairCompletionTime = repairCompletionTime,
                    ApprovalStatus = true
                }
            ]
        };
    }

    private static KYTReport BuildKytReport(
        int createdById,
        int? reviewedById,
        bool? approvalStatus,
        DateTime createdAtUtc,
        IReadOnlyCollection<int> technicianIds)
        => new()
        {
            CreatedById = createdById,
            CreatedAt = createdAtUtc,
            ApprovalStatus = approvalStatus,
            DangerousMode = 2,
            PrepareProcess = "Isolasi sumber daya listrik dan pneumatik (LOTO).",
            PreparePrediction = "Risiko energi tersisa pada aktuator.",
            PrepareControl = "Verifikasi zero-energy state sebelum pembongkaran.",
            MainProcess = "Pembongkaran dan penggantian komponen rusak.",
            MainPrediction = "Risiko terjepit dan paparan pelumas panas.",
            MainControl = "Gunakan sarung tangan tahan panas dan ganjal pengaman.",
            ConfirmProcess = "Uji fungsi tanpa beban dan pemeriksaan kebocoran.",
            ConfirmPrediction = "Risiko komponen longgar saat start awal.",
            ConfirmControl = "Pastikan seluruh pelindung terpasang sebelum energize.",
            Analysis = "Keausan normal akibat siklus operasi tinggi.",
            Description = "Pemeriksaan keselamatan kerja sebelum eksekusi perbaikan.",
            Action = "Penggantian suku cadang dan kalibrasi ulang.",
            ReviewedById = reviewedById,
            KYTReportTechnicians = technicianIds
                .Select(id => new KYTReportTechnician { TechnicianId = id })
                .ToList()
        };

    private static async Task<Department> EnsureDepartmentAsync(
        AppDbContext context,
        string name,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var department = await context.Departments
            .FirstOrDefaultAsync(d => d.Name == name, cancellationToken);

        if (department is not null)
        {
            return department;
        }

        department = new Department
        {
            Name = name,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Departments.Add(department);
        await context.SaveChangesAsync(cancellationToken);
        return department;
    }

    private static async Task<Line> EnsureLineAsync(
        AppDbContext context,
        int departmentId,
        string name,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var line = await context.Lines
            .FirstOrDefaultAsync(l => l.DepartmentId == departmentId && l.Name == name, cancellationToken);

        if (line is not null)
        {
            return line;
        }

        line = new Line
        {
            DepartmentId = departmentId,
            Name = name,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Lines.Add(line);
        await context.SaveChangesAsync(cancellationToken);
        return line;
    }

    private static async Task<Machine> EnsureMachineAsync(
        AppDbContext context,
        string name,
        string status,
        IReadOnlyCollection<int> lineIds,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var machine = await context.Machines
            .FirstOrDefaultAsync(m => m.Name == name, cancellationToken);

        if (machine is not null)
        {
            return machine;
        }

        machine = new Machine
        {
            Name = name,
            Status = status,
            CreatedAt = now,
            UpdatedAt = now,
            MachineLines = lineIds.Select(id => new MachineLine { LineId = id }).ToList()
        };

        context.Machines.Add(machine);
        await context.SaveChangesAsync(cancellationToken);
        return machine;
    }

    private static User CreateUser(
        IPasswordHasher<User> passwordHasher,
        string name,
        string userName,
        string phone,
        string role,
        bool isVerified,
        int? departmentId,
        int? lineId,
        DateTime now)
    {
        var user = new User
        {
            Name = name,
            UserName = userName,
            Phone = phone,
            Role = role,
            IsVerified = isVerified,
            DepartmentId = departmentId,
            LineId = lineId,
            CreatedAt = now,
            UpdatedAt = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, "Password123!");
        return user;
    }

    private static User CreateTechnician(string name, int departmentId, DateTime now)
        => new()
        {
            Name = name,
            UserName = null,
            PasswordHash = null,
            AvatarUrl = null,
            Phone = null,
            Role = UserRoles.Technician,
            IsVerified = true,
            DepartmentId = departmentId,
            LineId = null,
            CreatedAt = now,
            UpdatedAt = now
        };
}
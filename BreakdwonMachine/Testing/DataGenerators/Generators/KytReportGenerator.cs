using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Testing.DataGenerators.Generators;

public sealed class KytReportGenerator
{
    private const int MaxRowsPerSqlCommand = 100; // 18 parameter/baris -> 1.800 parameter (< batas 2.100 SQL Server)

    public async Task<int> GenerateAsync(
        AppDbContext context,
        TestDataGeneratorOptions options,
        IReadOnlyList<GeneratedRepairScheduleRef> schedules,
        IReadOnlyDictionary<int, IReadOnlyList<int>> creatorsByDepartment,
        IReadOnlyDictionary<int, IReadOnlyList<int>> reviewersByDepartment,
        IReadOnlyDictionary<int, IReadOnlyList<int>> techniciansByDepartment,
        IReadOnlyList<int> fallbackUserIds,
        Random random,
        CancellationToken cancellationToken = default)
    {
        if (options.KytReportCount <= 0)
        {
            return 0;
        }

        if (schedules.Count == 0)
        {
            throw new InvalidOperationException("Tidak ada data RepairSchedule dummy yang tersedia untuk membuat KYTReport.");
        }

        var approvedSchedules = schedules.Where(s => s.ApprovalStatus == true).ToList();
        var candidateSchedules = approvedSchedules.Count > 0 ? approvedSchedules : schedules;
        var departmentMap = candidateSchedules.ToDictionary(s => s.ScheduleId, s => s.DepartmentId);

        var nowUtc = DateTime.UtcNow;
        var effectiveBatchSize = Math.Min(options.BatchSize, MaxRowsPerSqlCommand);
        var totalInserted = 0;

        for (var offset = 0; offset < options.KytReportCount; offset += effectiveBatchSize)
        {
            var currentBatchSize = Math.Min(effectiveBatchSize, options.KytReportCount - offset);
            var batch = new List<KYTReport>(currentBatchSize);

            for (var i = 0; i < currentBatchSize; i++)
            {
                var sequence = offset + i + 1;
                var schedule = (offset + i) < candidateSchedules.Count
                    ? candidateSchedules[offset + i]
                    : candidateSchedules[random.Next(candidateSchedules.Count)];

                var creatorId = PickUserId(creatorsByDepartment, schedule.DepartmentId, fallbackUserIds, random);
                var approvalStatus = PickApprovalStatus(random);
                int? reviewedById = approvalStatus.HasValue
                    ? PickUserId(reviewersByDepartment, schedule.DepartmentId, fallbackUserIds, random)
                    : null;

                var createdAt = ClampToNow(schedule.CreatedAt.AddMinutes(random.Next(10, 180)), nowUtc);

                batch.Add(new KYTReport
                {
                    ScheduleId = schedule.ScheduleId,
                    CreatedById = creatorId,
                    CreatedAt = createdAt,
                    ApprovalStatus = approvalStatus,
                    DangerousMode = random.Next(1, 5),
                    PrepareProcess = "Isolasi sumber energi listrik, hidrolik, dan pneumatik (LOTO).",
                    PreparePrediction = "Potensi energi tersisa pada aktuator dan sirkuit kontrol.",
                    PrepareControl = "Pasang gembok LOTO dan verifikasi zero-energy state.",
                    MainProcess = "Pembongkaran modul rusak dan pemasangan suku cadang pengganti.",
                    MainPrediction = "Risiko terjepit komponen berat atau kontak permukaan panas.",
                    MainControl = "Gunakan APD lengkap, sarung tangan mekanik, dan penahan beban.",
                    ConfirmProcess = "Uji operasi tanpa beban dan inspeksi kebocoran/getaran.",
                    ConfirmPrediction = "Risiko komponen belum terkunci sempurna saat start awal.",
                    ConfirmControl = "Pastikan seluruh cover pengaman terpasang sebelum energizing.",
                    Analysis = "Degradasi komponen akibat beban siklus operasi berkelanjutan.",
                    Description = $"{options.DummyMarker} [KYT-{sequence:D6}] Analisis keselamatan kerja perbaikan mesin.",
                    Action = "Penggantian komponen aus, pelumasan ulang, dan kalibrasi sensor.",
                    ReviewedById = reviewedById
                });
            }

            context.KYTReports.AddRange(batch);
            await context.SaveChangesAsync(cancellationToken);

            // Tambahkan relasi teknisi pelaksana KYT untuk setiap KYTReport yang baru tersimpan
            var technicianLinks = new List<KYTReportTechnician>(batch.Count * 2);
            foreach (var kyt in batch)
            {
                var deptId = departmentMap[kyt.ScheduleId];
                if (!techniciansByDepartment.TryGetValue(deptId, out var deptTechs) || deptTechs.Count == 0)
                {
                    continue;
                }

                var firstTech = deptTechs[random.Next(deptTechs.Count)];
                technicianLinks.Add(new KYTReportTechnician
                {
                    KytId = kyt.KytId,
                    TechnicianId = firstTech
                });

                if (deptTechs.Count > 1 && random.Next(100) < 50)
                {
                    var secondTech = deptTechs.First(id => id != firstTech);
                    technicianLinks.Add(new KYTReportTechnician
                    {
                        KytId = kyt.KytId,
                        TechnicianId = secondTech
                    });
                }
            }

            if (technicianLinks.Count > 0)
            {
                context.KYTReportTechnicians.AddRange(technicianLinks);
                await context.SaveChangesAsync(cancellationToken);
            }

            totalInserted += batch.Count;
            context.ChangeTracker.Clear();
        }

        return totalInserted;
    }

    private static DateTime ClampToNow(DateTime candidate, DateTime nowUtc)
        => candidate > nowUtc ? nowUtc : candidate;

    private static bool? PickApprovalStatus(Random random)
    {
        var roll = random.Next(100);
        return roll switch
        {
            < 85 => true,
            < 95 => null,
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
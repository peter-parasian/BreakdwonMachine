using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Testing.DataGenerators;

public sealed class TestDataGeneratorOptions
{
    public const string SectionName = "DummyDataGenerator";

    public const string DefaultDummyMarker = "[DUMMY_LOAD_TEST]";

    [Required]
    [StringLength(50, MinimumLength = 5)]
    public string DummyMarker { get; set; } = DefaultDummyMarker;

    /// <summary>
    /// Opsional: ID departemen target. Jika diisi, diprioritaskan di atas TargetDepartmentName.
    /// </summary>
    public int? TargetDepartmentId { get; set; }

    /// <summary>
    /// Nama departemen tunggal tujuan generate data dummy.
    /// </summary>
    [StringLength(100)]
    public string? TargetDepartmentName { get; set; } = "Departemen Pompa";

    /// <summary>
    /// Jika true, generator otomatis menambahkan lini, mesin, dan teknisi di departemen target
    /// apabila jumlah saat ini kurang dari batas minimum agar variasi data realistis.
    /// </summary>
    public bool AutoProvisionDepartmentAssets { get; set; } = true;

    [Range(1, 20)]
    public int MinimumLinesInDepartment { get; set; } = 4;

    [Range(2, 50)]
    public int MinimumMachinesInDepartment { get; set; } = 12;

    [Range(1, 30)]
    public int MinimumTechniciansInDepartment { get; set; } = 5;

    /// <summary>
    /// Jika true, status kolom Machines.Status disinkronkan dengan kondisi laporan terbaru tiap mesin.
    /// </summary>
    public bool SyncMachineStatuses { get; set; } = true;

    /// <summary>
    /// Jumlah utama DamageReport yang di-generate. Tabel anak (RepairSchedule, KYTReport,
    /// KYTReportTechnician, RepairLog) diturunkan secara konsisten mengikuti siklus hidup tiap laporan.
    /// </summary>
    [Range(1, 100_000)]
    public int DamageReportCount { get; set; } = 1_000;

    [Range(50, 5_000)]
    public int BatchSize { get; set; } = 250;

    [Range(7, 3650)]
    public int HistoryDays { get; set; } = 365;

    /// <summary>
    /// Opsional: isi angka seed jika ingin menghasilkan pola data acak yang deterministik.
    /// </summary>
    public int? RandomSeed { get; set; }
}
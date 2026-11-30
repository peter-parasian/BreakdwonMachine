using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Testing.DataGenerators;

public sealed class TestDataGeneratorOptions
{
    public const string SectionName = "DummyDataGenerator";

    public const string DefaultDummyMarker = "[DUMMY_LOAD_TEST]";

    [Required]
    [StringLength(50, MinimumLength = 5)]
    public string DummyMarker { get; set; } = DefaultDummyMarker;

    [Range(0, 1_000_000)]
    public int DamageReportCount { get; set; } = 5_000;

    [Range(0, 1_000_000)]
    public int RepairScheduleCount { get; set; } = 5_000;

    [Range(0, 1_000_000)]
    public int KytReportCount { get; set; } = 3_000;

    [Range(0, 1_000_000)]
    public int RepairLogCount { get; set; } = 10_000;

    [Range(50, 5_000)]
    public int BatchSize { get; set; } = 500;

    [Range(1, 3650)]
    public int HistoryDays { get; set; } = 365;

    /// <summary>
    /// Opsional: isi angka seed jika ingin menghasilkan pola data acak yang deterministik.
    /// </summary>
    public int? RandomSeed { get; set; }
}
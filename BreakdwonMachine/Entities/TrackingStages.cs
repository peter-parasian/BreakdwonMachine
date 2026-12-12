namespace BreakdwonMachine.Entities;

public static class TrackingStages
{
    public const string MenungguValidasi = "MenungguValidasi";
    public const string Ditolak = "Ditolak";
    public const string MenungguPenjadwalanUlang = "MenungguPenjadwalanUlang";
    public const string MenungguPersetujuanJadwal = "MenungguPersetujuanJadwal";
    public const string MenungguKyt = "MenungguKyt";
    public const string MenungguReviewKyt = "MenungguReviewKyt";
    public const string KytDitolak = "KytDitolak";
    public const string SedangDiperbaiki = "SedangDiperbaiki";
    public const string Selesai = "Selesai";

    public const int TotalSteps = 5;

    public sealed record StageInfo(string Label, string? WaitingForRole, bool IsClosed, int Step);

    private static readonly IReadOnlyDictionary<string, StageInfo> Catalog = new Dictionary<string, StageInfo>(StringComparer.Ordinal)
    {
        [MenungguValidasi] = new("Menunggu validasi ManagerProduction", UserRoles.ManagerProduction, false, 1),
        [Ditolak] = new("Laporan ditolak ManagerProduction", null, true, 1),
        [MenungguPenjadwalanUlang] = new("Jadwal sebelumnya ditolak, menunggu penjadwalan ulang ManagerProduction", UserRoles.ManagerProduction, false, 2),
        [MenungguPersetujuanJadwal] = new("Jadwal perbaikan menunggu persetujuan LeaderMaintenance (pengisian form KYT)", UserRoles.LeaderMaintenance, false, 2),
        [MenungguKyt] = new("Menunggu LeaderMaintenance mengisi form KYT", UserRoles.LeaderMaintenance, false, 3),
        [MenungguReviewKyt] = new("Form KYT menunggu review ManagerMaintenance", UserRoles.ManagerMaintenance, false, 3),
        [KytDitolak] = new("Form KYT ditolak, menunggu LeaderMaintenance menolak jadwal agar dijadwalkan ulang", UserRoles.LeaderMaintenance, false, 3),
        [SedangDiperbaiki] = new("Mesin sedang diperbaiki", UserRoles.LeaderMaintenance, false, 4),
        [Selesai] = new("Perbaikan selesai", null, true, 5)
    };

    public static IEnumerable<string> AllStages => Catalog.Keys;

    public static bool IsValid(string stage) => Catalog.ContainsKey(stage);

    public static StageInfo Describe(string stage)
        => Catalog.TryGetValue(stage, out var info) ? info : new StageInfo("Tidak diketahui", null, false, 1);
}
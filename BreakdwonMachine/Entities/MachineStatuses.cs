namespace BreakdwonMachine.Entities;

public static class MachineStatuses
{
    public const string Operasional = "Operasional";
    public const string Rusak = "Rusak";
    public const string Pending = "Pending";
    public const string Pemeriksaan = "Pemeriksaan";
    public const string Perbaikan = "Perbaikan";

    public static readonly IReadOnlySet<string> AllStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Operasional,
        Rusak,
        Pending,
        Pemeriksaan,
        Perbaikan
    };
}
namespace BreakdwonMachine.Dtos.MaintenanceExports;

public sealed class MaintenanceExportRow
{
    public int No { get; init; }

    public string LiniProduksi { get; init; } = string.Empty;

    public string TipeMesin { get; init; } = string.Empty;

    public string Pelapor { get; init; } = string.Empty;

    public DateTime TanggalPelaporan { get; init; }

    public DateTime TanggalPembuatanKyt { get; init; }

    public DateTime TanggalPersetujuanKyt { get; init; }

    public DateTime TanggalSelesaiPerbaikan { get; init; }

    public double DurasiPerbaikanJam { get; init; }

    public string Teknisi { get; init; } = string.Empty;

    public string PenanggungJawab { get; init; } = string.Empty;

    public string AnalisisKecelakaan { get; init; } = string.Empty;

    public string DeskripsiKerusakan { get; init; } = string.Empty;

    public string TindakanDiperlukan { get; init; } = string.Empty;

    public string PersiapanProses { get; init; } = string.Empty;

    public string PersiapanPrediksiBahaya { get; init; } = string.Empty;

    public string PersiapanTindakanPengendalian { get; init; } = string.Empty;

    public string ProsesUtama { get; init; } = string.Empty;

    public string PrediksiBahayaUtama { get; init; } = string.Empty;

    public string TindakanPengendalianUtama { get; init; } = string.Empty;

    public string KonfirmasiProses { get; init; } = string.Empty;

    public string KonfirmasiPrediksiBahaya { get; init; } = string.Empty;

    public string KonfirmasiTindakanPengendalian { get; init; } = string.Empty;
}
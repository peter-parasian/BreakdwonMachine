using BreakdwonMachine.Dtos.MaintenanceExports;
using ClosedXML.Excel;

namespace BreakdwonMachine.Services;

public static class MaintenanceExcelBuilder
{
    private const string WorksheetName = "Laporan Maintenance";
    private const string DateTimeWibFormat = "yyyy-MM-dd HH:mm \"WIB\"";
    private const string DurationHoursFormat = "0.00 \"jam\"";

    private static readonly IReadOnlyList<string> Headers =
    [
        "No",
        "Lini Produksi",
        "Tipe Mesin",
        "Pelapor",
        "Tanggal Pelaporan",
        "Tanggal Pembuatan KYT",
        "Tanggal Persetujuan KYT",
        "Tanggal Selesai Perbaikan",
        "Durasi Perbaikan",
        "Teknisi",
        "Penanggung Jawab",
        "Analisis Kecelakaan",
        "Deskripsi Kerusakan",
        "Tindakan Diperlukan",
        "Persiapan Proses",
        "Persiapan Prediksi Bahaya",
        "Persiapan Tindakan Pengendalian",
        "Proses Utama",
        "Prediksi Bahaya Utama",
        "Tindakan Pengendalian Utama",
        "Konfirmasi Proses",
        "Konfirmasi Prediksi Bahaya",
        "Konfirmasi Tindakan Pengendalian"
    ];

    private static readonly IReadOnlyList<double> ColumnWidths =
    [
        6,   // No
        20,  // Lini Produksi
        24,  // Tipe Mesin
        22,  // Pelapor
        20,  // Tanggal Pelaporan
        22,  // Tanggal Pembuatan KYT
        22,  // Tanggal Persetujuan KYT
        24,  // Tanggal Selesai Perbaikan
        16,  // Durasi Perbaikan
        28,  // Teknisi
        22,  // Penanggung Jawab
        42,  // Analisis Kecelakaan
        42,  // Deskripsi Kerusakan
        42,  // Tindakan Diperlukan
        40,  // Persiapan Proses
        40,  // Persiapan Prediksi Bahaya
        40,  // Persiapan Tindakan Pengendalian
        40,  // Proses Utama
        40,  // Prediksi Bahaya Utama
        40,  // Tindakan Pengendalian Utama
        40,  // Konfirmasi Proses
        40,  // Konfirmasi Prediksi Bahaya
        40   // Konfirmasi Tindakan Pengendalian
    ];

    public static byte[] Build(IReadOnlyList<MaintenanceExportRow> rows)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(WorksheetName);

        WriteHeaders(worksheet);
        WriteRows(worksheet, rows);
        ApplyColumnWidths(worksheet);

        worksheet.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void WriteHeaders(IXLWorksheet worksheet)
    {
        string[][] headerRow = [[.. Headers]];
        worksheet.Cell(1, 1).InsertData(headerRow);

        var headerRange = worksheet.Range(1, 1, 1, Headers.Count);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

        worksheet.Row(1).Height = 24;
    }

    private static void WriteRows(IXLWorksheet worksheet, IReadOnlyList<MaintenanceExportRow> rows)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var rowValues = rows.Select(ToRowValues).ToList();
        worksheet.Cell(2, 1).InsertData(rowValues);

        var lastRow = rows.Count + 1;

        var dataRange = worksheet.Range(2, 1, lastRow, Headers.Count);
        dataRange.Style.Alignment.WrapText = true;
        dataRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

        worksheet.Range(2, 5, lastRow, 8).Style.DateFormat.Format = DateTimeWibFormat;
        worksheet.Range(2, 9, lastRow, 9).Style.NumberFormat.Format = DurationHoursFormat;
    }

    private static void ApplyColumnWidths(IXLWorksheet worksheet)
    {
        for (var col = 0; col < ColumnWidths.Count; col++)
        {
            worksheet.Column(col + 1).Width = ColumnWidths[col];
        }
    }

    private static object[] ToRowValues(MaintenanceExportRow item) =>
    [
        item.No,
        item.LiniProduksi,
        item.TipeMesin,
        item.Pelapor,
        item.TanggalPelaporan,
        item.TanggalPembuatanKyt,
        item.TanggalPersetujuanKyt,
        item.TanggalSelesaiPerbaikan,
        item.DurasiPerbaikanJam,
        item.Teknisi,
        item.PenanggungJawab,
        item.AnalisisKecelakaan,
        item.DeskripsiKerusakan,
        item.TindakanDiperlukan,
        item.PersiapanProses,
        item.PersiapanPrediksiBahaya,
        item.PersiapanTindakanPengendalian,
        item.ProsesUtama,
        item.PrediksiBahayaUtama,
        item.TindakanPengendalianUtama,
        item.KonfirmasiProses,
        item.KonfirmasiPrediksiBahaya,
        item.KonfirmasiTindakanPengendalian
    ];
}
using BreakdwonMachine.Dtos.MaintenanceExports;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class MaintenanceExportService(
    IMaintenanceExportRepository maintenanceExportRepository,
    ICurrentUserService currentUserService,
    TimeRangeResolver timeRangeResolver,
    IOptions<LocalTimeOptions> localTimeOptions,
    ILogger<MaintenanceExportService> logger) : IMaintenanceExportService
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const int DurationDecimalPlaces = 2;

    private readonly TimeSpan _wibOffset = TimeSpan.FromHours(localTimeOptions.Value.UtcOffsetHours);

    public async Task<ExcelFileResponse> ExportExcelAsync(
        MaintenanceExportRequest request,
        CancellationToken cancellationToken = default)
    {
        var (userId, departmentId) = EnsureManagerMaintenanceScope();
        var (fromUtc, toUtcExclusive) = timeRangeResolver.Resolve(request.StartDate, request.EndDate, isRequired: false);

        var candidates = await maintenanceExportRepository.GetCandidateRowsAsync(
            departmentId,
            fromUtc,
            toUtcExclusive,
            cancellationToken);

        var (validRows, skippedCount) = ValidateAndMapRows(candidates);
        var fileBytes = MaintenanceExcelBuilder.Build(validRows);
        var fileName = BuildFileName(departmentId, request.StartDate, request.EndDate);

        logger.LogInformation(
            "ManagerMaintenance {UserId} mengekspor laporan pemeliharaan Departemen {DepartmentId}: {ExportedCount} baris diekspor, {SkippedCount} baris dilewati",
            userId, departmentId, validRows.Count, skippedCount);

        return new ExcelFileResponse
        {
            Content = fileBytes,
            ContentType = ExcelContentType,
            FileName = fileName
        };
    }

    private (int UserId, int DepartmentId) EnsureManagerMaintenanceScope()
    {
        if (!string.Equals(currentUserService.Role, UserRoles.ManagerMaintenance, StringComparison.Ordinal))
        {
            throw new ForbiddenException("Hanya ManagerMaintenance yang dapat mengekspor laporan pemeliharaan.");
        }

        var userId = currentUserService.UserId
            ?? throw new UnauthorizedException("Identitas pengguna tidak valid.");

        var departmentId = currentUserService.DepartmentId
            ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");

        return (userId, departmentId);
    }

    private (List<MaintenanceExportRow> ValidRows, int SkippedCount) ValidateAndMapRows(
        IReadOnlyList<MaintenanceExportCandidateRow> candidates)
    {
        var validRows = new List<MaintenanceExportRow>(candidates.Count);
        var seenReportIds = new HashSet<int>();
        var skippedCount = 0;

        foreach (var candidate in candidates)
        {
            if (!seenReportIds.Add(candidate.ReportId))
            {
                skippedCount++;
                continue;
            }

            if (!TryCreateValidatedRow(candidate, validRows.Count + 1, out var row) || row is null)
            {
                skippedCount++;
                continue;
            }

            validRows.Add(row);
        }

        return (validRows, skippedCount);
    }

    private bool TryCreateValidatedRow(
        MaintenanceExportCandidateRow candidate,
        int rowNumber,
        out MaintenanceExportRow? row)
    {
        row = null;

        if (!candidate.KytApprovalTime.HasValue ||
            !candidate.RepairCompletionTime.HasValue ||
            candidate.ReportedAt == default ||
            candidate.KytCreatedAt == default ||
            candidate.KytApprovalTime.Value == default ||
            candidate.RepairCompletionTime.Value == default)
        {
            return false;
        }

        var repairDuration = candidate.RepairCompletionTime.Value - candidate.KytApprovalTime.Value;
        if (repairDuration < TimeSpan.Zero)
        {
            return false;
        }

        var technicians = string.Join(", ", candidate.TechnicianNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase));

        if (!AreAllStringsPresent(
                candidate.LineName,
                candidate.MachineName,
                candidate.ReporterName,
                technicians,
                candidate.ReviewerName,
                candidate.Analysis,
                candidate.DamageDescription,
                candidate.Action,
                candidate.PrepareProcess,
                candidate.PreparePrediction,
                candidate.PrepareControl,
                candidate.MainProcess,
                candidate.MainPrediction,
                candidate.MainControl,
                candidate.ConfirmProcess,
                candidate.ConfirmPrediction,
                candidate.ConfirmControl))
        {
            return false;
        }

        var durationHours = Math.Round(repairDuration.TotalHours, DurationDecimalPlaces, MidpointRounding.AwayFromZero);

        row = new MaintenanceExportRow
        {
            No = rowNumber,
            LiniProduksi = candidate.LineName!.Trim(),
            TipeMesin = candidate.MachineName!.Trim(),
            Pelapor = candidate.ReporterName!.Trim(),
            TanggalPelaporan = ToWibDateTime(candidate.ReportedAt),
            TanggalPembuatanKyt = ToWibDateTime(candidate.KytCreatedAt),
            TanggalPersetujuanKyt = ToWibDateTime(candidate.KytApprovalTime.Value),
            TanggalSelesaiPerbaikan = ToWibDateTime(candidate.RepairCompletionTime.Value),
            DurasiPerbaikanJam = durationHours,
            Teknisi = technicians,
            PenanggungJawab = candidate.ReviewerName!.Trim(),
            AnalisisKecelakaan = candidate.Analysis!.Trim(),
            DeskripsiKerusakan = candidate.DamageDescription!.Trim(),
            TindakanDiperlukan = candidate.Action!.Trim(),
            PersiapanProses = candidate.PrepareProcess!.Trim(),
            PersiapanPrediksiBahaya = candidate.PreparePrediction!.Trim(),
            PersiapanTindakanPengendalian = candidate.PrepareControl!.Trim(),
            ProsesUtama = candidate.MainProcess!.Trim(),
            PrediksiBahayaUtama = candidate.MainPrediction!.Trim(),
            TindakanPengendalianUtama = candidate.MainControl!.Trim(),
            KonfirmasiProses = candidate.ConfirmProcess!.Trim(),
            KonfirmasiPrediksiBahaya = candidate.ConfirmPrediction!.Trim(),
            KonfirmasiTindakanPengendalian = candidate.ConfirmControl!.Trim()
        };

        return true;
    }

    private DateTime ToWibDateTime(DateTime utcDateTime)
    {
        var normalizedUtc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return new DateTimeOffset(normalizedUtc).ToOffset(_wibOffset).DateTime;
    }

    private static bool AreAllStringsPresent(params string?[] values)
        => values.All(v => !string.IsNullOrWhiteSpace(v));

    private string BuildFileName(int departmentId, DateOnly? startDate, DateOnly? endDate)
    {
        var stamp = DateTimeOffset.UtcNow.ToOffset(_wibOffset).ToString("yyyyMMdd_HHmmss");
        var rangePart = (startDate, endDate) switch
        {
            (not null, not null) => $"_{startDate:yyyyMMdd}_sd_{endDate:yyyyMMdd}",
            (not null, null) => $"_mulai_{startDate:yyyyMMdd}",
            (null, not null) => $"_sampai_{endDate:yyyyMMdd}",
            _ => string.Empty
        };

        return $"Laporan_Maintenance_Dept_{departmentId}{rangePart}_{stamp}_WIB.xlsx";
    }
}
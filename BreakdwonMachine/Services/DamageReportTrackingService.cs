using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.DamageReportTracking;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class DamageReportTrackingService(
    IDamageReportTrackingRepository trackingRepository,
    ICurrentUserService currentUserService,
    TimeRangeResolver timeRangeResolver,
    CursorCodec cursorCodec,
    IOptions<ListQueryOptions> listQueryOptions) : IDamageReportTrackingService
{
    private static readonly IReadOnlySet<string> AllowedRoles = new HashSet<string>(StringComparer.Ordinal)
    {
        UserRoles.LeaderProduction,
        UserRoles.ManagerProduction,
        UserRoles.LeaderMaintenance,
        UserRoles.ManagerMaintenance
    };

    private readonly int _minSearchLength = listQueryOptions.Value.MinSearchLength;

    public async Task<CursorPagedResponse<DamageReportTrackingSummaryResponse>> GetPagedAsync(
        DamageReportTrackingFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        ValidateSearchLength(filter.Search);
        NormalizeAndValidateStage(filter);

        var (fromUtc, toUtcExclusive) = timeRangeResolver.Resolve(filter.DateFrom, filter.DateTo, isRequired: true);
        var cursor = cursorCodec.Decode(filter.Cursor);

        var items = await trackingRepository.GetPagedAsync(
            filter,
            scope,
            fromUtc!.Value,
            toUtcExclusive!.Value,
            cursor,
            cancellationToken);

        return CursorPaging.BuildResponse(
            items,
            filter.PageSize,
            cursorCodec,
            r => r.ReportedAt,
            r => r.ReportId);
    }

    public async Task<DamageReportTrackingDetailResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var scope = GetScope();

        var summary = await trackingRepository.GetSummaryByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Laporan kerusakan dengan ID {id} tidak ditemukan.");

        if (summary.DepartmentId != scope.DepartmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke laporan kerusakan dari departemen lain.");
        }

        if (scope.ReportedById.HasValue && summary.ReportedById != scope.ReportedById.Value)
        {
            throw new ForbiddenException("Anda hanya dapat melacak laporan kerusakan yang Anda buat sendiri.");
        }

        var graph = await trackingRepository.GetTimelineGraphByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Laporan kerusakan dengan ID {id} tidak ditemukan.");

        return new DamageReportTrackingDetailResponse
        {
            Report = summary,
            Timeline = TrackingTimelineBuilder.Build(graph, summary.CurrentStage)
        };
    }

    private TrackingScope GetScope()
    {
        var role = currentUserService.Role;
        if (string.IsNullOrWhiteSpace(role) || !AllowedRoles.Contains(role))
        {
            throw new ForbiddenException("Role Anda tidak memiliki akses untuk melacak laporan kerusakan.");
        }

        var departmentId = currentUserService.DepartmentId
            ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");

        if (string.Equals(role, UserRoles.LeaderProduction, StringComparison.Ordinal))
        {
            var userId = currentUserService.UserId
                ?? throw new UnauthorizedException("Identitas pengguna tidak valid.");
            return new TrackingScope(departmentId, userId);
        }

        return new TrackingScope(departmentId, null);
    }

    private void ValidateSearchLength(string? search)
    {
        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length < _minSearchLength)
        {
            throw new ValidationException($"Kata kunci pencarian minimal {_minSearchLength} karakter.");
        }
    }

    private static void NormalizeAndValidateStage(DamageReportTrackingFilterRequest filter)
    {
        if (string.IsNullOrWhiteSpace(filter.Stage))
        {
            filter.Stage = null;
            return;
        }

        filter.Stage = filter.Stage.Trim();
        if (!TrackingStages.IsValid(filter.Stage))
        {
            throw new ValidationException(
                $"Stage tidak valid. Nilai yang diperbolehkan: {string.Join(", ", TrackingStages.AllStages)}.");
        }
    }
}
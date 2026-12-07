using BreakdwonMachine.Dtos.Dashboard;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class DashboardService(
    IDashboardRepository dashboardRepository,
    DashboardWindowCalculator windowCalculator,
    ICurrentUserService currentUserService,
    IOptions<DashboardOptions> dashboardOptions,
    IMemoryCache cache,
    ILogger<DashboardService> logger) : IDashboardService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);
    private readonly DashboardOptions _options = dashboardOptions.Value;

    public Task<MachineStatusResponse> GetMachineStatusAsync(CancellationToken cancellationToken = default)
    {
        var scope = ResolveScope();
        return GetOrCreateAsync(
            CacheKey("machine-status", scope),
            () => LoadMachineStatusAsync(scope, cancellationToken));
    }

    public Task<BreakdownTrendResponse> GetBreakdownTrendAsync(
        DashboardPeriod period,
        CancellationToken cancellationToken = default)
    {
        var scope = ResolveScope();
        return GetOrCreateAsync(
            CacheKey("breakdown-trend", scope, period),
            () => LoadBreakdownTrendAsync(scope, period, cancellationToken));
    }

    public Task<BreakdownByLineResponse> GetBreakdownByLineAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default)
    {
        var scope = ResolveScope();
        var limit = top ?? _options.MaxLines;
        return GetOrCreateAsync(
            CacheKey("by-line", scope, period, limit),
            () => LoadBreakdownByLineAsync(scope, period, limit, cancellationToken));
    }

    public Task<RepairDurationResponse> GetRepairTechnicianAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default)
        => BuildRepairDurationResponseAsync(
            "repair-technician",
            period,
            top,
            dashboardRepository.GetRepairTechnicianRowsAsync,
            cancellationToken);

    public Task<RepairDurationResponse> GetRepairTotalAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default)
        => BuildRepairDurationResponseAsync(
            "repair-total",
            period,
            top,
            dashboardRepository.GetRepairTotalRowsAsync,
            cancellationToken);

    private async Task<MachineStatusResponse> LoadMachineStatusAsync(
        DashboardScope scope,
        CancellationToken cancellationToken)
    {
        var asOf = windowCalculator.ToLocalTime(DateTime.UtcNow);
        var rows = await dashboardRepository.GetMachineStatusCountsAsync(scope, cancellationToken);

        var statusCounts = DashboardMappings.OrderedMachineStatuses
            .ToDictionary(status => status, _ => 0, StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.Status) && statusCounts.ContainsKey(row.Status))
            {
                statusCounts[row.Status] += row.Count;
            }
            else
            {
                logger.LogWarning(
                    "Ditemukan {MachineCount} mesin dengan status di luar 5 kategori baku: {InvalidStatus}",
                    row.Count,
                    row.Status ?? "<null>");
            }
        }

        var items = DashboardMappings.OrderedMachineStatuses
            .Select(status => new MachineStatusItemResponse
            {
                Status = status,
                Count = statusCounts[status]
            })
            .ToList();

        return new MachineStatusResponse
        {
            AsOf = asOf,
            Total = items.Sum(i => i.Count),
            Items = items
        };
    }

    private async Task<BreakdownTrendResponse> LoadBreakdownTrendAsync(
        DashboardScope scope,
        DashboardPeriod period,
        CancellationToken cancellationToken)
    {
        var window = windowCalculator.CreateWindow(period, DateTime.UtcNow);
        var rows = await dashboardRepository.GetBreakdownTrendRowsAsync(
            scope,
            window.FromUtc,
            window.ToUtc,
            window.DatabaseBucketMinutes,
            cancellationToken);

        var items = windowCalculator.BuildTrendBuckets(window, rows);

        return new BreakdownTrendResponse
        {
            From = window.FromLocal,
            To = window.ToLocal,
            Granularity = window.Granularity,
            Total = items.Sum(i => i.Count),
            Items = items
        };
    }

    private async Task<BreakdownByLineResponse> LoadBreakdownByLineAsync(
        DashboardScope scope,
        DashboardPeriod period,
        int limit,
        CancellationToken cancellationToken)
    {
        var window = windowCalculator.CreateWindow(period, DateTime.UtcNow);
        var (total, rows) = await dashboardRepository.GetBreakdownByLineAsync(
            scope,
            window.FromUtc,
            window.ToUtc,
            limit,
            cancellationToken);

        return new BreakdownByLineResponse
        {
            From = window.FromLocal,
            To = window.ToLocal,
            Top = limit,
            Total = total,
            Items = rows.Select(r => r.ToResponse()).ToList()
        };
    }

    private Task<RepairDurationResponse> BuildRepairDurationResponseAsync(
        string cacheName,
        DashboardPeriod period,
        int? top,
        Func<DashboardScope, DateTime, DateTime, int, CancellationToken, Task<IReadOnlyList<MachineRepairDurationRow>>> rowsFetcher,
        CancellationToken cancellationToken)
    {
        var scope = ResolveScope();
        var limit = top ?? _options.MaxMachines;
        return GetOrCreateAsync(
            CacheKey(cacheName, scope, period, limit),
            () => LoadRepairDurationResponseAsync(scope, period, limit, rowsFetcher, cancellationToken));
    }

    private async Task<RepairDurationResponse> LoadRepairDurationResponseAsync(
        DashboardScope scope,
        DashboardPeriod period,
        int limit,
        Func<DashboardScope, DateTime, DateTime, int, CancellationToken, Task<IReadOnlyList<MachineRepairDurationRow>>> rowsFetcher,
        CancellationToken cancellationToken)
    {
        var window = windowCalculator.CreateWindow(period, DateTime.UtcNow);
        var rows = await rowsFetcher(scope, window.FromUtc, window.ToUtc, limit, cancellationToken);

        return new RepairDurationResponse
        {
            From = window.FromLocal,
            To = window.ToLocal,
            Top = limit,
            Unit = DashboardMappings.DurationUnitHours,
            Items = rows.Select(r => r.ToResponse()).ToList()
        };
    }

    private Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory) where T : class
        => cache.GetOrCreateAsync(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return factory();
        })!;

    private static string CacheKey(string name, DashboardScope scope, DashboardPeriod? period = null, int? limit = null)
        => $"dashboard:{name}:{scope.DepartmentId?.ToString() ?? "*"}:{scope.LineId?.ToString() ?? "*"}:{period}:{limit}";

    private DashboardScope ResolveScope()
    {
        if (currentUserService.IsSuperAdmin || currentUserService.IsAdmin)
        {
            return DashboardScope.All;
        }

        var departmentId = currentUserService.DepartmentId
            ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");

        int? lineId = null;
        if (string.Equals(currentUserService.Role, UserRoles.LeaderProduction, StringComparison.Ordinal))
        {
            lineId = currentUserService.LineId
                ?? throw new ForbiddenException("Akun LeaderProduction wajib terhubung ke lini produksi.");
        }

        return new DashboardScope(departmentId, lineId);
    }
}
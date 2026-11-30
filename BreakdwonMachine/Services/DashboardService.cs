using BreakdwonMachine.Dtos.Dashboard;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class DashboardService(
    IDashboardRepository dashboardRepository,
    DashboardWindowCalculator windowCalculator,
    IOptions<DashboardOptions> dashboardOptions,
    ILogger<DashboardService> logger) : IDashboardService
{
    private readonly DashboardOptions _options = dashboardOptions.Value;

    public async Task<MachineStatusResponse> GetMachineStatusAsync(CancellationToken cancellationToken = default)
    {
        var asOf = windowCalculator.ToLocalTime(DateTime.UtcNow);
        var rows = await dashboardRepository.GetMachineStatusCountsAsync(cancellationToken);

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

    public async Task<BreakdownTrendResponse> GetBreakdownTrendAsync(
        DashboardPeriod period,
        CancellationToken cancellationToken = default)
    {
        var window = windowCalculator.CreateWindow(period, DateTime.UtcNow);
        var rows = await dashboardRepository.GetBreakdownTrendRowsAsync(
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

    public async Task<BreakdownByLineResponse> GetBreakdownByLineAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default)
    {
        var limit = top ?? _options.MaxLines;
        var window = windowCalculator.CreateWindow(period, DateTime.UtcNow);
        var total = await dashboardRepository.GetTotalBreakdownsAsync(window.FromUtc, window.ToUtc, cancellationToken);
        var rows = await dashboardRepository.GetTopBreakdownByLineRowsAsync(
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

    public Task<RepairDurationResponse> GetRepairTechnicianAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default)
        => BuildRepairDurationResponseAsync(
            period,
            top,
            dashboardRepository.GetRepairTechnicianRowsAsync,
            cancellationToken);

    public Task<RepairDurationResponse> GetRepairTotalAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default)
        => BuildRepairDurationResponseAsync(
            period,
            top,
            dashboardRepository.GetRepairTotalRowsAsync,
            cancellationToken);

    private async Task<RepairDurationResponse> BuildRepairDurationResponseAsync(
        DashboardPeriod period,
        int? top,
        Func<DateTime, DateTime, int, CancellationToken, Task<IReadOnlyList<MachineRepairDurationRow>>> rowsFetcher,
        CancellationToken cancellationToken)
    {
        var limit = top ?? _options.MaxMachines;
        var window = windowCalculator.CreateWindow(period, DateTime.UtcNow);
        var rows = await rowsFetcher(window.FromUtc, window.ToUtc, limit, cancellationToken);

        return new RepairDurationResponse
        {
            From = window.FromLocal,
            To = window.ToLocal,
            Top = limit,
            Unit = DashboardMappings.DurationUnitHours,
            Items = rows.Select(r => r.ToResponse()).ToList()
        };
    }
}
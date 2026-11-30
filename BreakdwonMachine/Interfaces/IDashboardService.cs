using BreakdwonMachine.Dtos.Dashboard;

namespace BreakdwonMachine.Interfaces;

public interface IDashboardService
{
    Task<MachineStatusResponse> GetMachineStatusAsync(CancellationToken cancellationToken = default);

    Task<BreakdownTrendResponse> GetBreakdownTrendAsync(
        DashboardPeriod period,
        CancellationToken cancellationToken = default);

    Task<BreakdownByLineResponse> GetBreakdownByLineAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default);

    Task<RepairDurationResponse> GetRepairTechnicianAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default);

    Task<RepairDurationResponse> GetRepairTotalAsync(
        DashboardPeriod period,
        int? top = null,
        CancellationToken cancellationToken = default);
}
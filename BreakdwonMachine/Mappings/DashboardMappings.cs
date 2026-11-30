using System.Linq.Expressions;
using BreakdwonMachine.Dtos.Dashboard;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class DashboardMappings
{
    public const string DurationUnitHours = "jam";
    private const double MinutesPerHour = 60.0;
    private const int DurationDecimalPlaces = 2;

    public static readonly IReadOnlyList<string> OrderedMachineStatuses =
    [
        MachineStatuses.Rusak,
        MachineStatuses.Pending,
        MachineStatuses.Pemeriksaan,
        MachineStatuses.Perbaikan,
        MachineStatuses.Operasional
    ];

    public static readonly Expression<Func<DamageReport, bool>> IsValidBreakdownExpression =
        report => report.Status != false;

    public static BreakdownByLineItemResponse ToResponse(this LineBreakdownCountRow row)
        => new()
        {
            LineId = row.LineId,
            LineName = row.LineName,
            DepartmentName = row.DepartmentName,
            Count = row.Count
        };

    public static RepairDurationItemResponse ToResponse(this MachineRepairDurationRow row)
        => new()
        {
            MachineId = row.MachineId,
            MachineName = row.MachineName,
            DurationHours = ToRoundedHours(row.TotalMinutes),
            RepairCount = row.RepairCount
        };

    public static double ToRoundedHours(long totalMinutes)
        => Math.Round(totalMinutes / MinutesPerHour, DurationDecimalPlaces, MidpointRounding.AwayFromZero);
}
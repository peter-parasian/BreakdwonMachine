using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class DashboardPeriodFilterRequest
{
    [EnumDataType(typeof(DashboardPeriod), ErrorMessage = "Period tidak valid. Pilihan: Today, Last7Days, LastMonth, Last6Months, LastYear.")]
    public DashboardPeriod Period { get; set; } = DashboardPeriod.Today;
}
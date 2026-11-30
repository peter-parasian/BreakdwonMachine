using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class BreakdownByLineFilterRequest
{
    [EnumDataType(typeof(DashboardPeriod), ErrorMessage = "Period tidak valid. Pilihan: Today, Last7Days, LastMonth, Last6Months, LastYear.")]
    public DashboardPeriod Period { get; set; } = DashboardPeriod.Today;

    [AllowedValues(5, 10, 20, ErrorMessage = "Parameter top hanya boleh bernilai 5, 10, atau 20.")]
    public int? Top { get; set; }
}
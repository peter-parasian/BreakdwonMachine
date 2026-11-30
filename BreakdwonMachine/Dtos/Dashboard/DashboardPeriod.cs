using System.Text.Json.Serialization;

namespace BreakdwonMachine.Dtos.Dashboard;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DashboardPeriod
{
    Today = 0,
    Last7Days = 1,
    LastMonth = 2,
    Last6Months = 3,
    LastYear = 4
}
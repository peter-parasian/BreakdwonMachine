using System.Text.Json.Serialization;

namespace BreakdwonMachine.Dtos.Dashboard;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TrendGranularity
{
    Hour = 0,
    Day = 1,
    Week = 2,
    Month = 3
}
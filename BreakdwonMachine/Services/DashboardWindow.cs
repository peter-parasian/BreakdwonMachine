using BreakdwonMachine.Dtos.Dashboard;

namespace BreakdwonMachine.Services;

public sealed record DashboardWindow(
    DateTime FromUtc,
    DateTime ToUtc,
    DateTimeOffset FromLocal,
    DateTimeOffset ToLocal,
    TrendGranularity Granularity,
    int DatabaseBucketMinutes);
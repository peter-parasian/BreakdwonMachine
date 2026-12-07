namespace BreakdwonMachine.Dtos.Dashboard;

public sealed record DashboardScope(int? DepartmentId, int? LineId)
{
    public static readonly DashboardScope All = new(null, null);
}
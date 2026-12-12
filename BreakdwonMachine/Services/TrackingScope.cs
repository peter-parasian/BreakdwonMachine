namespace BreakdwonMachine.Services;

/// <param name="DepartmentId">Departemen (bisnis) yang boleh dilihat.</param>
/// <param name="ReportedById">Jika terisi, hanya laporan milik pelapor ini (LeaderProduction).</param>
public sealed record TrackingScope(int DepartmentId, int? ReportedById);
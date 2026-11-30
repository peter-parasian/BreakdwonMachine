using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Dtos.MaintenanceExports;

public sealed class MaintenanceExportRequest
{
    [FromQuery(Name = "start_date")]
    public DateOnly? StartDate { get; set; }

    [FromQuery(Name = "end_date")]
    public DateOnly? EndDate { get; set; }
}
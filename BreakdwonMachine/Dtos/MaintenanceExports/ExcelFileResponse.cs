namespace BreakdwonMachine.Dtos.MaintenanceExports;

public sealed class ExcelFileResponse
{
    public byte[] Content { get; init; } = [];

    public string ContentType { get; init; } = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public string FileName { get; init; } = string.Empty;
}
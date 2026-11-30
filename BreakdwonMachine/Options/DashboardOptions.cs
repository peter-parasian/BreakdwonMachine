using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Options;

public sealed class DashboardOptions
{
    public const string SectionName = "Dashboard";

    [AllowedValues(5, 10, 20, ErrorMessage = "Dashboard:MaxMachines hanya boleh bernilai 5, 10, atau 20.")]
    public int MaxMachines { get; set; } = 10;

    [AllowedValues(5, 10, 20, ErrorMessage = "Dashboard:MaxLines hanya boleh bernilai 5, 10, atau 20.")]
    public int MaxLines { get; set; } = 20;
}
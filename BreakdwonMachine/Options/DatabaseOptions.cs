using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required(ErrorMessage = "ConnectionString database wajib dikonfigurasi.")]
    public string ConnectionString { get; set; } = string.Empty;
}
using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Options;

public sealed class LocalTimeOptions
{
    public const string SectionName = "LocalTime";

    [Range(-12, 14, ErrorMessage = "LocalTime:UtcOffsetHours harus antara -12 sampai 14.")]
    public int UtcOffsetHours { get; set; } = 7;
}
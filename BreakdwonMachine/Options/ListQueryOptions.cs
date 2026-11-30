using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Options;

public sealed class ListQueryOptions : IValidatableObject
{
    public const string SectionName = "ListQuery";

    [Range(1, 3660, ErrorMessage = "ListQuery:DefaultRangeDays harus antara 1 sampai 3660 hari.")]
    public int DefaultRangeDays { get; set; } = 30;

    [Range(1, 3660, ErrorMessage = "ListQuery:MaxRangeDays harus antara 1 sampai 3660 hari.")]
    public int MaxRangeDays { get; set; } = 366;

    [Range(1, 50, ErrorMessage = "ListQuery:MinSearchLength harus antara 1 sampai 50 karakter.")]
    public int MinSearchLength { get; set; } = 3;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DefaultRangeDays > MaxRangeDays)
        {
            yield return new ValidationResult(
                "ListQuery:DefaultRangeDays tidak boleh lebih besar dari ListQuery:MaxRangeDays.",
                [nameof(DefaultRangeDays), nameof(MaxRangeDays)]);
        }
    }
}
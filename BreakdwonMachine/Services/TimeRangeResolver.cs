using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class TimeRangeResolver(
    IOptions<LocalTimeOptions> localTimeOptions,
    IOptions<ListQueryOptions> listQueryOptions)
{
    private readonly TimeSpan _offset = TimeSpan.FromHours(localTimeOptions.Value.UtcOffsetHours);
    private readonly int _defaultRangeDays = listQueryOptions.Value.DefaultRangeDays;
    private readonly int _maxRangeDays = listQueryOptions.Value.MaxRangeDays;

    public (DateTime? FromUtc, DateTime? ToUtcExclusive) Resolve(
        DateOnly? dateFrom,
        DateOnly? dateTo,
        bool isRequired,
        DateTime? utcNow = null)
    {
        var normalizedNowUtc = DateTime.SpecifyKind(utcNow ?? DateTime.UtcNow, DateTimeKind.Utc);
        var nowLocal = new DateTimeOffset(normalizedNowUtc).ToOffset(_offset);
        var todayLocal = DateOnly.FromDateTime(nowLocal.DateTime);
        var tomorrowLocal = todayLocal.AddDays(1);

        if (!dateFrom.HasValue && !dateTo.HasValue)
        {
            if (!isRequired)
            {
                return (null, null);
            }

            var defaultFromDate = tomorrowLocal.AddDays(-_defaultRangeDays);
            return (ToUtc(defaultFromDate), ToUtc(tomorrowLocal));
        }

        if (dateFrom.HasValue && dateTo.HasValue)
        {
            if (dateFrom.Value > dateTo.Value)
            {
                throw new ValidationException("DateFrom tidak boleh lebih besar dari DateTo.");
            }

            var totalDays = dateTo.Value.DayNumber - dateFrom.Value.DayNumber + 1;
            if (totalDays > _maxRangeDays)
            {
                throw new ValidationException($"Rentang tanggal maksimal adalah {_maxRangeDays} hari.");
            }

            return (ToUtc(dateFrom.Value), ToUtc(dateTo.Value.AddDays(1)));
        }

        if (dateFrom.HasValue)
        {
            if (!isRequired)
            {
                return (ToUtc(dateFrom.Value), null);
            }

            if (dateFrom.Value > todayLocal)
            {
                throw new ValidationException("DateFrom tidak boleh lebih besar dari tanggal hari ini.");
            }

            var totalDays = tomorrowLocal.DayNumber - dateFrom.Value.DayNumber;
            if (totalDays > _maxRangeDays)
            {
                throw new ValidationException($"Rentang tanggal maksimal adalah {_maxRangeDays} hari.");
            }

            return (ToUtc(dateFrom.Value), ToUtc(tomorrowLocal));
        }

        var exclusiveEndDate = dateTo!.Value.AddDays(1);
        if (!isRequired)
        {
            return (null, ToUtc(exclusiveEndDate));
        }

        var computedFromDate = exclusiveEndDate.AddDays(-_defaultRangeDays);
        return (ToUtc(computedFromDate), ToUtc(exclusiveEndDate));
    }

    private DateTime ToUtc(DateOnly localDate)
    {
        var localMidnight = new DateTimeOffset(localDate.ToDateTime(TimeOnly.MinValue), _offset);
        return DateTime.SpecifyKind(localMidnight.UtcDateTime, DateTimeKind.Utc);
    }
}
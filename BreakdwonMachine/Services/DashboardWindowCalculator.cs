using BreakdwonMachine.Dtos.Dashboard;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class DashboardWindowCalculator(IOptions<LocalTimeOptions> options)
{
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = 1440;
    private const int DaysPerWeek = 7;
    private const int MonthsInYearWindow = 12;

    private readonly TimeSpan _offset = TimeSpan.FromHours(options.Value.UtcOffsetHours);

    public DateTimeOffset ToLocalTime(DateTime utcNow)
    {
        var normalizedUtc = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
        return new DateTimeOffset(normalizedUtc).ToOffset(_offset);
    }

    public DashboardWindow CreateWindow(DashboardPeriod period, DateTime utcNow)
    {
        var toLocal = ToLocalTime(utcNow);
        var todayLocal = DateOnly.FromDateTime(toLocal.DateTime);

        var (startDate, granularity, dbBucketMinutes) = period switch
        {
            DashboardPeriod.Today => (todayLocal, TrendGranularity.Hour, MinutesPerHour),
            DashboardPeriod.Last7Days => (todayLocal.AddDays(-6), TrendGranularity.Day, MinutesPerDay),
            DashboardPeriod.LastMonth => (todayLocal.AddMonths(-1).AddDays(1), TrendGranularity.Day, MinutesPerDay),
            DashboardPeriod.Last6Months => (todayLocal.AddMonths(-6).AddDays(1), TrendGranularity.Week, MinutesPerDay),
            DashboardPeriod.LastYear => (GetFirstDayElevenMonthsAgo(todayLocal), TrendGranularity.Month, MinutesPerDay),
            _ => throw new ArgumentOutOfRangeException(nameof(period), period, "Periode dashboard tidak dikenali.")
        };

        var fromLocal = new DateTimeOffset(startDate.ToDateTime(TimeOnly.MinValue), _offset);
        return new DashboardWindow(fromLocal.UtcDateTime, toLocal.UtcDateTime, fromLocal, toLocal, granularity, dbBucketMinutes);
    }

    public IReadOnlyList<BreakdownTrendItemResponse> BuildTrendBuckets(
        DashboardWindow window,
        IReadOnlyList<TrendBucketCountRow> rawRows)
        => window.Granularity switch
        {
            TrendGranularity.Hour => BuildHourlyBuckets(window, rawRows),
            TrendGranularity.Day => BuildDailyBuckets(window, rawRows),
            TrendGranularity.Week => BuildWeeklyBuckets(window, rawRows),
            TrendGranularity.Month => BuildMonthlyBuckets(window, rawRows),
            _ => []
        };

    private static DateOnly GetFirstDayElevenMonthsAgo(DateOnly todayLocal)
    {
        var elevenMonthsAgo = todayLocal.AddMonths(-11);
        return new DateOnly(elevenMonthsAgo.Year, elevenMonthsAgo.Month, 1);
    }

    private static IReadOnlyList<BreakdownTrendItemResponse> BuildHourlyBuckets(
        DashboardWindow window,
        IReadOnlyList<TrendBucketCountRow> rawRows)
    {
        var bucketCount = (int)((window.ToLocal - window.FromLocal).TotalHours) + 1;
        var counts = AggregateIntoFixedArray(rawRows, bucketCount, idx => idx);

        return Enumerable.Range(0, bucketCount)
            .Select(i => new BreakdownTrendItemResponse
            {
                BucketStart = window.FromLocal.AddHours(i),
                Count = counts[i]
            })
            .ToList();
    }

    private static IReadOnlyList<BreakdownTrendItemResponse> BuildDailyBuckets(
        DashboardWindow window,
        IReadOnlyList<TrendBucketCountRow> rawRows)
    {
        var bucketCount = (int)((window.ToLocal - window.FromLocal).TotalDays) + 1;
        var counts = AggregateIntoFixedArray(rawRows, bucketCount, idx => idx);

        return Enumerable.Range(0, bucketCount)
            .Select(i => new BreakdownTrendItemResponse
            {
                BucketStart = window.FromLocal.AddDays(i),
                Count = counts[i]
            })
            .ToList();
    }

    private static IReadOnlyList<BreakdownTrendItemResponse> BuildWeeklyBuckets(
        DashboardWindow window,
        IReadOnlyList<TrendBucketCountRow> rawRows)
    {
        var totalDays = (int)((window.ToLocal - window.FromLocal).TotalDays) + 1;
        var weekCount = (totalDays + DaysPerWeek - 1) / DaysPerWeek;
        var counts = AggregateIntoFixedArray(rawRows, weekCount, dayIdx => dayIdx / DaysPerWeek);

        return Enumerable.Range(0, weekCount)
            .Select(i => new BreakdownTrendItemResponse
            {
                BucketStart = window.FromLocal.AddDays(i * DaysPerWeek),
                Count = counts[i]
            })
            .ToList();
    }

    private IReadOnlyList<BreakdownTrendItemResponse> BuildMonthlyBuckets(
        DashboardWindow window,
        IReadOnlyList<TrendBucketCountRow> rawRows)
    {
        var startDate = DateOnly.FromDateTime(window.FromLocal.DateTime);
        var counts = AggregateIntoFixedArray(rawRows, MonthsInYearWindow, dayIdx =>
        {
            var eventDate = startDate.AddDays(dayIdx);
            return ((eventDate.Year - startDate.Year) * MonthsInYearWindow) + (eventDate.Month - startDate.Month);
        });

        return Enumerable.Range(0, MonthsInYearWindow)
            .Select(i => new BreakdownTrendItemResponse
            {
                BucketStart = new DateTimeOffset(startDate.AddMonths(i).ToDateTime(TimeOnly.MinValue), _offset),
                Count = counts[i]
            })
            .ToList();
    }

    private static int[] AggregateIntoFixedArray(
        IReadOnlyList<TrendBucketCountRow> rawRows,
        int targetLength,
        Func<int, int> indexMapper)
    {
        var buckets = new int[targetLength];
        foreach (var row in rawRows)
        {
            if (row.BucketIndex < 0)
            {
                continue;
            }

            var targetIndex = indexMapper(row.BucketIndex);
            if (targetIndex >= 0 && targetIndex < targetLength)
            {
                buckets[targetIndex] += row.Count;
            }
        }

        return buckets;
    }
}
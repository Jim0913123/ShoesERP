namespace RedondoMvcapp.Models;

public sealed class DateFilterViewModel
{
    public const string Today = "today";
    public const string Yesterday = "yesterday";
    public const string Last7Days = "last7";
    public const string Last30Days = "last30";
    public const string ThisWeek = "thisWeek";
    public const string LastWeek = "lastWeek";
    public const string ThisMonth = "thisMonth";
    public const string LastMonth = "lastMonth";
    public const string ThisYear = "thisYear";
    public const string Custom = "custom";

    public static readonly IReadOnlyList<(string Value, string Label)> Presets =
    [
        (Today, "Today"),
        (Yesterday, "Yesterday"),
        (Last7Days, "Last 7 Days"),
        (Last30Days, "Last 30 Days"),
        (ThisWeek, "This Week"),
        (LastWeek, "Last Week"),
        (ThisMonth, "This Month"),
        (LastMonth, "Last Month"),
        (ThisYear, "This Year"),
        (Custom, "Custom Date Range")
    ];

    public string QuickFilter { get; init; } = Last30Days;
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public string? ErrorMessage { get; init; }
    public string DateFieldLabel { get; init; } = "Date Range";

    public bool IsValid => string.IsNullOrWhiteSpace(ErrorMessage);
    public DateTime? StartDate => ResolveRange().Start;
    public DateTime? EndDateExclusive => ResolveRange().EndExclusive;

    public string DisplayText
    {
        get
        {
            if (!IsValid)
            {
                return ErrorMessage!;
            }

            var range = ResolveRange();
            var preset = Presets.FirstOrDefault(option => option.Value == QuickFilter);
            if (QuickFilter != Custom && preset != default)
            {
                return preset.Label;
            }

            if (range.Start is null && range.EndExclusive is null)
            {
                return "All Dates";
            }

            var start = range.Start?.ToString("MMM d, yyyy") ?? "Start";
            var end = range.EndExclusive?.AddDays(-1).ToString("MMM d, yyyy") ?? "Today";
            return $"{start} -> {end}";
        }
    }

    public static DateFilterViewModel FromRequest(
        string? quickFilter,
        DateTime? dateFrom,
        DateTime? dateTo,
        string dateFieldLabel = "Date Range")
    {
        var normalizedFilter = string.IsNullOrWhiteSpace(quickFilter) ? Last30Days : quickFilter;
        if (!Presets.Any(option => option.Value == normalizedFilter))
        {
            normalizedFilter = Last30Days;
        }

        var error = dateFrom.HasValue && dateTo.HasValue && dateTo.Value.Date < dateFrom.Value.Date
            ? "End date cannot be earlier than start date."
            : null;

        return new DateFilterViewModel
        {
            QuickFilter = normalizedFilter,
            DateFrom = dateFrom?.Date,
            DateTo = dateTo?.Date,
            DateFieldLabel = dateFieldLabel,
            ErrorMessage = error
        };
    }

    public IQueryable<T> Apply<T>(IQueryable<T> query, System.Linq.Expressions.Expression<Func<T, DateTime>> dateSelector)
    {
        if (!IsValid)
        {
            return query.Where(_ => false);
        }

        var range = ResolveRange();
        if (range.Start is not null)
        {
            var parameter = dateSelector.Parameters[0];
            var comparison = System.Linq.Expressions.Expression.GreaterThanOrEqual(
                dateSelector.Body,
                System.Linq.Expressions.Expression.Constant(range.Start.Value));
            query = query.Where(System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(comparison, parameter));
        }

        if (range.EndExclusive is not null)
        {
            var parameter = dateSelector.Parameters[0];
            var comparison = System.Linq.Expressions.Expression.LessThan(
                dateSelector.Body,
                System.Linq.Expressions.Expression.Constant(range.EndExclusive.Value));
            query = query.Where(System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(comparison, parameter));
        }

        return query;
    }

    private (DateTime? Start, DateTime? EndExclusive) ResolveRange()
    {
        var today = DateTime.UtcNow.Date;
        return QuickFilter switch
        {
            Today => (today, today.AddDays(1)),
            Yesterday => (today.AddDays(-1), today),
            Last7Days => (today.AddDays(-6), today.AddDays(1)),
            Last30Days => (today.AddDays(-29), today.AddDays(1)),
            ThisWeek => (StartOfWeek(today), StartOfWeek(today).AddDays(7)),
            LastWeek => (StartOfWeek(today).AddDays(-7), StartOfWeek(today)),
            ThisMonth => (new DateTime(today.Year, today.Month, 1), new DateTime(today.Year, today.Month, 1).AddMonths(1)),
            LastMonth => (new DateTime(today.Year, today.Month, 1).AddMonths(-1), new DateTime(today.Year, today.Month, 1)),
            ThisYear => (new DateTime(today.Year, 1, 1), new DateTime(today.Year + 1, 1, 1)),
            Custom => (DateFrom?.Date, DateTo?.Date.AddDays(1)),
            _ => (today.AddDays(-29), today.AddDays(1))
        };
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-diff).Date;
    }
}

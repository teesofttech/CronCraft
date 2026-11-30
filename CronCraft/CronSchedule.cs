using CronCraft.Exceptions;
using CronCraft.Models;

namespace CronCraft;

/// <summary>Previews the instants matched by Unix and Quartz cron expressions.</summary>
public static class CronSchedule
{
    /// <summary>Returns the first scheduled occurrence strictly after the given instant.</summary>
    /// <param name="cronExpression">A supported Unix or Quartz cron expression.</param>
    /// <param name="fromUtc">The exclusive starting instant. Any input offset is accepted.</param>
    /// <param name="timeZone">The timezone in which to evaluate the schedule. Defaults to UTC.</param>
    /// <returns>The occurrence with its offset in the schedule timezone.</returns>
    /// <exception cref="ArgumentException">The expression is null, empty, or whitespace.</exception>
    /// <exception cref="InvalidCronExpressionException">
    /// The expression is malformed, unsupported, or has no future occurrence.
    /// </exception>
    public static DateTimeOffset GetNextOccurrence(
        string cronExpression,
        DateTimeOffset fromUtc,
        TimeZoneInfo? timeZone = null) =>
        GetNextOccurrences(cronExpression, fromUtc, 1, timeZone)[0];

    /// <summary>Returns up to <paramref name="count"/> scheduled occurrences strictly after the given instant.</summary>
    /// <param name="cronExpression">A supported Unix or Quartz cron expression.</param>
    /// <param name="fromUtc">The exclusive starting instant. Any input offset is accepted.</param>
    /// <param name="count">The maximum number of occurrences to return. Must be positive.</param>
    /// <param name="timeZone">The timezone in which to evaluate the schedule. Defaults to UTC.</param>
    /// <returns>Unique instants ordered chronologically, with offsets in the schedule timezone.</returns>
    /// <remarks>Skipped local times are omitted. Repeated local times contribute both instants.</remarks>
    /// <exception cref="ArgumentException">The expression is null, empty, or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is less than 1.</exception>
    /// <exception cref="InvalidCronExpressionException">
    /// The expression is malformed, unsupported, or has no future occurrence.
    /// </exception>
    public static IReadOnlyList<DateTimeOffset> GetNextOccurrences(
        string cronExpression,
        DateTimeOffset fromUtc,
        int count,
        TimeZoneInfo? timeZone = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cronExpression);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        if (CronExpressionParser.IsReboot(cronExpression))
            throw new InvalidCronExpressionException(cronExpression, new CronValidationError(
                CronValidationErrorCodes.UnsupportedSyntax,
                "@reboot has no scheduled time",
                "expression",
                cronExpression));

        string expanded = CronExpressionParser.ExpandAlias(cronExpression);
        var fields = CronExpressionParser.ParseFields(expanded, useQuartzWeekdayNumbers: true);
        var pattern = new SchedulePattern(cronExpression, fields);

        var occurrences = FindOccurrences(pattern, fromUtc, count, timeZone ?? TimeZoneInfo.Utc);
        if (occurrences.Count == 0)
            throw new InvalidCronExpressionException(cronExpression, new CronValidationError(
                CronValidationErrorCodes.NoFutureOccurrence,
                "the schedule has no occurrence after the starting instant",
                "expression",
                cronExpression));

        return occurrences.AsReadOnly();
    }

    private static List<DateTimeOffset> FindOccurrences(
        SchedulePattern pattern, DateTimeOffset fromUtc, int count, TimeZoneInfo timeZone)
    {
        var offsets = GetOffsets(timeZone);
        var occurrences = new List<DateTimeOffset>(Math.Min(count, 256));
        var streams = new List<IEnumerator<long>>(offsets.Length);
        var pending = new PriorityQueue<(TimeSpan Offset, IEnumerator<long> Matches), long>();

        // Merge candidate streams in UTC order. Each offset contributes at most one
        // pending candidate, regardless of how far apart the zone's offsets are.
        try
        {
            foreach (var offset in offsets)
            {
                long startLocalTicks = Math.Max(DateTime.MinValue.Ticks, fromUtc.UtcTicks + offset.Ticks + 1);
                long endLocalTicks = Math.Min(DateTime.MaxValue.Ticks, DateTime.MaxValue.Ticks + offset.Ticks);
                var matches = pattern.GetLocalMatches(startLocalTicks, endLocalTicks).GetEnumerator();
                streams.Add(matches);
                if (matches.MoveNext())
                    pending.Enqueue((offset, matches), matches.Current - offset.Ticks);
            }

            long checkedUtcTicks = -1;
            TimeSpan offsetAtInstant = default;
            while (pending.TryDequeue(out var candidate, out long utcTicks))
            {
                if (utcTicks != checkedUtcTicks)
                {
                    offsetAtInstant = timeZone.GetUtcOffset(new DateTimeOffset(utcTicks, TimeSpan.Zero));
                    checkedUtcTicks = utcTicks;
                }

                // The actual offset rejects nonexistent wall times and distinguishes
                // the two instants that share a wall time during a rollback.
                if (offsetAtInstant == candidate.Offset)
                {
                    occurrences.Add(new DateTimeOffset(candidate.Matches.Current, candidate.Offset));
                    if (occurrences.Count == count)
                        break;
                }

                if (candidate.Matches.MoveNext())
                    pending.Enqueue(candidate, candidate.Matches.Current - candidate.Offset.Ticks);
            }
        }
        finally
        {
            foreach (var stream in streams)
                stream.Dispose();
        }

        return occurrences;
    }

    private static TimeSpan[] GetOffsets(TimeZoneInfo timeZone)
    {
        var offsets = new SortedSet<TimeSpan> { timeZone.BaseUtcOffset };
        foreach (var rule in timeZone.GetAdjustmentRules())
        {
            var standardOffset = timeZone.BaseUtcOffset + rule.BaseUtcOffsetDelta;
            offsets.Add(standardOffset);
            offsets.Add(standardOffset + rule.DaylightDelta);
        }

        return offsets.ToArray();
    }

    private sealed class SchedulePattern
    {
        private readonly int[] _months;
        private readonly int[]? _years;
        private readonly int[] _hours;
        private readonly int[] _minutes;
        private readonly int[] _seconds;
        private readonly Func<DateTime, int, bool> _matchesDayOfMonth;
        private readonly Func<DateTime, int, bool> _matchesDayOfWeek;
        private readonly bool _matchEitherDay;

        public SchedulePattern(string expression, CronExpressionParser.ParsedCronFields fields)
        {
            _seconds = fields.Second is null
                ? [0]
                : CronExpressionParser.ExpandField(expression, fields.Second, "second", 0, 59);
            _minutes = CronExpressionParser.ExpandField(expression, fields.Minute, "minute", 0, 59);
            _hours = CronExpressionParser.ExpandField(expression, fields.Hour, "hour", 0, 23);
            _months = CronExpressionParser.ExpandField(expression, fields.Month, "month", 1, 12);
            _years = fields.Year is null or "*"
                ? null
                : CronExpressionParser.ExpandField(expression, fields.Year, "year", 1970, 2099);
            _matchesDayOfMonth = BuildDayOfMonthMatcher(expression, fields.DayOfMonth);
            _matchesDayOfWeek = BuildDayOfWeekMatcher(expression, fields.DayOfWeek, fields.IsQuartz);
            _matchEitherDay = IsRestrictedDay(fields.DayOfMonth, fields.IsQuartz) &&
                IsRestrictedDay(fields.DayOfWeek, fields.IsQuartz);
        }

        public IEnumerable<long> GetLocalMatches(long startTicks, long endTicks)
        {
            if (startTicks > endTicks)
                yield break;

            var start = new DateTime(startTicks);
            var end = new DateTime(endTicks);
            var years = _years ?? Enumerable.Range(start.Year, end.Year - start.Year + 1);

            foreach (int year in years)
            {
                if (year < start.Year || year > end.Year)
                    continue;

                foreach (int month in _months)
                {
                    if (year == start.Year && month < start.Month)
                        continue;

                    int lastDay = DateTime.DaysInMonth(year, month);
                    int firstDay = year == start.Year && month == start.Month ? start.Day : 1;
                    for (int day = firstDay; day <= lastDay; day++)
                    {
                        var date = new DateTime(year, month, day);
                        if (date.Ticks > endTicks)
                            yield break;
                        if (!MatchesDate(date, lastDay))
                            continue;

                        foreach (int hour in _hours)
                        {
                            long hourTicks = date.Ticks + hour * TimeSpan.TicksPerHour;
                            if (hourTicks + TimeSpan.TicksPerHour <= startTicks)
                                continue;

                            foreach (int minute in _minutes)
                            {
                                long minuteTicks = hourTicks + minute * TimeSpan.TicksPerMinute;
                                if (minuteTicks + TimeSpan.TicksPerMinute <= startTicks)
                                    continue;

                                foreach (int second in _seconds)
                                {
                                    long ticks = minuteTicks + second * TimeSpan.TicksPerSecond;
                                    if (ticks > endTicks)
                                        yield break;
                                    if (ticks >= startTicks)
                                        yield return ticks;
                                }
                            }
                        }
                    }
                }
            }
        }

        private bool MatchesDate(DateTime date, int lastDay) => _matchEitherDay
            ? _matchesDayOfMonth(date, lastDay) || _matchesDayOfWeek(date, lastDay)
            : _matchesDayOfMonth(date, lastDay) && _matchesDayOfWeek(date, lastDay);

        private static bool IsRestrictedDay(string field, bool isQuartz)
        {
            if (isQuartz)
                return !field.Split(',', StringSplitOptions.TrimEntries).Any(part => part is "*" or "?");

            // Unix cron checks the leading character, including for ranges with steps.
            var value = field.Trim();
            return !value.StartsWith('*') && value != "?";
        }

        private static Func<DateTime, int, bool> BuildDayOfMonthMatcher(string expression, string field)
        {
            if (field == "L")
                return (date, lastDay) => date.Day == lastDay;

            if (field == "LW")
                return (date, lastDay) => date.Day == NearestWeekday(date, lastDay, lastDay);

            if (field.EndsWith('W'))
            {
                int target = int.Parse(field[..^1]);
                return (date, lastDay) => date.Day == NearestWeekday(date, Math.Min(target, lastDay), lastDay);
            }

            var days = CronExpressionParser.ExpandField(expression, field, "day-of-month", 1, 31, allowQuestionMark: true)
                .ToHashSet();
            return (date, _) => days.Contains(date.Day);
        }

        private static Func<DateTime, int, bool> BuildDayOfWeekMatcher(string expression, string field, bool isQuartz)
        {
            if (field.EndsWith('L'))
            {
                int weekday = int.Parse(field[..^1]) - 1;
                return (date, lastDay) => (int)date.DayOfWeek == weekday && date.Day + 7 > lastDay;
            }

            if (field.Contains('#'))
            {
                var parts = field.Split('#');
                int weekday = int.Parse(parts[0]) - 1;
                int occurrence = int.Parse(parts[1]);
                return (date, _) => (int)date.DayOfWeek == weekday && (date.Day - 1) / 7 + 1 == occurrence;
            }

            var days = CronExpressionParser.ExpandField(
                    expression, field, "day-of-week", 0, 7, allowQuestionMark: true, wildcardMinimum: isQuartz ? 1 : 0)
                .Select(day => isQuartz ? Math.Max(0, day - 1) : day % 7)
                .ToHashSet();
            return (date, _) => days.Contains((int)date.DayOfWeek);
        }

        private static int NearestWeekday(DateTime date, int target, int lastDay) =>
            new DateTime(date.Year, date.Month, target).DayOfWeek switch
            {
                DayOfWeek.Saturday => target == 1 ? target + 2 : target - 1,
                DayOfWeek.Sunday => target == lastDay ? target - 2 : target + 1,
                _ => target
            };
    }
}

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using CronCraft.Models;

namespace CronCraft;

/// <summary>Converts common English schedule phrases to five-field Unix cron.</summary>
public static partial class EnglishCronParser
{
    /// <summary>Attempts to convert a supported English schedule without throwing.</summary>
    /// <param name="schedule">An English interval or a daily or weekly schedule with a time.</param>
    /// <param name="cronExpression">The generated cron expression on success.</param>
    /// <param name="error">Details about the rejected input on failure.</param>
    /// <returns><see langword="true"/> when the schedule maps to a cron expression.</returns>
    public static bool TryParse(
        string? schedule,
        [NotNullWhen(true)] out string? cronExpression,
        [NotNullWhen(false)] out CronValidationError? error)
    {
        cronExpression = null;
        if (string.IsNullOrWhiteSpace(schedule))
        {
            error = new(
                schedule is null ? CronValidationErrorCodes.NullExpression : CronValidationErrorCodes.EmptyExpression,
                "Enter an English schedule.",
                "schedule",
                schedule);
            return false;
        }

        string input = schedule.Trim();
        var interval = IntervalPattern().Match(input);
        if (interval.Success)
        {
            string countText = interval.Groups["count"].Value;
            bool minutes = interval.Groups["unit"].Value.StartsWith("minute", StringComparison.OrdinalIgnoreCase);
            int cycle = minutes ? 60 : 24;
            if (!int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out int count)
                || count < 1 || count > cycle || cycle % count != 0)
            {
                error = new(
                    CronValidationErrorCodes.InvalidFieldValue,
                    minutes
                        ? "The minute interval must divide evenly into 60."
                        : "The hour interval must divide evenly into 24.",
                    "interval",
                    countText);
                return false;
            }

            string step = count == 1 ? "*" : FormattableString.Invariant($"*/{count}");
            cronExpression = minutes
                ? count == cycle ? "0 * * * *" : $"{step} * * * *"
                : count == cycle ? "0 0 * * *" : $"0 {step} * * *";
            error = null;
            return true;
        }

        var fixedSchedule = FixedSchedulePattern().Match(input);
        if (!fixedSchedule.Success)
        {
            error = new(
                CronValidationErrorCodes.UnsupportedSyntax,
                "Use a supported phrase such as 'every 15 minutes' or 'weekdays at 09:30'.",
                "schedule",
                schedule);
            return false;
        }

        var time = TimePattern().Match(fixedSchedule.Groups["time"].Value);
        if (!time.Success || !TryReadTime(time, out int hour, out int minute))
        {
            error = new(
                CronValidationErrorCodes.InvalidFieldValue,
                "Use a 24-hour time with minutes, or a time with AM or PM.",
                "time",
                fixedSchedule.Groups["time"].Value);
            return false;
        }

        string day = fixedSchedule.Groups["day"].Value.ToLowerInvariant() switch
        {
            "weekdays" => "1-5",
            "weekends" => "0,6",
            "sunday" => "0",
            "monday" => "1",
            "tuesday" => "2",
            "wednesday" => "3",
            "thursday" => "4",
            "friday" => "5",
            "saturday" => "6",
            _ => "*"
        };

        cronExpression = FormattableString.Invariant($"{minute} {hour} * * {day}");
        error = null;
        return true;
    }

    private static bool TryReadTime(Match time, out int hour, out int minute)
    {
        hour = int.Parse(time.Groups["hour"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture);
        var minutes = time.Groups["minute"];
        minute = minutes.Success
            ? int.Parse(minutes.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture)
            : 0;

        if (minute > 59)
            return false;

        var period = time.Groups["period"];
        if (!period.Success)
            return minutes.Success && hour <= 23;

        if (hour is < 1 or > 12)
            return false;

        hour = hour % 12 + (period.Value.Equals("pm", StringComparison.OrdinalIgnoreCase) ? 12 : 0);
        return true;
    }

    [GeneratedRegex(@"\Aevery\s+(?<count>[0-9]+)\s+(?<unit>minutes?|hours?)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IntervalPattern();

    [GeneratedRegex(@"\A(?:every\s+)?(?<day>daily|day|weekdays|weekends|sunday|monday|tuesday|wednesday|thursday|friday|saturday)\s+at\s+(?<time>.+)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex FixedSchedulePattern();

    [GeneratedRegex(@"\A(?<hour>[0-9]{1,2})(?::(?<minute>[0-9]{2}))?(?:\s*(?<period>am|pm))?\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TimePattern();
}

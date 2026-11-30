using System.Globalization;
using System.Text.RegularExpressions;
using CronCraft.Exceptions;
using CronCraft.Models;

namespace CronCraft;

internal static class CronExpressionParser
{
    internal readonly record struct ParsedCronFields(
        string? Second,
        string Minute,
        string Hour,
        string DayOfMonth,
        string Month,
        string DayOfWeek,
        string? Year)
    {
        public bool IsQuartz => Second is not null;
    }

    private static readonly Regex NamedValuePattern = new(
        "[A-Za-z]+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly IReadOnlyDictionary<string, string> NamedWeekdays =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["SUN"] = "0",
            ["MON"] = "1",
            ["TUE"] = "2",
            ["WED"] = "3",
            ["THU"] = "4",
            ["FRI"] = "5",
            ["SAT"] = "6"
        };

    private static readonly IReadOnlyDictionary<string, string> NamedMonths =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["JAN"] = "1",
            ["FEB"] = "2",
            ["MAR"] = "3",
            ["APR"] = "4",
            ["MAY"] = "5",
            ["JUN"] = "6",
            ["JUL"] = "7",
            ["AUG"] = "8",
            ["SEP"] = "9",
            ["OCT"] = "10",
            ["NOV"] = "11",
            ["DEC"] = "12"
        };

    private static readonly IReadOnlyDictionary<string, string> CronAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["@hourly"] = "0 * * * *",
            ["@daily"] = "0 0 * * *",
            ["@weekly"] = "0 0 * * 0",
            ["@monthly"] = "0 0 1 * *",
            ["@yearly"] = "0 0 1 1 *"
        };

    private static readonly IReadOnlyDictionary<string, string> QuartzWeekdays = NamedWeekdays
        .ToDictionary(
            pair => pair.Key,
            pair => (int.Parse(pair.Value, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture),
            StringComparer.OrdinalIgnoreCase);

    internal static bool IsReboot(string cron) => cron.Trim().Equals("@reboot", StringComparison.OrdinalIgnoreCase);

    internal static string ExpandAlias(string cron)
    {
        var trimmedCron = cron.Trim();
        if (CronAliases.TryGetValue(trimmedCron, out var expandedCron))
            return expandedCron;

        if (trimmedCron.StartsWith('@'))
        {
            int partCount = trimmedCron.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            throw new InvalidCronExpressionException(
                cron,
                $"expected 5 parts but got {partCount}",
                new CronValidationError(
                    CronValidationErrorCodes.UnsupportedSyntax,
                    $"unsupported syntax '{trimmedCron}'",
                    "expression",
                    trimmedCron));
        }

        return cron;
    }

    internal static ParsedCronFields ParseFields(string cron, bool useQuartzWeekdayNumbers = false)
    {
        var fields = ReadFields(cron);
        // The description API retains its existing weekday numbering. Quartz occurrences use
        // 1-based weekdays, including special weekday expressions accepted without seconds.
        bool quartzWeekdays = useQuartzWeekdayNumbers &&
            (fields.IsQuartz || fields.DayOfWeek.Contains('#') || fields.DayOfWeek.EndsWith('L'));
        fields = fields with
        {
            Month = NormalizeNamedValues(fields.Month, NamedMonths),
            DayOfWeek = NormalizeWeekdays(fields.DayOfWeek, quartzWeekdays)
        };

        ValidateFields(cron, fields.Minute, fields.Hour, fields.DayOfMonth, fields.Month, fields.DayOfWeek);
        if (fields.Second is not null)
            ValidateField(cron, fields.Second, "second", 0, 59);
        if (fields.Year is not null)
            ValidateField(cron, fields.Year, "year", 1970, 2099);

        return fields;
    }

    private static ParsedCronFields ReadFields(string cron)
    {
        string[] parts = cron.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 5)
        {
            return new ParsedCronFields(
                null,
                parts[0],
                parts[1],
                parts[2],
                parts[3],
                parts[4],
                null);
        }

        if (parts.Length is 6 or 7)
        {
            return new ParsedCronFields(
                parts[0],
                parts[1],
                parts[2],
                parts[3] == "?" ? "*" : parts[3],
                parts[4],
                parts[5] == "?" ? "*" : parts[5],
                parts.Length == 7 ? parts[6] : null);
        }

        throw new InvalidCronExpressionException(
            cron,
            new CronValidationError(
                CronValidationErrorCodes.InvalidPartCount,
                $"expected 5 parts but got {parts.Length}",
                "expression",
                cron));
    }

    private static void ValidateFields(
        string cron,
        string minute,
        string hour,
        string dayOfMonth,
        string month,
        string dayOfWeek)
    {
        ValidateField(cron, minute, "minute", 0, 59);
        ValidateField(cron, hour, "hour", 0, 23);
        ValidateDayOfMonth(cron, dayOfMonth);
        ValidateField(cron, month, "month", 1, 12);
        ValidateDayOfWeek(cron, dayOfWeek);
    }

    private static void ValidateDayOfMonth(string cron, string expression)
    {
        if (expression is "L" or "LW" or "?")
            return;

        if (expression.EndsWith('W') &&
            int.TryParse(expression[..^1], out var nearestWeekday) &&
            nearestWeekday is >= 1 and <= 31)
        {
            return;
        }

        ValidateField(cron, expression, "day-of-month", 1, 31, allowQuestionMark: true);
    }

    private static void ValidateDayOfWeek(string cron, string expression)
    {
        if (expression == "?")
            return;

        if (expression.Contains('#'))
        {
            var parts = expression.Split('#');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out var day) && day is >= 1 and <= 7 &&
                int.TryParse(parts[1], out var occurrence) && occurrence is >= 1 and <= 5)
            {
                return;
            }

            ThrowInvalidField(cron, "day-of-week", expression);
        }

        if (expression.EndsWith('L') &&
            int.TryParse(expression[..^1], out var lastDay) &&
            lastDay is >= 1 and <= 7)
        {
            return;
        }

        ValidateField(cron, expression, "day-of-week", 0, 7, allowQuestionMark: true);
    }

    internal static int[] ExpandField(
        string cron,
        string expression,
        string fieldName,
        int minimum,
        int maximum,
        bool allowQuestionMark = false,
        int? wildcardMinimum = null)
    {
        var values = new SortedSet<int>();
        ValidateField(cron, expression, fieldName, minimum, maximum, allowQuestionMark, values, wildcardMinimum);
        if (values.Count == 0)
            ThrowInvalidField(cron, fieldName, expression);

        return values.ToArray();
    }

    private static void ValidateField(
        string cron,
        string expression,
        string fieldName,
        int minimum,
        int maximum,
        bool allowQuestionMark = false,
        SortedSet<int>? values = null,
        int? wildcardMinimum = null)
    {
        foreach (var item in expression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (item == "*" || allowQuestionMark && item == "?")
            {
                AddRange(wildcardMinimum ?? minimum, maximum, 1);
                continue;
            }

            var stepParts = item.Split('/');
            int step = 1;
            if (stepParts.Length > 2 ||
                stepParts.Length == 2 &&
                (!int.TryParse(stepParts[1], out step) || step < 1 || step > maximum - minimum + 1))
            {
                ThrowInvalidField(cron, fieldName, expression);
            }

            var valueExpression = stepParts[0];
            if (valueExpression == "*")
            {
                AddRange(wildcardMinimum ?? minimum, maximum, step);
                continue;
            }

            var rangeParts = valueExpression.Split('-');
            if (rangeParts.Length == 1 && IsInRange(rangeParts[0], minimum, maximum, out var start))
            {
                AddRange(start, stepParts.Length == 2 ? maximum : start, step);
                continue;
            }

            if (rangeParts.Length == 2)
            {
                if (IsInRange(rangeParts[0], minimum, maximum, out start) &&
                    IsInRange(rangeParts[1], minimum, maximum, out var end) &&
                    start <= end)
                {
                    AddRange(start, end, step);
                    continue;
                }

                ThrowInvalidRange(cron, fieldName, expression);
            }

            ThrowInvalidField(cron, fieldName, expression);
        }

        if (string.IsNullOrWhiteSpace(expression))
            ThrowInvalidField(cron, fieldName, expression);

        void AddRange(int start, int end, int step)
        {
            if (values is null)
                return;

            for (int value = start; value <= end; value += step)
                values.Add(value);
        }
    }

    private static bool IsInRange(string value, int minimum, int maximum, out int parsed) =>
        int.TryParse(value, out parsed) && parsed >= minimum && parsed <= maximum;

    private static void ThrowInvalidField(string cron, string fieldName, string value) =>
        throw new InvalidCronExpressionException(
            cron,
            new CronValidationError(
                CronValidationErrorCodes.InvalidFieldValue,
                $"invalid {fieldName} value '{value}'",
                fieldName,
                value));

    private static void ThrowInvalidRange(string cron, string fieldName, string value) =>
        throw new InvalidCronExpressionException(
            cron,
            $"invalid {fieldName} value '{value}'",
            new CronValidationError(
                CronValidationErrorCodes.InvalidRange,
                $"invalid {fieldName} range '{value}'",
                fieldName,
                value));

    private static string NormalizeWeekdays(string expression, bool quartzWeekdays)
    {
        if (quartzWeekdays && expression.EndsWith('L') &&
            QuartzWeekdays.TryGetValue(expression[..^1], out var weekday))
        {
            return weekday + "L";
        }

        return NormalizeNamedValues(expression, quartzWeekdays ? QuartzWeekdays : NamedWeekdays);
    }

    private static string NormalizeNamedValues(
        string expression,
        IReadOnlyDictionary<string, string> names)
    {
        return NamedValuePattern.Replace(
            expression,
            match => names.TryGetValue(match.Value, out var value) ? value : match.Value);
    }
}

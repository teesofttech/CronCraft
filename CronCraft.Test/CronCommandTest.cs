using System.Text.Json;
using CronCraft.Extensions;
using CronCraft.Models;
using CronCraft.Tool;

namespace CronCraft.Test;

[TestClass]
public sealed class CronCommandTest
{
    [TestMethod]
    public void Explain_HonorsFormattingOptions()
    {
        const string expression = "0 4 * * MON";
        var settings = new CronSettings
        {
            Language = "fr",
            DayNameFormat = "full",
            TimeZone = "Etc/GMT-1",
            TimeFormat = "HH:mm"
        };

        var result = Run("explain", expression, "--language", "fr", "--day-format", "full",
            "--timezone", "Etc/GMT-1", "--time-format", "HH:mm");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual(expression.ToHumanReadable(settings), result.Output.TrimEnd());
        Assert.AreEqual("", result.Diagnostics);
    }

    [TestMethod]
    public void Explain_JsonWritesDescriptionToStandardOutput()
    {
        var result = Run("explain", "@daily", "--json");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        using var json = JsonDocument.Parse(result.Output);
        Assert.AreEqual(1, json.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.AreEqual("@daily".ToHumanReadable(new CronSettings()),
            json.RootElement.GetProperty("description").GetString());
    }

    [TestMethod]
    public void Validate_JsonWritesSuccessToStandardOutput()
    {
        var result = Run("validate", "*/15 * * * *", "--json");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        using var json = JsonDocument.Parse(result.Output);
        Assert.IsTrue(json.RootElement.GetProperty("valid").GetBoolean());
    }

    [TestMethod]
    public void Validate_InvalidExpressionWritesStructuredErrorToStandardError()
    {
        var result = Run("validate", "*/61 * * * *", "--json");

        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual("", result.Output);
        using var json = JsonDocument.Parse(result.Diagnostics);
        var error = json.RootElement.GetProperty("error");
        Assert.AreEqual(CronValidationErrorCodes.InvalidFieldValue, error.GetProperty("code").GetString());
        Assert.AreEqual("minute", error.GetProperty("field").GetString());
    }

    [TestMethod]
    public void Explain_InvalidTimeZoneReturnsConversionError()
    {
        var result = Run("explain", "@daily", "--timezone", "Invalid/Zone", "--json");

        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual("", result.Output);
        using var json = JsonDocument.Parse(result.Diagnostics);
        Assert.AreEqual(CronValidationErrorCodes.InvalidTimeZone,
            json.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [DataTestMethod]
    [DataRow("--language", "")]
    [DataRow("--day-format", "custom")]
    [DataRow("--time-format", "%")]
    [DataRow("--missing-option", "value")]
    public void Explain_InvalidOptionsReportUsageError(string option, string value)
    {
        var result = Run("explain", "* * * * *", option, value, "--json");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual("", result.Output);
        using var json = JsonDocument.Parse(result.Diagnostics);
        Assert.AreEqual("invalid_usage", json.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [TestMethod]
    public void Help_WritesExamplesToStandardOutput()
    {
        var result = Run("--help");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        StringAssert.Contains(result.Output, "Examples:");
        StringAssert.Contains(result.Output, "croncraft explain");
    }

    [TestMethod]
    public void Next_DefaultsToFiveRunsFromCurrentUtcTime()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 3, 7, 2, 30, 0, TimeSpan.Zero));

        var result = Run(clock, "next", "30 2 * * *");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        CollectionAssert.AreEqual(new[]
        {
            "2026-03-08T02:30:00+00:00", "2026-03-09T02:30:00+00:00",
            "2026-03-10T02:30:00+00:00", "2026-03-11T02:30:00+00:00", "2026-03-12T02:30:00+00:00"
        }, result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [TestMethod]
    public void Next_TextSkipsNonexistentLocalTime()
    {
        var result = Run("next", "30 2 * * *", "--timezone", "America/New_York",
            "--from", "2026-03-07T00:00:00Z", "--count", "2");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        CollectionAssert.AreEqual(new[] { "2026-03-07T02:30:00-05:00", "2026-03-09T02:30:00-04:00" },
            result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [TestMethod]
    public void Next_JsonPreservesBothOffsetsForRepeatedLocalTime()
    {
        var result = Run("next", "30 1 * * *", "--timezone", "America/New_York",
            "--from", "2026-11-01T01:29:59.9999999-04:00", "--count", "2", "--json");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        using var json = JsonDocument.Parse(result.Output);
        Assert.AreEqual(1, json.RootElement.GetProperty("schemaVersion").GetInt32());
        CollectionAssert.AreEqual(new[] { "2026-11-01T01:30:00-04:00", "2026-11-01T01:30:00-05:00" },
            json.RootElement.GetProperty("occurrences").EnumerateArray().Select(item => item.GetString()).ToArray());
    }

    [TestMethod]
    public void Next_ShowsOnlyRemainingRunsForFiniteQuartzSchedule()
    {
        var result = Run("next", "30 0 9 2 JAN ? 2026", "--from", "2026-01-01T00:00Z", "--count", "2");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        Assert.AreEqual("2026-01-02T09:00:30+00:00", result.Output.TrimEnd());
    }

    [TestMethod]
    public void Next_ExplicitStartTakesPrecedenceAndIsExclusive()
    {
        var clock = new FixedTimeProvider(DateTimeOffset.UnixEpoch);

        var result = Run(clock, "next", "@hourly", "--from", "2026-01-01T09:00:00+02:00", "--count", "1");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        Assert.AreEqual("2026-01-01T08:00:00+00:00", result.Output.TrimEnd());
    }

    [TestMethod]
    public void Next_AcceptsMaximumCount()
    {
        var result = Run("next", "* * * * *", "--from", "2026-01-01T00:00:00Z", "--count", "100", "--json");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        using var json = JsonDocument.Parse(result.Output);
        Assert.AreEqual(100, json.RootElement.GetProperty("occurrences").GetArrayLength());
    }

    [DataTestMethod]
    [DataRow("--from", "")]
    [DataRow("--from", "2026-03-07T00:00:00")]
    [DataRow("--from", "2026-03-07")]
    [DataRow("--from", "2026-02-30T00:00:00Z")]
    [DataRow("--from", "2026-03-07T00:00:00+15:00")]
    [DataRow("--from", "tomorrow")]
    [DataRow("--count", "0")]
    [DataRow("--count", "-1")]
    [DataRow("--count", "101")]
    [DataRow("--count", "2147483648")]
    [DataRow("--count", "1.5")]
    [DataRow("--language", "fr")]
    [DataRow("--timezone", "")]
    public void Next_InvalidArgumentsReturnUsageError(string option, string value)
    {
        var result = Run("next", "@daily", option, value, "--json");

        AssertJsonError(result, 2, "invalid_usage", null, null);
    }

    [TestMethod]
    public void Next_RejectsDuplicateOptions()
    {
        var result = Run("next", "@daily", "--count", "1", "--count", "2", "--json");

        AssertJsonError(result, 2, "invalid_usage", null, null);
    }

    [DataTestMethod]
    [DataRow("", CronValidationErrorCodes.EmptyExpression, "expression", "")]
    [DataRow("*/61 * * * *", CronValidationErrorCodes.InvalidFieldValue, "minute", "*/61")]
    [DataRow("0 9 31 FEB *", CronValidationErrorCodes.NoFutureOccurrence, "expression", "0 9 31 FEB *")]
    [DataRow("@reboot", CronValidationErrorCodes.UnsupportedSyntax, "expression", "@reboot")]
    public void Next_InvalidScheduleReturnsStructuredError(string expression, string code, string field, string value)
    {
        var result = Run("next", expression, "--from", "2026-01-01T00:00:00Z", "--json");

        AssertJsonError(result, 1, code, field, value);
    }

    [TestMethod]
    public void Next_InvalidTimeZoneReturnsStructuredError()
    {
        var result = Run("next", "@daily", "--timezone", "Invalid/Zone", "--json");

        AssertJsonError(result, 1, CronValidationErrorCodes.InvalidTimeZone, nameof(CronSettings.TimeZone), "Invalid/Zone");
    }

    [DataTestMethod]
    [DataRow("explain")]
    [DataRow("validate")]
    public void PreviewOptionsAreSpecificToNext(string command)
    {
        var result = Run(command, "@daily", "--from", "2026-01-01T00:00:00Z", "--json");

        AssertJsonError(result, 2, "invalid_usage", null, null);
    }

    [TestMethod]
    public void Next_HelpIncludesPreviewUsage()
    {
        var result = Run("next", "--help");

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("", result.Diagnostics);
        StringAssert.Contains(result.Output, "croncraft next");
        StringAssert.Contains(result.Output, "--from");
    }

    private static void AssertJsonError(
        (int ExitCode, string Output, string Diagnostics) result,
        int expectedExitCode,
        string code,
        string? field,
        string? value)
    {
        Assert.AreEqual(expectedExitCode, result.ExitCode);
        Assert.AreEqual("", result.Output);
        using var json = JsonDocument.Parse(result.Diagnostics);
        Assert.AreEqual(1, json.RootElement.GetProperty("schemaVersion").GetInt32());
        var error = json.RootElement.GetProperty("error");
        Assert.AreEqual(code, error.GetProperty("code").GetString());
        Assert.AreEqual(field, error.GetProperty("field").GetString());
        Assert.AreEqual(value, error.GetProperty("value").GetString());
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static (int ExitCode, string Output, string Diagnostics) Run(params string[] args) =>
        Run(TimeProvider.System, args);

    private static (int ExitCode, string Output, string Diagnostics) Run(TimeProvider timeProvider, params string[] args)
    {
        using var output = new StringWriter();
        using var diagnostics = new StringWriter();
        return (CronCommand.Run(args, output, diagnostics, timeProvider), output.ToString(), diagnostics.ToString());
    }
}

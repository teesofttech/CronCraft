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

    private static (int ExitCode, string Output, string Diagnostics) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var diagnostics = new StringWriter();
        return (CronCommand.Run(args, output, diagnostics), output.ToString(), diagnostics.ToString());
    }
}

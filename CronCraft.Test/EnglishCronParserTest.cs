using CronCraft.Extensions;
using CronCraft.Models;

namespace CronCraft.Test;

[TestClass]
public sealed class EnglishCronParserTest
{
    [DataTestMethod]
    [DataRow("every 15 minutes", "*/15 * * * *")]
    [DataRow("every 1 minute", "* * * * *")]
    [DataRow("every 60 minutes", "0 * * * *")]
    [DataRow("every 6 hours", "0 */6 * * *")]
    [DataRow("every 24 hours", "0 0 * * *")]
    [DataRow("daily at 9:30 AM", "30 9 * * *")]
    [DataRow("daily at 9\nAM", "0 9 * * *")]
    [DataRow("every day at 12am", "0 0 * * *")]
    [DataRow("daily at 12:05 PM", "5 12 * * *")]
    [DataRow("weekdays at 18:00", "0 18 * * 1-5")]
    [DataRow("weekends at 23:59", "59 23 * * 0,6")]
    [DataRow("  EVERY\tMonday at 9aM  ", "0 9 * * 1")]
    [DataRow("Sunday at 1:15 pm", "15 13 * * 0")]
    public void TryParse_SupportedSchedule_ReturnsValidCron(string schedule, string expected)
    {
        Assert.IsTrue(EnglishCronParser.TryParse(schedule, out var expression, out var error));
        Assert.AreEqual(expected, expression);
        Assert.IsNull(error);
        Assert.IsTrue(expression.TryValidate(out var validationError), validationError?.Message);
    }

    [DataTestMethod]
    [DataRow(null, CronValidationErrorCodes.NullExpression, "schedule")]
    [DataRow("   ", CronValidationErrorCodes.EmptyExpression, "schedule")]
    [DataRow("next Tuesday", CronValidationErrorCodes.UnsupportedSyntax, "schedule")]
    [DataRow("run every 15 minutes", CronValidationErrorCodes.UnsupportedSyntax, "schedule")]
    [DataRow("every 0 minutes", CronValidationErrorCodes.InvalidFieldValue, "interval")]
    [DataRow("every 7 minutes", CronValidationErrorCodes.InvalidFieldValue, "interval")]
    [DataRow("every 5 hours", CronValidationErrorCodes.InvalidFieldValue, "interval")]
    [DataRow("every 999999999999 hours", CronValidationErrorCodes.InvalidFieldValue, "interval")]
    [DataRow("daily at 9", CronValidationErrorCodes.InvalidFieldValue, "time")]
    [DataRow("daily at 00am", CronValidationErrorCodes.InvalidFieldValue, "time")]
    [DataRow("daily at 13pm", CronValidationErrorCodes.InvalidFieldValue, "time")]
    [DataRow("daily at 24:00", CronValidationErrorCodes.InvalidFieldValue, "time")]
    [DataRow("daily at 09:60", CronValidationErrorCodes.InvalidFieldValue, "time")]
    [DataRow("daily at 9am UTC", CronValidationErrorCodes.InvalidFieldValue, "time")]
    public void TryParse_InvalidSchedule_ReturnsStructuredError(string? schedule, string code, string field)
    {
        Assert.IsFalse(EnglishCronParser.TryParse(schedule, out var expression, out var error));
        Assert.IsNull(expression);
        Assert.IsNotNull(error);
        Assert.AreEqual(code, error.Code);
        Assert.AreEqual(field, error.Field);
    }
}

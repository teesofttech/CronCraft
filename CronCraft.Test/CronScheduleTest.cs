using System.Globalization;
using CronCraft.Exceptions;
using CronCraft.Extensions;
using CronCraft.Models;

namespace CronCraft.Test;

[TestClass]
public sealed class CronScheduleTest
{
    [TestMethod]
    public void GetNextOccurrence_ExcludesStartingInstantAndUsesItsOffset()
    {
        var from = Parse("2026-01-01T09:00:00+02:00");

        var next = CronSchedule.GetNextOccurrence("0 * * * *", from);

        Assert.IsTrue(next.EqualsExact(Parse("2026-01-01T08:00:00Z")));
    }

    [TestMethod]
    public void GetNextOccurrences_UsesScheduleTimeZoneAcrossWeekend()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        var from = Parse("2026-03-06T03:29:59Z");

        var next = CronSchedule.GetNextOccurrences("0 9 * * MON-FRI", from, 3, zone);

        AssertOccurrences(next, "2026-03-06T09:00:00+05:30", "2026-03-09T09:00:00+05:30",
            "2026-03-10T09:00:00+05:30");
    }

    [TestMethod]
    public void GetNextOccurrences_SkipsSpringForwardGap()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var from = Parse("2026-03-07T00:00:00Z");

        var next = CronSchedule.GetNextOccurrences("30 2 * * *", from, 3, zone);

        AssertOccurrences(next, "2026-03-07T02:30:00-05:00", "2026-03-09T02:30:00-04:00",
            "2026-03-10T02:30:00-04:00");
    }

    [TestMethod]
    public void GetNextOccurrences_ReturnsBothInstantsInFallOverlap()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var from = Parse("2026-11-01T00:00:00Z");

        var next = CronSchedule.GetNextOccurrences("30 1 * * *", from, 3, zone);

        AssertOccurrences(next, "2026-11-01T01:30:00-04:00", "2026-11-01T01:30:00-05:00",
            "2026-11-02T01:30:00-05:00");
    }

    [TestMethod]
    public void GetNextOccurrences_OrdersInstantsAcrossRollbackFromWithinOverlap()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var from = Parse("2026-11-01T01:15:00-04:00");

        var next = CronSchedule.GetNextOccurrences("0,30 1 * * *", from, 3, zone);

        AssertOccurrences(next, "2026-11-01T01:30:00-04:00", "2026-11-01T01:00:00-05:00",
            "2026-11-01T01:30:00-05:00");
    }

    [TestMethod]
    public void GetNextOccurrence_FindsEarlierWallTimeAfterRollback()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var from = Parse("2026-11-01T01:45:00-04:00");

        var next = CronSchedule.GetNextOccurrence("30 1 * * *", from, zone);

        Assert.IsTrue(next.EqualsExact(Parse("2026-11-01T01:30:00-05:00")));
    }

    [TestMethod]
    public void GetNextOccurrences_SupportsHalfHourDaylightSavingOverlap()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Australia/Lord_Howe");
        var from = Parse("2026-04-04T14:35:00Z");

        var next = CronSchedule.GetNextOccurrences("45 1 * * *", from, 2, zone);

        AssertOccurrences(next, "2026-04-05T01:45:00+11:00", "2026-04-05T01:45:00+10:30");
    }

    [TestMethod]
    public void GetNextOccurrence_SkipsCalendarDateRemovedByOffsetChange()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Apia");
        var from = Parse("2011-12-29T09:30:00-10:00");

        var next = CronSchedule.GetNextOccurrence("30 9 * * *", from, zone);

        Assert.IsTrue(next.EqualsExact(Parse("2011-12-31T09:30:00+14:00")));
    }

    [TestMethod]
    public void GetNextOccurrences_OrdersSecondResolutionMatchesAcrossDateLineChange()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Apia");
        var from = Parse("2011-12-29T23:59:58-10:00");

        var next = CronSchedule.GetNextOccurrences("* * * * * ?", from, 3, zone);

        AssertOccurrences(next, "2011-12-29T23:59:59-10:00", "2011-12-31T00:00:00+14:00",
            "2011-12-31T00:00:01+14:00");
    }

    [DataTestMethod]
    [DataRow("  @DAILY  ", "2026-01-01T06:00:00Z", "2026-01-02T00:00:00Z")]
    [DataRow("0-45/15 9-17 * jan,mar mon-fri", "2026-01-01T09:15:00Z", "2026-01-01T09:30:00Z")]
    [DataRow("13/20 * * * *", "2026-01-01T08:13:00Z", "2026-01-01T08:33:00Z")]
    [DataRow("0 9 29 FEB *", "2025-01-01T00:00:00Z", "2028-02-29T09:00:00Z")]
    [DataRow("0 9 1 * MON", "2026-01-01T09:00:00Z", "2026-01-05T09:00:00Z")]
    [DataRow("0 9 1 * MON", "2026-01-26T09:00:00Z", "2026-02-01T09:00:00Z")]
    [DataRow("0 9 */2 * MON", "2026-01-01T00:00:00Z", "2026-01-05T09:00:00Z")]
    [DataRow("0 9 1,* * MON", "2026-01-01T09:00:00Z", "2026-01-02T09:00:00Z")]
    [DataRow("0 9 *,1 * MON", "2026-01-01T09:00:00Z", "2026-01-05T09:00:00Z")]
    [DataRow("0 9 ? * MON", "2026-01-01T09:00:00Z", "2026-01-05T09:00:00Z")]
    [DataRow("0 9 * * 7", "2026-01-01T00:00:00Z", "2026-01-04T09:00:00Z")]
    [DataRow("0 9 ? * 2#1", "2026-01-01T00:00:00Z", "2026-01-05T09:00:00Z")]
    [DataRow("0 9 ? * 6L", "2026-01-01T00:00:00Z", "2026-01-30T09:00:00Z")]
    [DataRow("5-35/15 0 9 ? * 2", "2026-01-05T09:00:05.500Z", "2026-01-05T09:00:20Z")]
    [DataRow("5-35/15 0 9 ? * MON", "2026-01-05T09:00:35Z", "2026-01-12T09:00:05Z")]
    [DataRow("0 0 9 ? * 7", "2026-01-01T00:00:00Z", "2026-01-03T09:00:00Z")]
    [DataRow("0 0 9 ? * SUN", "2026-01-01T00:00:00Z", "2026-01-04T09:00:00Z")]
    [DataRow("0 0 9 ? * */2", "2026-01-01T00:00:00Z", "2026-01-01T09:00:00Z")]
    [DataRow("0 0 9 * * SAT 2028", "2026-01-01T00:00:00Z", "2028-01-01T09:00:00Z")]
    [DataRow("0 0 9 1 JAN ? 2027-2033/2", "2027-01-01T09:00:00Z", "2029-01-01T09:00:00Z")]
    [DataRow("0 0 9 1 JAN ? 2027/2", "2027-01-01T09:00:00Z", "2029-01-01T09:00:00Z")]
    [DataRow("0 0 9 1 JAN ? 2027,2029", "2027-01-01T09:00:00Z", "2029-01-01T09:00:00Z")]
    [DataRow("0 0 9 1 JAN ? *", "2099-01-01T09:00:00Z", "2100-01-01T09:00:00Z")]
    [DataRow("0 0 9 L FEB ?", "2028-01-01T00:00:00Z", "2028-02-29T09:00:00Z")]
    [DataRow("0 0 9 LW MAY ?", "2026-01-01T00:00:00Z", "2026-05-29T09:00:00Z")]
    [DataRow("0 0 9 1W AUG ?", "2026-01-01T00:00:00Z", "2026-08-03T09:00:00Z")]
    [DataRow("0 0 9 31W FEB ?", "2026-01-01T00:00:00Z", "2026-02-27T09:00:00Z")]
    [DataRow("0 0 9 ? * MON#5", "2026-02-01T00:00:00Z", "2026-03-30T09:00:00Z")]
    [DataRow("0 0 9 ? * SUN#1", "2026-01-01T00:00:00Z", "2026-01-04T09:00:00Z")]
    [DataRow("0 0 9 ? JAN FRIL", "2026-01-01T00:00:00Z", "2026-01-30T09:00:00Z")]
    public void GetNextOccurrence_MatchesUnixAndQuartzSchedules(string expression, string from, string expected)
    {
        var next = CronSchedule.GetNextOccurrence(expression, Parse(from));

        Assert.IsTrue(next.EqualsExact(Parse(expected)), $"Expected {expected}, got {next:O}.");
    }

    [DataTestMethod]
    [DataRow("0 0 9 ? * SUN#1", "0 0 9 ? * 1#1", DayOfWeek.Sunday)]
    [DataRow("0 0 9 ? * MON#1", "0 0 9 ? * 2#1", DayOfWeek.Monday)]
    [DataRow("0 0 9 ? * FRIL", "0 0 9 ? * 6L", DayOfWeek.Friday)]
    [DataRow("0 9 ? * MON#1", "0 9 ? * 2#1", DayOfWeek.Monday)]
    public void NamedQuartzWeekdayModifiers_AgreeAcrossDescriptionAndPreview(
        string named, string numeric, DayOfWeek expectedDay)
    {
        var settings = new CronSettings { DayNameFormat = "full" };
        Assert.IsTrue(named.TryValidate(out var error), error?.Message);
        Assert.AreEqual(numeric.ToHumanReadable(settings), named.ToHumanReadable(settings));

        var from = Parse("2026-01-01T00:00:00Z");
        var next = CronSchedule.GetNextOccurrence(named, from);

        Assert.AreEqual(expectedDay, next.DayOfWeek);
        Assert.AreEqual(CronSchedule.GetNextOccurrence(numeric, from), next);
    }

    [DataTestMethod]
    [DataRow(", 9 * * *", "minute", ",")]
    [DataRow("0,,30 9 * * *", "minute", "0,,30")]
    [DataRow("0, 9 * * *", "minute", "0,")]
    [DataRow(",30 9 * * *", "minute", ",30")]
    [DataRow("0,\t,30 9 * * *", "minute", "0,\t,30")]
    [DataRow("0 9 * JAN1 *", "month", "JAN1")]
    [DataRow("0 9 * 1JAN *", "month", "1JAN")]
    [DataRow("0 9 * JAN/MAR *", "month", "1/MAR")]
    [DataRow("0 9 * * SUN1", "day-of-week", "SUN1")]
    public void MalformedFieldTokens_AreRejectedByDescriptionAndPreview(string expression, string field, string value)
    {
        Assert.IsFalse(expression.TryValidate(out var error));
        Assert.IsNotNull(error);
        Assert.AreEqual(CronValidationErrorCodes.InvalidFieldValue, error.Code);
        Assert.AreEqual(field, error.Field);
        Assert.AreEqual(value, error.Value);

        var ex = Assert.ThrowsException<InvalidCronExpressionException>(
            () => CronSchedule.GetNextOccurrence(expression, Parse("2026-01-01T00:00:00Z")));

        Assert.AreEqual(error, ex.ValidationError);
    }

    [TestMethod]
    public void GetNextOccurrences_DeduplicatesOverlappingValuesAndSundayAliases()
    {
        var from = Parse("2026-01-03T00:00:00Z");

        var next = CronSchedule.GetNextOccurrences("0,0-30/30 9 * * 0,7,SUN", from, 3);

        AssertOccurrences(next, "2026-01-04T09:00:00Z", "2026-01-04T09:30:00Z",
            "2026-01-11T09:00:00Z");
    }

    [TestMethod]
    public void GetNextOccurrences_ReturnsRemainingMatchesForFiniteSchedule()
    {
        var from = Parse("2026-01-01T00:00:00Z");

        var next = CronSchedule.GetNextOccurrences("0 0 9 1 JAN ? 2027", from, 3);

        AssertOccurrences(next, "2027-01-01T09:00:00Z");
    }

    [TestMethod]
    public void GetNextOccurrence_AppliesYearInTheScheduleTimeZone()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        var from = Parse("2026-12-31T18:00:00Z");

        var next = CronSchedule.GetNextOccurrence("0 0 0 1 JAN ? 2027", from, zone);

        Assert.IsTrue(next.EqualsExact(Parse("2027-01-01T00:00:00+05:30")));
    }

    [DataTestMethod]
    [DataRow("* * *", CronValidationErrorCodes.InvalidPartCount)]
    [DataRow("*/61 * * * *", CronValidationErrorCodes.InvalidFieldValue)]
    [DataRow("0 0 * * 5-1", CronValidationErrorCodes.InvalidRange)]
    [DataRow("0 0 12 * * ? 2100", CronValidationErrorCodes.InvalidFieldValue)]
    [DataRow("@sometimes", CronValidationErrorCodes.UnsupportedSyntax)]
    public void GetNextOccurrence_UsesExistingValidationErrors(string expression, string expectedCode)
    {
        var from = Parse("2026-01-01T00:00:00Z");
        Assert.IsFalse(expression.TryValidate(out var error));

        var ex = Assert.ThrowsException<InvalidCronExpressionException>(
            () => CronSchedule.GetNextOccurrence(expression, from));

        Assert.AreEqual(expectedCode, ex.ValidationError.Code);
        Assert.AreEqual(error, ex.ValidationError);
    }

    [TestMethod]
    public void GetNextOccurrence_RejectsEventBasedReboot()
    {
        var ex = Assert.ThrowsException<InvalidCronExpressionException>(
            () => CronSchedule.GetNextOccurrence("@reboot", DateTimeOffset.UnixEpoch));

        Assert.AreEqual(CronValidationErrorCodes.UnsupportedSyntax, ex.ValidationError.Code);
    }

    [DataTestMethod]
    [DataRow("0 9 31 FEB *")]
    [DataRow("0 0 9 1 JAN ? 2025")]
    public void GetNextOccurrence_ReportsNoFutureMatch(string expression)
    {
        var from = Parse("2026-01-01T00:00:00Z");

        var ex = Assert.ThrowsException<InvalidCronExpressionException>(
            () => CronSchedule.GetNextOccurrence(expression, from));

        Assert.AreEqual(CronValidationErrorCodes.NoFutureOccurrence, ex.ValidationError.Code);
    }

    [TestMethod]
    public void GetNextOccurrence_ReportsNoFutureMatchAtMaximumInstant()
    {
        var ex = Assert.ThrowsException<InvalidCronExpressionException>(
            () => CronSchedule.GetNextOccurrence("* * * * *", DateTimeOffset.MaxValue));

        Assert.AreEqual(CronValidationErrorCodes.NoFutureOccurrence, ex.ValidationError.Code);
    }

    [TestMethod]
    public void GetNextOccurrence_AllowsAnInstantBeforeTheStartOfLocalCalendar()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("UTC-5", TimeSpan.FromHours(-5), "UTC-5", "UTC-5");

        var next = CronSchedule.GetNextOccurrence("0 0 * * *", DateTimeOffset.MinValue, zone);

        Assert.IsTrue(next.EqualsExact(Parse("0001-01-01T00:00:00-05:00")));
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void GetNextOccurrences_RequiresPositiveCount(int count)
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(
            () => CronSchedule.GetNextOccurrences("* * * * *", DateTimeOffset.UnixEpoch, count));
    }

    private static void AssertOccurrences(IReadOnlyList<DateTimeOffset> actual, params string[] expected)
    {
        CollectionAssert.AreEqual(expected.Select(Parse).ToArray(), actual.ToArray());
        CollectionAssert.AreEqual(expected.Select(value => Parse(value).Offset).ToArray(), actual.Select(value => value.Offset).ToArray());
    }

    private static DateTimeOffset Parse(string value) => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);
}

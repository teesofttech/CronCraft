using System.Globalization;
using CronCraft.Extensions;
using CronCraft.Models;
using CronCraft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace CronCraft.Test;

[TestClass]
public sealed class LocalizationProviderTest
{
    private static readonly SwedishLocalization Swedish = new();

    [DataTestMethod]
    [DataRow("0 9 * * MON", "full", "Varje måndag kl. 09:00")]
    [DataRow("0 9 * * MON", "short", "Varje mån kl. 09:00")]
    [DataRow("0 9 * * MON", "single", "Varje M kl. 09:00")]
    [DataRow("0 9 * * 7", "full", "Varje söndag kl. 09:00")]
    [DataRow("0 9 * * MON-FRI", "full", "Varje måndag till fredag kl. 09:00")]
    [DataRow("0 9 * * MON,WED,FRI", "full", "Varje måndag, onsdag och fredag kl. 09:00")]
    [DataRow("0 9 * JAN-MAR *", "full", "Varje dag i januari till mars kl. 09:00")]
    [DataRow("0 9 1 JAN *", "full", "Varje år den 1:a januari kl. 09:00")]
    [DataRow("0 9 1-3 * *", "full", "Varje dag från 1:a–3:e kl. 09:00")]
    [DataRow("0 0 9 ? * 2#2", "full", "Varje andra måndag i månaden kl. 09:00")]
    [DataRow("0 0,30 9 * * ?", "full", "Varje dag kl. 09:00 och 09:30")]
    [DataRow("0 0 9 * * ? 2027-2029", "full", "Varje dag kl. 09:00 under 2027 till 2029")]
    [DataRow("*/2 * * * * ?", "full", "Varannan sekund")]
    [DataRow("@reboot", "full", "Vid systemstart")]
    public void DirectProvider_ControlsLocalizedOutput(string cron, string dayFormat, string expected)
    {
        var settings = new CronSettings
        {
            Language = "SV",
            DayNameFormat = dayFormat,
            LocalizationProvider = Swedish
        };

        Assert.AreEqual(expected, cron.ToHumanReadable(settings));
    }

    [TestMethod]
    public void ExplicitTimeFormatAndCustomDayNames_TakePrecedence()
    {
        var settings = new CronSettings
        {
            Language = "sv",
            DayNameFormat = "custom",
            TimeFormat = "h:mm tt",
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(i => i.ToString(), i => $"dag {i}"),
            LocalizationProvider = Swedish
        };

        Assert.AreEqual("Varje dag 1 kl. 1:05 PM", "5 13 * * MON".ToHumanReadable(settings));
    }

    [TestMethod]
    public void MissingTranslation_FallsBackToBuiltInLanguage()
    {
        var baseline = new CronSettings { Language = "fr" };
        var partial = new CronSettings { Language = "FR", LocalizationProvider = new MinuteLocalization("fr", "Chaque minute, test") };

        Assert.AreEqual("Chaque minute, test", "* * * * *".ToHumanReadable(partial));
        Assert.AreEqual(
            "0 9 * JAN MON-FRI".ToHumanReadable(baseline),
            "0 9 * JAN MON-FRI".ToHumanReadable(partial));
        Assert.AreEqual(
            "0 0 9 ? * 2#2".ToHumanReadable(baseline),
            "0 0 9 ? * 2#2".ToHumanReadable(partial));
    }

    [TestMethod]
    public void MissingTranslationForNewLanguage_FallsBackToEnglish()
    {
        var settings = new CronSettings { Language = "sv", LocalizationProvider = new MinuteLocalization("sv", "Varje minut") };

        Assert.AreEqual("Varje minut", "* * * * *".ToHumanReadable(settings));
        Assert.AreEqual("Every hour", "@hourly".ToHumanReadable(settings));
        Assert.AreEqual("Every Mon at 09:00 AM", "0 9 * * MON".ToHumanReadable(settings));
    }

    [TestMethod]
    public void ProviderForDifferentLanguage_IsIgnored()
    {
        var settings = new CronSettings { Language = "en", LocalizationProvider = Swedish };

        Assert.AreEqual("Every Mon at 09:00 AM", "0 9 * * MON".ToHumanReadable(settings));
    }

    [TestMethod]
    public void DependencyInjection_UsesLastMatchingProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(new MinuteLocalization("sv", "första"));
        services.AddCronCraft(settings => settings.Language = "SV");
        services.AddSingleton<ICronLocalizationProvider>(new MinuteLocalization("sV", "sista"));
        services.AddSingleton<ICronLocalizationProvider>(new MinuteLocalization("en", "other"));
        using var provider = services.BuildServiceProvider();
        var service = provider.GetRequiredService<CronCraftService>();

        Assert.IsTrue(service.TryConvert("* * * * *", out var description, out var error));
        Assert.AreEqual("sista", description);
        Assert.IsNull(error);
    }

    [TestMethod]
    public void DependencyInjection_PrefersExplicitMatchingProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(new MinuteLocalization("sv", "registrerad"));
        services.AddCronCraft(settings =>
        {
            settings.Language = "sv";
            settings.LocalizationProvider = new MinuteLocalization("SV", "uttrycklig");
        });
        using var provider = services.BuildServiceProvider();

        Assert.AreEqual("uttrycklig", provider.GetRequiredService<CronCraftService>().Convert("* * * * *"));
    }

    [TestMethod]
    public void DependencyInjection_UsesRegistrationWhenExplicitProviderDoesNotMatch()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(Swedish);
        services.AddCronCraft(settings =>
        {
            settings.Language = "sv";
            settings.LocalizationProvider = new MinuteLocalization("en", "other");
        });
        using var provider = services.BuildServiceProvider();

        Assert.AreEqual("Varje mån kl. 09:00", provider.GetRequiredService<CronCraftService>().Convert("0 9 * * MON"));
    }

    [DataTestMethod]
    [DataRow("{0}", null)]
    [DataRow("Varje minut", "%")]
    public void MalformedProviderData_ReturnsInvalidSettings(string template, string? format)
    {
        var settings = new CronSettings { Language = "sv", LocalizationProvider = new MinuteLocalization("sv", template, format) };

        Assert.IsFalse("* * * * *".TryToHumanReadable(settings, out var description, out var error));
        Assert.IsNull(description);
        Assert.IsNotNull(error);
        Assert.AreEqual(CronValidationErrorCodes.InvalidSettings, error.Code);
        Assert.AreEqual(nameof(CronSettings.LocalizationProvider), error.Field);
    }

    [TestMethod]
    public void DayMaps_CannotBeUsedToChangeBuiltInData()
    {
        var settings = new CronSettings();
        DayNameProvider.GetDayMap(settings)["1"] = "changed";

        Assert.AreEqual("Every Mon at 09:00 AM", "0 9 * * MON".ToHumanReadable(settings));
    }

    private sealed record MinuteLocalization(string Language, string Template, string? DefaultTimeFormat = null)
        : ICronLocalizationProvider
    {
        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) =>
            phrase == CronPhrase.EveryMinute ? Template : null;
    }

    private sealed class SwedishLocalization : ICronLocalizationProvider
    {
        private static readonly DateTimeFormatInfo Dates = CultureInfo.GetCultureInfo("sv-SE").DateTimeFormat;
        private static readonly string[] SingleWeekdayNames = ["S", "M", "T", "O", "T", "F", "L"];

        public string Language => "sv";
        public string DefaultTimeFormat => "HH:mm";

        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) => phrase switch
        {
            CronPhrase.EveryDay => "Varje dag",
            CronPhrase.AtTime => "kl. {0}",
            CronPhrase.EveryDayAtTimes => "Varje dag kl. {0}",
            CronPhrase.EveryDayOfWeek or CronPhrase.EveryDayOfWeekRange => "Varje {0}",
            CronPhrase.EveryDayInMonth => "Varje dag i {0}",
            CronPhrase.EveryYearOnMonthDay => "Varje år den {1} {0}",
            CronPhrase.EveryDayFromDayRange => "Varje dag från {0}",
            CronPhrase.NthWeekdayOfMonth => "Varje {0} {1} i månaden",
            CronPhrase.InYears => "under {0}",
            CronPhrase.EveryXSeconds when Equals(arguments[0], "2") => "Varannan sekund",
            CronPhrase.EveryXSeconds => "Var {0}:e sekund",
            CronPhrase.AtSystemReboot => "Vid systemstart",
            _ => null
        };

        public string GetDayName(DayOfWeek day, CronDayNameFormat format) => format switch
        {
            CronDayNameFormat.Full => Dates.GetDayName(day),
            CronDayNameFormat.Single => SingleWeekdayNames[(int)day],
            _ => Dates.GetAbbreviatedDayName(day)
        };

        public string GetMonthName(int month) => Dates.GetMonthName(month);
        public string FormatOrdinal(int number) => number % 100 is not (11 or 12) && number % 10 is 1 or 2
            ? $"{number}:a"
            : $"{number}:e";
        public string? FormatOccurrence(int number) => number == 2 ? "andra" : null;
        public string FormatList(IReadOnlyList<string> values) => string.Join(", ", values.Take(values.Count - 1)) + " och " + values[^1];
        public string FormatRange(string start, string end) => $"{start} till {end}";
        public string FormatOrdinalRange(string start, string end) => $"{start}–{end}";
    }
}

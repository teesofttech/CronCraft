using CronCraft.Extensions;
using CronCraft.Models;
using CronCraft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace CronCraft.Test;

[TestClass]
public sealed class PolishLocalizationTest
{
    [DataTestMethod]
    [DataRow("* * * * *", "Co minutę")]
    [DataRow("*/1 * * * *", "Co minutę")]
    [DataRow("*/01 * * * *", "Co minutę")]
    [DataRow("*/2 * * * *", "Co 2 minuty")]
    [DataRow("*/5 * * * *", "Co 5 minut")]
    [DataRow("*/11 * * * *", "Co 11 minut")]
    [DataRow("*/12 * * * *", "Co 12 minut")]
    [DataRow("*/14 * * * *", "Co 14 minut")]
    [DataRow("*/21 * * * *", "Co 21 minut")]
    [DataRow("*/22 * * * *", "Co 22 minuty")]
    [DataRow("*/24 * * * *", "Co 24 minuty")]
    [DataRow("*/25 * * * *", "Co 25 minut")]
    [DataRow("0 * * * *", "Co godzinę")]
    [DataRow("0 * * * WED", "Co godzinę w środę")]
    [DataRow("0 */2 * * MON-FRI", "Co 2 godziny od poniedziałku do piątku")]
    [DataRow("0 */5 * * TUE", "Co 5 godzin we wtorek")]
    [DataRow("0 */21 * * *", "Co 21 godzin")]
    [DataRow("0 */22 * * *", "Co 22 godziny")]
    [DataRow("0 8-17 * * MON-FRI", "Co godzinę od 08:00 do 17:00 od poniedziałku do piątku")]
    [DataRow("0 9 * * TUE", "Co tydzień we wtorek o 09:00")]
    [DataRow("0 9 * * 0", "Co tydzień w niedzielę o 09:00")]
    [DataRow("0 9 * * 7", "Co tydzień w niedzielę o 09:00")]
    [DataRow("0 9 * * MON-FRI", "Codziennie od poniedziałku do piątku o 09:00")]
    [DataRow("0 9 * * WED-SAT", "Codziennie od środy do soboty o 09:00")]
    [DataRow("0 9 * * MON,WED,FRI", "Co tydzień w poniedziałek, w środę i w piątek o 09:00")]
    [DataRow("0 9 * * MON,WED-FRI", "Co tydzień w poniedziałek i od środy do piątku o 09:00")]
    [DataRow("15 8 * SEP TUE", "Co tydzień we wtorek we wrześniu o 08:15")]
    [DataRow("0 9 * JAN-MAR *", "Codziennie od stycznia do marca o 09:00")]
    [DataRow("0 9 * JAN,MAR *", "Codziennie w styczniu i w marcu o 09:00")]
    [DataRow("0 9 * JAN,MAR-APR *", "Codziennie w styczniu i od marca do kwietnia o 09:00")]
    [DataRow("0 9 1 JAN,JUL *", "Co roku 1 stycznia i 1 lipca o 09:00")]
    [DataRow("30 10 15 MAR *", "Co roku 15 marca o 10:30")]
    [DataRow("0 9 15 JAN-MAR *", "Co roku 15 stycznia, 15 lutego i 15 marca o 09:00")]
    [DataRow("0 9 1-3 * *", "Codziennie od 1. do 3. dnia każdego miesiąca o 09:00")]
    [DataRow("0 9 1-3,10 * *", "Codziennie od 1. do 3. dnia i 10. dnia każdego miesiąca o 09:00")]
    [DataRow("0 9 1,15 * *", "1. i 15. dnia każdego miesiąca o 09:00")]
    [DataRow("0 9 15 */2 *", "Co 2 miesiące, 15. dnia o 09:00")]
    [DataRow("0 9 15 */5 *", "Co 5 miesięcy, 15. dnia o 09:00")]
    [DataRow("0 9 15 * MON", "15. dnia każdego miesiąca i co tydzień w poniedziałek o 09:00")]
    [DataRow("5-10 9 15 * *", "Co minutę od 09:05 do 09:10, 15. dnia każdego miesiąca")]
    [DataRow("0,30 8 * * MON,WED", "Co tydzień w poniedziałek i w środę o 08:00 i 08:30")]
    [DataRow("0,30 8 * * *", "Codziennie o 08:00 i 08:30")]
    [DataRow("0,30 8 15 * *", "15. dnia każdego miesiąca o 08:00 i 08:30")]
    [DataRow("@reboot", "Przy ponownym uruchomieniu systemu")]
    [DataRow("@monthly", "1. dnia każdego miesiąca o 00:00")]
    [DataRow("0 0 9 ? * 2#1", "W pierwszy poniedziałek każdego miesiąca o 09:00")]
    [DataRow("0 0 9 ? * WED#2", "W drugą środę każdego miesiąca o 09:00")]
    [DataRow("0 0 9 ? * SUN#3", "W trzecią niedzielę każdego miesiąca o 09:00")]
    [DataRow("0 0 9 ? * FRIL", "W ostatni piątek każdego miesiąca o 09:00")]
    [DataRow("0 0 9 ? * SATL", "W ostatnią sobotę każdego miesiąca o 09:00")]
    [DataRow("0 0 9 LW * ?", "W ostatni dzień roboczy miesiąca o 09:00")]
    [DataRow("0 0 9 L * ?", "Ostatniego dnia miesiąca o 09:00")]
    [DataRow("0 0 9 15W * ?", "W dzień roboczy najbliższy 15. dniowi miesiąca o 09:00")]
    [DataRow("30 15 10 * * ?", "Codziennie o 10:15:30")]
    [DataRow("* * * * * ?", "Co sekundę")]
    [DataRow("*/22 * * * * ?", "Co 22 sekundy")]
    [DataRow("*/21 * * * * ?", "Co 21 sekund")]
    [DataRow("1 * * * * ?", "W 1. sekundzie każdej minuty")]
    [DataRow("10,20 * * * * ?", "Co minutę w 10. sekundzie i w 20. sekundzie")]
    [DataRow("10-20 * * * * ?", "Co minutę od 10. do 20. sekundy")]
    [DataRow("*/10 15 10 * * ?", "Codziennie o 10:15, co 10 sekund w tej minucie")]
    [DataRow("0 0 9 * * ? 2027", "Codziennie o 09:00 (w 2027 r.)")]
    [DataRow("0 0 9 * * ? 2024-2026", "Codziennie o 09:00 (od 2024 r. do 2026 r.)")]
    [DataRow("0 0 9 * * ? 2027/2", "Codziennie o 09:00 (co 2 lata od 2027 r.)")]
    [DataRow("0 0 9 * * ? */5", "Codziennie o 09:00 (co 5 lat)")]
    [DataRow("0 0 9 * * ? */112", "Codziennie o 09:00 (co 112 lat)")]
    public void Polish_RendersUnixAndQuartzPhrases(string cron, string expected)
    {
        var settings = new CronSettings { Language = "pl", DayNameFormat = "full" };

        Assert.AreEqual(expected, cron.ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow("pl", "full", "środa", "środę")]
    [DataRow("PL", "SHORT", "śr.", "śr.")]
    [DataRow("pL", "single", "Ś", "Ś")]
    [DataRow("Pl", "custom", "Próba {A}", "Próba {A}")]
    public void Polish_UsesConfiguredWeekdayFormat(string language, string format, string label, string inPhrase)
    {
        var settings = new CronSettings
        {
            Language = language,
            DayNameFormat = format,
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(day => day.ToString(), day => day == 3 ? "Próba {A}" : $"Dzień {day}")
        };

        Assert.AreEqual(label, DayNameProvider.GetDayMap(settings)["3"]);
        Assert.AreEqual($"Co tydzień w {inPhrase} o 09:00", "0 9 * * WED".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Polish_SingleWeekdayLabelsKeepMondayAndFridayDistinct()
    {
        var settings = new CronSettings { Language = "pl", DayNameFormat = "single" };

        Assert.AreEqual("Co tydzień w P i w Ą o 09:00", "0 9 * * MON,FRI".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Polish_CustomWeekdayRangePreservesLiteralBraces()
    {
        var settings = new CronSettings
        {
            Language = "pl",
            DayNameFormat = "custom",
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(day => day.ToString(), day => $"{{{day}}}")
        };

        Assert.AreEqual("Codziennie od {1} do {5} o 09:00", "0 9 * * MON-FRI".ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow("0 4 * * *", null, null, "Codziennie o 04:00")]
    [DataRow("0 4 * * *", "Europe/Warsaw", null, "Codziennie o 05:00")]
    [DataRow("0 4 * * *", "Europe/Warsaw", "h:mm tt", "Codziennie o 5:00 przed południem")]
    [DataRow("0 14 * * *", "Europe/Warsaw", "h:mm tt", "Codziennie o 3:00 po południu")]
    public void Polish_RespectsTimeZoneAndExplicitClockFormat(
        string cron, string? timeZone, string? timeFormat, string expected)
    {
        var settings = new CronSettings { Language = "pl", TimeZone = timeZone };
        if (timeFormat is not null)
            settings.TimeFormat = timeFormat;

        Assert.AreEqual(expected, cron.ToHumanReadable(settings));
    }

    [TestMethod]
    public void Polish_CustomProviderFallsBackWithoutDuplicatingOrdinalMarkers()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(new CustomPolish());
        services.AddCronCraft(settings => settings.Language = "PL");
        using var provider = services.BuildServiceProvider();
        var cron = provider.GetRequiredService<CronCraftService>();

        Assert.AreEqual("Przy starcie", cron.Convert("@reboot"));
        Assert.AreEqual("1. i 15. dnia każdego miesiąca o 09:00", cron.Convert("0 9 1,15 * *"));
        Assert.AreEqual("Codziennie od 1. do 3. dnia każdego miesiąca o 09:00", cron.Convert("0 9 1-3 * *"));
    }

    private sealed class CustomPolish : ICronLocalizationProvider
    {
        public string Language => "pl";

        public string FormatOrdinal(int number) => $"{number}.";

        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) =>
            phrase == CronPhrase.AtSystemReboot ? "Przy starcie" : null;
    }
}

using CronCraft.Extensions;
using CronCraft.Models;
using CronCraft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace CronCraft.Test;

[TestClass]
public sealed class HindiLocalizationTest
{
    [DataTestMethod]
    [DataRow("* * * * *", "हर मिनट")]
    [DataRow("*/1 * * * *", "हर मिनट")]
    [DataRow("*/15 * * * *", "हर 15 मिनट में")]
    [DataRow("0 * * * MON", "हर सोमवार को हर घंटे")]
    [DataRow("0 */2 * * MON-FRI", "सोमवार से शुक्रवार तक हर 2 घंटे में")]
    [DataRow("15 8 * APR WED", "अप्रैल में हर बुधवार को 08:15 बजे")]
    [DataRow("0 9 * JAN-MAR *", "जनवरी से मार्च तक हर दिन 09:00 बजे")]
    [DataRow("0 9 * JAN,MAR *", "जनवरी और मार्च में हर दिन 09:00 बजे")]
    [DataRow("0 9 * * MON-FRI", "सोमवार से शुक्रवार तक हर दिन 09:00 बजे")]
    [DataRow("0 9 * * MON,WED,FRI", "हर सप्ताह सोमवार, बुधवार और शुक्रवार को 09:00 बजे")]
    [DataRow("0 9 * * 0", "हर रविवार को 09:00 बजे")]
    [DataRow("0 9 * * 7", "हर रविवार को 09:00 बजे")]
    [DataRow("0 9 1 JAN,JUL *", "हर साल 1 जनवरी और 1 जुलाई को 09:00 बजे")]
    [DataRow("30 10 15 MAR *", "हर साल 15 मार्च को 10:30 बजे")]
    [DataRow("0 9 15 JAN-MAR *", "हर साल 15 जनवरी, 15 फ़रवरी और 15 मार्च को 09:00 बजे")]
    [DataRow("0 9 1-3 * *", "हर महीने की 1 तारीख से 3 तारीख तक हर दिन 09:00 बजे")]
    [DataRow("0 9 1,15 * *", "हर महीने की 1 और 15 तारीखों को 09:00 बजे")]
    [DataRow("0 9 15 */3 *", "हर 3 महीने में 15 तारीख को 09:00 बजे")]
    [DataRow("0 9 15 * MON", "हर महीने की 15 तारीख को और हर सोमवार को 09:00 बजे")]
    [DataRow("0 4-6 * * *", "04:00 बजे से 06:00 बजे तक हर घंटे")]
    [DataRow("0 8-17 * * MON-FRI", "सोमवार से शुक्रवार तक 08:00 बजे से 17:00 बजे तक हर घंटे")]
    [DataRow("5-10 9 15 * *", "हर महीने की 15 तारीख को 09:05 बजे से 09:10 बजे तक हर मिनट")]
    [DataRow("0,30 8 * * MON,WED", "हर सप्ताह सोमवार और बुधवार को 08:00 और 08:30 बजे")]
    [DataRow("0,30 8 15 * *", "हर महीने की 15 तारीख को 08:00 और 08:30 बजे")]
    [DataRow("0,30 8 * * *", "हर दिन 08:00 और 08:30 बजे")]
    [DataRow("@reboot", "सिस्टम के फिर से शुरू होने पर")]
    [DataRow("@daily", "हर दिन 00:00 बजे")]
    [DataRow("@monthly", "हर महीने की 1 तारीख को 00:00 बजे")]
    [DataRow("0 0 9 ? * 2#1", "हर महीने के पहले सोमवार को 09:00 बजे")]
    [DataRow("0 0 9 ? * 2#2", "हर महीने के दूसरे सोमवार को 09:00 बजे")]
    [DataRow("0 0 9 ? * 2#5", "हर महीने के पाँचवें सोमवार को 09:00 बजे")]
    [DataRow("0 0 9 ? * 2L", "हर महीने के आख़िरी सोमवार को 09:00 बजे")]
    [DataRow("0 0 9 LW * ?", "हर महीने के आख़िरी कार्यदिवस को 09:00 बजे")]
    [DataRow("0 0 9 L * ?", "हर महीने के आख़िरी दिन 09:00 बजे")]
    [DataRow("0 0 9 15W * ?", "हर महीने की 15 तारीख के सबसे नज़दीकी कार्यदिवस पर 09:00 बजे")]
    [DataRow("30 15 10 * * ?", "हर दिन 10:15:30 बजे")]
    [DataRow("* * * * * ?", "हर सेकंड")]
    [DataRow("*/10 * * * * ?", "हर 10 सेकंड में")]
    [DataRow("1 * * * * ?", "हर मिनट की शुरुआत के 1 सेकंड बाद")]
    [DataRow("10,20 * * * * ?", "हर मिनट 10 सेकंड और 20 सेकंड पर")]
    [DataRow("10-20 * * * * ?", "हर मिनट 10 सेकंड से 20 सेकंड तक")]
    [DataRow("*/10 15 10 * * ?", "हर दिन 10:15 बजे, उस मिनट में हर 10 सेकंड पर")]
    [DataRow("0 0 9 * * ? 2027", "साल 2027 में, हर दिन 09:00 बजे")]
    [DataRow("0 0 9 * * ? 2024-2026", "साल 2024 से 2026 तक, हर दिन 09:00 बजे")]
    [DataRow("0 0 9 * * ? 2027/2", "साल 2027 से हर 2 साल में, हर दिन 09:00 बजे")]
    public void Hindi_RendersUnixAndQuartzPhrases(string cron, string expected)
    {
        var settings = new CronSettings { Language = "hi", DayNameFormat = "full" };

        var description = cron.ToHumanReadable(settings);

        Assert.AreEqual(expected, description);
        Assert.IsFalse(description.Any(char.IsAsciiLetter), description);
    }

    [DataTestMethod]
    [DataRow("hi", "full", "बुधवार")]
    [DataRow("HI", "SHORT", "बुध")]
    [DataRow("hI", "single", "बु")]
    [DataRow("Hi", "custom", "Midweek")]
    public void Hindi_UsesConfiguredWeekdayFormat(string language, string format, string expected)
    {
        var settings = new CronSettings
        {
            Language = language,
            DayNameFormat = format,
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(i => i.ToString(), i => i == 3 ? "Midweek" : $"Day {i}")
        };

        Assert.AreEqual(expected, DayNameProvider.GetDayMap(settings)["3"]);
        Assert.AreEqual($"हर {expected} को 09:00 बजे", "0 9 * * WED".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Hindi_SingleWeekdayLabelsKeepFridayAndSaturdayDistinct()
    {
        var settings = new CronSettings { Language = "hi", DayNameFormat = "single" };

        Assert.AreEqual("हर सप्ताह शु और श को 09:00 बजे", "0 9 * * FRI,SAT".ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow("0 4 * * *", null, "हर दिन 04:00 बजे")]
    [DataRow("0 4 * * *", "Asia/Kolkata", "हर दिन 09:30 बजे")]
    [DataRow("0 14 * * *", "Asia/Kolkata", "हर दिन 19:30 बजे")]
    public void Hindi_RendersTimesInTheConfiguredZone(string cron, string? timeZone, string expected)
    {
        var settings = new CronSettings { Language = "hi", TimeZone = timeZone };

        var description = cron.ToHumanReadable(settings);

        Assert.AreEqual(expected, description);
    }

    [TestMethod]
    public void Hindi_UsesLocalizedDesignatorsWithExplicitClockFormat()
    {
        var settings = new CronSettings { Language = "hi", TimeFormat = "tt h:mm" };

        Assert.AreEqual("हर दिन पूर्वाह्न 9:00 बजे", "0 9 * * *".ToHumanReadable(settings));
        Assert.AreEqual("हर दिन अपराह्न 2:00 बजे", "0 14 * * *".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Hindi_CustomProviderFallsBackToHindi()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(new CustomHindi());
        services.AddCronCraft(settings =>
        {
            settings.Language = "HI";
            settings.DayNameFormat = "full";
        });
        using var provider = services.BuildServiceProvider();
        var cron = provider.GetRequiredService<CronCraftService>();

        Assert.AreEqual("शुरू होने पर", cron.Convert("@reboot"));
        Assert.AreEqual("मार्च में हर सोमवार को 09:00 बजे", cron.Convert("0 9 * MAR MON"));
    }

    private sealed class CustomHindi : ICronLocalizationProvider
    {
        public string Language => "hi";

        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) =>
            phrase == CronPhrase.AtSystemReboot ? "शुरू होने पर" : null;
    }
}

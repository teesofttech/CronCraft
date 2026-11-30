using CronCraft.Extensions;
using CronCraft.Models;
using CronCraft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace CronCraft.Test;

[TestClass]
public sealed class RussianLocalizationTest
{
    [DataTestMethod]
    [DataRow("* * * * *", "Каждую минуту")]
    [DataRow("*/1 * * * *", "Каждую минуту")]
    [DataRow("*/2 * * * *", "Раз в 2 минуты")]
    [DataRow("*/5 * * * *", "Раз в 5 минут")]
    [DataRow("*/11 * * * *", "Раз в 11 минут")]
    [DataRow("*/14 * * * *", "Раз в 14 минут")]
    [DataRow("*/21 * * * *", "Раз в 21 минуту")]
    [DataRow("*/22 * * * *", "Раз в 22 минуты")]
    [DataRow("0 * * * *", "Каждый час")]
    [DataRow("0 * * * WED", "Каждый час в среду")]
    [DataRow("0 */2 * * MON-FRI", "Раз в 2 часа с понедельника по пятницу")]
    [DataRow("0 */5 * * TUE", "Раз в 5 часов во вторник")]
    [DataRow("0 8-17 * * MON-FRI", "Еженедельно с понедельника по пятницу: Каждый час с 08:00 до 17:00")]
    [DataRow("0 9 * * TUE", "Еженедельно во вторник в 09:00")]
    [DataRow("0 9 * * SUN", "Еженедельно в воскресенье в 09:00")]
    [DataRow("0 9 * * MON-FRI", "Ежедневно с понедельника по пятницу в 09:00")]
    [DataRow("0 9 * * WED-SAT", "Ежедневно со среды по субботу в 09:00")]
    [DataRow("0 9 * * MON,WED,FRI", "Еженедельно в понедельник, в среду и в пятницу в 09:00")]
    [DataRow("0 9 * * MON,WED-FRI", "Еженедельно в понедельник и со среды по пятницу в 09:00")]
    [DataRow("15 8 * APR WED", "Еженедельно в среду в апреле в 08:15")]
    [DataRow("0 9 * JAN-MAR *", "Ежедневно с января по март в 09:00")]
    [DataRow("0 9 * JAN,MAR *", "Ежедневно в январе и в марте в 09:00")]
    [DataRow("0 9 * JAN,MAR-APR *", "Ежедневно в январе и с марта по апрель в 09:00")]
    [DataRow("0 9 1 JAN,JUL *", "Ежегодно 1 января и 1 июля в 09:00")]
    [DataRow("30 10 15 MAR *", "Ежегодно 15 марта в 10:30")]
    [DataRow("0 9 15 JAN-MAR *", "Ежегодно 15 января, 15 февраля и 15 марта в 09:00")]
    [DataRow("0 9 1-3 * *", "Ежемесячно с 1 по 3 число в 09:00")]
    [DataRow("0 9 1-3,10 * *", "Ежемесячно с 1 по 3 число и 10 числа в 09:00")]
    [DataRow("0 9 1,15 * *", "Ежемесячно 1 и 15 числа в 09:00")]
    [DataRow("0 9 15 */3 *", "Раз в 3 месяца, 15 числа в 09:00")]
    [DataRow("0 9 15 */5 *", "Раз в 5 месяцев, 15 числа в 09:00")]
    [DataRow("0 9 15 * MON", "Ежемесячно 15 числа и еженедельно в понедельник в 09:00")]
    [DataRow("5-10 9 15 * *", "Ежемесячно 15 числа: Каждую минуту с 09:05 до 09:10")]
    [DataRow("0,30 8 * * MON,WED", "Еженедельно в понедельник и в среду в 08:00 и 08:30")]
    [DataRow("0,30 8 * * *", "Ежедневно в 08:00 и 08:30")]
    [DataRow("@reboot", "При перезагрузке системы")]
    [DataRow("@monthly", "Ежемесячно 1 числа в 00:00")]
    [DataRow("0 0 9 ? * 2#1", "В первый понедельник каждого месяца в 09:00")]
    [DataRow("0 0 9 ? * 4#2", "Во вторую среду каждого месяца в 09:00")]
    [DataRow("0 0 9 ? * 1#3", "В третье воскресенье каждого месяца в 09:00")]
    [DataRow("0 0 9 ? * 6L", "В последнюю пятницу каждого месяца в 09:00")]
    [DataRow("0 0 9 LW * ?", "В последний будний день месяца в 09:00")]
    [DataRow("0 0 9 L * ?", "В последний день месяца в 09:00")]
    [DataRow("0 0 9 15W * ?", "В ближайший к 15-му числу будний день месяца в 09:00")]
    [DataRow("30 15 10 * * ?", "Ежедневно в 10:15:30")]
    [DataRow("* * * * * ?", "Каждую секунду")]
    [DataRow("*/10 * * * * ?", "Раз в 10 секунд")]
    [DataRow("*/21 * * * * ?", "Раз в 21 секунду")]
    [DataRow("1 * * * * ?", "На 1-й секунде каждой минуты")]
    [DataRow("10,20 * * * * ?", "Каждую минуту на 10-й секунде и на 20-й секунде")]
    [DataRow("10-20 * * * * ?", "Каждую минуту с 10-й по 20-ю секунду")]
    [DataRow("*/10 15 10 * * ?", "Ежедневно в 10:15, раз в 10 секунд в течение этой минуты")]
    [DataRow("0 0 9 * * ? 2027", "Ежедневно в 09:00 (в 2027 г.)")]
    [DataRow("0 0 9 * * ? 2024-2026", "Ежедневно в 09:00 (с 2024 г. по 2026 г.)")]
    [DataRow("0 0 9 * * ? 2027/2", "Ежедневно в 09:00 (раз в 2 года, начиная с 2027 года)")]
    [DataRow("0 0 9 * * ? */5", "Ежедневно в 09:00 (раз в 5 лет)")]
    public void Russian_RendersUnixAndQuartzPhrases(string cron, string expected)
    {
        var settings = new CronSettings { Language = "ru", DayNameFormat = "full" };

        var description = cron.ToHumanReadable(settings);

        Assert.AreEqual(expected, description);
        Assert.IsFalse(description.Any(char.IsAsciiLetter), description);
    }

    [DataTestMethod]
    [DataRow("ru", "full", "среда", "среду")]
    [DataRow("RU", "SHORT", "ср", "ср")]
    [DataRow("rU", "single", "С", "С")]
    [DataRow("Ru", "custom", "Mid{week}", "Mid{week}")]
    public void Russian_UsesConfiguredWeekdayFormat(string language, string format, string label, string inPhrase)
    {
        var settings = new CronSettings
        {
            Language = language,
            DayNameFormat = format,
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(i => i.ToString(), i => i == 3 ? "Mid{week}" : $"Day {i}")
        };

        Assert.AreEqual(label, DayNameProvider.GetDayMap(settings)["3"]);
        Assert.AreEqual($"Еженедельно в {inPhrase} в 09:00", "0 9 * * WED".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Russian_SingleWeekdayLabelsKeepMondayAndFridayDistinct()
    {
        var settings = new CronSettings { Language = "ru", DayNameFormat = "single" };

        Assert.AreEqual("Еженедельно в П и в Я в 09:00", "0 9 * * MON,FRI".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Russian_CustomWeekdayRangesPreserveLiteralBraces()
    {
        var settings = new CronSettings
        {
            Language = "ru",
            DayNameFormat = "custom",
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(i => i.ToString(), i => $"{{{i}}}")
        };

        Assert.AreEqual("Ежедневно с {1} по {5} в 09:00", "0 9 * * MON-FRI".ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow(null, null, "Ежедневно в 03:00")]
    [DataRow("Europe/Moscow", null, "Ежедневно в 06:00")]
    [DataRow("Europe/Moscow", "h:mm tt", "Ежедневно в 6:00 дп")]
    public void Russian_RespectsTimeZoneAndExplicitTimeFormat(string? timeZone, string? timeFormat, string expected)
    {
        var settings = new CronSettings { Language = "ru", TimeZone = timeZone };

        if (timeFormat is not null)
            settings.TimeFormat = timeFormat;

        Assert.AreEqual(expected, "0 3 * * *".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Russian_CustomProviderFallsBackToRussian()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(new CustomRussian());
        services.AddCronCraft(settings =>
        {
            settings.Language = "RU";
            settings.DayNameFormat = "full";
        });
        using var provider = services.BuildServiceProvider();
        var cron = provider.GetRequiredService<CronCraftService>();

        Assert.AreEqual("При запуске", cron.Convert("@reboot"));
        Assert.AreEqual("Еженедельно в субботу в мае в 09:00", cron.Convert("0 9 * MAY SAT"));
    }

    private sealed class CustomRussian : ICronLocalizationProvider
    {
        public string Language => "ru";

        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) =>
            phrase == CronPhrase.AtSystemReboot ? "При запуске" : null;
    }
}

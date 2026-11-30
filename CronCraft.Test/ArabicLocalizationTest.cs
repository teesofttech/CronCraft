using System.Globalization;
using CronCraft.Extensions;
using CronCraft.Models;
using CronCraft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace CronCraft.Test;

[TestClass]
public sealed class ArabicLocalizationTest
{
    [DataTestMethod]
    [DataRow("* * * * *", "كل دقيقة")]
    [DataRow("*/1 * * * *", "كل دقيقة")]
    [DataRow("*/2 * * * *", "كل دقيقتين")]
    [DataRow("*/3 * * * *", "كل 3 دقائق")]
    [DataRow("*/10 * * * *", "كل 10 دقائق")]
    [DataRow("*/11 * * * *", "كل 11 دقيقة")]
    [DataRow("0 */2 * * *", "كل ساعتين")]
    [DataRow("0 */3 * * MON-FRI", "كل 3 ساعات من الاثنين إلى الجمعة")]
    [DataRow("0 8-17 * * MON-FRI", "من الاثنين إلى الجمعة، كل ساعة من الساعة 08:00 إلى الساعة 17:00")]
    [DataRow("0 9 * * MON-FRI", "كل يوم من الاثنين إلى الجمعة عند الساعة 09:00")]
    [DataRow("0 9 * * MON,WED,FRI", "أيام الاثنين، الأربعاء والجمعة من كل أسبوع عند الساعة 09:00")]
    [DataRow("0,30 9 * * MON,WED", "أيام الاثنين والأربعاء من كل أسبوع عند الساعة 09:00 و09:30")]
    [DataRow("0 9 * MAR MON", "يوم الاثنين من كل أسبوع في مارس عند الساعة 09:00")]
    [DataRow("0 9 * JAN-MAR *", "كل يوم من يناير إلى مارس عند الساعة 09:00")]
    [DataRow("0 9 1 JAN,JUL *", "كل عام في 1 يناير و1 يوليو عند الساعة 09:00")]
    [DataRow("30 10 15 MAR *", "كل عام في 15 مارس عند الساعة 10:30")]
    [DataRow("0 9 1-3 * *", "يوميًا من اليوم 1 إلى اليوم 3 من كل شهر عند الساعة 09:00")]
    [DataRow("0 9 1,15 * *", "في الأيام 1 و15 من كل شهر عند الساعة 09:00")]
    [DataRow("0 9 15 */2 *", "كل شهرين في اليوم 15 عند الساعة 09:00")]
    [DataRow("0 9 * */11 *", "كل 11 شهرًا عند الساعة 09:00")]
    [DataRow("@reboot", "عند بدء تشغيل النظام")]
    [DataRow("@daily", "كل يوم عند الساعة 00:00")]
    [DataRow("@monthly", "في اليوم 1 من كل شهر عند الساعة 00:00")]
    [DataRow("0 0 9 ? * 2#2", "في الاثنين الثاني من كل شهر عند الساعة 09:00")]
    [DataRow("0 0 9 ? * 2L", "في آخر يوم الاثنين من كل شهر عند الساعة 09:00")]
    [DataRow("0 0 9 LW * ?", "في آخر يوم عمل من كل شهر عند الساعة 09:00")]
    [DataRow("0 0 9 L * ?", "في اليوم الأخير من كل شهر عند الساعة 09:00")]
    [DataRow("0 0 9 15W * ?", "في أقرب يوم عمل إلى اليوم 15 من كل شهر عند الساعة 09:00")]
    [DataRow("30 15 10 * * ?", "كل يوم عند الساعة 10:15:30")]
    [DataRow("*/2 * * * * ?", "كل ثانيتين")]
    [DataRow("*/5 * * * * ?", "كل 5 ثوانٍ")]
    [DataRow("10-20 * * * * ?", "من الثانية 10 إلى الثانية 20 من كل دقيقة")]
    [DataRow("10,20 * * * * ?", "عند الثانية 10 والثانية 20 من كل دقيقة")]
    [DataRow("*/10 15 10 * * ?", "كل يوم عند الساعة 10:15، كل 10 ثوانٍ خلال تلك الدقيقة")]
    [DataRow("0 0 9 * * ? 2027", "كل يوم عند الساعة 09:00، في عام 2027")]
    [DataRow("0 0 9 * * ? 2027-2029", "كل يوم عند الساعة 09:00، من عام 2027 إلى عام 2029")]
    [DataRow("0 0 9 * * ? 2027,2029", "كل يوم عند الساعة 09:00، في عام 2027 وعام 2029")]
    [DataRow("0 0 9 * * ? 2027/2", "كل يوم عند الساعة 09:00، كل سنتين ابتداءً من عام 2027")]
    [DataRow("0 0 9 * * ? */103", "كل يوم عند الساعة 09:00، كل 103 سنوات")]
    public void Arabic_RendersUnixAndQuartzPhrases(string cron, string expected)
    {
        var settings = new CronSettings { Language = "ar", DayNameFormat = "full" };
        string output = cron.ToHumanReadable(settings);

        Assert.AreEqual(expected, output);
        Assert.IsFalse(output.Any(char.IsAsciiLetter), "Found an English fragment in the Arabic output.");
        Assert.IsFalse(HasFormatControls(output), "Found a hidden formatting character.");
    }

    [DataTestMethod]
    [DataRow("ar", "full", "الاثنين")]
    [DataRow("AR", "short", "اثنين")]
    [DataRow("aR", "single", "ن")]
    [DataRow("Ar", "custom", "الصيانة")]
    public void Arabic_UsesConfiguredWeekdayFormat(string language, string format, string expected)
    {
        var settings = new CronSettings
        {
            Language = language,
            DayNameFormat = format,
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(day => day.ToString(), _ => "الصيانة")
        };

        Assert.AreEqual(expected, DayNameProvider.GetDayMap(settings)["1"]);
        Assert.AreEqual($"يوم {expected} من كل أسبوع عند الساعة 09:00", "0 9 * * MON".ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow("0")]
    [DataRow("7")]
    public void Arabic_RecognizesBothSundayValues(string weekday)
    {
        var settings = new CronSettings { Language = "ar", DayNameFormat = "full" };

        Assert.AreEqual("يوم الأحد من كل أسبوع عند الساعة 09:00", $"0 9 * * {weekday}".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Arabic_UsesWesternDigitsInArabicProcessCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            var settings = new CronSettings { Language = "AR" };

            Assert.AreEqual("كل عام في 15 مارس عند الساعة 10:30", "30 10 15 MAR *".ToHumanReadable(settings));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [TestMethod]
    public void Arabic_AppliesTimeZoneAndExplicitTimeFormat()
    {
        var settings = new CronSettings { Language = "ar", TimeZone = "Asia/Riyadh" };

        Assert.AreEqual("كل يوم عند الساعة 15:00", "0 12 * * *".ToHumanReadable(settings));
        Assert.AreEqual("كل يوم عند الساعة 12:00", "0 12 * * *".ToHumanReadable(settings, TimeZoneInfo.Utc));
        settings.TimeFormat = "h:mm tt";
        Assert.AreEqual("كل يوم عند الساعة 3:00 م", "0 12 * * *".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Arabic_PreservesCallerProvidedLatinTextAndClockOrder()
    {
        var settings = new CronSettings
        {
            Language = "ar",
            DayNameFormat = "custom",
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(day => day.ToString(), _ => "Build A")
        };

        string output = "0,30 9 * * MON".ToHumanReadable(settings);

        Assert.AreEqual("يوم Build A من كل أسبوع عند الساعة 09:00 و09:30", output);
        Assert.IsFalse(HasFormatControls(output));
    }

    [TestMethod]
    public void Arabic_CustomProviderFallsBackToArabic()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(new CustomArabic());
        services.AddCronCraft(settings =>
        {
            settings.Language = "AR";
            settings.DayNameFormat = "full";
        });
        using var provider = services.BuildServiceProvider();
        var cron = provider.GetRequiredService<CronCraftService>();

        Assert.AreEqual("عند الإقلاع", cron.Convert("@reboot"));
        Assert.AreEqual("كل يوم من الاثنين إلى الجمعة عند الساعة 09:00", cron.Convert("0 9 * * MON-FRI"));
    }

    private static bool HasFormatControls(string text) =>
        text.Any(c => char.GetUnicodeCategory(c) == UnicodeCategory.Format);

    private sealed class CustomArabic : ICronLocalizationProvider
    {
        public string Language => "ar";

        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) =>
            phrase == CronPhrase.AtSystemReboot ? "عند الإقلاع" : null;
    }
}

using System.Globalization;
using CronCraft.Extensions;
using CronCraft.Models;
using CronCraft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace CronCraft.Test;

[TestClass]
public sealed class TurkishLocalizationTest
{
    [DataTestMethod]
    [DataRow("* * * * *", "Her dakika")]
    [DataRow("*/1 * * * *", "Her dakika")]
    [DataRow("*/15 * * * *", "15 dakikada bir")]
    [DataRow("0 */2 * * *", "2 saatte bir")]
    [DataRow("0 */2 * * MON-FRI", "Pazartesi ile Cuma arasında 2 saatte bir")]
    [DataRow("0 8-17 * * MON-FRI", "Pazartesi ile Cuma arasında saat 08:00'den 17:00'ye kadar her saat")]
    [DataRow("0 4-6 * * *", "saat 04:00'ten 06:00'ya kadar her saat")]
    [DataRow("0 9 * * MON-FRI", "Pazartesi ile Cuma arasında her gün saat 09:00'da")]
    [DataRow("0 9 * * MON,WED,FRI", "Pazartesi, Çarşamba ve Cuma günleri saat 09:00'da")]
    [DataRow("0,30 8 * * MON,WED", "Pazartesi ve Çarşamba günleri saat 08:00 ve 08:30'da")]
    [DataRow("4 14 * * *", "Her gün saat 14:04'te")]
    [DataRow("15 8 * APR WED", "Nisan ayında Çarşamba günleri saat 08:15'te")]
    [DataRow("0 9 * JAN-MAR *", "Ocak ile Mart arasında her gün saat 09:00'da")]
    [DataRow("0 9 * JAN,MAR *", "Ocak ve Mart aylarında her gün saat 09:00'da")]
    [DataRow("0 9 1 JAN,JUL *", "Her yıl 1 Ocak ve 1 Temmuz tarihlerinde saat 09:00'da")]
    [DataRow("0 9 15 JAN-MAR *", "Her yıl 15 Ocak, 15 Şubat ve 15 Mart tarihlerinde saat 09:00'da")]
    [DataRow("0 9 15 JAN-FEB,JUL *", "Her yıl 15 Ocak, 15 Şubat ve 15 Temmuz tarihlerinde saat 09:00'da")]
    [DataRow("30 10 15 MAR *", "Her yıl 15 Mart tarihinde saat 10:30'da")]
    [DataRow("0 9 1-3 * *", "Her ayın 1. günü ile 3. günü arasında her gün saat 09:00'da")]
    [DataRow("0 9 1,15 * *", "Her ayın 1 ve 15. günlerinde saat 09:00'da")]
    [DataRow("0 9 15 */3 *", "3 ayda bir, ayın 15. gününde saat 09:00'da")]
    [DataRow("@reboot", "Sistem başlatıldığında")]
    [DataRow("@daily", "Her gün saat 00:00'da")]
    [DataRow("@monthly", "Her ayın 1. gününde saat 00:00'da")]
    [DataRow("0 0 9 ? * 2#2", "Her ayın ikinci Pazartesi günü saat 09:00'da")]
    [DataRow("0 0 9 ? * 2L", "Her ayın son Pazartesi günü saat 09:00'da")]
    [DataRow("0 0 9 LW * ?", "Her ayın hafta içine denk gelen son gününde saat 09:00'da")]
    [DataRow("0 0 9 L * ?", "Her ayın son gününde saat 09:00'da")]
    [DataRow("0 0 9 15W * ?", "Her ayın 15. gününe en yakın hafta içi gününde saat 09:00'da")]
    [DataRow("30 15 10 * * ?", "Her gün saat 10:15:30'da")]
    [DataRow("8 0 9 * * ?", "Her gün saat 09:00:08'de")]
    [DataRow("*/10 * * * * ?", "10 saniyede bir")]
    [DataRow("10,20 * * * * ?", "Her dakika 10. saniye ve 20. saniyede")]
    [DataRow("10-20 * * * * ?", "Her dakika 10. saniye ile 20. saniye arasında")]
    [DataRow("*/10 15 10 * * ?", "Her gün saat 10:15'te başlayan bir dakika boyunca 10 saniyede bir")]
    [DataRow("0 0 9 * * ? 2027", "Her gün saat 09:00'da (2027'de)")]
    [DataRow("0 0 9 * * ? 2024-2026", "Her gün saat 09:00'da (2024'ten 2026'ya kadar)")]
    [DataRow("0 0 9 * * ? 2027/2", "Her gün saat 09:00'da (2027'den itibaren 2 yılda bir)")]
    public void Turkish_RendersUnixAndQuartzPhrases(string cron, string expected)
    {
        var settings = new CronSettings { Language = "tr", DayNameFormat = "full" };

        Assert.AreEqual(expected, cron.ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow("tr", "full", "Çarşamba")]
    [DataRow("TR", "short", "Çar")]
    [DataRow("tR", "single", "Ç")]
    [DataRow("Tr", "custom", "Tatil günü")]
    public void Turkish_UsesConfiguredWeekdayFormat(string language, string format, string expected)
    {
        var settings = new CronSettings
        {
            Language = language,
            DayNameFormat = format,
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(i => i.ToString(), _ => "Tatil günü")
        };

        Assert.AreEqual(expected, DayNameProvider.GetDayMap(settings)["3"]);
        Assert.AreEqual($"{expected} günleri saat 09:00'da", "0 9 * * WED".ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow("")]
    [DataRow("tr-TR")]
    public void Turkish_UsesCultureIndependentCronTokensAndSettings(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var settings = new CronSettings { Language = "TR", DayNameFormat = "SINGLE" };

            Assert.AreEqual("Nisan ayında C günleri saat 09:00'da", "0 9 * apr fri".ToHumanReadable(settings));
            Assert.AreEqual("Nisan ayında C günleri saat 09:00'da", "0 9 * APR FRI".ToHumanReadable(settings));
            settings.DayNameFormat = "full";
            Assert.AreEqual("Salı günleri saat 09:00'da", "0 9 * * TUE".ToHumanReadable(settings));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [TestMethod]
    public void Turkish_UsesTimeZoneAndExplicitTimeFormat()
    {
        var turkeyTime = TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "TRT", "TRT");
        var settings = new CronSettings { Language = "tr", TimeZone = "Asia/Seoul" };

        Assert.AreEqual("Her gün saat 13:00'te", "0 4 * * *".ToHumanReadable(settings));
        Assert.AreEqual("Her gün saat 07:00'de", "0 4 * * *".ToHumanReadable(settings, turkeyTime));
        settings.TimeFormat = "HH.mm";
        Assert.AreEqual("Her gün saat 07.00'de", "0 4 * * *".ToHumanReadable(settings, turkeyTime));
        settings.TimeFormat = "tt h:mm";
        Assert.AreEqual("Her gün saat ÖS 1:00'de", "0 4 * * *".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Turkish_CustomProviderFallsBackToTurkish()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(new CustomTurkish());
        services.AddCronCraft(settings =>
        {
            settings.Language = "TR";
            settings.DayNameFormat = "full";
        });
        using var provider = services.BuildServiceProvider();
        var cron = provider.GetRequiredService<CronCraftService>();

        Assert.AreEqual("Açılışta", cron.Convert("@reboot"));
        Assert.AreEqual("Mart ayında Pazartesi günleri saat 09:00'da", cron.Convert("0 9 * MAR MON"));
    }

    [DataTestMethod]
    [DataRow("0 9 1 * *", "Her ayın 1. gününde saat 09:00'da")]
    [DataRow("0 9 1,15 * *", "Her ayın 1. ve 15. günlerinde saat 09:00'da")]
    [DataRow("0 9 1-3 * *", "Her ayın 1. günü ile 3. günü arasında her gün saat 09:00'da")]
    [DataRow("0 0 9 15W * ?", "Her ayın 15. gününe en yakın hafta içi gününde saat 09:00'da")]
    public void Turkish_PreservesOrdinalsFromPartialProviders(string cron, string expected)
    {
        var settings = new CronSettings { Language = "tr", LocalizationProvider = new CustomTurkishOrdinals() };

        Assert.AreEqual(expected, cron.ToHumanReadable(settings));
    }

    private sealed class CustomTurkishOrdinals : ICronLocalizationProvider
    {
        public string Language => "tr";

        public string FormatOrdinal(int number) => $"{number}.";
    }

    private sealed class CustomTurkish : ICronLocalizationProvider
    {
        public string Language => "tr";

        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) =>
            phrase == CronPhrase.AtSystemReboot ? "Açılışta" : null;
    }
}

using CronCraft.Extensions;
using CronCraft.Models;
using CronCraft.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace CronCraft.Test;

[TestClass]
public sealed class KoreanLocalizationTest
{
    [DataTestMethod]
    [DataRow("* * * * *", "매분")]
    [DataRow("*/1 * * * *", "매분")]
    [DataRow("*/15 * * * *", "15분마다")]
    [DataRow("0 */2 * * *", "2시간마다")]
    [DataRow("0 */2 * * MON-FRI", "매주 월요일부터 금요일까지 2시간마다")]
    [DataRow("0 8-17 * * MON-FRI", "매주 월요일부터 금요일까지 08:00부터 17:00까지 매시간")]
    [DataRow("0 9 * * MON,WED,FRI", "매주 월요일, 수요일 및 금요일 09:00에")]
    [DataRow("0,30 9 * * MON,WED", "매주 월요일 및 수요일 09:00 및 09:30에")]
    [DataRow("0 9 * MAR MON", "3월 중 매주 월요일 09:00에")]
    [DataRow("0 9 * JAN-MAR *", "1월부터 3월까지 매일 09:00에")]
    [DataRow("0 9 1 JAN,JUL *", "매년 1월 1일 및 7월 1일 09:00에")]
    [DataRow("30 10 15 MAR *", "매년 3월 15일 10:30에")]
    [DataRow("0 9 1-3 * *", "매월 1일부터 3일까지 매일 09:00에")]
    [DataRow("0 9 15 */3 *", "3개월마다 15일 09:00에")]
    [DataRow("@reboot", "시스템 시작 시")]
    [DataRow("@daily", "매일 00:00에")]
    [DataRow("@monthly", "매월 1일 00:00에")]
    [DataRow("0 0 9 ? * 2#2", "매월 두 번째 월요일 09:00에")]
    [DataRow("0 0 9 ? * 2L", "매월 마지막 월요일 09:00에")]
    [DataRow("0 0 9 LW * ?", "매월 마지막 평일 09:00에")]
    [DataRow("0 0 9 L * ?", "매월 마지막 날 09:00에")]
    [DataRow("0 0 9 15W * ?", "매월 15일에 가장 가까운 평일 09:00에")]
    [DataRow("30 15 10 * * ?", "매일 10:15:30에")]
    [DataRow("*/10 * * * * ?", "10초마다")]
    [DataRow("10-20 * * * * ?", "매분 10초부터 20초까지")]
    [DataRow("10,20 * * * * ?", "매분 10초 및 20초에")]
    [DataRow("*/10 15 10 * * ?", "매일 10:15에 시작하는 1분 동안 10초마다")]
    [DataRow("0 0 9 * * ? 2027", "2027년에 매일 09:00에")]
    [DataRow("0 0 9 * * ? 2027-2029", "2027년부터 2029년까지 매일 09:00에")]
    [DataRow("0 0 9 * * ? 2027,2029", "2027년 및 2029년에 매일 09:00에")]
    [DataRow("0 0 9 * * ? 2027/2", "2027년부터 2년마다 매일 09:00에")]
    public void Korean_RendersUnixAndQuartzPhrases(string cron, string expected)
    {
        var settings = new CronSettings { Language = "ko", DayNameFormat = "full" };

        Assert.AreEqual(expected, cron.ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow("ko", "full", "월요일")]
    [DataRow("KO", "short", "월")]
    [DataRow("kO", "single", "월")]
    [DataRow("Ko", "custom", "휴무일")]
    public void Korean_UsesConfiguredWeekdayFormat(string language, string format, string expected)
    {
        var settings = new CronSettings
        {
            Language = language,
            DayNameFormat = format,
            CustomDayMappings = Enumerable.Range(0, 8).ToDictionary(day => day.ToString(), _ => "휴무일")
        };

        Assert.AreEqual(expected, DayNameProvider.GetDayMap(settings)["1"]);
        Assert.AreEqual($"매주 {expected} 09:00에", "0 9 * * MON".ToHumanReadable(settings));
    }

    [DataTestMethod]
    [DataRow("0", "일요일")]
    [DataRow("7", "일요일")]
    public void Korean_RecognizesBothSundayValues(string field, string day)
    {
        var settings = new CronSettings { Language = "KO", DayNameFormat = "full" };

        Assert.AreEqual($"매주 {day} 09:00에", $"0 9 * * {field}".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Korean_AppliesTimeZoneAndExplicitTimeFormat()
    {
        var settings = new CronSettings { Language = "ko", TimeZone = "Asia/Seoul" };

        Assert.AreEqual("매일 13:00에", "0 4 * * *".ToHumanReadable(settings));
        Assert.AreEqual("매일 04:00에", "0 4 * * *".ToHumanReadable(settings, TimeZoneInfo.Utc));
        settings.TimeFormat = "tt h:mm";
        Assert.AreEqual("매일 오후 1:00에", "0 4 * * *".ToHumanReadable(settings));
    }

    [TestMethod]
    public void Korean_CustomProviderFallsBackToKorean()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICronLocalizationProvider>(new CustomKorean());
        services.AddCronCraft(settings =>
        {
            settings.Language = "KO";
            settings.DayNameFormat = "full";
        });
        using var provider = services.BuildServiceProvider();
        var cron = provider.GetRequiredService<CronCraftService>();

        Assert.AreEqual("부팅 시 실행", cron.Convert("@reboot"));
        Assert.AreEqual("매주 월요일부터 금요일까지 09:00에", cron.Convert("0 9 * * MON-FRI"));
        Assert.AreEqual("매년 3월 15일 09:00에", cron.Convert("0 9 15 MAR *"));
    }

    private sealed class CustomKorean : ICronLocalizationProvider
    {
        public string Language => "ko";

        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) =>
            phrase == CronPhrase.AtSystemReboot ? "부팅 시 실행" : null;
    }
}

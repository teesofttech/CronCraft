using System.Globalization;
using static CronCraft.Providers.CronPhrase;

namespace CronCraft.Providers;

internal sealed class KoreanLocalizationProvider : ICronLocalizationProvider
{
    internal static readonly KoreanLocalizationProvider Instance = new();

    // Keep explicit 12-hour formats localized even in globalization-invariant hosts.
    internal static readonly DateTimeFormatInfo ClockFormat = DateTimeFormatInfo.ReadOnly(
        new DateTimeFormatInfo { AMDesignator = "오전", PMDesignator = "오후" });

    private static readonly string[] Weekdays = ["일", "월", "화", "수", "목", "금", "토"];

    private KoreanLocalizationProvider()
    {
    }

    public string Language => "ko";
    public string DefaultTimeFormat => "HH:mm";

    public string GetDayName(DayOfWeek day, CronDayNameFormat format) =>
        format == CronDayNameFormat.Full ? $"{Weekdays[(int)day]}요일" : Weekdays[(int)day];

    public string GetMonthName(int month) => $"{month}월";
    public string FormatOrdinal(int number) => $"{number}일";
    public string FormatOccurrence(int number) => number switch
    {
        1 => "첫 번째",
        2 => "두 번째",
        3 => "세 번째",
        4 => "네 번째",
        5 => "다섯 번째",
        _ => $"{number}번째"
    };

    public string FormatList(IReadOnlyList<string> values) =>
        string.Join(", ", values.Take(values.Count - 1)) + " 및 " + values[^1];

    public string FormatRange(string start, string end) => $"{start}부터 {end}까지";

    public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) => phrase switch
    {
        EveryDay => "매일",
        EveryMinute => "매분",
        EverySecond => "매초",
        EveryXSeconds => "{0}초마다",
        AtSecondOfEveryMinute => "매분 {0}초에",
        AtSecondsOfEveryMinute => EndsWithRange(arguments) ? "매분 {0}" : "매분 {0}에",
        AtSecond => "({0}초)",
        AtSeconds => "({0})",
        EverySecondDuringSchedule => "{0} 시작하는 1분 동안 매초",
        EveryXSecondsDuringSchedule => "{0} 시작하는 1분 동안 {1}초마다",
        EveryHour => "매시간",
        EveryHourOn => EndsWithRange(arguments) ? "매주 {0} 매시간" : "매주 {0}에 매시간",
        EveryMonth => "매월",
        AtSystemReboot => "시스템 시작 시",
        AtTime => "{0}에",
        EveryXMinutes => "{0}분마다",
        EveryXHours => "{0}시간마다",
        EveryXHoursOn => EndsWithRange(arguments, 1) ? "매주 {1} {0}시간마다" : "매주 {1}에 {0}시간마다",
        EveryMonthOnDay => "매월 {0}",
        EveryYearOnMonthDay => "매년 {0} {1}",
        EveryYearOnDates => "매년 {0}",
        MonthAndDay => "{0} {1}",
        EveryDayInMonth => EndsWithRange(arguments) ? "{0} 매일" : "{0}에는 매일",
        EveryXMonths => "{0}개월마다",
        OnDayAndWeek => "매월 {0} 및 매주 {1}",
        EveryDayOfWeek or EveryDayOfWeekRange => "매주 {0}",
        EveryDayOfWeekInMonth => EndsWithRange(arguments, 1) ? "{1} 매주 {0}" : "{1} 중 매주 {0}",
        EveryXMonthsOnDay => "{0}개월마다 {1}",
        EveryHourFromTo => "{0}부터 {1}까지 매시간",
        EveryMinuteFromTo => "{0}부터 {1}까지 매분",
        EveryDayAtTimes => "매일 {0}에",
        AtTimesOnDays => "매주 {1} {0}에",
        AtTimesOnDaysOfMonth => "매월 {1} {0}에",
        TimePatternOnDays => "매주 {1} {0}",
        TimePatternOnDaysOfMonth => "매월 {1} {0}",
        EveryDayFromDayRange => "매월 {0} 매일",
        NthWeekdayOfMonth => "매월 {0} {1}",
        LastDayOfWeekInMonth => "매월 마지막 {0}",
        LastWeekdayOfMonth => "매월 마지막 평일",
        LastDayOfMonth => "매월 마지막 날",
        NearestWeekdayToDay => "매월 {0}에 가장 가까운 평일",
        InYears => EndsWithRange(arguments) ? "{0}" : "{0}에",
        EveryXYears => "{0}년마다",
        EveryXYearsStartingIn => "{1}년부터 {0}년마다",
        ScheduleWithYearConstraint => "{1} {0}",
        YearValue => "{0}년",
        SecondValue => "{0}초",
        DayFieldValue => "요일 값 {0}",
        Days => "요일",
        _ => null
    };

    private static bool EndsWithRange(IReadOnlyList<object> arguments, int index = 0) =>
        arguments[index] is string value && value.EndsWith("까지", StringComparison.Ordinal);
}

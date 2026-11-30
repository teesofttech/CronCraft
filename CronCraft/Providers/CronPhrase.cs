namespace CronCraft.Providers;

/// <summary>Identifies a template that a localization provider can override.</summary>
public enum CronPhrase
{
    /// <summary>English template: Every day.</summary>
    EveryDay = 0,

    /// <summary>English template: Every minute.</summary>
    EveryMinute = 1,

    /// <summary>English template: Every second.</summary>
    EverySecond = 2,

    /// <summary>English template: Every {0} seconds.</summary>
    EveryXSeconds = 3,

    /// <summary>English template: At second {0} of every minute.</summary>
    AtSecondOfEveryMinute = 4,

    /// <summary>English template: At seconds {0} of every minute.</summary>
    AtSecondsOfEveryMinute = 5,

    /// <summary>English template: At second {0}.</summary>
    AtSecond = 6,

    /// <summary>English template: At seconds {0}.</summary>
    AtSeconds = 7,

    /// <summary>English template: {0}, every second during that scheduled minute.</summary>
    EverySecondDuringSchedule = 8,

    /// <summary>English template: {0}, every {1} seconds during that scheduled minute.</summary>
    EveryXSecondsDuringSchedule = 9,

    /// <summary>English template: Every hour.</summary>
    EveryHour = 10,

    /// <summary>English template: Every hour on {0}.</summary>
    EveryHourOn = 11,

    /// <summary>English template: Every month.</summary>
    EveryMonth = 12,

    /// <summary>English template: At system reboot.</summary>
    AtSystemReboot = 13,

    /// <summary>English template: At {0}.</summary>
    AtTime = 14,

    /// <summary>English template: Every {0} minutes.</summary>
    EveryXMinutes = 15,

    /// <summary>English template: Every {0} hours.</summary>
    EveryXHours = 16,

    /// <summary>English template: Every {0} hours on {1}.</summary>
    EveryXHoursOn = 17,

    /// <summary>English template: Every month on the {0}.</summary>
    EveryMonthOnDay = 18,

    /// <summary>English template: Every year on {0} {1}, with month {0} and day ordinal {1}.</summary>
    EveryYearOnMonthDay = 19,

    /// <summary>English template: Every year on {0}.</summary>
    EveryYearOnDates = 20,

    /// <summary>English template: {0} {1}, with month {0} and day ordinal {1}.</summary>
    MonthAndDay = 21,

    /// <summary>English template: Every day in {0}.</summary>
    EveryDayInMonth = 22,

    /// <summary>English template: Every {0} months.</summary>
    EveryXMonths = 23,

    /// <summary>English template: On {0} and {1}, with day ordinals {0} and weekdays {1}.</summary>
    OnDayAndWeek = 24,

    /// <summary>English template: Every {0}.</summary>
    EveryDayOfWeek = 25,

    /// <summary>English template: Every {0}.</summary>
    EveryDayOfWeekRange = 26,

    /// <summary>English template: Every {0} in {1}.</summary>
    EveryDayOfWeekInMonth = 27,

    /// <summary>English template: Every {0} months on the {1}.</summary>
    EveryXMonthsOnDay = 28,

    /// <summary>English template: Every hour from {0} to {1}.</summary>
    EveryHourFromTo = 29,

    /// <summary>English template: Every minute from {0} to {1}.</summary>
    EveryMinuteFromTo = 30,

    /// <summary>English template: Every day at {0}.</summary>
    EveryDayAtTimes = 31,

    /// <summary>English template: At {0} on {1}.</summary>
    AtTimesOnDays = 32,

    /// <summary>English template: At {0} on the {1} of every month.</summary>
    AtTimesOnDaysOfMonth = 33,

    /// <summary>English template: {0} on {1}.</summary>
    TimePatternOnDays = 34,

    /// <summary>English template: {0} on the {1} of every month.</summary>
    TimePatternOnDaysOfMonth = 35,

    /// <summary>English template: Every day from the {0}.</summary>
    EveryDayFromDayRange = 36,

    /// <summary>English template: Every {0} {1} of the month.</summary>
    NthWeekdayOfMonth = 37,

    /// <summary>English template: Last {0} of the month.</summary>
    LastDayOfWeekInMonth = 38,

    /// <summary>English template: Last weekday of the month.</summary>
    LastWeekdayOfMonth = 39,

    /// <summary>English template: Last day of the month.</summary>
    LastDayOfMonth = 40,

    /// <summary>English template: Nearest weekday to the {0} of the month.</summary>
    NearestWeekdayToDay = 41,

    /// <summary>English template: In {0}.</summary>
    InYears = 42,

    /// <summary>English template: Every {0} years.</summary>
    EveryXYears = 43,

    /// <summary>English template: Every {0} years starting in {1}.</summary>
    EveryXYearsStartingIn = 44,

    /// <summary>Combines schedule description {0} with localized year constraint {1}.</summary>
    ScheduleWithYearConstraint = 45,

    /// <summary>Formats a single year value {0} before it is included in a range or list.</summary>
    YearValue = 46,

    /// <summary>Formats a single second value {0} before it is included in a range or list.</summary>
    SecondValue = 47,

    /// <summary>Formats a weekday field value {0} without a matching weekday display name.</summary>
    DayFieldValue = 48,

    /// <summary>Fallback label for an empty list of weekday names.</summary>
    Days = 49,
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SeasonalLibraryArt.Dates
{
    /// <summary>Turns a <see cref="DateRule"/> into actual Gregorian dates.</summary>
    public static class DateRuleEvaluator
    {
        private static readonly ChineseLunisolarCalendar Chinese = new ChineseLunisolarCalendar();
        private static readonly UmAlQuraCalendar Hijri = new UmAlQuraCalendar();
        private static readonly HebrewCalendar Hebrew = new HebrewCalendar();

        /// <summary>
        /// All dates the rule produces whose base date (before the offset) falls in the given Gregorian year.
        /// Usually one date, but lunar calendars can hit a Gregorian year twice (the Islamic year is ~354 days)
        /// or not at all (outside the calendar's supported range).
        /// </summary>
        public static IReadOnlyList<DateTime> Resolve(DateRule rule, int year)
        {
            if (rule == null || year < 1901 || year > 2199)
            {
                return Array.Empty<DateTime>();
            }

            IEnumerable<DateTime> bases;
            switch (rule.Type)
            {
                case DateRuleTypes.Easter:
                    bases = new[] { WesternEaster(year) };
                    break;
                case DateRuleTypes.OrthodoxEaster:
                    bases = new[] { OrthodoxEaster(year) };
                    break;
                case DateRuleTypes.NthWeekday:
                    bases = new[] { NthWeekday(year, rule.Month, rule.Weekday, rule.Nth) };
                    break;
                case DateRuleTypes.WeekdayOnOrAfter:
                    bases = new[] { NextWeekday(FixedDate(year, rule.Month, rule.Day), rule.Weekday) };
                    break;
                case DateRuleTypes.Lunar:
                    bases = LunarDates(rule.Calendar, rule.Month, rule.Day, year);
                    break;
                default:
                    bases = new[] { FixedDate(year, rule.Month, rule.Day) };
                    break;
            }

            return bases.Select(d => d.AddDays(rule.OffsetDays)).OrderBy(d => d).ToList();
        }

        /// <summary>Western Easter Sunday (anonymous Gregorian algorithm).</summary>
        public static DateTime WesternEaster(int year)
        {
            int a = year % 19;
            int b = year / 100;
            int c = year % 100;
            int d = b / 4;
            int e = b % 4;
            int f = (b + 8) / 25;
            int g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30;
            int i = c / 4;
            int k = c % 4;
            int l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31;
            int day = ((h + l - 7 * m + 114) % 31) + 1;
            return new DateTime(year, month, day);
        }

        /// <summary>Orthodox Easter Sunday (Meeus' Julian algorithm, converted to the Gregorian calendar).</summary>
        public static DateTime OrthodoxEaster(int year)
        {
            int a = year % 4;
            int b = year % 7;
            int c = year % 19;
            int d = (19 * c + 15) % 30;
            int e = (2 * a + 4 * b - d + 34) % 7;
            int month = (d + e + 114) / 31;
            int day = ((d + e + 114) % 31) + 1;

            // Julian → Gregorian: 13 days in 1900-2099, 14 days in 2100-2199.
            int shift = year < 2100 ? 13 : 14;
            return new DateTime(year, month, day).AddDays(shift);
        }

        /// <summary>The given day of the month, clamped to the month's length (29 Feb → 28 Feb in common years).</summary>
        public static DateTime FixedDate(int year, int month, int day)
        {
            month = Clamp(month, 1, 12);
            day = Clamp(day, 1, DateTime.DaysInMonth(year, month));
            return new DateTime(year, month, day);
        }

        /// <summary>The n-th weekday of a month (1-5), or the last one for n = -1. A missing 5th becomes the last.</summary>
        public static DateTime NthWeekday(int year, int month, int weekday, int nth)
        {
            month = Clamp(month, 1, 12);
            weekday = Clamp(weekday, 0, 6);

            if (nth < 0)
            {
                var last = new DateTime(year, month, DateTime.DaysInMonth(year, month));
                int back = ((int)last.DayOfWeek - weekday + 7) % 7;
                return last.AddDays(-back);
            }

            var first = NextWeekday(new DateTime(year, month, 1), weekday);
            var result = first.AddDays(7 * (Clamp(nth, 1, 5) - 1));
            while (result.Month != month)
            {
                result = result.AddDays(-7);
            }

            return result;
        }

        /// <summary>The first date on or after <paramref name="date"/> that falls on <paramref name="weekday"/>.</summary>
        public static DateTime NextWeekday(DateTime date, int weekday)
        {
            int forward = (Clamp(weekday, 0, 6) - (int)date.DayOfWeek + 7) % 7;
            return date.AddDays(forward);
        }

        private static IEnumerable<DateTime> LunarDates(string calendarName, int month, int day, int gregorianYear)
        {
            Calendar calendar;
            switch (calendarName)
            {
                case LunarCalendars.Chinese:
                    calendar = Chinese;
                    break;
                case LunarCalendars.Hijri:
                    calendar = Hijri;
                    break;
                case LunarCalendars.Hebrew:
                    calendar = Hebrew;
                    break;
                default:
                    yield break;
            }

            int firstYear, lastYear;
            try
            {
                firstYear = calendar.GetYear(new DateTime(gregorianYear, 1, 1)) - 1;
                lastYear = calendar.GetYear(new DateTime(gregorianYear, 12, 31)) + 1;
            }
            catch (ArgumentOutOfRangeException)
            {
                yield break;
            }

            for (int lunarYear = firstYear; lunarYear <= lastYear; lunarYear++)
            {
                var date = ToGregorian(calendar, lunarYear, month, day);
                if (date.HasValue && date.Value.Year == gregorianYear)
                {
                    yield return date.Value;
                }
            }
        }

        /// <summary>
        /// Converts a lunar date to Gregorian. <paramref name="month"/> uses the calendar's "common year" numbering;
        /// in leap years the months after the inserted leap month are shifted, as .NET numbers months sequentially.
        /// </summary>
        private static DateTime? ToGregorian(Calendar calendar, int year, int month, int day)
        {
            try
            {
                if (year < calendar.GetYear(calendar.MinSupportedDateTime) || year > calendar.GetYear(calendar.MaxSupportedDateTime))
                {
                    return null;
                }

                int leapMonth = calendar.GetLeapMonth(year);
                if (leapMonth > 0 && month >= leapMonth)
                {
                    month++;
                }

                int monthsInYear = calendar.GetMonthsInYear(year);
                if (month < 1 || month > monthsInYear)
                {
                    return null;
                }

                day = Clamp(day, 1, calendar.GetDaysInMonth(year, month));
                return calendar.ToDateTime(year, month, day, 0, 0, 0, 0);
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    }
}

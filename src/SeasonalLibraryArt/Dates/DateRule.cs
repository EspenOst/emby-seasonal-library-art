namespace SeasonalLibraryArt.Dates
{
    /// <summary>
    /// A date that recurs every year, e.g. "24 December", "Easter Sunday", "4th Thursday of November"
    /// or "1 Ramadan", plus an optional offset in days.
    /// </summary>
    public class DateRule
    {
        /// <summary>One of the values in <see cref="DateRuleTypes"/>.</summary>
        public string Type { get; set; } = DateRuleTypes.Fixed;

        /// <summary>Month (1-12). For lunar rules: month in the selected calendar (1-13).</summary>
        public int Month { get; set; } = 1;

        /// <summary>Day of month. Used by Fixed, WeekdayOnOrAfter and Lunar.</summary>
        public int Day { get; set; } = 1;

        /// <summary>Day of week, 0 = Sunday … 6 = Saturday. Used by NthWeekday and WeekdayOnOrAfter.</summary>
        public int Weekday { get; set; }

        /// <summary>Which occurrence of <see cref="Weekday"/> in the month: 1-5, or -1 for the last one.</summary>
        public int Nth { get; set; } = 1;

        /// <summary>One of the values in <see cref="LunarCalendars"/>. Used by Lunar.</summary>
        public string Calendar { get; set; }

        /// <summary>Days added to the resolved date (may be negative).</summary>
        public int OffsetDays { get; set; }

        public DateRule Clone() => (DateRule)MemberwiseClone();

        public static DateRule Fixed(int month, int day, int offset = 0) =>
            new DateRule { Type = DateRuleTypes.Fixed, Month = month, Day = day, OffsetDays = offset };

        public static DateRule Easter(int offset = 0) =>
            new DateRule { Type = DateRuleTypes.Easter, OffsetDays = offset };

        public static DateRule OrthodoxEaster(int offset = 0) =>
            new DateRule { Type = DateRuleTypes.OrthodoxEaster, OffsetDays = offset };

        public static DateRule NthWeekday(int nth, int weekday, int month, int offset = 0) =>
            new DateRule { Type = DateRuleTypes.NthWeekday, Nth = nth, Weekday = weekday, Month = month, OffsetDays = offset };

        public static DateRule WeekdayOnOrAfter(int weekday, int month, int day, int offset = 0) =>
            new DateRule { Type = DateRuleTypes.WeekdayOnOrAfter, Weekday = weekday, Month = month, Day = day, OffsetDays = offset };

        public static DateRule Lunar(string calendar, int month, int day, int offset = 0) =>
            new DateRule { Type = DateRuleTypes.Lunar, Calendar = calendar, Month = month, Day = day, OffsetDays = offset };
    }

    public static class DateRuleTypes
    {
        /// <summary>Same calendar date every year.</summary>
        public const string Fixed = "Fixed";

        /// <summary>Western (Gregorian) Easter Sunday.</summary>
        public const string Easter = "Easter";

        /// <summary>Orthodox (Julian) Easter Sunday.</summary>
        public const string OrthodoxEaster = "OrthodoxEaster";

        /// <summary>The n-th (or last) given weekday of a month, e.g. 4th Thursday of November.</summary>
        public const string NthWeekday = "NthWeekday";

        /// <summary>The first given weekday on or after a date, e.g. the Sunday on or after 27 November.</summary>
        public const string WeekdayOnOrAfter = "WeekdayOnOrAfter";

        /// <summary>A date in a lunar/lunisolar calendar (Chinese, Islamic, Hebrew).</summary>
        public const string Lunar = "Lunar";
    }

    public static class LunarCalendars
    {
        public const string Chinese = "Chinese";

        /// <summary>Islamic calendar (Umm al-Qura).</summary>
        public const string Hijri = "Hijri";

        public const string Hebrew = "Hebrew";
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace SeasonalLibraryArt.Dates
{
    /// <summary>A concrete period, first and last day inclusive.</summary>
    public struct DatePeriod
    {
        public DatePeriod(DateTime start, DateTime end)
        {
            Start = start.Date;
            End = end.Date;
        }

        public DateTime Start { get; }

        public DateTime End { get; }

        public int Days => (int)(End - Start).TotalDays + 1;

        public bool Contains(DateTime date) => date.Date >= Start && date.Date <= End;

        public bool Overlaps(DatePeriod other) => Start <= other.End && other.Start <= End;
    }

    /// <summary>A stretch of days where the same theme (or none) wins.</summary>
    public class TimelineSegment
    {
        public DateTime Start { get; set; }

        public DateTime End { get; set; }

        /// <summary>The winning theme, or null when no theme applies.</summary>
        public ThemeSeason Theme { get; set; }
    }

    /// <summary>Works out which themes apply on which days.</summary>
    public class ThemeSchedule
    {
        /// <summary>Longest period accepted. Anything longer is treated as a misconfiguration.</summary>
        public const int MaxPeriodDays = 366;

        private readonly IReadOnlyList<ThemeSeason> _themes;
        private readonly Dictionary<(ThemeSeason, int), IReadOnlyList<DatePeriod>> _cache =
            new Dictionary<(ThemeSeason, int), IReadOnlyList<DatePeriod>>();

        /// <param name="themes">All themes in priority order (first wins). Disabled themes are ignored.</param>
        public ThemeSchedule(IEnumerable<ThemeSeason> themes)
        {
            _themes = (themes ?? Enumerable.Empty<ThemeSeason>())
                .Where(t => t != null && t.Enabled && t.Start != null && t.End != null)
                .ToList();
        }

        public IReadOnlyList<ThemeSeason> Themes => _themes;

        /// <summary>
        /// The periods of a theme that start in the given year. The end is the first end date on or after the start,
        /// so a period like 1 December – end of February runs into the next year.
        /// </summary>
        public static IReadOnlyList<DatePeriod> PeriodsStartingIn(ThemeSeason theme, int year)
        {
            var result = new List<DatePeriod>();
            var ends = DateRuleEvaluator.Resolve(theme.End, year)
                .Concat(DateRuleEvaluator.Resolve(theme.End, year + 1))
                .OrderBy(d => d)
                .ToList();

            foreach (var start in DateRuleEvaluator.Resolve(theme.Start, year))
            {
                var end = ends.Where(e => e >= start).Cast<DateTime?>().FirstOrDefault();
                if (end.HasValue && (end.Value - start).TotalDays < MaxPeriodDays)
                {
                    result.Add(new DatePeriod(start, end.Value));
                }
            }

            return result;
        }

        /// <summary>The next <paramref name="count"/> periods that end on or after <paramref name="from"/> (the current one first, if any).</summary>
        public static IReadOnlyList<DatePeriod> UpcomingPeriods(ThemeSeason theme, DateTime from, int count)
        {
            var result = new List<DatePeriod>();
            for (int year = from.Year - 1; year <= from.Year + 6 && result.Count < count; year++)
            {
                result.AddRange(PeriodsStartingIn(theme, year).Where(p => p.End >= from.Date));
            }

            return result.OrderBy(p => p.Start).Take(count).ToList();
        }

        /// <summary>The period of <paramref name="theme"/> that covers <paramref name="date"/>, if any.</summary>
        public DatePeriod? PeriodOn(ThemeSeason theme, DateTime date)
        {
            foreach (var year in new[] { date.Year - 1, date.Year })
            {
                foreach (var period in CachedPeriods(theme, year))
                {
                    if (period.Contains(date))
                    {
                        return period;
                    }
                }
            }

            return null;
        }

        /// <summary>Enabled themes active on the date, in priority order.</summary>
        public IReadOnlyList<ThemeSeason> ActiveOn(DateTime date) =>
            _themes.Where(t => PeriodOn(t, date).HasValue).ToList();

        /// <summary>The highest-priority active theme that passes <paramref name="filter"/> (e.g. "has an image for this library").</summary>
        public ThemeSeason WinnerOn(DateTime date, Func<ThemeSeason, bool> filter = null) =>
            _themes.FirstOrDefault(t => (filter == null || filter(t)) && PeriodOn(t, date).HasValue);

        /// <summary>Day-by-day winners from <paramref name="from"/>, merged into segments.</summary>
        public IReadOnlyList<TimelineSegment> Timeline(DateTime from, int days, Func<ThemeSeason, bool> filter = null)
        {
            var segments = new List<TimelineSegment>();
            var day = from.Date;
            for (int i = 0; i < days; i++, day = day.AddDays(1))
            {
                var winner = WinnerOn(day, filter);
                var last = segments.LastOrDefault();
                if (last != null && ReferenceEquals(last.Theme, winner))
                {
                    last.End = day;
                }
                else
                {
                    segments.Add(new TimelineSegment { Start = day, End = day, Theme = winner });
                }
            }

            return segments;
        }

        private IReadOnlyList<DatePeriod> CachedPeriods(ThemeSeason theme, int year)
        {
            if (!_cache.TryGetValue((theme, year), out var periods))
            {
                periods = PeriodsStartingIn(theme, year);
                _cache[(theme, year)] = periods;
            }

            return periods;
        }
    }
}

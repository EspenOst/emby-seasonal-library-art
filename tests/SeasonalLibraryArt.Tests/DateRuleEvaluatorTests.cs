using System;
using System.Linq;
using SeasonalLibraryArt.Dates;
using Xunit;

namespace SeasonalLibraryArt.Tests
{
    public class DateRuleEvaluatorTests
    {
        private static DateTime Single(DateRule rule, int year) => Assert.Single(DateRuleEvaluator.Resolve(rule, year));

        [Theory]
        [InlineData(2024, 3, 31)]
        [InlineData(2025, 4, 20)]
        [InlineData(2026, 4, 5)]
        [InlineData(2027, 3, 28)]
        [InlineData(2038, 4, 25)]
        public void Western_easter(int year, int month, int day) =>
            Assert.Equal(new DateTime(year, month, day), DateRuleEvaluator.WesternEaster(year));

        [Theory]
        [InlineData(2024, 5, 5)]
        [InlineData(2025, 4, 20)]
        [InlineData(2026, 4, 12)]
        [InlineData(2027, 5, 2)]
        public void Orthodox_easter(int year, int month, int day) =>
            Assert.Equal(new DateTime(year, month, day), DateRuleEvaluator.OrthodoxEaster(year));

        [Fact]
        public void Easter_offset_gives_palm_sunday() =>
            Assert.Equal(new DateTime(2026, 3, 29), Single(DateRule.Easter(-7), 2026));

        [Fact]
        public void Fixed_29_february_falls_back_to_28_in_common_years()
        {
            Assert.Equal(new DateTime(2027, 2, 28), Single(DateRule.Fixed(2, 29), 2027));
            Assert.Equal(new DateTime(2028, 2, 29), Single(DateRule.Fixed(2, 29), 2028));
        }

        [Fact]
        public void Last_day_of_february_via_offset() =>
            Assert.Equal(new DateTime(2028, 2, 29), Single(DateRule.Fixed(3, 1, -1), 2028));

        [Theory]
        [InlineData(2025, 11, 27)]
        [InlineData(2026, 11, 26)]
        [InlineData(2027, 11, 25)]
        public void Fourth_thursday_of_november(int year, int month, int day) =>
            Assert.Equal(new DateTime(year, month, day), Single(DateRule.NthWeekday(4, 4, 11), year));

        [Fact]
        public void Last_monday_of_may() =>
            Assert.Equal(new DateTime(2026, 5, 25), Single(DateRule.NthWeekday(-1, 1, 5), 2026));

        [Fact]
        public void Missing_fifth_weekday_becomes_the_last() =>
            Assert.Equal(new DateTime(2026, 2, 23), Single(DateRule.NthWeekday(5, 1, 2), 2026));

        [Theory]
        [InlineData(2025, 11, 30)]
        [InlineData(2026, 11, 29)]
        [InlineData(2027, 11, 28)]
        public void First_advent_sunday(int year, int month, int day) =>
            Assert.Equal(new DateTime(year, month, day), Single(DateRule.WeekdayOnOrAfter(0, 11, 27), year));

        [Theory]
        [InlineData(2025, 1, 29)]
        [InlineData(2026, 2, 17)]
        [InlineData(2027, 2, 6)]
        public void Chinese_new_year(int year, int month, int day) =>
            Assert.Equal(new DateTime(year, month, day), Single(DateRule.Lunar(LunarCalendars.Chinese, 1, 1), year));

        [Fact]
        public void Mid_autumn_festival_2026() =>
            Assert.Equal(new DateTime(2026, 9, 25), Single(DateRule.Lunar(LunarCalendars.Chinese, 8, 15), 2026));

        [Fact]
        public void Ramadan_2026_starts_mid_february()
        {
            var start = Single(DateRule.Lunar(LunarCalendars.Hijri, 9, 1), 2026);
            Assert.InRange(start, new DateTime(2026, 2, 17), new DateTime(2026, 2, 19));
        }

        [Fact]
        public void Ramadan_starts_twice_in_2030()
        {
            var starts = DateRuleEvaluator.Resolve(DateRule.Lunar(LunarCalendars.Hijri, 9, 1), 2030);
            Assert.Equal(2, starts.Count);
            Assert.Equal(1, starts[0].Month);
            Assert.Equal(12, starts[1].Month);
        }

        [Theory]
        [InlineData(2025, 12, 15)]
        [InlineData(2026, 12, 5)]
        public void Hanukkah_first_day(int year, int month, int day) =>
            Assert.Equal(new DateTime(year, month, day), Single(DateRule.Lunar(LunarCalendars.Hebrew, 3, 25), year));

        [Fact]
        public void Passover_2027_in_a_hebrew_leap_year() =>
            // 5787 is a leap year (Adar I + Adar II); Nisan must still be found.
            Assert.Equal(new DateTime(2027, 4, 22), Single(DateRule.Lunar(LunarCalendars.Hebrew, 7, 15), 2027));

        [Fact]
        public void Passover_2026() =>
            Assert.Equal(new DateTime(2026, 4, 2), Single(DateRule.Lunar(LunarCalendars.Hebrew, 7, 15), 2026));

        [Fact]
        public void Rosh_hashanah_2026() =>
            Assert.Equal(new DateTime(2026, 9, 12), Single(DateRule.Lunar(LunarCalendars.Hebrew, 1, 1), 2026));

        [Fact]
        public void Unknown_calendar_gives_no_dates() =>
            Assert.Empty(DateRuleEvaluator.Resolve(DateRule.Lunar("Mayan", 1, 1), 2026));

        [Fact]
        public void Every_preset_resolves_for_the_next_decade()
        {
            foreach (var preset in PresetCatalog.All)
            {
                foreach (var hemisphere in new[] { Hemispheres.North, Hemispheres.South })
                {
                    var theme = new ThemeSeason { Start = preset.StartFor(hemisphere), End = preset.EndFor(hemisphere) };
                    for (int year = 2026; year <= 2036; year++)
                    {
                        var periods = ThemeSchedule.PeriodsStartingIn(theme, year);
                        Assert.True(periods.Count >= 1, $"{preset.Id} ({hemisphere}) has no period starting in {year}");
                        Assert.All(periods, p => Assert.InRange(p.Days, 1, 100));
                    }
                }
            }
        }

        [Fact]
        public void Preset_ids_are_unique() =>
            Assert.Equal(PresetCatalog.All.Count, PresetCatalog.All.Select(p => p.Id).Distinct().Count());
    }
}

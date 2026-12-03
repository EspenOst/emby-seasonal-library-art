using System;
using System.Linq;
using SeasonalLibraryArt.Dates;
using Xunit;

namespace SeasonalLibraryArt.Tests
{
    public class ThemeScheduleTests
    {
        private static ThemeSeason Theme(string name, DateRule start, DateRule end) =>
            new ThemeSeason { Id = name.ToLowerInvariant(), Name = name, Start = start, End = end };

        private static readonly ThemeSeason Christmas = Theme("Christmas", DateRule.Fixed(12, 1), DateRule.Fixed(12, 26));
        private static readonly ThemeSeason Winter = Theme("Winter", DateRule.Fixed(12, 1), DateRule.Fixed(3, 1, -1));
        private static readonly ThemeSeason Easter = Theme("Easter", DateRule.Easter(-7), DateRule.Easter(1));

        [Fact]
        public void Period_wrapping_new_year_includes_leap_day()
        {
            var schedule = new ThemeSchedule(new[] { Winter });
            Assert.NotNull(schedule.WinnerOn(new DateTime(2028, 1, 15)));
            Assert.NotNull(schedule.WinnerOn(new DateTime(2028, 2, 29)));
            Assert.Null(schedule.WinnerOn(new DateTime(2028, 3, 1)));
            Assert.Null(schedule.WinnerOn(new DateTime(2027, 11, 30)));
            Assert.NotNull(schedule.WinnerOn(new DateTime(2027, 12, 1)));
        }

        [Fact]
        public void First_theme_in_the_list_wins_overlaps()
        {
            var schedule = new ThemeSchedule(new[] { Christmas, Winter });
            Assert.Same(Christmas, schedule.WinnerOn(new DateTime(2026, 12, 10)));
            Assert.Same(Winter, schedule.WinnerOn(new DateTime(2026, 12, 27)));
            Assert.Equal(new[] { Christmas, Winter }, schedule.ActiveOn(new DateTime(2026, 12, 3)));
        }

        [Fact]
        public void Filter_falls_back_to_next_theme()
        {
            var schedule = new ThemeSchedule(new[] { Christmas, Winter });
            Assert.Same(Winter, schedule.WinnerOn(new DateTime(2026, 12, 10), t => t != Christmas));
        }

        [Fact]
        public void Disabled_themes_are_ignored()
        {
            var disabled = Theme("Off", DateRule.Fixed(1, 1), DateRule.Fixed(12, 31));
            disabled.Enabled = false;
            Assert.Null(new ThemeSchedule(new[] { disabled }).WinnerOn(new DateTime(2026, 6, 1)));
        }

        [Fact]
        public void Movable_feast_follows_easter()
        {
            var schedule = new ThemeSchedule(new[] { Easter });
            Assert.NotNull(schedule.WinnerOn(new DateTime(2026, 3, 29)));
            Assert.NotNull(schedule.WinnerOn(new DateTime(2026, 4, 6)));
            Assert.Null(schedule.WinnerOn(new DateTime(2026, 4, 7)));
            Assert.Null(schedule.WinnerOn(new DateTime(2027, 4, 5)));
        }

        [Fact]
        public void Timeline_merges_days()
        {
            var schedule = new ThemeSchedule(new[] { Christmas, Winter });
            var timeline = schedule.Timeline(new DateTime(2026, 11, 29), 40);

            Assert.Equal(3, timeline.Count);
            Assert.Null(timeline[0].Theme);
            Assert.Equal(new DateTime(2026, 11, 30), timeline[0].End);
            Assert.Same(Christmas, timeline[1].Theme);
            Assert.Equal(new DateTime(2026, 12, 26), timeline[1].End);
            Assert.Same(Winter, timeline[2].Theme);
        }

        [Fact]
        public void Upcoming_periods_include_the_current_one()
        {
            var periods = ThemeSchedule.UpcomingPeriods(Winter, new DateTime(2027, 1, 10), 2);
            Assert.Equal(new DateTime(2026, 12, 1), periods[0].Start);
            Assert.Equal(new DateTime(2027, 2, 28), periods[0].End);
            Assert.Equal(new DateTime(2027, 12, 1), periods[1].Start);
        }

        [Fact]
        public void End_before_start_is_never_a_year_long_period()
        {
            // Start and end on the same day: a one-day period, not 366 days.
            var oneDay = Theme("One day", DateRule.Fixed(5, 4), DateRule.Fixed(5, 4));
            Assert.Equal(1, ThemeSchedule.PeriodsStartingIn(oneDay, 2026).Single().Days);
        }
    }
}

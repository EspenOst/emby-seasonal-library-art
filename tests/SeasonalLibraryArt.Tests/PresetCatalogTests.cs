using System;
using System.Linq;
using SeasonalLibraryArt.Dates;
using Xunit;

namespace SeasonalLibraryArt.Tests
{
    public class PresetCatalogTests
    {
        private static readonly DateTime Today = new DateTime(2026, 12, 3);

        private static string Top(string query, string hemisphere = Hemispheres.North) =>
            PresetCatalog.Suggest(query, hemisphere, Today, null).First().Preset.Id;

        [Theory]
        [InlineData("Christmas", "christmas")]
        [InlineData("jul", "christmas")]
        [InlineData("Weihnachten", "christmas")]
        [InlineData("Noël", "christmas")]
        [InlineData("chri", "christmas")]
        [InlineData("påske", "easter")]
        [InlineData("Ostern", "easter")]
        [InlineData("høst", "autumn")]
        [InlineData("fall", "autumn")]
        [InlineData("sommer", "summer")]
        [InlineData("17. mai", "norway-national-day")]
        [InlineData("sankthans", "midsummer")]
        [InlineData("Halloween 2026", "halloween")]
        [InlineData("Chinese New Year", "lunar-new-year")]
        [InlineData("nyttår", "new-year")]
        [InlineData("Ramadan", "ramadan")]
        [InlineData("chanukah", "hanukkah")]
        public void Finds_preset_from_name_in_several_languages(string query, string expected) =>
            Assert.Equal(expected, Top(query));

        [Fact]
        public void Unknown_name_gives_no_matches() =>
            Assert.Empty(PresetCatalog.Suggest("Marvel marathon", Hemispheres.North, Today, null));

        [Fact]
        public void Without_query_lists_everything_soonest_first()
        {
            var all = PresetCatalog.Suggest(null, Hemispheres.North, Today, null);
            Assert.Equal(PresetCatalog.All.Count, all.Count);

            // On 3 December, Advent/Christmas/Winter are already running and come first.
            var firstIds = all.Take(4).Select(s => s.Preset.Id).ToList();
            Assert.Contains("christmas", firstIds);
            Assert.Contains("winter", firstIds);
            Assert.True(all.Zip(all.Skip(1), (a, b) => a.Next.Value.Start <= b.Next.Value.Start).All(x => x));
        }

        [Fact]
        public void Seasons_follow_the_hemisphere()
        {
            var north = PresetCatalog.Suggest("summer", Hemispheres.North, Today, null).First();
            var south = PresetCatalog.Suggest("summer", Hemispheres.South, Today, null).First();

            Assert.Equal(new DateTime(2027, 6, 1), north.Next.Value.Start);
            Assert.Equal(new DateTime(2026, 12, 1), south.Next.Value.Start);
            Assert.Equal(new DateTime(2027, 2, 28), south.Next.Value.End);
        }

        [Fact]
        public void Marks_presets_already_added()
        {
            var result = PresetCatalog.Suggest("christmas", Hemispheres.North, Today, new[] { "christmas" });
            Assert.True(result.First().AlreadyAdded);
        }

        [Fact]
        public void Suggestion_rules_are_copies()
        {
            var s = PresetCatalog.Suggest("christmas", Hemispheres.North, Today, null).First();
            s.Start.Day = 20;
            Assert.Equal(1, PresetCatalog.Find("christmas").Start.Day);
        }

        [Theory]
        [InlineData("Påske!", "paske")]
        [InlineData("  Høst / Autumn ", "host autumn")]
        [InlineData("St. Patrick's", "st patricks")]
        public void Normalize(string input, string expected) =>
            Assert.Equal(expected, PresetCatalog.Normalize(input));
    }
}

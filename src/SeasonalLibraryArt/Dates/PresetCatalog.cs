using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SeasonalLibraryArt.Dates
{
    public static class Hemispheres
    {
        public const string North = "North";
        public const string South = "South";
    }

    public static class PresetCategories
    {
        public const string Holiday = "Holiday";
        public const string Season = "Season";
    }

    /// <summary>A suggested theme season with a sensible default period.</summary>
    public class ThemePreset
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public string Category { get; set; }

        /// <summary>Where the occasion is mainly celebrated, shown to help users pick.</summary>
        public string Region { get; set; }

        /// <summary>Search words in several languages, matched against what the user types as the theme name.</summary>
        public string[] Keywords { get; set; }

        public DateRule Start { get; set; }

        public DateRule End { get; set; }

        /// <summary>Southern-hemisphere period, for seasons. Null when the dates are the same everywhere.</summary>
        public DateRule SouthStart { get; set; }

        public DateRule SouthEnd { get; set; }

        public DateRule StartFor(string hemisphere) => hemisphere == Hemispheres.South && SouthStart != null ? SouthStart : Start;

        public DateRule EndFor(string hemisphere) => hemisphere == Hemispheres.South && SouthEnd != null ? SouthEnd : End;
    }

    /// <summary>A preset matched for the user, with the next periods worked out.</summary>
    public class ThemeSuggestion
    {
        public ThemePreset Preset { get; set; }

        public DateRule Start { get; set; }

        public DateRule End { get; set; }

        public DatePeriod? Next { get; set; }

        public DatePeriod? Following { get; set; }

        /// <summary>How well the preset matches the search (0 when listing without a search).</summary>
        public int Score { get; set; }

        /// <summary>True when a theme made from this preset already exists.</summary>
        public bool AlreadyAdded { get; set; }
    }

    public static class PresetCatalog
    {
        private const int Sun = 0, Mon = 1, Thu = 4, Sat = 6;

        public static readonly IReadOnlyList<ThemePreset> All = new List<ThemePreset>
        {
            // ---------- Seasons (meteorological) ----------
            Season("spring", "Spring", DateRule.Fixed(3, 1), DateRule.Fixed(5, 31), DateRule.Fixed(9, 1), DateRule.Fixed(11, 30),
                "spring", "springtime", "var", "varen", "fruhling", "fruhjahr", "printemps", "primavera", "kevat", "lente", "wiosna"),
            Season("summer", "Summer", DateRule.Fixed(6, 1), DateRule.Fixed(8, 31), DateRule.Fixed(12, 1), DateRule.Fixed(3, 1, -1),
                "summer", "summertime", "sommer", "sommar", "ete", "verano", "estate", "kesa", "zomer", "lato", "verao"),
            Season("autumn", "Autumn", DateRule.Fixed(9, 1), DateRule.Fixed(11, 30), DateRule.Fixed(3, 1), DateRule.Fixed(5, 31),
                "autumn", "fall", "host", "hosten", "herbst", "automne", "otono", "autunno", "syksy", "herfst", "jesien", "outono"),
            Season("winter", "Winter", DateRule.Fixed(12, 1), DateRule.Fixed(3, 1, -1), DateRule.Fixed(6, 1), DateRule.Fixed(8, 31),
                "winter", "wintertime", "vinter", "vinteren", "hiver", "invierno", "inverno", "talvi", "zima"),

            // ---------- Widely celebrated ----------
            Holiday("christmas", "Christmas", "Worldwide", DateRule.Fixed(12, 1), DateRule.Fixed(12, 26),
                "christmas", "xmas", "x-mas", "jul", "julen", "julehelg", "weihnachten", "noel", "navidad", "natale", "kerst", "kerstmis",
                "joulu", "boze narodzenie", "natal", "holidays", "holiday season", "yule"),
            Holiday("advent", "Advent", "Worldwide", DateRule.WeekdayOnOrAfter(Sun, 11, 27), DateRule.Fixed(12, 24),
                "advent", "adventstid", "adventszeit", "avent", "adviento"),
            Holiday("new-year", "New Year", "Worldwide", DateRule.Fixed(12, 27), DateRule.Fixed(1, 2),
                "new year", "new years eve", "nye", "nyttar", "nyttarsaften", "nyar", "nytar", "silvester", "neujahr", "nouvel an",
                "reveillon", "ano nuevo", "nochevieja", "capodanno", "oud en nieuw", "uusivuosi", "hogmanay"),
            Holiday("valentines", "Valentine's Day", "Worldwide", DateRule.Fixed(2, 7), DateRule.Fixed(2, 14),
                "valentine", "valentines", "valentinsdag", "valentinstag", "alla hjartans dag", "saint valentin", "san valentin", "love"),
            Holiday("carnival", "Carnival", "Worldwide", DateRule.Easter(-52), DateRule.Easter(-47),
                "carnival", "karneval", "fasching", "fastnacht", "fastelavn", "mardi gras", "shrove tuesday", "pancake day", "carnaval",
                "carnevale", "laskiainen"),
            Holiday("easter", "Easter", "Worldwide", DateRule.Easter(-7), DateRule.Easter(1),
                "easter", "paske", "pask", "ostern", "paques", "pascua", "pasqua", "pasen", "paasiainen", "semana santa", "holy week",
                "wielkanoc", "pascoa"),
            Holiday("orthodox-easter", "Orthodox Easter", "Eastern Europe", DateRule.OrthodoxEaster(-7), DateRule.OrthodoxEaster(1),
                "orthodox easter", "pascha", "paskha", "pasha", "vaskrs", "velikden"),
            Holiday("orthodox-christmas", "Orthodox Christmas", "Eastern Europe", DateRule.Fixed(1, 6), DateRule.Fixed(1, 8),
                "orthodox christmas", "rozhdestvo", "bozic"),
            Holiday("halloween", "Halloween", "Worldwide", DateRule.Fixed(10, 1), DateRule.Fixed(10, 31),
                "halloween", "all hallows", "spooky", "spooky season", "horror", "samhain"),
            Holiday("pride", "Pride Month", "Worldwide", DateRule.Fixed(6, 1), DateRule.Fixed(6, 30),
                "pride", "pride month", "lgbt", "lgbtq"),
            Holiday("star-wars-day", "Star Wars Day", "Worldwide", DateRule.Fixed(5, 4), DateRule.Fixed(5, 4),
                "star wars", "may the 4th", "may the fourth", "star wars day"),

            // ---------- Nordic ----------
            Holiday("norway-national-day", "17 May (Norway)", "Nordic", DateRule.Fixed(5, 14), DateRule.Fixed(5, 17),
                "17 mai", "17. mai", "syttende mai", "nasjonaldag", "nasjonaldagen", "grunnlovsdag", "grunnlovsdagen",
                "constitution day", "norway", "norge"),
            Holiday("sweden-national-day", "National Day (Sweden)", "Nordic", DateRule.Fixed(6, 6), DateRule.Fixed(6, 6),
                "nationaldagen", "sveriges nationaldag", "sweden", "sverige"),
            Holiday("denmark-constitution-day", "Constitution Day (Denmark)", "Nordic", DateRule.Fixed(6, 5), DateRule.Fixed(6, 5),
                "grundlovsdag", "denmark", "danmark"),
            Holiday("finland-independence-day", "Independence Day (Finland)", "Nordic", DateRule.Fixed(12, 6), DateRule.Fixed(12, 6),
                "itsenaisyyspaiva", "finland", "suomi"),
            Holiday("midsummer", "Midsummer", "Nordic", DateRule.Fixed(6, 19), DateRule.Fixed(6, 25),
                "midsummer", "midsommar", "midtsommer", "sankthans", "sankt hans", "st hans", "st. hans", "jonsok", "juhannus",
                "johannistag", "summer solstice"),
            Holiday("lucia", "St. Lucia", "Nordic", DateRule.Fixed(12, 13), DateRule.Fixed(12, 13),
                "lucia", "luciadagen", "santa lucia"),

            // ---------- North America ----------
            Holiday("thanksgiving-us", "Thanksgiving (US)", "North America", DateRule.NthWeekday(4, Thu, 11, -3), DateRule.NthWeekday(4, Thu, 11, 3),
                "thanksgiving", "turkey day"),
            Holiday("thanksgiving-ca", "Thanksgiving (Canada)", "North America", DateRule.NthWeekday(2, Mon, 10, -2), DateRule.NthWeekday(2, Mon, 10),
                "thanksgiving", "canadian thanksgiving", "action de grace"),
            Holiday("independence-day-us", "Independence Day (US)", "North America", DateRule.Fixed(7, 1), DateRule.Fixed(7, 4),
                "4th of july", "fourth of july", "july 4th", "independence day", "usa"),
            Holiday("canada-day", "Canada Day", "North America", DateRule.Fixed(7, 1), DateRule.Fixed(7, 1),
                "canada day", "fete du canada", "canada"),
            Holiday("day-of-the-dead", "Day of the Dead", "Latin America", DateRule.Fixed(10, 31), DateRule.Fixed(11, 2),
                "day of the dead", "dia de muertos", "dia de los muertos", "mexico"),

            // ---------- UK, Ireland, Europe ----------
            Holiday("st-patricks-day", "St. Patrick's Day", "Ireland & UK", DateRule.Fixed(3, 10), DateRule.Fixed(3, 17),
                "st patricks", "st. patrick", "saint patrick", "paddys day", "ireland", "irish"),
            Holiday("bonfire-night", "Bonfire Night", "Ireland & UK", DateRule.Fixed(11, 1), DateRule.Fixed(11, 5),
                "bonfire night", "guy fawkes", "fireworks night"),
            Holiday("oktoberfest", "Oktoberfest", "Europe", DateRule.WeekdayOnOrAfter(Sat, 9, 15), DateRule.WeekdayOnOrAfter(Sun, 10, 1),
                "oktoberfest", "wiesn", "beer festival"),
            Holiday("kings-day", "King's Day (Netherlands)", "Europe", DateRule.Fixed(4, 27), DateRule.Fixed(4, 27),
                "koningsdag", "kings day", "netherlands"),

            // ---------- Lunar calendars ----------
            Holiday("lunar-new-year", "Lunar New Year", "East Asia", DateRule.Lunar(LunarCalendars.Chinese, 1, 1, -3), DateRule.Lunar(LunarCalendars.Chinese, 1, 15),
                "lunar new year", "chinese new year", "spring festival", "chunjie", "tet", "seollal", "kinesisk nyttar", "lantern festival"),
            Holiday("mid-autumn", "Mid-Autumn Festival", "East Asia", DateRule.Lunar(LunarCalendars.Chinese, 8, 15, -3), DateRule.Lunar(LunarCalendars.Chinese, 8, 15),
                "mid autumn", "mid-autumn", "moon festival", "mooncake", "zhongqiu", "chuseok"),
            Holiday("ramadan", "Ramadan & Eid al-Fitr", "Worldwide", DateRule.Lunar(LunarCalendars.Hijri, 9, 1), DateRule.Lunar(LunarCalendars.Hijri, 10, 3),
                "ramadan", "ramazan", "ramadhan", "eid", "eid al fitr", "eid ul fitr", "bayram"),
            Holiday("eid-al-adha", "Eid al-Adha", "Worldwide", DateRule.Lunar(LunarCalendars.Hijri, 12, 10), DateRule.Lunar(LunarCalendars.Hijri, 12, 13),
                "eid al adha", "eid ul adha", "kurban bayrami", "bakrid", "eid"),
            Holiday("hanukkah", "Hanukkah", "Worldwide", DateRule.Lunar(LunarCalendars.Hebrew, 3, 25), DateRule.Lunar(LunarCalendars.Hebrew, 3, 25, 7),
                "hanukkah", "chanukah", "hanukka", "chanuka", "festival of lights"),
            Holiday("passover", "Passover", "Worldwide", DateRule.Lunar(LunarCalendars.Hebrew, 7, 15), DateRule.Lunar(LunarCalendars.Hebrew, 7, 22),
                "passover", "pesach", "pesah"),
            Holiday("high-holidays", "Rosh Hashanah & Yom Kippur", "Worldwide", DateRule.Lunar(LunarCalendars.Hebrew, 1, 1), DateRule.Lunar(LunarCalendars.Hebrew, 1, 10),
                "rosh hashanah", "rosh hashana", "yom kippur", "high holidays", "jewish new year"),
        };

        public static ThemePreset Find(string id) => All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Suggestions for a new theme. Without a search: every preset, soonest first.
        /// With a search: presets whose name or keywords match, best match first, then soonest.
        /// </summary>
        public static IReadOnlyList<ThemeSuggestion> Suggest(
            string query,
            string hemisphere,
            DateTime today,
            IEnumerable<string> existingPresetIds)
        {
            var existing = new HashSet<string>(existingPresetIds ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            var q = Normalize(query);

            var result = new List<ThemeSuggestion>();
            foreach (var preset in All)
            {
                int score = string.IsNullOrEmpty(q) ? 0 : Score(preset, q);
                if (!string.IsNullOrEmpty(q) && score == 0)
                {
                    continue;
                }

                var start = preset.StartFor(hemisphere).Clone();
                var end = preset.EndFor(hemisphere).Clone();
                var probe = new ThemeSeason { Start = start, End = end };
                var upcoming = ThemeSchedule.UpcomingPeriods(probe, today, 2);

                result.Add(new ThemeSuggestion
                {
                    Preset = preset,
                    Start = start,
                    End = end,
                    Next = upcoming.Count > 0 ? upcoming[0] : (DatePeriod?)null,
                    Following = upcoming.Count > 1 ? upcoming[1] : (DatePeriod?)null,
                    Score = score,
                    AlreadyAdded = existing.Contains(preset.Id),
                });
            }

            return result
                .OrderByDescending(s => s.Score)
                .ThenBy(s => s.Next?.Start ?? DateTime.MaxValue)
                .ToList();
        }

        /// <summary>0 = no match. Higher is better.</summary>
        internal static int Score(ThemePreset preset, string normalizedQuery)
        {
            int best = 0;
            foreach (var word in new[] { preset.Name }.Concat(preset.Keywords))
            {
                var k = Normalize(word);
                if (k.Length == 0)
                {
                    continue;
                }

                int score;
                if (k == normalizedQuery)
                {
                    score = 100;
                }
                else if (k.StartsWith(normalizedQuery, StringComparison.Ordinal) && normalizedQuery.Length >= 2)
                {
                    score = 80;
                }
                else if (ContainsWord(normalizedQuery, k) && k.Length >= 3)
                {
                    // "Christmas 2026", "Our summer theme"
                    score = 70;
                }
                else if (normalizedQuery.Length >= 3 && k.Contains(normalizedQuery))
                {
                    score = 50;
                }
                else
                {
                    score = 0;
                }

                best = Math.Max(best, score);
            }

            return best;
        }

        /// <summary>Lower-case, accents removed (å → a, ø → o, æ → ae), punctuation turned into single spaces.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var decomposed = text.Trim().ToLowerInvariant()
                .Replace("ø", "o").Replace("æ", "ae").Replace("ß", "ss").Replace("œ", "oe").Replace("'", string.Empty).Replace("’", string.Empty)
                .Normalize(NormalizationForm.FormD);

            var sb = new StringBuilder(decomposed.Length);
            bool lastWasSpace = false;
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                    lastWasSpace = false;
                }
                else if (!lastWasSpace && sb.Length > 0)
                {
                    sb.Append(' ');
                    lastWasSpace = true;
                }
            }

            return sb.ToString().TrimEnd();
        }

        private static bool ContainsWord(string haystack, string phrase) =>
            (" " + haystack + " ").Contains(" " + phrase + " ");

        private static ThemePreset Season(string id, string name, DateRule start, DateRule end, DateRule southStart, DateRule southEnd, params string[] keywords) =>
            new ThemePreset
            {
                Id = id,
                Name = name,
                Category = PresetCategories.Season,
                Region = "Worldwide",
                Keywords = keywords,
                Start = start,
                End = end,
                SouthStart = southStart,
                SouthEnd = southEnd,
            };

        private static ThemePreset Holiday(string id, string name, string region, DateRule start, DateRule end, params string[] keywords) =>
            new ThemePreset
            {
                Id = id,
                Name = name,
                Category = PresetCategories.Holiday,
                Region = region,
                Keywords = keywords,
                Start = start,
                End = end,
            };
    }
}

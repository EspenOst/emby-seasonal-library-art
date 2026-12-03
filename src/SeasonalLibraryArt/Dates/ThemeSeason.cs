namespace SeasonalLibraryArt.Dates
{
    /// <summary>
    /// A named period (e.g. "Christmas" or "Summer") with its own library images.
    /// The images live on disk (see ImageStore), keyed by <see cref="Id"/> and library id.
    /// The order of themes in the configuration is their priority: when periods overlap, the first one wins.
    /// </summary>
    public class ThemeSeason
    {
        /// <summary>Stable id, also used as folder name for the theme's images.</summary>
        public string Id { get; set; }

        public string Name { get; set; }

        public bool Enabled { get; set; } = true;

        /// <summary>The suggestion this theme was created from, if any. Used to mark suggestions as already added.</summary>
        public string PresetId { get; set; }

        /// <summary>First day of the period (inclusive).</summary>
        public DateRule Start { get; set; } = DateRule.Fixed(1, 1);

        /// <summary>Last day of the period (inclusive). If it comes before the start, the period runs into the next year.</summary>
        public DateRule End { get; set; } = DateRule.Fixed(1, 1);
    }
}

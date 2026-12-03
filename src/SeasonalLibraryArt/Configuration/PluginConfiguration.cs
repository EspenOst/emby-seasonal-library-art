using MediaBrowser.Model.Plugins;
using SeasonalLibraryArt.Dates;

namespace SeasonalLibraryArt.Configuration
{
    /// <summary>Saved by Emby as XML. Images are not part of it; they are stored as files (see ImageStore).</summary>
    public class PluginConfiguration : BasePluginConfiguration
    {
        /// <summary>Used when suggesting season dates: <see cref="Hemispheres.North"/> or <see cref="Hemispheres.South"/>.</summary>
        public string Hemisphere { get; set; } = Hemispheres.North;

        /// <summary>Theme seasons in priority order. When periods overlap, the first one wins.</summary>
        public ThemeSeason[] Themes { get; set; } = new ThemeSeason[0];
    }
}

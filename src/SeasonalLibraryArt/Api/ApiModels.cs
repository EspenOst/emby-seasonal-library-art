using System.Collections.Generic;
using System.IO;
using MediaBrowser.Model.Services;
using SeasonalLibraryArt.Dates;

namespace SeasonalLibraryArt.Api
{
    // ---------- Requests ----------

    [Route("/SeasonalLibraryArt/Suggestions", "GET", Summary = "Suggested theme seasons, optionally matched against a name")]
    public class GetSuggestions : IReturn<List<SuggestionDto>>
    {
        /// <summary>What the user has typed as the theme name. Empty = list everything, soonest first.</summary>
        public string Query { get; set; }

        public string Hemisphere { get; set; }

        /// <summary>Comma-separated preset ids already used by existing themes.</summary>
        public string Existing { get; set; }

        /// <summary>yyyy-MM-dd; defaults to today.</summary>
        public string Date { get; set; }
    }

    /// <summary>Body: <see cref="OverviewRequest"/> as JSON. Takes the themes from the request so unsaved edits can be previewed.</summary>
    [Route("/SeasonalLibraryArt/Overview", "POST", Summary = "Libraries, uploaded images, theme periods and the coming year's timeline")]
    public class PostOverview : IRequiresRequestStream, IReturn<OverviewDto>
    {
        public Stream RequestStream { get; set; }
    }

    public class OverviewRequest
    {
        public ThemeSeason[] Themes { get; set; }

        /// <summary>yyyy-MM-dd; defaults to today. Lets the user preview another day.</summary>
        public string Date { get; set; }
    }

    [Route("/SeasonalLibraryArt/Images/{Slot}/{LibraryId}", "GET", Summary = "An uploaded image")]
    public class GetImage
    {
        public string Slot { get; set; }

        public string LibraryId { get; set; }
    }

    /// <summary>Body: the image, as raw bytes or base64 (optionally a data: URL).</summary>
    [Route("/SeasonalLibraryArt/Images/{Slot}/{LibraryId}", "POST", Summary = "Upload an image for a theme (or 'default') and library")]
    public class PostImage : IRequiresRequestStream, IReturn<ImageInfoDto>
    {
        public string Slot { get; set; }

        public string LibraryId { get; set; }

        public Stream RequestStream { get; set; }
    }

    [Route("/SeasonalLibraryArt/Images/{Slot}/{LibraryId}", "DELETE", Summary = "Remove an uploaded image")]
    public class DeleteImage : IReturnVoid
    {
        public string Slot { get; set; }

        public string LibraryId { get; set; }
    }

    [Route("/SeasonalLibraryArt/Images/{Slot}/{LibraryId}/CopyCurrent", "POST", Summary = "Use the library's current Emby image for this slot")]
    public class CopyCurrentImage : IReturn<ImageInfoDto>
    {
        public string Slot { get; set; }

        public string LibraryId { get; set; }
    }

    [Route("/SeasonalLibraryArt/Apply", "POST", Summary = "Apply today's images now")]
    public class ApplyNow : IReturn<List<ApplyResultDto>>
    {
        /// <summary>Rewrite every managed library's image, even if it looks up to date.</summary>
        public bool Force { get; set; }
    }

    // ---------- Responses ----------

    public class PeriodDto
    {
        public string Start { get; set; }

        public string End { get; set; }
    }

    public class SuggestionDto
    {
        public string PresetId { get; set; }

        public string Name { get; set; }

        public string Category { get; set; }

        public string Region { get; set; }

        public DateRule Start { get; set; }

        public DateRule End { get; set; }

        public PeriodDto Next { get; set; }

        public PeriodDto Following { get; set; }

        public bool AlreadyAdded { get; set; }

        public int Score { get; set; }
    }

    public class ImageInfoDto
    {
        public string Slot { get; set; }

        public string LibraryId { get; set; }

        public string Version { get; set; }
    }

    public class OverviewDto
    {
        public string Date { get; set; }

        public List<LibraryDto> Libraries { get; set; }

        public List<ThemeInfoDto> Themes { get; set; }

        /// <summary>The coming year, by theme priority alone (ignores which libraries have images).</summary>
        public List<TimelineDto> Timeline { get; set; }
    }

    public class LibraryDto
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public string CollectionType { get; set; }

        /// <summary>Uploaded images: slot → version.</summary>
        public Dictionary<string, string> Images { get; set; }

        /// <summary>Theme id, "default", "original" or null: what the library should show on the overview date.</summary>
        public string ShowingSlot { get; set; }

        public string ShowingThemeName { get; set; }

        /// <summary>True when the plugin has changed this library's image and will restore it later.</summary>
        public bool Managed { get; set; }

        /// <summary>When the library has a theme image now: the coming year, for this library.</summary>
        public List<TimelineDto> Timeline { get; set; }
    }

    public class ThemeInfoDto
    {
        public string Id { get; set; }

        /// <summary>The current or next period, then the one after.</summary>
        public List<PeriodDto> Periods { get; set; }

        public bool ActiveOnDate { get; set; }

        /// <summary>Other themes whose periods overlap the next period of this one.</summary>
        public List<OverlapDto> Overlaps { get; set; }

        /// <summary>Set when the rules don't produce a usable period (e.g. it would be longer than a year).</summary>
        public string Problem { get; set; }
    }

    public class OverlapDto
    {
        public string ThemeId { get; set; }

        public string ThemeName { get; set; }

        /// <summary>True when this theme comes first in the list and wins the overlapping days.</summary>
        public bool Wins { get; set; }

        public PeriodDto Days { get; set; }
    }

    public class TimelineDto
    {
        public string Start { get; set; }

        public string End { get; set; }

        /// <summary>Null when no theme applies.</summary>
        public string ThemeId { get; set; }
    }

    public class ApplyResultDto
    {
        public string LibraryId { get; set; }

        public string LibraryName { get; set; }

        public string Action { get; set; }

        public string Slot { get; set; }

        public string ThemeName { get; set; }

        public string Message { get; set; }
    }
}

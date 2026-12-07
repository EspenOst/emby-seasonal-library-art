using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Extensions;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.LiveTv;
using MediaBrowser.Controller.Net;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Model.Services;
using SeasonalLibraryArt.Dates;
using SeasonalLibraryArt.Imaging;

namespace SeasonalLibraryArt.Api
{
    /// <summary>REST endpoints used by the plugin's dashboard page. Admins only.</summary>
    [Authenticated(Roles = "Admin")]
    public class SeasonalArtService : IService, IRequiresRequest
    {
        private const string DateFormat = "yyyy-MM-dd";

        private readonly IJsonSerializer _json;
        private readonly IHttpResultFactory _resultFactory;
        private readonly ILogger _logger;
        private readonly LibraryArtApplier _applier;

        public SeasonalArtService(
            ILibraryManager libraryManager,
            ILiveTvManager liveTvManager,
            IProviderManager providerManager,
            IFileSystem fileSystem,
            IJsonSerializer json,
            IApplicationPaths appPaths,
            ILogManager logManager,
            IHttpResultFactory resultFactory)
        {
            _json = json;
            _resultFactory = resultFactory;
            _logger = logManager.GetLogger("SeasonalLibraryArt");
            _applier = new LibraryArtApplier(libraryManager, liveTvManager, providerManager, fileSystem, json, appPaths, _logger);
        }

        public IRequest Request { get; set; }

        private ImageStore Store => _applier.Store;

        public object Get(GetSuggestions request)
        {
            var hemisphere = request.Hemisphere == Hemispheres.South ? Hemispheres.South : Hemispheres.North;
            var existing = (request.Existing ?? string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            return PresetCatalog.Suggest(request.Query, hemisphere, ParseDate(request.Date), existing)
                .Select(s => new SuggestionDto
                {
                    PresetId = s.Preset.Id,
                    Name = s.Preset.Name,
                    Category = s.Preset.Category,
                    Region = s.Preset.Region,
                    Start = s.Start,
                    End = s.End,
                    Next = ToDto(s.Next),
                    Following = ToDto(s.Following),
                    AlreadyAdded = s.AlreadyAdded,
                    Score = s.Score,
                })
                .ToList();
        }

        public async Task<object> Post(PostOverview request)
        {
            // Emby 4.9 runs on Kestrel, which forbids synchronous reads of the request body.
            var text = Encoding.UTF8.GetString(await ReadBodyAsync(request.RequestStream).ConfigureAwait(false));
            var body = string.IsNullOrWhiteSpace(text) ? new OverviewRequest() : _json.DeserializeFromString<OverviewRequest>(text);

            var themes = (body?.Themes ?? Plugin.Instance.Configuration.Themes ?? new ThemeSeason[0])
                .Where(t => t != null && ImageStore.IsValidKey(t.Id))
                .ToList();
            var date = ParseDate(body?.Date);
            var schedule = new ThemeSchedule(themes);
            var inventory = Store.Inventory();
            var state = _applier.LoadState();

            var libraries = _applier.GetLibraries().Select(library =>
            {
                var desired = _applier.Resolve(schedule, library.Id, date);
                var hasThemeImages = themes.Any(t => Store.Has(t.Id, library.Id));
                return new LibraryDto
                {
                    Id = library.Id,
                    Name = library.Name,
                    CollectionType = library.CollectionType,
                    Images = inventory
                        .Where(kv => kv.Value.Contains(library.Id, StringComparer.OrdinalIgnoreCase))
                        .ToDictionary(kv => kv.Key, kv => Store.Version(kv.Key, library.Id)),
                    ShowingSlot = desired.Slot,
                    ShowingThemeName = desired.Theme?.Name,
                    Managed = state.Libraries.ContainsKey(library.Id),
                    Timeline = hasThemeImages
                        ? ToDto(schedule.Timeline(date, 365, t => Store.Has(t.Id, library.Id)))
                        : null,
                };
            }).ToList();

            return new OverviewDto
            {
                Date = date.ToString(DateFormat, CultureInfo.InvariantCulture),
                Libraries = libraries,
                Themes = themes.Select(t => DescribeTheme(t, themes, schedule, date)).ToList(),
                Timeline = ToDto(schedule.Timeline(date, 365)),
            };
        }

        public object Get(GetImage request)
        {
            var path = Store.Find(request.Slot, request.LibraryId);
            if (path == null)
            {
                throw new ResourceNotFoundException("No image uploaded for this theme and library.");
            }

            var headers = new Dictionary<string, string> { ["Cache-Control"] = "no-cache" };
            return _resultFactory.GetResult(Request, new ReadOnlyMemory<byte>(File.ReadAllBytes(path)), ImageStore.MimeType(path), headers);
        }

        public async Task<object> Post(PostImage request)
        {
            CheckSlot(request.Slot, request.LibraryId);
            var data = DecodeUpload(await ReadBodyAsync(request.RequestStream).ConfigureAwait(false));

            Store.Save(request.Slot, request.LibraryId, data);
            _logger.Info("Seasonal Library Art: image uploaded for library {0}, slot {1} ({2} KB)", request.LibraryId, request.Slot, data.Length / 1024);
            return new ImageInfoDto { Slot = request.Slot, LibraryId = request.LibraryId, Version = Store.Version(request.Slot, request.LibraryId) };
        }

        public void Delete(DeleteImage request)
        {
            CheckSlot(request.Slot, request.LibraryId);
            Store.Delete(request.Slot, request.LibraryId);
        }

        public object Post(CopyCurrentImage request)
        {
            CheckSlot(request.Slot, request.LibraryId);
            if (!_applier.CopyCurrentImage(request.LibraryId, request.Slot))
            {
                throw new ResourceNotFoundException("This library has no image of its own in Emby to copy.");
            }

            return new ImageInfoDto { Slot = request.Slot, LibraryId = request.LibraryId, Version = Store.Version(request.Slot, request.LibraryId) };
        }

        public async Task<object> Post(ApplyNow request)
        {
            var results = await _applier.ApplyAsync(Plugin.Instance.Configuration, DateTime.Now, request.Force, CancellationToken.None).ConfigureAwait(false);
            return results.Select(r => new ApplyResultDto
            {
                LibraryId = r.LibraryId,
                LibraryName = r.LibraryName,
                Action = r.Action,
                Slot = r.Slot,
                ThemeName = r.ThemeName,
                Message = r.Message,
            }).ToList();
        }

        private static ThemeInfoDto DescribeTheme(ThemeSeason theme, List<ThemeSeason> all, ThemeSchedule schedule, DateTime date)
        {
            var info = new ThemeInfoDto { Id = theme.Id, Overlaps = new List<OverlapDto>() };
            var periods = ThemeSchedule.UpcomingPeriods(theme, date, 2);
            info.Periods = periods.Select(p => ToDto(p)).ToList();
            info.ActiveOnDate = theme.Enabled && periods.Any(p => p.Contains(date));

            if (periods.Count == 0)
            {
                info.Problem = "These dates don't give a period (the end must come less than a year after the start).";
                return info;
            }

            var next = periods[0];
            int myIndex = all.IndexOf(theme);
            foreach (var other in all.Where(o => o != theme && o.Enabled && o.Start != null && o.End != null))
            {
                var overlap = Enumerable.Range(next.Start.Year - 1, 3)
                    .SelectMany(year => ThemeSchedule.PeriodsStartingIn(other, year))
                    .Where(p => p.Overlaps(next))
                    .Select(p => (DatePeriod?)p)
                    .FirstOrDefault();

                if (overlap.HasValue)
                {
                    var start = overlap.Value.Start > next.Start ? overlap.Value.Start : next.Start;
                    var end = overlap.Value.End < next.End ? overlap.Value.End : next.End;
                    info.Overlaps.Add(new OverlapDto
                    {
                        ThemeId = other.Id,
                        ThemeName = other.Name,
                        Wins = myIndex < all.IndexOf(other),
                        Days = ToDto(new DatePeriod(start, end)),
                    });
                }
            }

            return info;
        }

        /// <summary>Reads the whole request body asynchronously, refusing bodies far larger than any valid upload.</summary>
        private static async Task<byte[]> ReadBodyAsync(Stream stream)
        {
            // Base64 makes an image about a third larger.
            const int maxBytes = ImageStore.MaxImageBytes / 3 * 4 + 1024 * 1024;
            if (stream == null)
            {
                return Array.Empty<byte>();
            }

            using (var memory = new MemoryStream())
            {
                var buffer = new byte[81920];
                int read;
                while ((read = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                {
                    memory.Write(buffer, 0, read);
                    if (memory.Length > maxBytes)
                    {
                        throw new ArgumentException("The image is larger than 25 MB.");
                    }
                }

                return memory.ToArray();
            }
        }

        /// <summary>The page sends base64 (like Emby's own image upload); raw bytes are accepted too.</summary>
        private static byte[] DecodeUpload(byte[] body)
        {
            if (ImageStore.DetectExtension(body) != null)
            {
                return body;
            }

            var text = Encoding.ASCII.GetString(body).Trim();
            int comma = text.IndexOf(',');
            if (text.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && comma > 0)
            {
                text = text.Substring(comma + 1);
            }

            try
            {
                return Convert.FromBase64String(text);
            }
            catch (FormatException)
            {
                throw new ArgumentException("Unsupported image format. Use JPEG, PNG, WebP or GIF.");
            }
        }

        private static void CheckSlot(string slot, string libraryId)
        {
            if (!ImageStore.IsValidKey(slot) || !ImageStore.IsValidKey(libraryId) || slot == ImageStore.OriginalSlot)
            {
                throw new ArgumentException("Invalid theme or library id.");
            }
        }

        private static DateTime ParseDate(string value) =>
            DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date.Date
                : DateTime.Now.Date;

        private static PeriodDto ToDto(DatePeriod? period) =>
            period.HasValue
                ? new PeriodDto
                {
                    Start = period.Value.Start.ToString(DateFormat, CultureInfo.InvariantCulture),
                    End = period.Value.End.ToString(DateFormat, CultureInfo.InvariantCulture),
                }
                : null;

        private static List<TimelineDto> ToDto(IEnumerable<TimelineSegment> segments) =>
            segments.Select(s => new TimelineDto
            {
                Start = s.Start.ToString(DateFormat, CultureInfo.InvariantCulture),
                End = s.End.ToString(DateFormat, CultureInfo.InvariantCulture),
                ThemeId = s.Theme?.Id,
            }).ToList();
    }
}

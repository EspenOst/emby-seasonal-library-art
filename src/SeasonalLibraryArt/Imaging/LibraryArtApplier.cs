using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Channels;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.LiveTv;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Serialization;
using SeasonalLibraryArt.Configuration;
using SeasonalLibraryArt.Dates;

namespace SeasonalLibraryArt.Imaging
{
    /// <summary>An Emby library (a top-level "virtual folder").</summary>
    public class LibraryRef
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public string CollectionType { get; set; }

        public BaseItem Item { get; set; }
    }

    /// <summary>Which image a library should show on a given day.</summary>
    public class DesiredImage
    {
        /// <summary>Theme id, <see cref="ImageStore.DefaultSlot"/>, <see cref="ImageStore.OriginalSlot"/>, or null for "no image".</summary>
        public string Slot { get; set; }

        /// <summary>The winning theme, when <see cref="Slot"/> is a theme.</summary>
        public ThemeSeason Theme { get; set; }

        public string Path { get; set; }

        public string Version { get; set; }

        public string Stamp => (Slot ?? "none") + ":" + (Version ?? string.Empty);
    }

    public class ApplyResult
    {
        public string LibraryId { get; set; }

        public string LibraryName { get; set; }

        /// <summary>Applied, Restored, Removed, Unchanged, NotManaged or Failed.</summary>
        public string Action { get; set; }

        public string Slot { get; set; }

        public string ThemeName { get; set; }

        public string Message { get; set; }
    }

    /// <summary>What the plugin has done to each library, so it only touches images when something changes.</summary>
    public class AppliedState
    {
        public Dictionary<string, LibraryState> Libraries { get; set; } = new Dictionary<string, LibraryState>();
    }

    public class LibraryState
    {
        /// <summary><see cref="DesiredImage.Stamp"/> of the image last written to Emby.</summary>
        public string AppliedStamp { get; set; }

        /// <summary>True once Emby's own image has been backed up (or found missing).</summary>
        public bool OriginalCaptured { get; set; }

        /// <summary>Whether the library had its own image before the plugin changed it.</summary>
        public bool HadOriginal { get; set; }
    }

    /// <summary>Puts the right image on each library for a given date.</summary>
    public class LibraryArtApplier
    {
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);

        private readonly ILibraryManager _libraryManager;
        private readonly ILiveTvManager _liveTvManager;
        private readonly IProviderManager _providerManager;
        private readonly IFileSystem _fileSystem;
        private readonly IJsonSerializer _json;
        private readonly ILogger _logger;
        private readonly string _statePath;

        public LibraryArtApplier(
            ILibraryManager libraryManager,
            ILiveTvManager liveTvManager,
            IProviderManager providerManager,
            IFileSystem fileSystem,
            IJsonSerializer json,
            IApplicationPaths appPaths,
            ILogger logger)
        {
            _libraryManager = libraryManager;
            _liveTvManager = liveTvManager;
            _providerManager = providerManager;
            _fileSystem = fileSystem;
            _json = json;
            _logger = logger;

            var dataPath = DataPath(appPaths);
            Store = new ImageStore(dataPath);
            _statePath = Path.Combine(dataPath, "state.json");
        }

        public ImageStore Store { get; }

        public static string DataPath(IApplicationPaths appPaths) => Path.Combine(appPaths.PluginConfigurationsPath, "SeasonalLibraryArt");

        public List<LibraryRef> GetLibraries()
        {
            var result = new List<LibraryRef>();
            foreach (var folder in _libraryManager.GetVirtualFolders())
            {
                var item = FindItem(folder.ItemId);
                if (item == null || !ImageStore.IsValidKey(folder.ItemId))
                {
                    continue;
                }

                result.Add(new LibraryRef
                {
                    Id = folder.ItemId,
                    Name = folder.Name,
                    CollectionType = folder.CollectionType,
                    Item = item,
                });
            }

            // Channels from plugins (e.g. Trailers) show up next to the libraries in "My Media", so treat them the same way.
            var channels = _libraryManager.GetItemList(new InternalItemsQuery { IncludeItemTypes = new[] { nameof(Channel) } });
            foreach (var found in channels)
            {
                var id = found.InternalId.ToString(CultureInfo.InvariantCulture);
                if (result.Any(l => l.Id == id))
                {
                    continue;
                }

                // GetItemList returns fresh copies from the database. Emby builds the home screen from the instance in its
                // item cache, so change that one, or the apps keep getting the old image tag.
                var channel = _libraryManager.GetItemById(found.InternalId) ?? found;
                result.Add(new LibraryRef
                {
                    Id = id,
                    Name = channel.Name,
                    CollectionType = "channels",
                    Item = channel,
                });
            }

            var liveTv = GetLiveTvFolder();
            if (liveTv != null)
            {
                var id = liveTv.InternalId.ToString(CultureInfo.InvariantCulture);
                if (result.All(l => l.Id != id))
                {
                    result.Add(new LibraryRef
                    {
                        Id = id,
                        Name = liveTv.Name,
                        CollectionType = "livetv",
                        Item = liveTv,
                    });
                }
            }

            return result.OrderBy(l => l.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        /// <summary>
        /// Live TV sits in "My Media" too, but it is neither a library nor a channel: Emby keeps it as an internal folder.
        /// Null when Live TV is not in use.
        /// </summary>
        private BaseItem GetLiveTvFolder()
        {
            try
            {
                // Emby keeps the folder even on servers that never set up Live TV, so only show it once there are channels.
                var channelIds = _libraryManager.GetInternalItemIds(new InternalItemsQuery
                {
                    IncludeItemTypes = new[] { nameof(LiveTvChannel) },
                    Limit = 1,
                });
                if (channelIds.Length == 0)
                {
                    return null;
                }

                var folder = _liveTvManager?.GetInternalLiveTvFolder(false, null, CancellationToken.None);
                if (folder == null)
                {
                    return null;
                }

                // Same as for channels: change the cached instance the home screen is built from.
                return _libraryManager.GetItemById(folder.InternalId) ?? folder;
            }
            catch (Exception ex)
            {
                _logger.ErrorException("Seasonal Library Art: could not look up the Live TV folder", ex);
                return null;
            }
        }

        /// <summary>
        /// The highest-priority active theme that has an image for this library; otherwise the user's default image;
        /// otherwise the backed-up original; otherwise none.
        /// </summary>
        public DesiredImage Resolve(ThemeSchedule schedule, string libraryId, DateTime date)
        {
            var theme = schedule.WinnerOn(date, t => Store.Has(t.Id, libraryId));
            string slot = theme?.Id
                ?? (Store.Has(ImageStore.DefaultSlot, libraryId) ? ImageStore.DefaultSlot
                : Store.Has(ImageStore.OriginalSlot, libraryId) ? ImageStore.OriginalSlot
                : null);

            return new DesiredImage
            {
                Slot = slot,
                Theme = theme,
                Path = slot == null ? null : Store.Find(slot, libraryId),
                Version = slot == null ? null : Store.Version(slot, libraryId),
            };
        }

        public AppliedState LoadState()
        {
            try
            {
                if (File.Exists(_statePath))
                {
                    return _json.DeserializeFromFile<AppliedState>(_statePath) ?? new AppliedState();
                }
            }
            catch (Exception ex)
            {
                _logger.ErrorException("Seasonal Library Art: could not read {0}, starting fresh", ex, _statePath);
            }

            return new AppliedState();
        }

        /// <param name="date">The day to apply images for (normally today).</param>
        /// <param name="force">Write the images even if the plugin thinks they are already in place.</param>
        public async Task<List<ApplyResult>> ApplyAsync(PluginConfiguration config, DateTime date, bool force, CancellationToken cancellationToken)
        {
            await Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var schedule = new ThemeSchedule(config.Themes);
                var state = LoadState();
                var results = new List<ApplyResult>();

                foreach (var library in GetLibraries())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var result = new ApplyResult { LibraryId = library.Id, LibraryName = library.Name };
                    try
                    {
                        await ApplyToLibrary(library, schedule, date, force, state, result, cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        result.Action = "Failed";
                        result.Message = ex.Message;
                        _logger.ErrorException("Seasonal Library Art: could not update the image of «{0}»", ex, library.Name);
                    }

                    results.Add(result);
                }

                SaveState(state);

                var removed = Store.DeleteOrphanSlots(config.Themes.Select(t => t.Id));
                foreach (var slot in removed)
                {
                    _logger.Info("Seasonal Library Art: removed images of deleted theme {0}", slot);
                }

                return results;
            }
            finally
            {
                Gate.Release();
            }
        }

        private async Task ApplyToLibrary(
            LibraryRef library,
            ThemeSchedule schedule,
            DateTime date,
            bool force,
            AppliedState state,
            ApplyResult result,
            CancellationToken cancellationToken)
        {
            state.Libraries.TryGetValue(library.Id, out var libraryState);
            var desired = Resolve(schedule, library.Id, date);
            result.Slot = desired.Slot;
            result.ThemeName = desired.Theme?.Name;

            bool backToOriginal = desired.Slot == null || desired.Slot == ImageStore.OriginalSlot;
            if (libraryState == null && backToOriginal)
            {
                // The plugin has never touched this library and has nothing to put on it.
                result.Action = "NotManaged";
                return;
            }

            if (!force && libraryState?.AppliedStamp == desired.Stamp)
            {
                result.Action = "Unchanged";
                return;
            }

            if (libraryState == null)
            {
                libraryState = new LibraryState();
                state.Libraries[library.Id] = libraryState;
            }

            if (!libraryState.OriginalCaptured)
            {
                CaptureOriginal(library, libraryState);
            }

            if (desired.Slot != null)
            {
                await SaveImageAsync(library.Item, desired.Path, cancellationToken).ConfigureAwait(false);
                result.Action = backToOriginal ? "Restored" : "Applied";
                _logger.Info(
                    "Seasonal Library Art: «{0}» now shows {1}",
                    library.Name,
                    desired.Theme != null ? "the «" + desired.Theme.Name + "» image" : backToOriginal ? "its original image" : "its default image");
            }
            else if (!libraryState.HadOriginal)
            {
                RemoveImage(library.Item);
                result.Action = "Removed";
                _logger.Info("Seasonal Library Art: «{0}» is back to Emby's automatic image", library.Name);
            }
            else
            {
                // It had an image, but the backup is gone. Leave whatever is there rather than deleting it.
                result.Action = "Unchanged";
                result.Message = "The backup of the original image is missing; the current image was left in place.";
                _logger.Warn("Seasonal Library Art: backup of the original image for «{0}» is missing; leaving the current image", library.Name);
            }

            if (backToOriginal)
            {
                // Back where we started: forget the library so a later theme takes a fresh backup.
                state.Libraries.Remove(library.Id);
                Store.Delete(ImageStore.OriginalSlot, library.Id);
            }
            else
            {
                libraryState.AppliedStamp = desired.Stamp;
            }
        }

        /// <summary>Copies Emby's current image for the library into the store, so it can be put back later.</summary>
        private void CaptureOriginal(LibraryRef library, LibraryState libraryState)
        {
            libraryState.OriginalCaptured = true;
            var info = library.Item.GetImageInfo(ImageType.Primary, 0);
            if (info == null || !info.IsLocalFile || string.IsNullOrEmpty(info.Path) || !File.Exists(info.Path))
            {
                libraryState.HadOriginal = false;
                return;
            }

            libraryState.HadOriginal = true;
            try
            {
                Store.Save(ImageStore.OriginalSlot, library.Id, File.ReadAllBytes(info.Path));
                _logger.Info("Seasonal Library Art: backed up the original image of «{0}»", library.Name);
            }
            catch (Exception ex)
            {
                _logger.ErrorException("Seasonal Library Art: could not back up the original image of «{0}» ({1})", ex, library.Name, info.Path);
            }
        }

        /// <summary>Copies Emby's current image for a library into a slot ("use the current image as default").</summary>
        public bool CopyCurrentImage(string libraryId, string slot)
        {
            var library = GetLibraries().FirstOrDefault(l => l.Id == libraryId);
            var info = library?.Item.GetImageInfo(ImageType.Primary, 0);
            if (info == null || !info.IsLocalFile || !File.Exists(info.Path))
            {
                return false;
            }

            Store.Save(slot, libraryId, File.ReadAllBytes(info.Path));
            return true;
        }

        private async Task SaveImageAsync(BaseItem item, string path, CancellationToken cancellationToken)
        {
            var libraryOptions = _libraryManager.GetLibraryOptions(item);
            var directoryService = new DirectoryService(_logger, _fileSystem);

            using (var stream = new MemoryStream(File.ReadAllBytes(path)))
            {
                await _providerManager.SaveImage(
                    item,
                    libraryOptions,
                    stream,
                    ImageStore.MimeType(path).AsMemory(),
                    ImageType.Primary,
                    null,
                    Array.Empty<long>(),
                    directoryService,
                    true,
                    cancellationToken).ConfigureAwait(false);
            }

            _libraryManager.UpdateItem(item, item.GetParent(), ItemUpdateType.ImageUpdate);
        }

        private void RemoveImage(BaseItem item)
        {
            if (item.HasImage(ImageType.Primary, 0))
            {
                item.DeleteImage(ImageType.Primary, 0);
                _libraryManager.UpdateItem(item, item.GetParent(), ItemUpdateType.ImageUpdate);
            }
        }

        private BaseItem FindItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return null;
            }

            if (long.TryParse(itemId, out var internalId))
            {
                return _libraryManager.GetItemById(internalId);
            }

            return Guid.TryParse(itemId, out var guid) ? _libraryManager.GetItemById(guid) : null;
        }

        private void SaveState(AppliedState state)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_statePath));
                _json.SerializeToFile(state, _statePath);
            }
            catch (Exception ex)
            {
                _logger.ErrorException("Seasonal Library Art: could not save {0}", ex, _statePath);
            }
        }
    }
}

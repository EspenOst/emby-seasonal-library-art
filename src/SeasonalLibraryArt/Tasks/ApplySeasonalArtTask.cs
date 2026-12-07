using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.LiveTv;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Model.Tasks;
using SeasonalLibraryArt.Imaging;

namespace SeasonalLibraryArt.Tasks
{
    /// <summary>Runs every night just after midnight (and at startup) and puts today's images on the libraries.</summary>
    public class ApplySeasonalArtTask : IScheduledTask
    {
        private readonly ILibraryManager _libraryManager;
        private readonly ILiveTvManager _liveTvManager;
        private readonly IProviderManager _providerManager;
        private readonly IFileSystem _fileSystem;
        private readonly IJsonSerializer _json;
        private readonly IApplicationPaths _appPaths;
        private readonly ILogger _logger;

        public ApplySeasonalArtTask(
            ILibraryManager libraryManager,
            ILiveTvManager liveTvManager,
            IProviderManager providerManager,
            IFileSystem fileSystem,
            IJsonSerializer json,
            IApplicationPaths appPaths,
            ILogManager logManager)
        {
            _libraryManager = libraryManager;
            _liveTvManager = liveTvManager;
            _providerManager = providerManager;
            _fileSystem = fileSystem;
            _json = json;
            _appPaths = appPaths;
            _logger = logManager.GetLogger("SeasonalLibraryArt");
        }

        public string Name => "Apply seasonal library images";

        public string Key => "SeasonalLibraryArtApply";

        public string Description => "Puts today's theme season image on each library, or the main image when no theme is active.";

        public string Category => "Seasonal Library Art";

        public async Task Execute(CancellationToken cancellationToken, IProgress<double> progress)
        {
            var applier = new LibraryArtApplier(_libraryManager, _liveTvManager, _providerManager, _fileSystem, _json, _appPaths, _logger);
            var results = await applier.ApplyAsync(Plugin.Instance.Configuration, DateTime.Now, false, cancellationToken).ConfigureAwait(false);

            var changed = results.Count(r => r.Action == "Applied" || r.Action == "Restored" || r.Action == "Removed");
            var failed = results.Count(r => r.Action == "Failed");
            _logger.Info("Seasonal Library Art: {0} library image(s) changed, {1} failed", changed, failed);
            progress.Report(100);
        }

        public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
        {
            return new[]
            {
                new TaskTriggerInfo
                {
                    Type = TaskTriggerInfo.TriggerDaily,
                    TimeOfDayTicks = TimeSpan.FromMinutes(1).Ticks,
                },
                new TaskTriggerInfo
                {
                    Type = TaskTriggerInfo.TriggerStartup,
                },
            };
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Drawing;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using SeasonalLibraryArt.Configuration;

namespace SeasonalLibraryArt
{
    /// <summary>
    /// Seasonal Library Art: swaps the images of Emby's libraries according to the time of year
    /// (seasons, holidays and any periods the user defines).
    /// </summary>
    public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages, IHasThumbImage
    {
        public static readonly Guid PluginGuid = new Guid("b6a1f3d2-7c4e-4f19-9a85-2e6d0c71f5ab");

        public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
            : base(applicationPaths, xmlSerializer)
        {
            Instance = this;
        }

        public static Plugin Instance { get; private set; }

        public override string Name => "Seasonal Library Art";

        public override string Description =>
            "Changes the images of your libraries with the seasons and holidays. Upload a main image per library and extra images for each theme season.";

        public override Guid Id => PluginGuid;

        public IEnumerable<PluginPageInfo> GetPages()
        {
            return new[]
            {
                new PluginPageInfo
                {
                    Name = "SeasonalLibraryArt",
                    DisplayName = "Seasonal Library Art",
                    EmbeddedResourcePath = "SeasonalLibraryArt.Web.configPage.html",
                    IsMainConfigPage = true,
                    EnableInMainMenu = true,
                    MenuIcon = "wallpaper",
                },
                new PluginPageInfo
                {
                    Name = "seasonallibraryartjs",
                    EmbeddedResourcePath = "SeasonalLibraryArt.Web.configPage.js",
                },
            };
        }

        public Stream GetThumbImage() =>
            GetType().Assembly.GetManifestResourceStream("SeasonalLibraryArt.Resources.thumb.png");

        public ImageFormat ThumbImageFormat => ImageFormat.Png;
    }
}

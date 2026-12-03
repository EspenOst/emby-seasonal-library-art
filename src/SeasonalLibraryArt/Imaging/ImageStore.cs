using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace SeasonalLibraryArt.Imaging
{
    /// <summary>
    /// The images uploaded to the plugin, stored as
    /// <c>&lt;plugin data&gt;/images/&lt;slot&gt;/&lt;libraryId&gt;.&lt;ext&gt;</c>.
    /// A slot is a theme id, <see cref="DefaultSlot"/> (the user's main image) or <see cref="OriginalSlot"/>
    /// (a backup of the library image Emby had before the plugin first changed it).
    /// </summary>
    public class ImageStore
    {
        public const string DefaultSlot = "default";
        public const string OriginalSlot = "original";

        /// <summary>Uploads larger than this are refused.</summary>
        public const int MaxImageBytes = 25 * 1024 * 1024;

        private static readonly string[] Extensions = { ".jpg", ".png", ".webp", ".gif" };
        private static readonly Regex SafeName = new Regex("^[A-Za-z0-9_-]{1,64}$", RegexOptions.Compiled);

        private readonly string _root;

        public ImageStore(string pluginDataPath)
        {
            _root = Path.Combine(pluginDataPath, "images");
        }

        public static bool IsValidKey(string value) => value != null && SafeName.IsMatch(value);

        /// <summary>Full path of the stored image, or null.</summary>
        public string Find(string slot, string libraryId)
        {
            if (!IsValidKey(slot) || !IsValidKey(libraryId))
            {
                return null;
            }

            var dir = Path.Combine(_root, slot);
            return Extensions.Select(ext => Path.Combine(dir, libraryId + ext)).FirstOrDefault(File.Exists);
        }

        public bool Has(string slot, string libraryId) => Find(slot, libraryId) != null;

        /// <summary>Changes whenever the stored file changes. Used for cache busting and to detect new uploads.</summary>
        public string Version(string slot, string libraryId)
        {
            var path = Find(slot, libraryId);
            if (path == null)
            {
                return null;
            }

            var info = new FileInfo(path);
            return info.LastWriteTimeUtc.Ticks.ToString("x", CultureInfo.InvariantCulture) + info.Length.ToString("x", CultureInfo.InvariantCulture);
        }

        /// <summary>Stores an image. Throws <see cref="ArgumentException"/> if the data is not a supported image.</summary>
        public string Save(string slot, string libraryId, byte[] data)
        {
            if (!IsValidKey(slot) || !IsValidKey(libraryId))
            {
                throw new ArgumentException("Invalid theme or library id.");
            }

            if (data == null || data.Length == 0)
            {
                throw new ArgumentException("The image is empty.");
            }

            if (data.Length > MaxImageBytes)
            {
                throw new ArgumentException("The image is larger than 25 MB.");
            }

            var ext = DetectExtension(data) ?? throw new ArgumentException("Unsupported image format. Use JPEG, PNG, WebP or GIF.");

            Delete(slot, libraryId);
            var dir = Path.Combine(_root, slot);
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, libraryId + ext);
            File.WriteAllBytes(path, data);
            return path;
        }

        public bool Delete(string slot, string libraryId)
        {
            bool deleted = false;
            string path;
            while ((path = Find(slot, libraryId)) != null)
            {
                File.Delete(path);
                deleted = true;
            }

            return deleted;
        }

        /// <summary>All slots on disk, with the library ids that have an image in each.</summary>
        public Dictionary<string, List<string>> Inventory()
        {
            var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(_root))
            {
                return result;
            }

            foreach (var dir in Directory.GetDirectories(_root))
            {
                var slot = Path.GetFileName(dir);
                result[slot] = Directory.GetFiles(dir)
                    .Where(f => Extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .Select(Path.GetFileNameWithoutExtension)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            return result;
        }

        /// <summary>
        /// Removes image folders of themes that no longer exist. Folders changed in the last day are kept,
        /// so images uploaded for a theme that has not been saved yet survive.
        /// </summary>
        public IReadOnlyList<string> DeleteOrphanSlots(IEnumerable<string> liveThemeIds)
        {
            var keep = new HashSet<string>(liveThemeIds ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase)
            {
                DefaultSlot,
                OriginalSlot,
            };

            var removed = new List<string>();
            if (!Directory.Exists(_root))
            {
                return removed;
            }

            foreach (var dir in Directory.GetDirectories(_root))
            {
                var slot = Path.GetFileName(dir);
                var newest = Directory.GetFiles(dir).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(Directory.GetLastWriteTimeUtc(dir)).Max();
                if (!keep.Contains(slot) && newest < DateTime.UtcNow.AddDays(-1))
                {
                    Directory.Delete(dir, true);
                    removed.Add(slot);
                }
            }

            return removed;
        }

        public static string MimeType(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".png": return "image/png";
                case ".webp": return "image/webp";
                case ".gif": return "image/gif";
                default: return "image/jpeg";
            }
        }

        /// <summary>Recognises the format from the file's first bytes.</summary>
        public static string DetectExtension(byte[] data)
        {
            if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            {
                return ".jpg";
            }

            if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
            {
                return ".png";
            }

            if (data.Length >= 12 && data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F'
                && data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P')
            {
                return ".webp";
            }

            if (data.Length >= 4 && data[0] == 'G' && data[1] == 'I' && data[2] == 'F' && data[3] == '8')
            {
                return ".gif";
            }

            return null;
        }
    }
}

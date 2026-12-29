using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace WorldPlaces
{
    internal sealed class WebcamCatalog
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string NameDe { get; set; }
        public string Description { get; set; }
        public List<WebcamInfo> Webcams { get; set; }

        public WebcamCatalog()
        {
            Id = string.Empty;
            Name = string.Empty;
            NameDe = string.Empty;
            Description = string.Empty;
            Webcams = new List<WebcamInfo>();
        }

        internal string DisplayName(bool german)
        {
            if (german && !string.IsNullOrEmpty(NameDe))
            {
                return NameDe;
            }
            if (!string.IsNullOrEmpty(Name))
            {
                return Name;
            }
            return Id;
        }
    }

    /// <summary>
    /// Reads the read-only catalogs shipped in the Data folder next to the
    /// plugin DLL. Each *.json file is one catalog, so adding a region later is
    /// only a new file, no code.
    /// </summary>
    internal static class WorldPlacesCatalogStore
    {
        private const string FolderName = "Data";

        internal static string Folder
        {
            get
            {
                string baseDirectory = string.Empty;
                try
                {
                    baseDirectory = Path.GetDirectoryName(typeof(WorldPlacesCatalogStore).Assembly.Location);
                }
                catch
                {
                }
                if (string.IsNullOrEmpty(baseDirectory))
                {
                    baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
                }
                return Path.Combine(baseDirectory, FolderName);
            }
        }

        internal static List<WebcamCatalog> LoadAll()
        {
            List<WebcamCatalog> catalogs = new List<WebcamCatalog>();
            string folder = Folder;
            if (!Directory.Exists(folder))
            {
                return catalogs;
            }
            string[] files;
            try
            {
                files = Directory.GetFiles(folder, "*.json");
            }
            catch
            {
                return catalogs;
            }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
            {
                if (WorldPlacesFavoritesStore.IsFavoritesFile(file))
                {
                    continue;
                }
                WebcamCatalog catalog = LoadFile(file);
                if (catalog != null)
                {
                    catalogs.Add(catalog);
                }
            }
            return catalogs;
        }

        internal static WebcamCatalog Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (WorldPlacesFavoritesStore.IsFavoritesId(id))
            {
                return WorldPlacesFavoritesStore.Load();
            }
            foreach (WebcamCatalog catalog in LoadAll())
            {
                if (string.Equals(catalog.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return catalog;
                }
            }
            return null;
        }

        private static WebcamCatalog LoadFile(string file)
        {
            try
            {
                string json = File.ReadAllText(file, Encoding.UTF8);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                WebcamCatalog catalog = null;
                try
                {
                    catalog = serializer.Deserialize<WebcamCatalog>(json);
                }
                catch
                {
                    catalog = null;
                }
                if (catalog == null || catalog.Webcams == null)
                {
                    // Plain array of webcams, same shape as the JSON endpoint.
                    catalog = new WebcamCatalog();
                    List<WebcamInfo> list = serializer.Deserialize<List<WebcamInfo>>(json);
                    catalog.Webcams = list ?? new List<WebcamInfo>();
                }
                catalog.Id = Path.GetFileNameWithoutExtension(file);
                if (string.IsNullOrEmpty(catalog.Name))
                {
                    catalog.Name = catalog.Id;
                }
                foreach (WebcamInfo webcam in catalog.Webcams)
                {
                    if (webcam != null)
                    {
                        webcam.Normalize();
                    }
                }
                catalog.Webcams.RemoveAll(delegate(WebcamInfo webcam) { return webcam == null; });
                return catalog;
            }
            catch
            {
                return null;
            }
        }
    }
}

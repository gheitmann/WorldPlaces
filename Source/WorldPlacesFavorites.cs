using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace WorldPlaces
{
    /// <summary>
    /// Stores the user's favorites as a normal catalog list in the catalog
    /// folder (Data\favorites.json). If the plugin folder is read-only, the
    /// file falls back to the MediaPortal program data folder; it is never
    /// written into MediaPortal.xml.
    /// </summary>
    internal static class WorldPlacesFavoritesStore
    {
        internal const string FavoritesId = "favorites";
        internal const string FileName = "favorites.json";
        private static string writablePath = string.Empty;

        internal static bool IsFavoritesId(string id)
        {
            return string.Equals((id ?? string.Empty).Trim(), FavoritesId, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsFavoritesFile(string path)
        {
            return string.Equals(Path.GetFileName(path), FileName, StringComparison.OrdinalIgnoreCase);
        }

        private static string FallbackPath
        {
            get
            {
                string baseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                return Path.Combine(baseDirectory, "Team MediaPortal", "MediaPortal", "WorldPlaces", FileName);
            }
        }

        private static string[] CandidatePaths()
        {
            return new string[]
            {
                Path.Combine(WorldPlacesCatalogStore.Folder, FileName),
                FallbackPath
            };
        }

        private static string ExistingPath()
        {
            if (!string.IsNullOrEmpty(writablePath) && File.Exists(writablePath))
            {
                return writablePath;
            }
            foreach (string path in CandidatePaths())
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }
            return CandidatePaths()[0];
        }

        internal static WebcamCatalog Load()
        {
            string path = ExistingPath();
            WebcamCatalog catalog = null;
            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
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
                        catalog = new WebcamCatalog();
                        List<WebcamInfo> list = serializer.Deserialize<List<WebcamInfo>>(json);
                        catalog.Webcams = list ?? new List<WebcamInfo>();
                    }
                }
                catch (Exception ex)
                {
                    catalog = null;
                    MediaPortal.GUI.Library.Log.Warn("WorldPlaces: could not parse favorites file '{0}': {1}",
                        path, ex.Message);
                    try
                    {
                        string backup = path + ".bad";
                        if (File.Exists(backup))
                        {
                            backup = path + ".bad." +
                                DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
                        }
                        File.Move(path, backup);
                        MediaPortal.GUI.Library.Log.Warn("WorldPlaces: moved corrupt favorites file to '{0}'", backup);
                    }
                    catch (Exception moveError)
                    {
                        MediaPortal.GUI.Library.Log.Warn("WorldPlaces: could not back up corrupt favorites file '{0}': {1}",
                            path, moveError.Message);
                    }
                }
            }
            if (catalog == null)
            {
                catalog = new WebcamCatalog();
            }
            catalog.Id = FavoritesId;
            catalog.Name = "Favorites";
            catalog.NameDe = "Favoriten";
            if (catalog.Webcams == null)
            {
                catalog.Webcams = new List<WebcamInfo>();
            }
            catalog.Webcams.RemoveAll(delegate(WebcamInfo webcam) { return webcam == null; });
            foreach (WebcamInfo webcam in catalog.Webcams)
            {
                webcam.Normalize();
            }
            return catalog;
        }

        internal static bool Contains(WebcamCatalog catalog, WebcamInfo webcam)
        {
            return IndexOf(catalog, webcam) >= 0;
        }

        internal static bool Add(WebcamCatalog catalog, WebcamInfo webcam)
        {
            if (catalog == null || webcam == null || Contains(catalog, webcam))
            {
                return false;
            }
            WebcamInfo copy = webcam.Clone();
            copy.Normalize();
            catalog.Webcams.Add(copy);
            return true;
        }

        internal static bool Remove(WebcamCatalog catalog, WebcamInfo webcam)
        {
            int index = IndexOf(catalog, webcam);
            if (index < 0)
            {
                return false;
            }
            catalog.Webcams.RemoveAt(index);
            return true;
        }

        private static int IndexOf(WebcamCatalog catalog, WebcamInfo webcam)
        {
            if (catalog == null || webcam == null || catalog.Webcams == null)
            {
                return -1;
            }
            string key = WorldPlacesSettings.ViewKey(webcam);
            if (string.IsNullOrEmpty(key))
            {
                return -1;
            }
            for (int i = 0; i < catalog.Webcams.Count; i++)
            {
                WebcamInfo entry = catalog.Webcams[i];
                if (entry != null && string.Equals(WorldPlacesSettings.ViewKey(entry), key, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        internal static bool Save(WebcamCatalog catalog)
        {
            if (catalog == null)
            {
                return false;
            }
            catalog.Id = FavoritesId;
            catalog.Name = "Favorites";
            catalog.NameDe = "Favoriten";
            if (catalog.Webcams == null)
            {
                catalog.Webcams = new List<WebcamInfo>();
            }
            string json = new JavaScriptSerializer().Serialize(catalog);
            List<string> targets = new List<string>();
            if (!string.IsNullOrEmpty(writablePath))
            {
                targets.Add(writablePath);
            }
            foreach (string path in CandidatePaths())
            {
                if (!targets.Contains(path))
                {
                    targets.Add(path);
                }
            }
            foreach (string path in targets)
            {
                try
                {
                    string folder = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(folder))
                    {
                        Directory.CreateDirectory(folder);
                    }
                    string temp = path + ".tmp";
                    File.WriteAllText(temp, json, new UTF8Encoding(false));
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                    File.Move(temp, path);
                    writablePath = path;
                    return true;
                }
                catch
                {
                    try
                    {
                        string temp = path + ".tmp";
                        if (File.Exists(temp))
                        {
                            File.Delete(temp);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            return false;
        }
    }
}
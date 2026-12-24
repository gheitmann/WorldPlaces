using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Web.Script.Serialization;

namespace WorldPlaces
{
    internal sealed class WorldPlacesLoader : IDisposable
    {
        private const int RequestTimeoutMilliseconds = 15000;

        private readonly WebClient client;
        private readonly string cacheFolder;

        internal WorldPlacesLoader()
        {
            client = new TimeoutWebClient(RequestTimeoutMilliseconds);
            client.Headers.Add("user-agent", "WorldPlaces/2.0 (contact: worldplaces@example.org)");
            cacheFolder = Path.Combine(Path.GetTempPath(), "WorldPlaces");
            Directory.CreateDirectory(cacheFolder);
        }

        /// <summary>
        /// WebClient has no request timeout by default, so an unreachable webcam
        /// host blocked the calling thread for the full OS TCP timeout.
        /// </summary>
        private sealed class TimeoutWebClient : WebClient
        {
            private readonly int timeout;

            internal TimeoutWebClient(int timeoutMilliseconds)
            {
                timeout = timeoutMilliseconds;
            }

            protected override WebRequest GetWebRequest(Uri address)
            {
                WebRequest request = base.GetWebRequest(address);
                if (request != null)
                {
                    // Proxy auto-detection (WPAD) can block for minutes without
                    // honouring the request timeout; webcam images and map tiles
                    // are fetched directly.
                    request.Proxy = null;
                    request.Timeout = timeout;
                    HttpWebRequest http = request as HttpWebRequest;
                    if (http != null)
                    {
                        http.ReadWriteTimeout = timeout;
                        http.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    }
                }
                return request;
            }
        }

        internal List<WebcamInfo> Load(WorldPlacesSettings settings, out List<string> errors)
        {
            List<WebcamInfo> result = LoadEntries(settings, out errors);
            foreach (WebcamInfo webcam in result)
            {
                List<string> mediaErrors = LoadMedia(webcam, settings.ShowMap, false);
                errors.AddRange(mediaErrors);
            }
            return result;
        }

        /// <summary>
        /// Reads the webcam entries only (catalog, own list, JSON endpoint). The
        /// images and map tiles are fetched separately so the window can show the
        /// list without waiting for every download.
        /// </summary>
        internal List<WebcamInfo> LoadEntries(WorldPlacesSettings settings, out List<string> errors)
        {
            errors = new List<string>();
            List<WebcamInfo> result = new List<WebcamInfo>();

            if (settings.IsCatalogSource)
            {
                WebcamCatalog catalog = WorldPlacesCatalogStore.Find(settings.Catalog);
                if (catalog == null)
                {
                    errors.Add("Catalog not found: " + settings.Catalog);
                }
                else
                {
                    foreach (WebcamInfo webcam in catalog.Webcams)
                    {
                        WebcamInfo copy = webcam.Clone();
                        copy.Normalize();
                        result.Add(copy);
                    }
                }
            }
            else
            {
                foreach (WebcamInfo webcam in settings.Webcams)
                {
                    result.Add(webcam.Clone());
                }

                if (settings.IsEndpointSource && !string.IsNullOrEmpty(settings.JsonEndpoint))
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(settings.ApiKey))
                        {
                            client.Headers["Authorization"] = "Bearer " + settings.ApiKey;
                            client.Headers["X-Api-Key"] = settings.ApiKey;
                        }
                        client.Headers["Accept"] = "application/json";
                        string json = client.DownloadString(settings.JsonEndpoint);
                        List<WebcamInfo> remote = ParseJson(json);
                        foreach (WebcamInfo webcam in remote)
                        {
                            webcam.Normalize();
                            result.Add(webcam);
                        }
                    }
                    catch (Exception error)
                    {
                        errors.Add(settings.JsonEndpoint + ": " + error.Message);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Downloads the webcam image and, when enabled, the map tile. Errors are
        /// returned for logging instead of blocking the entry list.
        /// </summary>
        private static string CacheHash(string url)
        {
            return Math.Abs(url.GetHashCode()).ToString(CultureInfo.InvariantCulture);
        }

        private static string CacheExtension(string url)
        {
            string extension = string.Empty;
            try
            {
                extension = Path.GetExtension(new Uri(url).LocalPath);
            }
            catch
            {
            }
            if (string.IsNullOrEmpty(extension) || extension.Length > 5)
            {
                extension = ".jpg";
            }
            return extension;
        }

        private static bool IsImageCacheFile(string path, string baseName)
        {
            string stem = Path.GetFileNameWithoutExtension(path);
            return stem.Equals(baseName, StringComparison.Ordinal) ||
                stem.StartsWith(baseName + "_", StringComparison.Ordinal);
        }

        /// <summary>
        /// Returns the newest cached file for a webcam image URL without
        /// downloading anything. Used to fill the facade immediately when the
        /// window opens; fresh images follow in the background.
        /// </summary>
        internal string FindCachedImage(string url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }
            string baseName = "img_" + CacheHash(url);
            string extension = CacheExtension(url);
            string newest = string.Empty;
            DateTime newestTime = DateTime.MinValue;
            try
            {
                foreach (string candidate in Directory.GetFiles(cacheFolder, baseName + "*" + extension))
                {
                    if (!IsImageCacheFile(candidate, baseName))
                    {
                        continue;
                    }
                    FileInfo info = new FileInfo(candidate);
                    if (info.Length > 0 && info.LastWriteTimeUtc > newestTime)
                    {
                        newestTime = info.LastWriteTimeUtc;
                        newest = candidate;
                    }
                }
            }
            catch
            {
            }
            return newest;
        }

        internal List<string> LoadMedia(WebcamInfo webcam, bool showMap, bool refresh)
        {
            List<string> errors = new List<string>();
            try
            {
                webcam.CurrentImage = DownloadImage(webcam.ImageUrl, refresh);
            }
            catch (Exception error)
            {
                errors.Add(webcam.Title + ": " + error.Message);
            }
            if (showMap)
            {
                try
                {
                    webcam.MapImage = DownloadMap(webcam);
                }
                catch
                {
                }
            }
            return errors;
        }

        private static List<WebcamInfo> ParseJson(string json)
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            try
            {
                List<WebcamInfo> list = serializer.Deserialize<List<WebcamInfo>>(json);
                if (list != null)
                {
                    return list;
                }
            }
            catch
            {
            }
            try
            {
                Dictionary<string, object> root = serializer.Deserialize<Dictionary<string, object>>(json);
                object value;
                if (root != null && root.TryGetValue("webcams", out value))
                {
                    string nested = serializer.Serialize(value);
                    List<WebcamInfo> list = serializer.Deserialize<List<WebcamInfo>>(nested);
                    if (list != null)
                    {
                        return list;
                    }
                }
            }
            catch
            {
            }
            return new List<WebcamInfo>();
        }

        internal string DownloadImage(string url, bool refresh)
        {
            if (string.IsNullOrEmpty(url))
            {
                return string.Empty;
            }
            if (File.Exists(url))
            {
                return url;
            }
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }
            string extension = CacheExtension(url);
            string hash = CacheHash(url);
            string file = Path.Combine(cacheFolder, "img_" + hash + extension);
            if (!refresh)
            {
                string cached = FindCachedImage(url);
                if (!string.IsNullOrEmpty(cached))
                {
                    return cached;
                }
            }
            // Icons are cached by file name in MediaPortal's texture manager, so
            // a refreshed image needs a new file name; overwriting the old file
            // in place would keep showing the cached texture.
            string temp = Path.Combine(cacheFolder, "dl_" + hash + "_" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                client.DownloadFile(url, temp);
                string target = file;
                if (refresh || File.Exists(file))
                {
                    target = Path.Combine(cacheFolder, "img_" + hash + "_" +
                        DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture) + extension);
                }
                if (File.Exists(target))
                {
                    File.Delete(target);
                }
                File.Move(temp, target);
                return target;
            }
            finally
            {
                if (File.Exists(temp))
                {
                    try
                    {
                        File.Delete(temp);
                    }
                    catch
                    {
                    }
                }
            }
        }

        internal string DownloadMap(WebcamInfo webcam)
        {
            if (webcam.Latitude == 0 && webcam.Longitude == 0)
            {
                return string.Empty;
            }
            int zoom = 10;
            double lat = webcam.Latitude * Math.PI / 180.0;
            double n = Math.Pow(2.0, zoom);
            int x = (int)Math.Floor((webcam.Longitude + 180.0) / 360.0 * n);
            int y = (int)Math.Floor((1.0 - Math.Log(Math.Tan(lat) + 1.0 / Math.Cos(lat)) / Math.PI) / 2.0 * n);
            string url = string.Format(CultureInfo.InvariantCulture,
                "https://tile.openstreetmap.de/{0}/{1}/{2}.png", zoom, x, y);
            string file = Path.Combine(cacheFolder, "mapde_" + zoom + "_" + x + "_" + y + ".png");
            if (File.Exists(file) && new FileInfo(file).Length > 0)
            {
                return file;
            }
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                client.DownloadFile(url, temp);
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
                File.Move(temp, file);
            }
            finally
            {
                if (File.Exists(temp))
                {
                    try
                    {
                        File.Delete(temp);
                    }
                    catch
                    {
                    }
                }
            }
            return file;
        }

        public void Dispose()
        {
            client.Dispose();
        }
    }
}

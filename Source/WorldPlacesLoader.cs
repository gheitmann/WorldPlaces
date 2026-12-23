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
                List<string> mediaErrors = LoadMedia(webcam, settings.ShowMap);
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
        internal List<string> LoadMedia(WebcamInfo webcam, bool showMap)
        {
            List<string> errors = new List<string>();
            try
            {
                webcam.CurrentImage = DownloadImage(webcam.ImageUrl);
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

        internal string DownloadImage(string url)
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
            string extension = Path.GetExtension(new Uri(url).LocalPath);
            if (string.IsNullOrEmpty(extension) || extension.Length > 5)
            {
                extension = ".jpg";
            }
            string file = Path.Combine(cacheFolder, "img_" + Math.Abs(url.GetHashCode()).ToString(CultureInfo.InvariantCulture) + extension);
            if (File.Exists(file) && new FileInfo(file).Length > 0)
            {
                return file;
            }
            string temp = file + ".tmp";
            client.DownloadFile(url, temp);
            if (File.Exists(file))
            {
                File.Delete(file);
            }
            File.Move(temp, file);
            return file;
        }

        private string DownloadMap(WebcamInfo webcam)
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
            string temp = file + ".tmp";
            client.DownloadFile(url, temp);
            if (File.Exists(file))
            {
                File.Delete(file);
            }
            File.Move(temp, file);
            return file;
        }

        public void Dispose()
        {
            client.Dispose();
        }
    }
}

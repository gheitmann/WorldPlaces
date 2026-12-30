using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace WorldPlaces
{
    internal sealed class WorldPlacesLoader : IDisposable
    {
        private const int RequestTimeoutMilliseconds = 15000;
        private const int TileSize = 256;

        static WorldPlacesLoader()
        {
            // The tile server only speaks TLS 1.2; older .NET Framework builds
            // default to TLS 1.0 and the handshake times out silently.
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            }
            catch
            {
            }
        }

        // The composed map is a 3x3 tile grid (768x768 pixels) centered on the
        // webcam position, with a marker pin on the exact position.
        internal const int MapGridTiles = 3;
        internal const int MapSize = TileSize * MapGridTiles;

        private readonly WebClient client;
        private readonly string cacheFolder;

        internal WorldPlacesLoader()
        {
            client = new TimeoutWebClient(RequestTimeoutMilliseconds);
            client.Headers.Add("user-agent", "WorldPlaces/2.1 (MediaPortal plugin; contact: worldplaces@example.org)");
            cacheFolder = Path.Combine(Path.GetTempPath(), "WorldPlaces");
            Directory.CreateDirectory(cacheFolder);
        }

        // WebClient keeps request state per instance and is not safe for
        // parallel calls, so image downloads use one client per worker.
        private const string TileHost = "tile.openstreetmap.de";
        private static volatile string workingTileAddress;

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
                List<string> mediaErrors = LoadMedia(webcam, false);
                errors.AddRange(mediaErrors);
            }
            return result;
        }

        /// <summary>
        /// Reads the webcam entries only (catalog, own list, optional JSON
        /// endpoint). The images and map tiles are fetched separately so the
        /// window can show the list without waiting for every download.
        /// </summary>
        internal List<WebcamInfo> LoadEntries(WorldPlacesSettings settings, out List<string> errors)
        {
            errors = new List<string>();
            List<WebcamInfo> result = new List<WebcamInfo>();

            if (settings.IsWindySource)
            {
                result = LoadWindy(settings, out errors);
            }
            else if (settings.IsCatalogSource)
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
                WebcamList list = settings.ActiveOwnList;
                if (list != null)
                {
                    foreach (WebcamInfo webcam in list.Webcams)
                    {
                        result.Add(webcam.Clone());
                    }
                }

                if (list != null && !string.IsNullOrEmpty(list.JsonEndpoint))
                {
                    try
                    {
                        client.Headers["Accept"] = "application/json";
                        if (!string.IsNullOrEmpty(list.ApiKey))
                        {
                            client.Headers["Authorization"] = "Bearer " + list.ApiKey;
                            client.Headers["X-Api-Key"] = list.ApiKey;
                        }
                        else
                        {
                            client.Headers.Remove("Authorization");
                            client.Headers.Remove("X-Api-Key");
                        }
                        string json = client.DownloadString(list.JsonEndpoint);
                        List<WebcamInfo> remote = ParseJson(json);
                        foreach (WebcamInfo webcam in remote)
                        {
                            webcam.Normalize();
                            result.Add(webcam);
                        }
                    }
                    catch (Exception error)
                    {
                        errors.Add(list.JsonEndpoint + ": " + error.Message);
                    }
                }
            }

            // The stored counter wins over the Views value that came with the
            // entry, so counts survive a reload from a catalog or JSON endpoint.
            foreach (WebcamInfo webcam in result)
            {
                webcam.Views = settings.GetViews(webcam);
            }
            return result;
        }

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

        internal List<string> LoadMedia(WebcamInfo webcam, bool refresh)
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
            return errors;
        }

        internal const string WindyApiBase = "https://api.windy.com/webcams/api/v3/webcams";

        /// <summary>
        /// Request URL for the Windy Webcams API v3 list endpoint. The API key
        /// is sent in the x-windy-api-key header, never in the URL.
        /// </summary>
        internal static string BuildWindyUrl(WorldPlacesSettings settings)
        {
            StringBuilder url = new StringBuilder(WindyApiBase);
            int limit = Math.Max(1, Math.Min(50, settings.WindyLimit));
            url.Append("?limit=").Append(limit.ToString(CultureInfo.InvariantCulture));
            url.Append("&include=images,location,urls");
            url.Append("&lang=en");
            url.Append("&sortKey=popularity&sortDirection=desc");
            string countries = WorldPlacesSettings.NormalizeCountries(settings.WindyCountries);
            if (countries.Length > 0)
            {
                url.Append("&countries=").Append(Uri.EscapeDataString(countries));
            }
            return url.ToString();
        }

        /// <summary>
        /// Loads the webcam list from the Windy Webcams API (webcams.travel).
        /// The list is fetched on every window open, because the image URLs of
        /// the free tier carry tokens that expire after about ten minutes.
        /// </summary>
        internal List<WebcamInfo> LoadWindy(WorldPlacesSettings settings, out List<string> errors)
        {
            errors = new List<string>();
            List<WebcamInfo> result = new List<WebcamInfo>();
            string key = (settings.WindyApiKey ?? string.Empty).Trim();
            if (key.Length == 0)
            {
                errors.Add("Windy API key missing (plugin configuration).");
                return result;
            }
            try
            {
                client.Headers["Accept"] = "application/json";
                client.Headers["x-windy-api-key"] = key;
                client.Headers.Remove("Authorization");
                client.Headers.Remove("X-Api-Key");
                string json = client.DownloadString(BuildWindyUrl(settings));
                result = ParseWindy(json, errors);
            }
            catch (Exception error)
            {
                errors.Add("windy.com: " + error.Message);
            }
            finally
            {
                try
                {
                    client.Headers.Remove("x-windy-api-key");
                }
                catch
                {
                }
            }
            return result;
        }

        private static Dictionary<string, object> AsDict(object value)
        {
            return value as Dictionary<string, object>;
        }

        private static string AsString(object value)
        {
            return value == null ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static double AsDouble(object value)
        {
            double parsed;
            if (value != null && double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture),
                NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }
            return 0;
        }

        private static string WindyImage(Dictionary<string, object> webcam)
        {
            Dictionary<string, object> images = AsDict(GetValue(webcam, "images"));
            if (images == null)
            {
                return string.Empty;
            }
            Dictionary<string, object> current = AsDict(GetValue(images, "current"));
            if (current == null)
            {
                return string.Empty;
            }
            // The free tier only returns the smaller sizes; take the best one
            // that is present, whatever the tier.
            string[] order = new string[] { "preview", "full", "thumbnail", "icon", "large", "medium", "small" };
            foreach (string size in order)
            {
                string url = AsString(GetValue(current, size));
                if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    return url;
                }
            }
            foreach (KeyValuePair<string, object> pair in current)
            {
                string url = AsString(pair.Value);
                if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    return url;
                }
            }
            return string.Empty;
        }

        private static object GetValue(Dictionary<string, object> map, string key)
        {
            object value;
            if (map != null && map.TryGetValue(key, out value))
            {
                return value;
            }
            return null;
        }

        /// <summary>
        /// Converts the JSON of the Windy Webcams API v3 list endpoint into
        /// webcam entries. Inactive webcams and entries without an image are
        /// skipped; the source URL is the windy.com detail page of the webcam.
        /// </summary>
        internal static List<WebcamInfo> ParseWindy(string json, List<string> errors)
        {
            List<WebcamInfo> list = new List<WebcamInfo>();
            Dictionary<string, object> root = null;
            try
            {
                root = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
            }
            catch (Exception error)
            {
                if (errors != null)
                {
                    errors.Add("windy.com: " + error.Message);
                }
                return list;
            }
            if (root == null)
            {
                return list;
            }
            object raw = GetValue(root, "webcams");
            // JavaScriptSerializer returns JSON arrays as ArrayList when the
            // target is Dictionary<string, object>.
            System.Collections.IEnumerable webcams = raw as System.Collections.IEnumerable;
            if (webcams == null || raw is string || raw is Dictionary<string, object>)
            {
                if (errors != null)
                {
                    string message = AsString(GetValue(root, "message"));
                    if (message.Length == 0)
                    {
                        message = AsString(GetValue(root, "error"));
                    }
                    errors.Add("windy.com: " + (message.Length > 0 ? message : "unexpected response"));
                }
                return list;
            }
            foreach (object item in webcams)
            {
                Dictionary<string, object> map = item as Dictionary<string, object>;
                if (map == null)
                {
                    continue;
                }
                string status = AsString(GetValue(map, "status"));
                if (status.Length > 0 && !string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string image = WindyImage(map);
                if (image.Length == 0)
                {
                    continue;
                }
                Dictionary<string, object> location = AsDict(GetValue(map, "location"));
                Dictionary<string, object> urls = AsDict(GetValue(map, "urls"));
                WebcamInfo webcam = new WebcamInfo();
                webcam.Title = AsString(GetValue(map, "title")).Trim();
                webcam.Place = AsString(GetValue(location, "city")).Trim();
                if (webcam.Place.Length == 0)
                {
                    webcam.Place = AsString(GetValue(location, "region")).Trim();
                }
                webcam.Country = AsString(GetValue(location, "country")).Trim();
                webcam.Latitude = AsDouble(GetValue(location, "latitude"));
                webcam.Longitude = AsDouble(GetValue(location, "longitude"));
                webcam.Timezone = AsString(GetValue(location, "timezone")).Trim();
                webcam.ImageUrl = image;
                webcam.SourceUrl = AsString(GetValue(urls, "detail")).Trim();
                if (webcam.SourceUrl.Length == 0)
                {
                    webcam.SourceUrl = "https://www.windy.com/webcams/" + AsString(GetValue(map, "webcamId"));
                }
                webcam.Updated = AsString(GetValue(map, "lastUpdatedOn")).Trim();
                webcam.Normalize();
                if (string.IsNullOrEmpty(webcam.Place) && !string.IsNullOrEmpty(webcam.Country))
                {
                    webcam.Place = webcam.Country;
                }
                list.Add(webcam);
            }
            return list;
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
                if (!IsDownloadedImage(temp, client.ResponseHeaders))
                {
                    MediaPortal.GUI.Library.Log.Info("WorldPlaces: rejected non-image response from " + url);
                    return string.Empty;
                }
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

        /// <summary>
        /// Rejects HTTP 200 responses that carry an HTML error or hotlink block
        /// page instead of a decodable image, so they never enter the cache.
        /// </summary>
        private static bool IsDownloadedImage(string path, WebHeaderCollection headers)
        {
            try
            {
                string contentType = headers == null ? null : headers["Content-Type"];
                if (!string.IsNullOrEmpty(contentType))
                {
                    string mediaType = contentType.Split(';')[0].Trim();
                    if (!mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase) &&
                        !mediaType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }
                FileInfo info = new FileInfo(path);
                if (!info.Exists || info.Length < 12)
                {
                    return false;
                }
                using (FileStream stream = File.OpenRead(path))
                {
                    byte[] header = new byte[12];
                    if (stream.Read(header, 0, header.Length) < header.Length)
                    {
                        return false;
                    }
                    // JPEG
                    if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                    {
                        return true;
                    }
                    // PNG
                    if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                        header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
                    {
                        return true;
                    }
                    // GIF87a / GIF89a
                    if (header[0] == (byte)'G' && header[1] == (byte)'I' && header[2] == (byte)'F' &&
                        header[3] == (byte)'8' && (header[4] == (byte)'7' || header[4] == (byte)'9') && header[5] == (byte)'a')
                    {
                        return true;
                    }
                    // BMP
                    if (header[0] == (byte)'B' && header[1] == (byte)'M')
                    {
                        return true;
                    }
                    // WebP (RIFF....WEBP)
                    if (header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' &&
                        header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P')
                    {
                        return true;
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        /// <summary>
        /// Stable cache key for a coordinate pair (rounded to 5 decimals, about
        /// one metre) so cached maps survive a restart.
        /// </summary>
        internal static string MapCacheKey(double latitude, double longitude)
        {
            string text = latitude.ToString("0.00000", CultureInfo.InvariantCulture) + "_" +
                longitude.ToString("0.00000", CultureInfo.InvariantCulture);
            uint hash = 2166136261u;
            foreach (char ch in text)
            {
                hash ^= ch;
                hash *= 16777619u;
            }
            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }

        private static void WorldPixel(double latitude, double longitude, int zoom,
            out double pixelX, out double pixelY)
        {
            double world = TileSize * Math.Pow(2.0, zoom);
            double lat = Math.Max(-85.05112878, Math.Min(85.05112878, latitude));
            double radians = lat * Math.PI / 180.0;
            pixelX = (longitude + 180.0) / 360.0 * world;
            pixelY = (1.0 - Math.Log(Math.Tan(radians) + 1.0 / Math.Cos(radians)) / Math.PI) / 2.0 * world;
        }

        private string TileFile(int zoom, int x, int y)
        {
            return Path.Combine(cacheFolder, "tile_" + zoom.ToString(CultureInfo.InvariantCulture) + "_" +
                x.ToString(CultureInfo.InvariantCulture) + "_" + y.ToString(CultureInfo.InvariantCulture) + ".png");
        }

        /// <summary>
        /// Downloads a single OpenStreetMap tile into the cache. Returns false
        /// when the tile could not be fetched; cached tiles are not fetched
        /// again.
        /// </summary>
        private bool EnsureTile(int zoom, int x, int y)
        {
            int tiles = 1 << zoom;
            int wrappedX = ((x % tiles) + tiles) % tiles;
            if (y < 0 || y >= tiles)
            {
                return false;
            }
            string file = TileFile(zoom, wrappedX, y);
            if (File.Exists(file) && new FileInfo(file).Length > 0)
            {
                return true;
            }
            string relativePath = "/" + zoom.ToString(CultureInfo.InvariantCulture) + "/" +
                wrappedX.ToString(CultureInfo.InvariantCulture) + "/" + y.ToString(CultureInfo.InvariantCulture) + ".png";
            return DownloadTile(relativePath, file);
        }

        // The DNS name has more than one address and one of them currently
        // does not answer, so .NET waits for its connect timeout on every new
        // connection. The working address is resolved once and then used with
        // the Host header (certificate validation still checks the host name).
        private static bool DownloadTile(string relativePath, string targetFile)
        {
            string known = workingTileAddress;
            if (!string.IsNullOrEmpty(known))
            {
                if (FetchTile("https://" + known + relativePath, true, 8000, targetFile))
                {
                    return true;
                }
                workingTileAddress = null;
            }
            IPAddress[] addresses = null;
            try
            {
                addresses = Dns.GetHostAddresses(TileHost);
            }
            catch
            {
            }
            if (addresses != null)
            {
                foreach (IPAddress address in addresses)
                {
                    if (address.AddressFamily != AddressFamily.InterNetwork)
                    {
                        continue;
                    }
                    string ip = address.ToString();
                    if (ip == known)
                    {
                        continue;
                    }
                    if (FetchTile("https://" + ip + relativePath, true, 4000, targetFile))
                    {
                        workingTileAddress = ip;
                        return true;
                    }
                }
            }
            return FetchTile("https://" + TileHost + relativePath, false, 20000, targetFile);
        }

        private static bool FetchTile(string url, bool setHost, int timeoutMilliseconds, string targetFile)
        {
            string temp = targetFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Proxy = null;
                request.Timeout = timeoutMilliseconds;
                request.ReadWriteTimeout = timeoutMilliseconds;
                request.UserAgent = "WorldPlaces/2.1 (MediaPortal plugin; contact: worldplaces@example.org)";
                request.Accept = "image/png,image/*";
                request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                if (setHost)
                {
                    request.Host = TileHost;
                }
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    if (response.StatusCode != HttpStatusCode.OK)
                    {
                        return false;
                    }
                    using (Stream stream = response.GetResponseStream())
                    using (FileStream output = File.Create(temp))
                    {
                        stream.CopyTo(output);
                    }
                }
                if (!File.Exists(temp) || new FileInfo(temp).Length == 0)
                {
                    return false;
                }
                if (File.Exists(targetFile))
                {
                    File.Delete(targetFile);
                }
                File.Move(temp, targetFile);
                return true;
            }
            catch
            {
                return false;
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

        /// <summary>
        /// Builds the map image for a webcam at the given zoom level: a 3x3
        /// OpenStreetMap tile grid centered on the coordinates with the marker
        /// pin on the exact position. The composed image is cached per
        /// coordinate and zoom, so changing the zoom level back is instant.
        /// Returns an empty string when no tile could be loaded.
        /// </summary>
        internal string DownloadMap(WebcamInfo webcam, int zoom)
        {
            if (webcam == null || (webcam.Latitude == 0 && webcam.Longitude == 0))
            {
                return string.Empty;
            }
            if (zoom < WorldPlacesSettings.MinMapZoom || zoom > WorldPlacesSettings.MaxMapZoom)
            {
                zoom = WorldPlacesSettings.MinMapZoom;
            }
            string file = Path.Combine(cacheFolder, "map_" + MapCacheKey(webcam.Latitude, webcam.Longitude) + "_" +
                zoom.ToString(CultureInfo.InvariantCulture) + ".png");
            if (File.Exists(file) && new FileInfo(file).Length > 0)
            {
                return file;
            }

            double centerX;
            double centerY;
            WorldPixel(webcam.Latitude, webcam.Longitude, zoom, out centerX, out centerY);
            double left = centerX - MapSize / 2.0;
            double top = centerY - MapSize / 2.0;
            int firstX = (int)Math.Floor(left / TileSize);
            int firstY = (int)Math.Floor(top / TileSize);
            int lastX = (int)Math.Floor((left + MapSize - 1) / TileSize);
            int lastY = (int)Math.Floor((top + MapSize - 1) / TileSize);

            List<Point> tilesToLoad = new List<Point>();
            for (int tx = firstX; tx <= lastX; tx++)
            {
                for (int ty = firstY; ty <= lastY; ty++)
                {
                    tilesToLoad.Add(new Point(tx, ty));
                }
            }

            // Fetch missing tiles in parallel (at most four at a time); the
            // tile cache already holds most of them after the first view.
            int loaded = 0;
            object sync = new object();
            Parallel.ForEach(tilesToLoad, new ParallelOptions { MaxDegreeOfParallelism = 4 }, delegate(Point tile)
            {
                if (EnsureTile(zoom, tile.X, tile.Y))
                {
                    lock (sync)
                    {
                        loaded++;
                    }
                }
            });
            if (loaded == 0)
            {
                return string.Empty;
            }

            string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (Bitmap bitmap = new Bitmap(MapSize, MapSize, PixelFormat.Format32bppArgb))
                {
                    using (Graphics graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.FromArgb(232, 232, 232));
                        foreach (Point tile in tilesToLoad)
                        {
                            int tiles = 1 << zoom;
                            int wrappedX = ((tile.X % tiles) + tiles) % tiles;
                            string tileFile = TileFile(zoom, wrappedX, tile.Y);
                            if (!File.Exists(tileFile))
                            {
                                continue;
                            }
                            float drawX = (float)(tile.X * TileSize - left);
                            float drawY = (float)(tile.Y * TileSize - top);
                            try
                            {
                                using (Image image = Image.FromFile(tileFile))
                                {
                                    graphics.DrawImage(image, drawX, drawY, TileSize, TileSize);
                                }
                            }
                            catch
                            {
                                // A damaged tile is fetched again next time.
                                try
                                {
                                    File.Delete(tileFile);
                                }
                                catch
                                {
                                }
                            }
                        }
                        GraphicsPath pin = CreatePinPath((float)(centerX - left), (float)(centerY - top));
                        using (SolidBrush shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                        {
                            graphics.FillEllipse(shadow, (float)(centerX - left) - 9, (float)(centerY - top) - 3, 18, 7);
                        }
                        using (GraphicsPath outline = (GraphicsPath)pin.Clone())
                        {
                            using (Pen pen = new Pen(Color.White, 3.0f))
                            {
                                pen.LineJoin = LineJoin.Round;
                                graphics.DrawPath(pen, outline);
                            }
                        }
                        using (SolidBrush brush = new SolidBrush(Color.FromArgb(215, 30, 30)))
                        {
                            graphics.FillPath(brush, pin);
                        }
                        using (SolidBrush dot = new SolidBrush(Color.White))
                        {
                            float headX = (float)(centerX - left);
                            float headY = (float)(centerY - top) - 30.0f;
                            graphics.FillEllipse(dot, headX - 5.0f, headY - 5.0f, 10.0f, 10.0f);
                        }
                        pin.Dispose();
                    }
                    bitmap.Save(temp, ImageFormat.Png);
                }
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
                File.Move(temp, file);
                return file;
            }
            catch
            {
                return string.Empty;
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

        // Classic map pin: a round head above the point, tapering down to the
        // exact coordinate so the tip marks the position at every zoom level.
        private static GraphicsPath CreatePinPath(float x, float y)
        {
            GraphicsPath path = new GraphicsPath();
            float headY = y - 30.0f;
            float radius = 15.0f;
            path.AddEllipse(x - radius, headY - radius, radius * 2.0f, radius * 2.0f);
            PointF[] tip = new PointF[]
            {
                new PointF(x - 9.5f, headY + 11.0f),
                new PointF(x + 9.5f, headY + 11.0f),
                new PointF(x, y)
            };
            path.AddPolygon(tip);
            path.FillMode = FillMode.Winding;
            return path;
        }

        public void Dispose()
        {
            client.Dispose();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using MediaPortal.Profile;

namespace WorldPlaces
{
    internal sealed class WebcamInfo
    {
        public string Title { get; set; }
        public string Place { get; set; }
        public string Country { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string Timezone { get; set; }
        public string ImageUrl { get; set; }
        public string SourceUrl { get; set; }
        public int Rating { get; set; }
        public int Views { get; set; }
        public string Updated { get; set; }

        [ScriptIgnore]
        internal string CurrentImage { get; set; }

        [ScriptIgnore]
        internal string MapImage { get; set; }

        // Zoom level of the map currently in MapImage; 0 when no map is shown.
        [ScriptIgnore]
        internal int MapZoom { get; set; }

        public WebcamInfo()
        {
            Title = string.Empty;
            Place = string.Empty;
            Country = string.Empty;
            Timezone = string.Empty;
            ImageUrl = string.Empty;
            SourceUrl = string.Empty;
            Updated = string.Empty;
            CurrentImage = string.Empty;
            MapImage = string.Empty;
            MapZoom = 0;
        }

        internal WebcamInfo Clone()
        {
            return new WebcamInfo
            {
                Title = Title,
                Place = Place,
                Country = Country,
                Latitude = Latitude,
                Longitude = Longitude,
                Timezone = Timezone,
                ImageUrl = ImageUrl,
                SourceUrl = SourceUrl,
                Rating = Rating,
                Views = Views,
                Updated = Updated
            };
        }

        internal void Normalize()
        {
            if (string.IsNullOrEmpty(Title))
            {
                Title = Place;
            }
            if (string.IsNullOrEmpty(Title))
            {
                Title = "Webcam";
            }
        }
    }

    /// <summary>
    /// One user-defined webcam list. A list has a name and its own entries and
    /// may additionally merge entries from a JSON endpoint.
    /// </summary>
    internal sealed class WebcamList
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<WebcamInfo> Webcams { get; set; }
        public string JsonEndpoint { get; set; }
        public string ApiKey { get; set; }

        public WebcamList()
        {
            Id = string.Empty;
            Name = string.Empty;
            Webcams = new List<WebcamInfo>();
            JsonEndpoint = string.Empty;
            ApiKey = string.Empty;
        }

        internal void Normalize()
        {
            if (Webcams == null)
            {
                Webcams = new List<WebcamInfo>();
            }
            Webcams.RemoveAll(delegate(WebcamInfo webcam) { return webcam == null; });
            foreach (WebcamInfo webcam in Webcams)
            {
                webcam.Normalize();
            }
            if (Name == null)
            {
                Name = string.Empty;
            }
            if (JsonEndpoint == null)
            {
                JsonEndpoint = string.Empty;
            }
            if (ApiKey == null)
            {
                ApiKey = string.Empty;
            }
        }

        internal string DisplayName(bool german)
        {
            if (!string.IsNullOrEmpty(Name))
            {
                return Name;
            }
            return german ? "Eigene Liste" : "Own list";
        }
    }

    internal sealed class WorldPlacesSettings
    {
        private const string Section = "WorldPlaces";
        internal const int MinMapZoom = 10;
        internal const int MaxMapZoom = 16;

        public List<WebcamList> OwnLists { get; set; }
        public string OwnListId { get; set; }
        public string ListSource { get; set; }
        public string Catalog { get; set; }
        public string WindyApiKey { get; set; }
        public string WindyCountries { get; set; }
        public int WindyLimit { get; set; }
        public int RefreshSeconds { get; set; }
        public bool ShowMap { get; set; }
        public string ViewMode { get; set; }
        public string FacadeLayout { get; set; }
        public int MapZoom { get; set; }
        public bool CountViews { get; set; }
        public bool EnableRating { get; set; }
        public Dictionary<string, int> ViewCounts { get; set; }

        /// <summary>User rating (0-5) per image key, stored like the view counters.</summary>
        public Dictionary<string, int> RatingOverrides { get; set; }

        internal WorldPlacesSettings()
        {
            OwnLists = new List<WebcamList>();
            OwnListId = string.Empty;
            ListSource = string.Empty;
            Catalog = string.Empty;
            WindyApiKey = string.Empty;
            WindyCountries = string.Empty;
            WindyLimit = 50;
            RefreshSeconds = 300;
            ShowMap = true;
            ViewMode = "Images";
            FacadeLayout = "SmallIcons";
            MapZoom = MinMapZoom;
            CountViews = true;
            EnableRating = true;
            ViewCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            RatingOverrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        internal bool IsCatalogSource
        {
            get { return string.Equals(ListSource, "catalog", StringComparison.OrdinalIgnoreCase); }
        }

        internal bool IsOwnSource
        {
            get { return string.Equals(ListSource, "own", StringComparison.OrdinalIgnoreCase); }
        }

        internal bool IsWindySource
        {
            get { return string.Equals(ListSource, "windy", StringComparison.OrdinalIgnoreCase); }
        }

        internal WebcamList FindOwnList(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            foreach (WebcamList list in OwnLists)
            {
                if (string.Equals(list.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return list;
                }
            }
            return null;
        }

        /// <summary>
        /// The own list that is active in the window (and the target for
        /// "Copy to own"): the selected list or the first remaining one.
        /// </summary>
        internal WebcamList ActiveOwnList
        {
            get
            {
                WebcamList list = FindOwnList(OwnListId);
                if (list == null && OwnLists.Count > 0)
                {
                    list = OwnLists[0];
                }
                return list;
            }
        }

        internal static string NewListId()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        /// <summary>
        /// Stable key for the view counter of one image: the image URL when set
        /// (the same picture keeps its counter across lists), otherwise the title.
        /// </summary>
        internal static string ViewKey(WebcamInfo webcam)
        {
            if (webcam == null)
            {
                return string.Empty;
            }
            string url = (webcam.ImageUrl ?? string.Empty).Trim();
            if (url.Length > 0)
            {
                return "u:" + url.ToLowerInvariant();
            }
            string title = (webcam.Title ?? string.Empty).Trim();
            return "t:" + title.ToLowerInvariant();
        }

        /// <summary>
        /// Effective views of a webcam: the stored counter when there is one,
        /// otherwise the value that came with the entry (own list or JSON source).
        /// </summary>
        internal int GetViews(WebcamInfo webcam)
        {
            if (webcam == null)
            {
                return 0;
            }
            string key = ViewKey(webcam);
            int stored;
            if (ViewCounts != null && key.Length > 0 && ViewCounts.TryGetValue(key, out stored))
            {
                return stored < 0 ? 0 : stored;
            }
            return webcam.Views > 0 ? webcam.Views : 0;
        }

        internal void SetViews(WebcamInfo webcam, int views)
        {
            if (webcam == null)
            {
                return;
            }
            int value = views < 0 ? 0 : views;
            webcam.Views = value;
            string key = ViewKey(webcam);
            if (key.Length > 0)
            {
                if (ViewCounts == null)
                {
                    ViewCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                }
                ViewCounts[key] = value;
            }
        }

        /// <summary>
        /// Counts one view of the image as shown in the overlay. Returns the new
        /// count; leaves the value untouched when counting is switched off.
        /// </summary>
        internal int CountView(WebcamInfo webcam)
        {
            if (webcam == null)
            {
                return 0;
            }
            int views = GetViews(webcam);
            if (!CountViews)
            {
                return views;
            }
            SetViews(webcam, views + 1);
            return views + 1;
        }

        /// <summary>
        /// Effective rating of a webcam: the user's stored rating when there is
        /// one, otherwise the value that came with the entry (own list or JSON
        /// source). Always 0-5; 0 means "not rated". EnableRating only controls
        /// whether ratings are shown and editable, never whether they are kept.
        /// </summary>
        internal int GetRating(WebcamInfo webcam)
        {
            if (webcam == null)
            {
                return 0;
            }
            string key = ViewKey(webcam);
            int stored;
            if (RatingOverrides != null && key.Length > 0 && RatingOverrides.TryGetValue(key, out stored))
            {
                return stored < 0 ? 0 : (stored > 5 ? 5 : stored);
            }
            return webcam.Rating < 0 ? 0 : (webcam.Rating > 5 ? 5 : webcam.Rating);
        }

        /// <summary>Stores the user's rating (0-5) for the image key of a webcam.</summary>
        internal void SetRating(WebcamInfo webcam, int rating)
        {
            if (webcam == null)
            {
                return;
            }
            int value = rating < 0 ? 0 : (rating > 5 ? 5 : rating);
            string key = ViewKey(webcam);
            if (key.Length == 0)
            {
                return;
            }
            if (RatingOverrides == null)
            {
                RatingOverrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }
            RatingOverrides[key] = value;
        }

        /// <summary>Drops the user's rating; the entry's own rating applies again.</summary>
        internal void ClearRating(WebcamInfo webcam)
        {
            if (webcam == null || RatingOverrides == null)
            {
                return;
            }
            string key = ViewKey(webcam);
            if (key.Length > 0)
            {
                RatingOverrides.Remove(key);
            }
        }

        internal bool HasStoredRating(WebcamInfo webcam)
        {
            if (webcam == null || RatingOverrides == null)
            {
                return false;
            }
            string key = ViewKey(webcam);
            return key.Length > 0 && RatingOverrides.ContainsKey(key);
        }

        /// <summary>
        /// Drops every user rating: the stored overrides and the rating values
        /// of the own lists. Catalogue entries keep the rating of their JSON
        /// source, which is not a user rating.
        /// </summary>
        internal void ResetAllRatings()
        {
            if (RatingOverrides != null)
            {
                RatingOverrides.Clear();
            }
            foreach (WebcamList list in OwnLists)
            {
                if (list != null && list.Webcams != null)
                {
                    foreach (WebcamInfo webcam in list.Webcams)
                    {
                        if (webcam != null)
                        {
                            webcam.Rating = 0;
                        }
                    }
                }
            }
        }

        internal void ResetAllViews()
        {
            if (ViewCounts == null)
            {
                ViewCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }
            foreach (string key in new List<string>(ViewCounts.Keys))
            {
                ViewCounts[key] = 0;
            }
            foreach (WebcamList list in OwnLists)
            {
                if (list != null && list.Webcams != null)
                {
                    foreach (WebcamInfo webcam in list.Webcams)
                    {
                        SetViews(webcam, 0);
                    }
                }
            }
            foreach (WebcamCatalog catalog in WorldPlacesCatalogStore.LoadAll())
            {
                foreach (WebcamInfo webcam in catalog.Webcams)
                {
                    SetViews(webcam, 0);
                }
            }
        }

        internal string ActiveListName(bool german)
        {
            if (IsWindySource)
            {
                // Courtesy line requested by the Windy Webcams API terms.
                return "Webcams provided by windy.com";
            }
            if (IsCatalogSource)
            {
                WebcamCatalog catalog = WorldPlacesCatalogStore.Find(Catalog);
                if (catalog != null)
                {
                    return catalog.DisplayName(german);
                }
                return Catalog;
            }
            WebcamList list = ActiveOwnList;
            if (list != null)
            {
                return list.DisplayName(german);
            }
            return german ? "Eigene Liste" : "Own list";
        }

        internal static WorldPlacesSettings Load()
        {
            WorldPlacesSettings settings = new WorldPlacesSettings();
            List<WebcamInfo> legacyWebcams = null;
            string legacyEndpoint = string.Empty;
            string legacyApiKey = string.Empty;
            try
            {
                using (Settings reader = new MPSettings())
                {
                    string ownListsJson = reader.GetValueAsString(Section, "ownLists", string.Empty);
                    if (!string.IsNullOrEmpty(ownListsJson))
                    {
                        try
                        {
                            List<WebcamList> lists = new JavaScriptSerializer().Deserialize<List<WebcamList>>(ownListsJson);
                            if (lists != null)
                            {
                                settings.OwnLists = lists;
                            }
                        }
                        catch
                        {
                        }
                    }
                    settings.OwnListId = reader.GetValueAsString(Section, "ownListId", string.Empty);
                    settings.ListSource = reader.GetValueAsString(Section, "listSource", string.Empty);
                    settings.Catalog = reader.GetValueAsString(Section, "catalog", string.Empty);
                    settings.WindyApiKey = reader.GetValueAsString(Section, "windyApiKey", string.Empty);
                    settings.WindyCountries = reader.GetValueAsString(Section, "windyCountries", string.Empty);
                    settings.WindyLimit = reader.GetValueAsInt(Section, "windyLimit", settings.WindyLimit);
                    settings.RefreshSeconds = reader.GetValueAsInt(Section, "refreshSeconds", settings.RefreshSeconds);
                    settings.ShowMap = reader.GetValueAsBool(Section, "showMap", settings.ShowMap);
                    settings.ViewMode = reader.GetValueAsString(Section, "viewMode", settings.ViewMode);
                    settings.FacadeLayout = reader.GetValueAsString(Section, "facadeLayout", settings.FacadeLayout);
                    settings.MapZoom = reader.GetValueAsInt(Section, "mapZoom", settings.MapZoom);
                    settings.CountViews = reader.GetValueAsBool(Section, "countViews", settings.CountViews);
                    settings.EnableRating = reader.GetValueAsBool(Section, "enableRating", settings.EnableRating);
                    string viewCountsJson = reader.GetValueAsString(Section, "viewCounts", string.Empty);
                    if (!string.IsNullOrEmpty(viewCountsJson))
                    {
                        try
                        {
                            Dictionary<string, int> counts = new JavaScriptSerializer().Deserialize<Dictionary<string, int>>(viewCountsJson);
                            if (counts != null)
                            {
                                settings.ViewCounts = new Dictionary<string, int>(counts, StringComparer.OrdinalIgnoreCase);
                            }
                        }
                        catch
                        {
                        }
                    }
                    string ratingsJson = reader.GetValueAsString(Section, "ratings", string.Empty);
                    if (!string.IsNullOrEmpty(ratingsJson))
                    {
                        try
                        {
                            Dictionary<string, int> ratings = new JavaScriptSerializer().Deserialize<Dictionary<string, int>>(ratingsJson);
                            if (ratings != null)
                            {
                                settings.RatingOverrides = new Dictionary<string, int>(ratings, StringComparer.OrdinalIgnoreCase);
                            }
                        }
                        catch
                        {
                        }
                    }

                    // Settings written up to 2.1.15: one unnamed own list ("webcams")
                    // and a global JSON endpoint that was selected as its own source.
                    string legacyJson = reader.GetValueAsString(Section, "webcams", string.Empty);
                    if (!string.IsNullOrEmpty(legacyJson))
                    {
                        try
                        {
                            List<WebcamInfo> webcams = new JavaScriptSerializer().Deserialize<List<WebcamInfo>>(legacyJson);
                            if (webcams != null)
                            {
                                legacyWebcams = webcams;
                            }
                        }
                        catch
                        {
                        }
                    }
                    legacyEndpoint = reader.GetValueAsString(Section, "jsonEndpoint", string.Empty);
                    legacyApiKey = reader.GetValueAsString(Section, "apiKey", string.Empty);
                }
            }
            catch
            {
            }
            settings.MigrateLegacy(legacyWebcams, legacyEndpoint, legacyApiKey);
            settings.Normalize();
            return settings;
        }

        /// <summary>
        /// Moves the single own list and the global JSON endpoint of older
        /// versions into the named list model, so upgrades keep working without
        /// touching MediaPortal.xml by hand.
        /// </summary>
        internal void MigrateLegacy(List<WebcamInfo> legacyWebcams, string legacyEndpoint, string legacyApiKey)
        {
            if (OwnLists == null)
            {
                OwnLists = new List<WebcamList>();
            }
            if (OwnLists.Count > 0)
            {
                return;
            }
            bool legacySelected = string.Equals(ListSource, "own", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(ListSource, "endpoint", StringComparison.OrdinalIgnoreCase);
            bool hasEntries = legacyWebcams != null && legacyWebcams.Count > 0;
            if (!legacySelected && !hasEntries && string.IsNullOrEmpty(legacyEndpoint))
            {
                return;
            }
            WebcamList list = new WebcamList();
            list.Id = "own";
            list.Name = string.Empty;
            if (legacyWebcams != null)
            {
                list.Webcams.AddRange(legacyWebcams);
            }
            list.JsonEndpoint = legacyEndpoint ?? string.Empty;
            list.ApiKey = legacyApiKey ?? string.Empty;
            OwnLists.Add(list);
            if (legacySelected)
            {
                ListSource = "own";
                OwnListId = list.Id;
            }
        }

        /// <summary>
        /// Sanitises the comma separated ISO country list of the Windy source:
        /// upper case two letter codes, no duplicates, at most 10 (API limit).
        /// </summary>
        internal static string NormalizeCountries(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            List<string> codes = new List<string>();
            foreach (string part in value.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string code = part.Trim().ToUpperInvariant();
                if (code.Length != 2 || !char.IsLetter(code[0]) || !char.IsLetter(code[1]))
                {
                    continue;
                }
                if (!codes.Contains(code))
                {
                    codes.Add(code);
                }
                if (codes.Count >= 10)
                {
                    break;
                }
            }
            return string.Join(",", codes.ToArray());
        }

        internal void Normalize()
        {
            if (OwnLists == null)
            {
                OwnLists = new List<WebcamList>();
            }
            OwnLists.RemoveAll(delegate(WebcamList list) { return list == null; });
            foreach (WebcamList list in OwnLists)
            {
                list.Normalize();
            }
            // Every install keeps at least one own list so the settings window
            // always has a list to add entries to.
            if (OwnLists.Count == 0)
            {
                WebcamList empty = new WebcamList();
                empty.Id = "own";
                OwnLists.Add(empty);
            }
            foreach (WebcamList list in OwnLists)
            {
                if (string.IsNullOrEmpty(list.Id))
                {
                    list.Id = NewListId();
                }
            }
            if (FindOwnList(OwnListId) == null)
            {
                OwnListId = ActiveOwnList != null ? ActiveOwnList.Id : string.Empty;
            }
            if (RefreshSeconds < 0 || RefreshSeconds > 86400)
            {
                RefreshSeconds = 300;
            }
            if (string.IsNullOrEmpty(ViewMode))
            {
                ViewMode = "Images";
            }
            if (string.IsNullOrEmpty(FacadeLayout))
            {
                FacadeLayout = "SmallIcons";
            }
            if (MapZoom < MinMapZoom || MapZoom > MaxMapZoom)
            {
                MapZoom = MinMapZoom;
            }
            if (ViewCounts == null)
            {
                ViewCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }
            foreach (string key in new List<string>(ViewCounts.Keys))
            {
                if (string.IsNullOrEmpty(key) || ViewCounts[key] < 0)
                {
                    ViewCounts.Remove(key);
                }
            }
            if (RatingOverrides == null)
            {
                RatingOverrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }
            foreach (string key in new List<string>(RatingOverrides.Keys))
            {
                if (string.IsNullOrEmpty(key) || RatingOverrides[key] < 0 || RatingOverrides[key] > 5)
                {
                    RatingOverrides.Remove(key);
                }
            }
            bool catalog = string.Equals(ListSource, "catalog", StringComparison.OrdinalIgnoreCase);
            bool own = string.Equals(ListSource, "own", StringComparison.OrdinalIgnoreCase);
            bool windy = string.Equals(ListSource, "windy", StringComparison.OrdinalIgnoreCase);
            if (WindyApiKey == null)
            {
                WindyApiKey = string.Empty;
            }
            WindyCountries = NormalizeCountries(WindyCountries);
            if (WindyLimit < 1 || WindyLimit > 50)
            {
                WindyLimit = 50;
            }
            if (catalog)
            {
                if (WorldPlacesCatalogStore.Find(Catalog) == null)
                {
                    List<WebcamCatalog> catalogs = WorldPlacesCatalogStore.LoadAll();
                    if (catalogs.Count > 0)
                    {
                        Catalog = catalogs[0].Id;
                    }
                    else
                    {
                        // No catalog installed: fall back to the own list.
                        ListSource = "own";
                        Catalog = string.Empty;
                    }
                }
            }
            else if (windy)
            {
                Catalog = string.Empty;
            }
            else if (!own)
            {
                // No explicit selection stored (fresh install or upgrade from a
                // version without the list selection): keep the previous
                // behaviour - use the own list when it has content or a JSON
                // endpoint, otherwise the first built-in catalog.
                WebcamList active = ActiveOwnList;
                bool hasContent = active != null && (active.Webcams.Count > 0 || !string.IsNullOrEmpty(active.JsonEndpoint));
                if (hasContent)
                {
                    ListSource = "own";
                    Catalog = string.Empty;
                }
                else
                {
                    List<WebcamCatalog> catalogs = WorldPlacesCatalogStore.LoadAll();
                    if (catalogs.Count > 0)
                    {
                        ListSource = "catalog";
                        Catalog = catalogs[0].Id;
                    }
                    else
                    {
                        ListSource = "own";
                        Catalog = string.Empty;
                    }
                }
            }
            else
            {
                Catalog = string.Empty;
            }
        }

        internal void Save()
        {
            Normalize();
            string json = new JavaScriptSerializer().Serialize(OwnLists);
            string viewCountsJson = new JavaScriptSerializer().Serialize(ViewCounts ?? new Dictionary<string, int>());
            string ratingsJson = new JavaScriptSerializer().Serialize(RatingOverrides ?? new Dictionary<string, int>());
            using (Settings writer = new MPSettings())
            {
                writer.SetValue(Section, "ownLists", json);
                writer.SetValue(Section, "ownListId", OwnListId);
                writer.SetValue(Section, "listSource", ListSource);
                writer.SetValue(Section, "catalog", Catalog);
                writer.SetValue(Section, "windyApiKey", WindyApiKey ?? string.Empty);
                writer.SetValue(Section, "windyCountries", WindyCountries ?? string.Empty);
                writer.SetValue(Section, "windyLimit", WindyLimit);
                writer.SetValue(Section, "refreshSeconds", RefreshSeconds);
                writer.SetValueAsBool(Section, "showMap", ShowMap);
                writer.SetValue(Section, "viewMode", ViewMode);
                writer.SetValue(Section, "facadeLayout", FacadeLayout);
                writer.SetValue(Section, "mapZoom", MapZoom);
                writer.SetValueAsBool(Section, "countViews", CountViews);
                writer.SetValueAsBool(Section, "enableRating", EnableRating);
                writer.SetValue(Section, "viewCounts", viewCountsJson);
                writer.SetValue(Section, "ratings", ratingsJson);
            }
        }
    }
}

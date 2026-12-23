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

    internal sealed class WorldPlacesSettings
    {
        private const string Section = "WorldPlaces";

        public List<WebcamInfo> Webcams { get; set; }
        public string JsonEndpoint { get; set; }
        public string ApiKey { get; set; }
        public int RefreshSeconds { get; set; }
        public bool ShowMap { get; set; }
        public string ViewMode { get; set; }

        // Active list: "catalog" (built-in read-only catalog named by Catalog),
        // "own" (the manual entries) or "endpoint" (manual entries plus the JSON
        // endpoint). An empty value is derived in Normalize() so upgrades keep
        // working without a settings migration.
        public string ListSource { get; set; }
        public string Catalog { get; set; }

        // Remembered facade layout, so the view a user picked is restored the
        // next time the window opens.
        public string FacadeLayout { get; set; }

        internal WorldPlacesSettings()
        {
            Webcams = new List<WebcamInfo>();
            JsonEndpoint = string.Empty;
            ApiKey = string.Empty;
            RefreshSeconds = 300;
            ShowMap = true;
            ViewMode = "Images";
            ListSource = string.Empty;
            Catalog = string.Empty;
            FacadeLayout = "SmallIcons";
        }

        internal bool IsCatalogSource
        {
            get { return string.Equals(ListSource, "catalog", StringComparison.OrdinalIgnoreCase); }
        }

        internal bool IsEndpointSource
        {
            get { return string.Equals(ListSource, "endpoint", StringComparison.OrdinalIgnoreCase); }
        }

        internal string ActiveListName(bool german)
        {
            if (IsCatalogSource)
            {
                WebcamCatalog catalog = WorldPlacesCatalogStore.Find(Catalog);
                if (catalog != null)
                {
                    return catalog.DisplayName(german);
                }
                return Catalog;
            }
            if (IsEndpointSource)
            {
                return german ? "JSON-Endpunkt" : "JSON endpoint";
            }
            return german ? "Eigene Liste" : "Own list";
        }

        internal static WorldPlacesSettings Load()
        {
            WorldPlacesSettings settings = new WorldPlacesSettings();
            try
            {
                using (Settings reader = new MPSettings())
                {
                    string json = reader.GetValueAsString(Section, "webcams", string.Empty);
                    if (!string.IsNullOrEmpty(json))
                    {
                        List<WebcamInfo> webcams = new JavaScriptSerializer().Deserialize<List<WebcamInfo>>(json);
                        if (webcams != null)
                        {
                            settings.Webcams = webcams;
                        }
                    }
                    settings.JsonEndpoint = reader.GetValueAsString(Section, "jsonEndpoint", settings.JsonEndpoint);
                    settings.ApiKey = reader.GetValueAsString(Section, "apiKey", settings.ApiKey);
                    settings.RefreshSeconds = reader.GetValueAsInt(Section, "refreshSeconds", settings.RefreshSeconds);
                    settings.ShowMap = reader.GetValueAsBool(Section, "showMap", settings.ShowMap);
                    settings.ViewMode = reader.GetValueAsString(Section, "viewMode", settings.ViewMode);
                    settings.ListSource = reader.GetValueAsString(Section, "listSource", settings.ListSource);
                    settings.Catalog = reader.GetValueAsString(Section, "catalog", settings.Catalog);
                    settings.FacadeLayout = reader.GetValueAsString(Section, "facadeLayout", settings.FacadeLayout);
                }
            }
            catch
            {
            }
            settings.Normalize();
            return settings;
        }

        internal void Normalize()
        {
            if (Webcams == null)
            {
                Webcams = new List<WebcamInfo>();
            }
            foreach (WebcamInfo webcam in Webcams)
            {
                webcam.Normalize();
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
            bool catalog = string.Equals(ListSource, "catalog", StringComparison.OrdinalIgnoreCase);
            bool own = string.Equals(ListSource, "own", StringComparison.OrdinalIgnoreCase);
            bool endpoint = string.Equals(ListSource, "endpoint", StringComparison.OrdinalIgnoreCase);
            if (!catalog && !own && !endpoint)
            {
                // No explicit selection stored yet (fresh install or upgrade from
                // a version without the list selection): keep the previous
                // behaviour, which used the manual entries and the JSON endpoint
                // whenever one was set.
                if (!string.IsNullOrEmpty(JsonEndpoint))
                {
                    ListSource = "endpoint";
                }
                else if (Webcams.Count > 0)
                {
                    ListSource = "own";
                }
                else
                {
                    ListSource = "catalog";
                }
            }
            if (ListSource == "catalog" || catalog)
            {
                ListSource = "catalog";
                if (WorldPlacesCatalogStore.Find(Catalog) == null)
                {
                    List<WebcamCatalog> catalogs = WorldPlacesCatalogStore.LoadAll();
                    if (catalogs.Count > 0)
                    {
                        Catalog = catalogs[0].Id;
                    }
                    else
                    {
                        // No catalog installed: fall back to the manual list.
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
            string json = new JavaScriptSerializer().Serialize(Webcams);
            using (Settings writer = new MPSettings())
            {
                writer.SetValue(Section, "webcams", json);
                writer.SetValue(Section, "jsonEndpoint", JsonEndpoint);
                writer.SetValue(Section, "apiKey", ApiKey);
                writer.SetValue(Section, "refreshSeconds", RefreshSeconds);
                writer.SetValueAsBool(Section, "showMap", ShowMap);
                writer.SetValue(Section, "viewMode", ViewMode);
                writer.SetValue(Section, "listSource", ListSource);
                writer.SetValue(Section, "catalog", Catalog);
                writer.SetValue(Section, "facadeLayout", FacadeLayout);
            }
        }
    }
}

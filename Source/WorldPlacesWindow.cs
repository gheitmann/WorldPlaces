using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;

namespace WorldPlaces
{
    public class WorldPlacesWindow : GUIWindow, ISetupForm
    {
        private const int WindowId = 7981;

        [SkinControl(50)] protected GUIListControl webcamList = null;

        private WorldPlacesSettings settings;
        private List<WebcamInfo> webcams;
        private int selectedIndex;
        private bool german;
        private System.Windows.Forms.Timer refreshTimer;
        private volatile bool loading;
        private bool destroyed;

        public WorldPlacesWindow()
        {
            GetID = WindowId;
        }

        public override int GetID
        {
            get { return WindowId; }
            set { }
        }

        public override bool Init()
        {
            return Load(GUIGraphicsContext.Skin + @"\WorldPlaces.xml");
        }

        protected override void OnPageLoad()
        {
            base.OnPageLoad();
            destroyed = false;
            loading = false;
            settings = WorldPlacesSettings.Load();
            german = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("de", StringComparison.OrdinalIgnoreCase);
            SetTranslations();
            LoadWebcams(false);

            if (settings.RefreshSeconds > 0)
            {
                refreshTimer = new System.Windows.Forms.Timer();
                refreshTimer.Interval = Math.Max(30000, settings.RefreshSeconds * 1000);
                refreshTimer.Tick += delegate { LoadWebcams(true); };
                refreshTimer.Start();
            }
        }

        protected override void OnPageDestroy(int newWindowId)
        {
            destroyed = true;
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
                refreshTimer.Dispose();
                refreshTimer = null;
            }
            base.OnPageDestroy(newWindowId);
        }

        private void LoadWebcams(bool preserveSelection)
        {
            if (loading)
            {
                return;
            }
            loading = true;

            string previousTitle = null;
            if (preserveSelection && webcams != null && selectedIndex >= 0 && selectedIndex < webcams.Count)
            {
                previousTitle = webcams[selectedIndex].Title;
            }

            WorldPlacesSettings activeSettings = settings;
            Set("Status", T("Lade Webcams...", "Loading webcams..."));

            WebcamLoadResult pending = new WebcamLoadResult();
            pending.PreviousTitle = previousTitle;

            // Downloading images and map tiles on the UI thread stalled the
            // render loop whenever a webcam host was slow to answer.
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                List<string> errors = new List<string>();
                try
                {
                    using (WorldPlacesLoader worker = new WorldPlacesLoader())
                    {
                        pending.Webcams = worker.Load(activeSettings, out errors);
                    }
                }
                catch (Exception error)
                {
                    errors.Add(error.Message);
                    pending.Webcams = new List<WebcamInfo>();
                }
                pending.Errors = errors;
                try
                {
                    GUIWindowManager.SendThreadCallback(OnWebcamsLoaded, 0, 0, pending);
                }
                catch
                {
                    loading = false;
                }
            });
        }

        private sealed class WebcamLoadResult
        {
            internal List<WebcamInfo> Webcams;
            internal List<string> Errors;
            internal string PreviousTitle;
        }

        private int OnWebcamsLoaded(int param1, int param2, object data)
        {
            WebcamLoadResult result = data as WebcamLoadResult;
            loading = false;
            if (destroyed || result == null)
            {
                return 0;
            }

            webcams = result.Webcams ?? new List<WebcamInfo>();
            List<string> errors = result.Errors ?? new List<string>();
            MediaPortal.GUI.Library.Log.Info("WorldPlaces: loaded " + webcams.Count + " webcam(s), " +
                errors.Count + " error(s), source=" + (string.IsNullOrEmpty(settings.JsonEndpoint) ? "manual" : settings.JsonEndpoint));
            FillList();
            Set("Count", webcams.Count.ToString(CultureInfo.InvariantCulture));
            Set("ViewMode", settings.ViewMode);
            Set("ShowMap", settings.ShowMap ? "true" : "false");
            if (errors.Count > 0)
            {
                Set("Status", errors.Count + T(" Fehler: ", " error(s): ") + errors[0]);
            }
            else
            {
                Set("Status", webcams.Count + T(" Webcams", " webcams"));
            }
            if (webcams.Count > 0)
            {
                int index = 0;
                if (result.PreviousTitle != null)
                {
                    for (int i = 0; i < webcams.Count; i++)
                    {
                        if (webcams[i].Title == result.PreviousTitle)
                        {
                            index = i;
                            break;
                        }
                    }
                }
                selectedIndex = index;
                if (webcamList != null)
                {
                    webcamList.SelectedListItemIndex = index;
                }
                DisplayWebcam(index);
            }
            else
            {
                ClearProperties();
            }
            return 0;
        }

        private void FillList()
        {
            if (webcamList == null)
            {
                return;
            }
            webcamList.Clear();
            for (int i = 0; i < webcams.Count; i++)
            {
                WebcamInfo webcam = webcams[i];
                GUIListItem item = new GUIListItem(webcam.Title);
                item.ItemId = i;
                item.Label2 = webcam.Place + (string.IsNullOrEmpty(webcam.Country) ? string.Empty : ", " + webcam.Country);
                item.Label3 = webcam.Rating > 0 ? webcam.Rating + " / 5" : string.Empty;
                item.OnItemSelected += OnItemSelected;
                webcamList.Add(item);
            }
        }

        private void OnItemSelected(GUIListItem item, GUIControl parent)
        {
            if (item != null)
            {
                DisplayWebcam(item.ItemId);
            }
        }

        private void DisplayWebcam(int index)
        {
            if (webcams == null || index < 0 || index >= webcams.Count)
            {
                return;
            }
            selectedIndex = index;
            WebcamInfo webcam = webcams[index];
            DateTime local = WebcamTime(webcam);
            Set("LocationItemTitle", webcam.Title);
            Set("LocationItemPlace", webcam.Place);
            Set("LocationItemCountry", webcam.Country);
            Set("LocationItemLatitude", webcam.Latitude == 0 && webcam.Longitude == 0
                ? string.Empty
                : webcam.Latitude.ToString("0.0000", CultureInfo.InvariantCulture));
            Set("LocationItemLongitude", webcam.Latitude == 0 && webcam.Longitude == 0
                ? string.Empty
                : webcam.Longitude.ToString("0.0000", CultureInfo.InvariantCulture));
            Set("LocationItemTimezone", webcam.Timezone);
            Set("LocationItemDate", local.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
            Set("LocationItemTime", local.ToString("HH:mm", CultureInfo.InvariantCulture));
            Set("LocationItemRating", webcam.Rating > 0 ? webcam.Rating.ToString(CultureInfo.InvariantCulture) : string.Empty);
            Set("LocationItemViews", webcam.Views > 0 ? webcam.Views.ToString(CultureInfo.InvariantCulture) : string.Empty);
            Set("LocationItemCurrentImage", webcam.CurrentImage);
            Set("LocationItemMapImage", webcam.MapImage);
            Set("LocationItemSource", webcam.SourceUrl);
            Set("LocationItemUpdated", webcam.Updated);
            Set("ReportText", BuildReport(webcam, local));
        }

        private static DateTime WebcamTime(WebcamInfo webcam)
        {
            try
            {
                if (!string.IsNullOrEmpty(webcam.Timezone))
                {
                    TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById(webcam.Timezone);
                    return TimeZoneInfo.ConvertTime(DateTime.UtcNow, zone);
                }
            }
            catch
            {
            }
            return DateTime.Now;
        }

        private string BuildReport(WebcamInfo webcam, DateTime local)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine(webcam.Title);
            text.AppendLine(webcam.Place + (string.IsNullOrEmpty(webcam.Country) ? string.Empty : ", " + webcam.Country));
            if (webcam.Latitude != 0 || webcam.Longitude != 0)
            {
                text.AppendLine(T("Koordinaten: ", "Coordinates: ") +
                    webcam.Latitude.ToString("0.0000", CultureInfo.InvariantCulture) + ", " +
                    webcam.Longitude.ToString("0.0000", CultureInfo.InvariantCulture));
            }
            text.AppendLine(T("Ortszeit: ", "Local time: ") + local.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture));
            if (webcam.Rating > 0)
            {
                text.AppendLine(T("Bewertung: ", "Rating: ") + webcam.Rating + " / 5");
            }
            if (webcam.Views > 0)
            {
                text.AppendLine(T("Aufrufe: ", "Views: ") + webcam.Views);
            }
            if (!string.IsNullOrEmpty(webcam.SourceUrl))
            {
                text.AppendLine(T("Quelle: ", "Source: ") + webcam.SourceUrl);
            }
            return text.ToString();
        }

        private void ClearProperties()
        {
            Set("LocationItemTitle", string.Empty);
            Set("LocationItemPlace", string.Empty);
            Set("LocationItemCountry", string.Empty);
            Set("LocationItemLatitude", string.Empty);
            Set("LocationItemLongitude", string.Empty);
            Set("LocationItemTimezone", string.Empty);
            Set("LocationItemDate", string.Empty);
            Set("LocationItemTime", string.Empty);
            Set("LocationItemRating", string.Empty);
            Set("LocationItemViews", string.Empty);
            Set("LocationItemCurrentImage", string.Empty);
            Set("LocationItemMapImage", string.Empty);
            Set("LocationItemSource", string.Empty);
            Set("LocationItemUpdated", string.Empty);
            Set("ReportText", T("Keine Webcams konfiguriert. MENU: Einstellungen.", "No webcams configured. MENU: settings."));
        }

        private void ShowLocationMenu()
        {
            GUIDialogMenu menu = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);
            if (menu == null)
            {
                return;
            }
            menu.Reset();
            menu.SetHeading(T("Webcam", "Webcam"));
            foreach (WebcamInfo webcam in webcams)
            {
                menu.Add(webcam.Title);
            }
            menu.DoModal(GetID);
            if (menu.SelectedLabel >= 0 && menu.SelectedLabel < webcams.Count)
            {
                DisplayWebcam(menu.SelectedLabel);
                if (webcamList != null)
                {
                    webcamList.SelectedListItemIndex = menu.SelectedLabel;
                }
            }
        }

        private void ToggleMap()
        {
            settings.ShowMap = !settings.ShowMap;
            settings.Save();
            LoadWebcams(true);
        }

        private void CycleView()
        {
            if (settings.ViewMode == "Images")
            {
                settings.ViewMode = "List";
            }
            else if (settings.ViewMode == "List")
            {
                settings.ViewMode = "Map";
            }
            else
            {
                settings.ViewMode = "Images";
            }
            settings.Save();
            Set("ViewMode", settings.ViewMode);
        }

        private void ChangeWebcam(int delta)
        {
            if (webcams == null || webcams.Count == 0)
            {
                return;
            }
            selectedIndex += delta;
            if (selectedIndex < 0)
            {
                selectedIndex = webcams.Count - 1;
            }
            else if (selectedIndex >= webcams.Count)
            {
                selectedIndex = 0;
            }
            DisplayWebcam(selectedIndex);
            if (webcamList != null)
            {
                webcamList.SelectedListItemIndex = selectedIndex;
            }
        }

        private void SetTranslations()
        {
            Set("TranslationDate", T("Datum", "Date"));
            Set("TranslationTime", T("Zeit", "Time"));
            Set("TranslationLocation", T("Ort", "Location"));
            Set("TranslationLatitude", T("Breite", "Latitude"));
            Set("TranslationLongitude", T("Länge", "Longitude"));
            Set("TranslationRating", T("Bewertung", "Rating"));
            Set("TranslationViews", T("Aufrufe", "Views"));
            Set("FooterText", T("MENU: Einstellungen   INFO: Overlay   REC: Aktualisieren   LINKS/RECHTS: Webcam   BACK: zurück",
                "MENU: settings   INFO: overlay   REC: refresh   LEFT/RIGHT: webcam   BACK: exit"));
        }

        private void Set(string name, string value)
        {
            GUIPropertyManager.SetProperty("#WorldPlaces." + name, value ?? string.Empty);
        }

        private string T(string de, string en)
        {
            return german ? de : en;
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                GUIWindowManager.ActivateWindow(79810);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_RECORD)
            {
                LoadWebcams(true);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_CONTEXT_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_ACTIONMENU)
            {
                using (WorldPlacesSetupForm form = new WorldPlacesSetupForm(settings))
                {
                    if (form.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        settings = WorldPlacesSettings.Load();
                        LoadWebcams(false);
                    }
                }
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_LEFT)
            {
                ChangeWebcam(-1);
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_RIGHT)
            {
                ChangeWebcam(1);
                return;
            }

            base.OnAction(action);
        }

        protected override void OnClicked(int controlId, GUIControl control,
            MediaPortal.GUI.Library.Action.ActionType actionType)
        {
            switch (controlId)
            {
                case 2:
                    ShowLocationMenu();
                    return;
                case 3:
                    ToggleMap();
                    return;
                case 4:
                    CycleView();
                    return;
                case 9:
                    LoadWebcams(true);
                    return;
            }
            base.OnClicked(controlId, control, actionType);
        }

        #region ISetupForm

        public string PluginName()
        {
            return "World Places";
        }

        public string Description()
        {
            return "Webcam viewer with manual webcams, a generic JSON source and OpenStreetMap tiles.";
        }

        public string Author()
        {
            return "Backdrop project";
        }

        public void ShowPlugin()
        {
            using (WorldPlacesSetupForm form = new WorldPlacesSetupForm(WorldPlacesSettings.Load()))
            {
                form.ShowDialog();
            }
        }

        public bool CanEnable()
        {
            return true;
        }

        public int GetWindowId()
        {
            return WindowId;
        }

        public bool DefaultEnabled()
        {
            return true;
        }

        public bool HasSetup()
        {
            return true;
        }

        public bool GetHome(out string strButtonText, out string strButtonImage,
            out string strButtonImageFocus, out string strPictureImage)
        {
            strButtonText = PluginName();
            strButtonImage = string.Empty;
            strButtonImageFocus = string.Empty;
            strPictureImage = string.Empty;
            return true;
        }

        #endregion
    }

    public class WorldPlacesOverlayWindow : GUIWindow
    {
        private const int OverlayId = 79810;

        public WorldPlacesOverlayWindow()
        {
            GetID = OverlayId;
        }

        public override int GetID
        {
            get { return OverlayId; }
            set { }
        }

        public override bool Init()
        {
            return Load(GUIGraphicsContext.Skin + @"\WorldPlacesOverlay.xml");
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                GUIWindowManager.ShowPreviousWindow();
                return;
            }
            base.OnAction(action);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;
using MediaPortal.Configuration;

namespace WorldPlaces
{
    [PluginIcons("WorldPlaces.PluginIcon.png", "WorldPlaces.PluginIconDisabled.png")]
    public class WorldPlacesWindow : GUIWindow, ISetupForm
    {
        private const int WindowId = 7981;
        private const int MaxParallelDownloads = 8;
        internal const int MapControlId = 51;
        private const int ZoomButtonId = 5;
        private const int SearchButtonId = 10;
        private const int RestoreButtonId = 12;
        private const int FavoriteButtonId = 14;
        private const int RatingButtonId = 11;
        private const int CatalogButtonId = 13;

        [SkinControl(50)] protected GUIControl webcamControl = null;

        // The overlay window reads the selected webcam and the map state from
        // the running window (both classes live in the same process).
        internal static WorldPlacesWindow Current;
        internal static bool OverlayShowsMap;

        private WorldPlacesSettings settings;
        private List<WebcamInfo> webcams;
        private List<WebcamInfo> allWebcams;
        private string filterField = string.Empty;
        private string filterText = string.Empty;
        private int filterRating;
        private int selectedIndex;
        private bool german;
        private System.Windows.Forms.Timer refreshTimer;
        private System.Windows.Forms.Timer focusTimer;
        private bool ratingDialogOpen;
        private int ratingReturnFocus;
        private volatile bool loading;
        private bool destroyed;
        private DateTime lastFacadeClick = DateTime.MinValue;
        private int lastFacadeIndex = -1;
        private bool facadeFocused;
        private readonly List<GUIListItem> facadeItems = new List<GUIListItem>();
        private int loadGeneration;
        private readonly HashSet<WebcamInfo> pendingMaps = new HashSet<WebcamInfo>();
        // MediaPortal raises ItemSelected on a worker thread while the main
        // thread may call EnsureMap as well; the HashSet is not thread-safe.
        private readonly object mapSync = new object();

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

        // MediaPortal sets #currentmodule from this name on window open; the
        // GUIWindow default returns an empty string.
        public override string GetModuleName()
        {
            return "World Places";
        }

        protected override void OnPageLoad()
        {
            base.OnPageLoad();
            DisposeRefreshTimer();
            DisposeFocusTimer();
            ratingDialogOpen = false;
            ratingReturnFocus = 0;
            destroyed = false;
            loading = false;
            facadeFocused = false;
            // Opening the window from a menu starts with the full list again.
            bool freshOpen = !ReferenceEquals(Current, this);
            Current = this;
            OverlayShowsMap = false;
            if (freshOpen)
            {
                filterField = string.Empty;
                filterText = string.Empty;
                filterRating = 0;
                allWebcams = null;
                webcams = null;
            }
            settings = WorldPlacesSettings.Load();
            german = CurrentLanguageCode().StartsWith("de", StringComparison.OrdinalIgnoreCase);
            SetTranslations();
            SetZoomProperties();
            if (Facade != null)
            {
                // A facadeview renders the layout selected in CurrentLayout; its
                // default is List, and our skins ship no list child. Restore the
                // layout the user picked last time.
                try
                {
                    Facade.CurrentLayout = ParseLayout(settings.FacadeLayout);
                }
                catch (Exception layoutError)
                {
                    Log.Info("WorldPlaces: could not set facade layout: " + layoutError.GetType().Name);
                }
            }
            // MediaPortal re-runs OnPageLoad after the overlay window (79810)
            // closes, so the entry selected before the overlay has to survive
            // that reload instead of jumping back to the first webcam.
            bool returningWithList = webcams != null && webcams.Count > 0;
            LoadWebcams(returningWithList);

            if (settings.RefreshSeconds > 0)
            {
                refreshTimer = new System.Windows.Forms.Timer();
                ApplyRefreshInterval();
                refreshTimer.Tick += delegate
                {
                    // Do not reload the webcam list behind the map overlay.
                    if (GUIWindowManager.ActiveWindow == WorldPlacesOverlayWindow.OverlayId)
                    {
                        return;
                    }
                    LoadWebcams(true);
                };
                refreshTimer.Start();
            }
        }

        private void ApplyRefreshInterval()
        {
            if (refreshTimer == null || settings == null)
            {
                return;
            }
            int refreshInterval = Math.Max(30000, settings.RefreshSeconds * 1000);
            if (settings.IsWindySource)
            {
                // Free Windy image tokens last about ten minutes; reloading
                // sooner would only re-download the same images under new
                // URLs and grow the image cache.
                refreshInterval = Math.Max(refreshInterval, 540000);
            }
            refreshTimer.Interval = refreshInterval;
        }

        private void DisposeRefreshTimer()
        {
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
                refreshTimer.Dispose();
                refreshTimer = null;
            }
        }

        protected override void OnPageDestroy(int newWindowId)
        {
            if (newWindowId == WorldPlacesOverlayWindow.OverlayId)
            {
                // MediaPortal deinitialises this window while the overlay window
                // (79810) is activated. Keep the selected webcam, the settings
                // and running map downloads alive, otherwise the overlay has no
                // main window to work with (Current would be null and the map
                // download results would be dropped).
                DisposeRefreshTimer();
                base.OnPageDestroy(newWindowId);
                return;
            }
            destroyed = true;
            loadGeneration++;
            if (ReferenceEquals(Current, this))
            {
                Current = null;
            }
            DisposeRefreshTimer();
            DisposeFocusTimer();
            base.OnPageDestroy(newWindowId);
        }

        private void LoadWebcams(bool preserveSelection)
        {
            if (loading)
            {
                return;
            }
            loading = true;
            int generation = ++loadGeneration;

            string previousTitle = null;
            if (preserveSelection && webcams != null && selectedIndex >= 0 && selectedIndex < webcams.Count)
            {
                previousTitle = webcams[selectedIndex].Title;
            }

            WorldPlacesSettings activeSettings = settings;
            Set("Status", T("Lade Webcams...", "Loading webcams..."));

            WebcamLoadResult pending = new WebcamLoadResult();
            pending.PreviousTitle = previousTitle;
            pending.Generation = generation;
            pending.PreserveSelection = preserveSelection;

            // Downloading images and map tiles on the UI thread stalled the
            // render loop whenever a webcam host was slow to answer. The entry
            // list is read first so the window fills immediately; images follow
            // in the background.
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                List<string> errors = new List<string>();
                try
                {
                    using (WorldPlacesLoader worker = new WorldPlacesLoader())
                    {
                        pending.Webcams = worker.LoadEntries(activeSettings, out errors);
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
            internal int Generation;
            internal bool PreserveSelection;
        }

        private sealed class MediaLoadResult
        {
            internal WebcamInfo Webcam;
            internal int Index;
            internal int Generation;
        }

        private sealed class MediaLoadBatch
        {
            internal int Generation;
            internal int WorkerCount;
            internal int WorkersDone;
            internal int Errors;
            internal int Next;
            internal WebcamInfo[] Webcams;
        }

        private sealed class MapLoadResult
        {
            internal WebcamInfo Webcam;
            internal string Path;
            internal int Zoom;
        }

        private int OnWebcamsLoaded(int param1, int param2, object data)
        {
            WebcamLoadResult result = data as WebcamLoadResult;
            if (result == null || destroyed || result.Generation != loadGeneration)
            {
                return 0;
            }
            loading = false;

            List<WebcamInfo> previousWebcams = webcams;
            allWebcams = result.Webcams ?? new List<WebcamInfo>();
            webcams = FilteredWebcams(allWebcams);
            ReuseImages(result.PreserveSelection, previousWebcams);
            List<string> errors = result.Errors ?? new List<string>();
            string listName = settings.ActiveListName(german);
            MediaPortal.GUI.Library.Log.Info("WorldPlaces: loaded " + allWebcams.Count + " webcam(s), " +
                errors.Count + " error(s), source=" + settings.ListSource +
                (settings.IsCatalogSource ? ":" + settings.Catalog :
                    ":" + listName + " (" + settings.OwnListId + ")"));
            FillList();
            Set("Count", webcams.Count.ToString(CultureInfo.InvariantCulture));
            Set("ListName", listName);
            Set("ListCount", allWebcams.Count.ToString(CultureInfo.InvariantCulture));
            Set("ItemCount", webcams.Count.ToString(CultureInfo.InvariantCulture));
            SetFilterProperties();
            Log.Info("WorldPlaces: facade items=" + (Facade != null ? Facade.Count.ToString(CultureInfo.InvariantCulture) : "n/a") +
                " layout=" + (Facade != null ? Facade.CurrentLayout.ToString() : "n/a") +
                " layouts=" + LayoutCounts(Facade));
            Set("ViewMode", settings.ViewMode);
            SetMapProperties();
            if (errors.Count > 0)
            {
                Set("Status", errors.Count + T(" Fehler: ", " error(s): ") + errors[0]);
            }
            else
            {
                SetStatusText(listName);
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
                SelectIndex(index);
                DisplayWebcam(index);
                FocusFacadeOnce();
                StartMediaLoad(result.Generation, true);
            }
            else
            {
                ClearProperties();
                SetFilterProperties();
            }
            return 0;
        }

        // The facade keeps the images that were already on screen (timer
        // refresh) or the cached files from a previous session (first open)
        // while the fresh images download in the background.
        private void ReuseImages(bool preserveSelection, List<WebcamInfo> previousWebcams)
        {
            if (webcams == null || webcams.Count == 0)
            {
                return;
            }
            try
            {
                using (WorldPlacesLoader cache = new WorldPlacesLoader())
                {
                    foreach (WebcamInfo webcam in webcams)
                    {
                        if (preserveSelection && previousWebcams != null)
                        {
                            for (int i = 0; i < previousWebcams.Count; i++)
                            {
                                WebcamInfo old = previousWebcams[i];
                                if (old.Title != webcam.Title)
                                {
                                    continue;
                                }
                                if (!string.IsNullOrEmpty(old.CurrentImage) && File.Exists(old.CurrentImage))
                                {
                                    webcam.CurrentImage = old.CurrentImage;
                                }
                                if (!string.IsNullOrEmpty(old.MapImage) && File.Exists(old.MapImage))
                                {
                                    webcam.MapImage = old.MapImage;
                                    webcam.MapZoom = old.MapZoom;
                                }
                                break;
                            }
                        }
                        if (string.IsNullOrEmpty(webcam.CurrentImage))
                        {
                            string cachedImage = cache.FindCachedImage(webcam.ImageUrl);
                            if (!string.IsNullOrEmpty(cachedImage))
                            {
                                webcam.CurrentImage = cachedImage;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not reuse cached images: " + ex.GetType().Name);
            }
        }

        // Images and map tiles are downloaded after the list is already visible.
        // Up to eight requests run at the same time; the facade is rebuilt once
        // when the batch is in instead of once per arriving picture, which made
        // the facades flicker badly. The visible webcam still updates as soon as
        // its own picture is there.
        private void StartMediaLoad(int generation, bool refresh)
        {
            if (webcams == null || webcams.Count == 0)
            {
                return;
            }
            WorldPlacesSettings activeSettings = settings;
            List<WebcamInfo> targets = webcams;
            int count = targets.Count;
            // The webcam on screen is refreshed first; the rest follows in list
            // order so a slow host cannot delay the visible entry.
            int first = selectedIndex >= 0 && selectedIndex < count ? selectedIndex : 0;
            int[] order = new int[count];
            for (int n = 0; n < count; n++)
            {
                order[n] = (first + n) % count;
            }

            MediaLoadBatch batch = new MediaLoadBatch();
            batch.Generation = generation;
            batch.Webcams = new WebcamInfo[count];
            batch.WorkerCount = Math.Min(MaxParallelDownloads, count);
            for (int w = 0; w < batch.WorkerCount; w++)
            {
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    int loadErrors = 0;
                    using (WorldPlacesLoader worker = new WorldPlacesLoader())
                    {
                        while (true)
                        {
                            int slot;
                            lock (batch)
                            {
                                slot = batch.Next++;
                            }
                            if (slot >= count)
                            {
                                break;
                            }
                            int i = order[slot];
                            if (destroyed || generation != loadGeneration)
                            {
                                break;
                            }
                            List<string> errors = worker.LoadMedia(targets[i], refresh);
                            loadErrors += errors.Count;
                            if (errors.Count > 0)
                            {
                                MediaPortal.GUI.Library.Log.Info("WorldPlaces: image error: " + errors[0]);
                            }
                            lock (batch)
                            {
                                batch.Webcams[i] = targets[i];
                            }
                            if (i == selectedIndex)
                            {
                                MediaLoadResult early = new MediaLoadResult();
                                early.Webcam = targets[i];
                                early.Index = i;
                                early.Generation = generation;
                                try
                                {
                                    GUIWindowManager.SendThreadCallback(OnMediaLoaded, 0, 0, early);
                                }
                                catch
                                {
                                }
                            }
                        }
                    }
                    bool last;
                    lock (batch)
                    {
                        batch.Errors += loadErrors;
                        batch.WorkersDone++;
                        last = batch.WorkersDone >= batch.WorkerCount;
                    }
                    if (!last)
                    {
                        return;
                    }
                    Log.Info("WorldPlaces: media download finished, " + batch.Errors + " error(s)");
                    try
                    {
                        GUIWindowManager.SendThreadCallback(OnMediaBatchLoaded, 0, 0, batch);
                    }
                    catch
                    {
                    }
                });
            }
        }

        private int OnMediaLoaded(int param1, int param2, object data)
        {
            MediaLoadResult update = data as MediaLoadResult;
            if (update == null || destroyed || update.Generation != loadGeneration)
            {
                return 0;
            }
            if (webcams == null || update.Index < 0 || update.Index >= webcams.Count || update.Index >= facadeItems.Count)
            {
                return 0;
            }
            WebcamInfo webcam = webcams[update.Index];
            if (!ReferenceEquals(webcam, update.Webcam))
            {
                return 0;
            }
            if (ApplyImageToItem(update.Index, webcam))
            {
                RefreshFacade();
            }
            if (update.Index == selectedIndex)
            {
                Set("LocationItemCurrentImage", webcam.CurrentImage);
                ApplyMapProperty(webcam);
            }
            return 0;
        }

        private int OnMediaBatchLoaded(int param1, int param2, object data)
        {
            MediaLoadBatch batch = data as MediaLoadBatch;
            if (batch == null || destroyed || batch.Generation != loadGeneration)
            {
                return 0;
            }
            if (webcams == null || batch.Webcams == null || webcams.Count != batch.Webcams.Length)
            {
                return 0;
            }
            bool changed = false;
            for (int i = 0; i < webcams.Count; i++)
            {
                if (!ReferenceEquals(webcams[i], batch.Webcams[i]))
                {
                    continue;
                }
                if (ApplyImageToItem(i, webcams[i]))
                {
                    changed = true;
                }
            }
            if (changed)
            {
                RefreshFacade();
            }
            if (selectedIndex >= 0 && selectedIndex < webcams.Count)
            {
                Set("LocationItemCurrentImage", webcams[selectedIndex].CurrentImage);
                ApplyMapProperty(webcams[selectedIndex]);
            }
            return 0;
        }

        // Moves a downloaded image into the facade item and releases the
        // previous texture and cache file once nobody uses it any more.
        private bool ApplyImageToItem(int index, WebcamInfo webcam)
        {
            if (facadeItems == null || index < 0 || index >= facadeItems.Count)
            {
                return false;
            }
            GUIListItem item = facadeItems[index];
            if (item == null)
            {
                return false;
            }
            if (string.IsNullOrEmpty(webcam.CurrentImage) || !File.Exists(webcam.CurrentImage))
            {
                return false;
            }
            string previousImage = item.ThumbnailImage;
            if (previousImage == webcam.CurrentImage && item.IconImageBig == webcam.CurrentImage)
            {
                return false;
            }
            try
            {
                item.ThumbnailImage = webcam.CurrentImage;
                item.IconImageBig = webcam.CurrentImage;
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not update facade image: " + ex.GetType().Name);
                return false;
            }
            if (!string.IsNullOrEmpty(previousImage) && previousImage != webcam.CurrentImage &&
                !IsImageInUse(previousImage, webcam))
            {
                try
                {
                    GUITextureManager.ReleaseTexture(previousImage);
                }
                catch
                {
                }
                try
                {
                    string cacheFolder = Path.Combine(Path.GetTempPath(), "WorldPlaces");
                    if (previousImage.StartsWith(cacheFolder, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(previousImage);
                    }
                }
                catch
                {
                }
            }
            return true;
        }

        private void RefreshFacade()
        {
            GUIFacadeControl facade = Facade;
            if (facade == null)
            {
                return;
            }
            try
            {
                facade.RefreshCoverArt();
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not refresh the facade: " + ex.GetType().Name);
            }
        }

        private bool IsImageInUse(string path, WebcamInfo except)
        {
            if (webcams == null)
            {
                return false;
            }
            for (int i = 0; i < webcams.Count; i++)
            {
                if (!ReferenceEquals(webcams[i], except) && webcams[i].CurrentImage == path)
                {
                    return true;
                }
            }
            return false;
        }

        private void FillList()
        {
            if (Facade == null && ListControl == null)
            {
                return;
            }
            ClearItems();
            facadeItems.Clear();
            for (int i = 0; i < webcams.Count; i++)
            {
                WebcamInfo webcam = webcams[i];
                GUIListItem item = new GUIListItem(webcam.Title);
                item.ItemId = i;
                // same line in the 1.39 list controls and overlapped the place text.
                item.Label2 = BuildItemLabel2(webcam);
                item.Label3 = string.Empty;
                if (!string.IsNullOrEmpty(webcam.CurrentImage) && File.Exists(webcam.CurrentImage))
                {
                    // Facade thumbs (thumbnail panel, filmstrip, cover flow) use the
                    // downloaded webcam image instead of a text-only list.
                    item.ThumbnailImage = webcam.CurrentImage;
                    item.IconImageBig = webcam.CurrentImage;
                }
                item.OnItemSelected += OnItemSelected;
                facadeItems.Add(item);
                AddItem(item);
            }
        }

        private string BuildItemLabel2(WebcamInfo webcam)
        {
            return webcam.Place + (string.IsNullOrEmpty(webcam.Country) ? string.Empty : ", " + webcam.Country);
        }


        private GUIFacadeControl Facade
        {
            get { return webcamControl as GUIFacadeControl; }
        }

        private GUIListControl ListControl
        {
            get { return webcamControl as GUIListControl; }
        }

        private void ClearItems()
        {
            if (Facade != null)
            {
                // MediaPortal's GUIFacadeControl.Clear() only clears the active
                // layout and disposes the shared item list; the item lists of the
                // other layouts keep their references. Every reload would append
                // the new items a second time there, and the stale copies point to
                // cache images that were already deleted on refresh - they show
                // up as empty entries when the user switches the view. Clear the
                // layout controls explicitly before the facade rebuilds.
                ClearLayouts(Facade);
                Facade.Clear();
            }
            else if (ListControl != null)
            {
                ListControl.Clear();
            }
        }

        private static void ClearLayouts(GUIFacadeControl facade)
        {
            if (facade == null)
            {
                return;
            }
            try
            {
                if (facade.ListLayout != null)
                {
                    facade.ListLayout.Clear();
                }
                if (facade.AlbumListLayout != null)
                {
                    facade.AlbumListLayout.Clear();
                }
                if (facade.PlayListLayout != null)
                {
                    facade.PlayListLayout.Clear();
                }
                if (facade.ThumbnailLayout != null)
                {
                    facade.ThumbnailLayout.Clear();
                }
                if (facade.FilmstripLayout != null)
                {
                    facade.FilmstripLayout.Clear();
                }
                if (facade.CoverFlowLayout != null)
                {
                    facade.CoverFlowLayout.Clear();
                }
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not clear facade layouts: " + ex.GetType().Name);
            }
        }

        private static string LayoutCounts(GUIFacadeControl facade)
        {
            if (facade == null)
            {
                return "n/a";
            }
            try
            {
                return "list=" + (facade.ListLayout != null ? facade.ListLayout.Count.ToString(CultureInfo.InvariantCulture) : "-") +
                    ",thumbnail=" + (facade.ThumbnailLayout != null ? facade.ThumbnailLayout.Count.ToString(CultureInfo.InvariantCulture) : "-") +
                    ",filmstrip=" + (facade.FilmstripLayout != null ? facade.FilmstripLayout.Count.ToString(CultureInfo.InvariantCulture) : "-") +
                    ",coverflow=" + (facade.CoverFlowLayout != null ? facade.CoverFlowLayout.Count.ToString(CultureInfo.InvariantCulture) : "-");
            }
            catch (Exception ex)
            {
                return "error:" + ex.GetType().Name;
            }
        }

        private void AddItem(GUIListItem item)
        {
            if (Facade != null)
            {
                Facade.Add(item);
            }
            else if (ListControl != null)
            {
                ListControl.Add(item);
            }
        }

        private void SelectIndex(int index)
        {
            if (Facade != null)
            {
                Facade.SelectedListItemIndex = index;
            }
            else if (ListControl != null)
            {
                ListControl.SelectedListItemIndex = index;
            }
        }

        private void FocusFacadeOnce()
        {
            // The webcams arrive on a worker thread, so when MediaPortal applies
            // <defaultcontrol> at page load the facade is still empty and the focus
            // stays on whatever control came first. Put it on the facade once the
            // items exist - only for the first load of this page, so a refresh
            // never steals the focus from the menu buttons.
            if (facadeFocused)
            {
                return;
            }
            facadeFocused = true;
            if (Facade == null || Facade.Count == 0)
            {
                return;
            }
            FocusFacadeItem();
        }

        // Puts the focus on the facade and makes sure one item is selected, so the
        // thumbnail, filmstrip and cover flow views react to the arrow keys right
        // after opening and right after a layout change.
        private void FocusFacadeItem()
        {
            GUIFacadeControl facade = Facade;
            if (facade == null || facade.Count == 0)
            {
                return;
            }
            try
            {
                if (facade.SelectedListItemIndex < 0 || facade.SelectedListItemIndex >= facade.Count)
                {
                    facade.SelectedListItemIndex = 0;
                }
                GUIControl.FocusControl(GetID, 50);
                MediaPortal.GUI.Library.Log.Info("WorldPlaces: focus moved to facade 50 after first load (" +
                    facade.Count.ToString(CultureInfo.InvariantCulture) + " items, " +
                    facade.CurrentLayout.ToString() + ")");
            }
            catch (Exception ex)
            {
                MediaPortal.GUI.Library.Log.Info("WorldPlaces: could not focus the facade: " + ex.GetType().Name);
            }
        }

        // Layout names are stored as text so a settings file stays readable.
        private static GUIFacadeControl.Layout ParseLayout(string name)
        {
            if (string.Equals(name, "List", StringComparison.OrdinalIgnoreCase))
            {
                return GUIFacadeControl.Layout.List;
            }
            if (string.Equals(name, "Filmstrip", StringComparison.OrdinalIgnoreCase))
            {
                return GUIFacadeControl.Layout.Filmstrip;
            }
            if (string.Equals(name, "CoverFlow", StringComparison.OrdinalIgnoreCase))
            {
                return GUIFacadeControl.Layout.CoverFlow;
            }
            return GUIFacadeControl.Layout.SmallIcons;
        }

        private static string LayoutName(GUIFacadeControl.Layout layout)
        {
            if (layout == GUIFacadeControl.Layout.List)
            {
                return "List";
            }
            if (layout == GUIFacadeControl.Layout.Filmstrip)
            {
                return "Filmstrip";
            }
            if (layout == GUIFacadeControl.Layout.CoverFlow)
            {
                return "CoverFlow";
            }
            return "SmallIcons";
        }

        // Remembers the layout for the next start and puts the focus back on the
        // first cover flow / filmstrip item.
        private void RememberLayout(GUIFacadeControl facade)
        {
            if (facade == null)
            {
                return;
            }
            string name = LayoutName(facade.CurrentLayout);
            try
            {
                if (settings != null)
                {
                    settings.FacadeLayout = name;
                    settings.Save();
                }
                Log.Info("WorldPlaces: facade layout saved as " + name);
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not save facade layout: " + ex.GetType().Name);
            }
            FocusFacadeItem();
        }

        private void CycleFacadeLayout()
        {
            GUIFacadeControl facade = Facade;
            if (facade == null)
            {
                return;
            }
            try
            {
                List<GUIFacadeControl.Layout> order = new List<GUIFacadeControl.Layout>();
                order.Add(GUIFacadeControl.Layout.List);
                order.Add(GUIFacadeControl.Layout.SmallIcons);
                order.Add(GUIFacadeControl.Layout.Filmstrip);
                order.Add(GUIFacadeControl.Layout.CoverFlow);
                int current = order.IndexOf(facade.CurrentLayout);
                for (int step = 1; step <= order.Count; step++)
                {
                    GUIFacadeControl.Layout candidate = order[(current + step + order.Count) % order.Count];
                    if (!HasLayout(facade, candidate))
                    {
                        continue;
                    }
                    facade.CurrentLayout = candidate;
                    break;
                }
                facade.SelectedListItemIndex = selectedIndex;
                Log.Info("WorldPlaces: facade layout " + facade.CurrentLayout);
                RememberLayout(facade);
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not change facade layout: " + ex.GetType().Name);
            }
        }

        private static bool HasLayout(GUIFacadeControl facade, GUIFacadeControl.Layout layout)
        {
            try
            {
                return !facade.IsNullLayout(layout);
            }
            catch
            {
                // Older MediaPortal builds may not expose IsNullLayout; offer the layout anyway.
                return true;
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
            Set("ItemIndex", (index + 1).ToString(CultureInfo.InvariantCulture));
            Set("ItemCount", webcams.Count.ToString(CultureInfo.InvariantCulture));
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
            int rating = settings.GetRating(webcam);
            Set("LocationItemRating", rating > 0 ? rating.ToString(CultureInfo.InvariantCulture) : string.Empty);
            Set("LocationItemViews", webcam.Views > 0 ? webcam.Views.ToString(CultureInfo.InvariantCulture) : string.Empty);
            Set("LocationItemStats", BuildItemStats(webcam, rating));
            Set("LocationItemCurrentImage", webcam.CurrentImage);
            ApplyMapProperty(webcam);
            Set("LocationItemSource", webcam.SourceUrl);
            Set("LocationItemUpdated", webcam.Updated);
            Set("ReportText", BuildReport(webcam, local));
            UpdateFavoriteState(webcam);
            EnsureMap(index);
        }

        // Combined line for the detail block below the image: "Rating: 4, Views: 12",
        // or only the views when the rating is switched off in the configuration.
        private string BuildItemStats(WebcamInfo webcam, int rating)
        {
            StringBuilder text = new StringBuilder();
            if (settings != null && settings.EnableRating)
            {
                text.Append(TranslateUi("rating")).Append(": ");
                if (rating > 0)
                {
                    text.Append(rating.ToString(CultureInfo.InvariantCulture));
                }
                text.Append(", ");
            }
            text.Append(T("Aufrufe", "Views")).Append(": ");
            if (webcam != null && webcam.Views > 0)
            {
                text.Append(webcam.Views.ToString(CultureInfo.InvariantCulture));
            }
            return text.ToString();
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
            int rating = settings.GetRating(webcam);
            if (rating > 0)
            {
                text.AppendLine(T("Bewertung: ", "Rating: ") + rating + " / 5");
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
            Set("ItemIndex", string.Empty);
            Set("ItemCount", "0");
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
            Set("LocationItemStats", string.Empty);
            Set("LocationItemCurrentImage", string.Empty);
            Set("LocationItemMapImage", string.Empty);
            Set("LocationItemSource", string.Empty);
            Set("LocationItemUpdated", string.Empty);
            bool favoritesList = settings != null && settings.IsCatalogSource &&
                WorldPlacesFavoritesStore.IsFavoritesId(settings.Catalog);
            Set("ReportText", favoritesList
                ? T("Die Favoritenliste ist leer. Eine Webcam mit der Favoriten-Taste hinzufügen.", "The favorites list is empty. Add a webcam with the favorites button.")
                : T("Keine Webcams konfiguriert. Einstellungen in der MediaPortal-Konfiguration.", "No webcams configured. Settings are in MediaPortal Configuration."));
            UpdateFavoriteState(null);
            SetMapProperties();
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
                int index = menu.SelectedLabel;
                DisplayWebcam(index);
                SelectIndex(index);
                // A location picked from the "Ort..." menu shows its overlay at once.
                OpenOverlay();
            }
        }

        // WINDOW_DIALOG_SELECT is a shared MediaPortal dialog. Control 5 is a
        // video-database button in some skins ("IMDB"/"TMDB") that is useless
        // in our list dialogs; hide it only while our modal is open and restore
        // its visibility afterwards, including on exceptions.
        private static void ShowSelectDialog(GUIDialogSelect dialog, int parentId)
        {
            if (dialog == null)
            {
                return;
            }
            GUIControl.HideControl(dialog.GetID, 5);
            try
            {
                dialog.DoModal(parentId);
            }
            finally
            {
                GUIControl.ShowControl(dialog.GetID, 5);
            }
        }

        private sealed class ListChoice
        {
            internal string Source;
            internal string Id;
            internal string Label;
        }

        // "Katalog..." / "Catalog...": switches the active source (built-in
        // catalog, own list or Windy) without going back to the configuration.
        private void ShowListDialog()
        {
            if (settings == null)
            {
                return;
            }
            List<ListChoice> choices = new List<ListChoice>();
            WebcamCatalog favorites = WorldPlacesFavoritesStore.Load();
            ListChoice favoritesChoice = new ListChoice();
            favoritesChoice.Source = "catalog";
            favoritesChoice.Id = WorldPlacesFavoritesStore.FavoritesId;
            favoritesChoice.Label = favorites.DisplayName(german) + " (" + favorites.Webcams.Count + ")";
            choices.Add(favoritesChoice);
            foreach (WebcamCatalog catalog in WorldPlacesCatalogStore.LoadAll())
            {
                ListChoice choice = new ListChoice();
                choice.Source = "catalog";
                choice.Id = catalog.Id;
                choice.Label = catalog.DisplayName(german) + " (" +
                    (catalog.Webcams != null ? catalog.Webcams.Count : 0) + ")";
                choices.Add(choice);
            }
            if (!string.IsNullOrEmpty(settings.WindyApiKey))
            {
                ListChoice windy = new ListChoice();
                windy.Source = "windy";
                windy.Id = string.Empty;
                windy.Label = "Windy Webcams (windy.com)";
                choices.Add(windy);
            }
            foreach (WebcamList list in settings.OwnLists)
            {
                if (list == null)
                {
                    continue;
                }
                ListChoice choice = new ListChoice();
                choice.Source = "own";
                choice.Id = list.Id;
                choice.Label = list.DisplayName(german) + " (" +
                    (list.Webcams != null ? list.Webcams.Count : 0) + ")";
                choices.Add(choice);
            }
            if (choices.Count == 0)
            {
                return;
            }

            int current = -1;
            for (int i = 0; i < choices.Count; i++)
            {
                if (IsActiveChoice(choices[i]))
                {
                    current = i;
                    choices[i].Label += T(" (aktiv)", " (active)");
                    break;
                }
            }

            GUIDialogSelect dialog = (GUIDialogSelect)GUIWindowManager.GetWindow(
                (int)GUIWindow.Window.WINDOW_DIALOG_SELECT);
            if (dialog == null)
            {
                return;
            }
            dialog.Reset();
            dialog.SetHeading(T("Katalog / Liste wählen", "Select catalog / list"));
            foreach (ListChoice choice in choices)
            {
                dialog.Add(choice.Label);
            }
            ShowSelectDialog(dialog, GetID);
            int selected = dialog.SelectedLabel;
            if (selected < 0 || selected >= choices.Count || selected == current)
            {
                return;
            }

            ListChoice target = choices[selected];
            settings.ListSource = target.Source;
            settings.Catalog = target.Source == "catalog" ? target.Id : string.Empty;
            if (target.Source == "own")
            {
                settings.OwnListId = target.Id;
            }
            settings.Save();
            ApplyRefreshInterval();
            loadGeneration++;
            loading = false;
            filterField = string.Empty;
            filterText = string.Empty;
            filterRating = 0;
            allWebcams = null;
            webcams = null;
            Log.Info("WorldPlaces: list switched to " + settings.ListSource +
                (settings.IsCatalogSource ? ":" + settings.Catalog : string.Empty) +
                (settings.IsOwnSource ? ":" + settings.OwnListId : string.Empty));
            LoadWebcams(false);
        }

        private bool IsActiveChoice(ListChoice choice)
        {
            if (choice.Source == "catalog")
            {
                return settings.IsCatalogSource &&
                    string.Equals(settings.Catalog, choice.Id, StringComparison.OrdinalIgnoreCase);
            }
            if (choice.Source == "windy")
            {
                return settings.IsWindySource;
            }
            if (choice.Source == "own")
            {
                WebcamList active = settings.ActiveOwnList;
                return settings.IsOwnSource && active != null &&
                    string.Equals(active.Id, choice.Id, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        // Map state for skins: true/false flags plus the translated label. Some
        // skin examples omit the dot in the property name, so both spellings
        // are published.
        private void SetMapProperties()
        {
            bool showMap = settings != null && settings.ShowMap;
            string on = showMap ? "true" : "false";
            string off = showMap ? "false" : "true";
            Set("ShowMap", on);
            Set("MapOn", on);
            Set("MapOff", off);
            Set("MapStatus", TranslateMapStatus(showMap));
            GUIPropertyManager.SetProperty("WorldPlacesMapOn", on);
            GUIPropertyManager.SetProperty("WorldPlacesMapOff", off);
        }

        private void ToggleMap()
        {
            settings.ShowMap = !settings.ShowMap;
            settings.Save();
            SetMapProperties();
            if (!settings.ShowMap)
            {
                if (webcams != null)
                {
                    for (int i = 0; i < webcams.Count; i++)
                    {
                        webcams[i].MapImage = string.Empty;
                        webcams[i].MapZoom = 0;
                    }
                }
                Set("LocationItemMapImage", string.Empty);
                if (OverlayShowsMap)
                {
                    UpdateOverlayProperties();
                }
                return;
            }
            // The map of the visible webcam is fetched right away instead of
            // waiting for the reload of all entries and their images.
            EnsureMap(selectedIndex);
        }

        private static int ZoomCount
        {
            get { return WorldPlacesSettings.MaxMapZoom - WorldPlacesSettings.MinMapZoom + 1; }
        }

        private void SetZoomProperties()
        {
            int zoom = settings != null ? settings.MapZoom : WorldPlacesSettings.MinMapZoom;
            int step = zoom - WorldPlacesSettings.MinMapZoom + 1;
            Set("MapZoom", zoom.ToString(CultureInfo.InvariantCulture));
            Set("MapZoomStep", step.ToString(CultureInfo.InvariantCulture) + " / " +
                ZoomCount.ToString(CultureInfo.InvariantCulture));
            Set("ZoomFactor", FormatZoomFactor(CurrentLanguageCode(), zoom));
        }

        // The map property carries the latest downloaded map image of the
        // selected webcam, so a zoom step keeps the previous level on screen
        // until the new tiles are composed.
        private void ApplyMapProperty(WebcamInfo webcam)
        {
            if (webcam == null || !settings.ShowMap)
            {
                Set("LocationItemMapImage", string.Empty);
                return;
            }
            string path = webcam.MapImage;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                path = string.Empty;
            }
            Set("LocationItemMapImage", path);
        }

        // One button press / map click advances one zoom level; after the
        // closest level the next press starts again at the overview.
        internal void ZoomMap()
        {
            if (settings == null)
            {
                return;
            }
            int next = settings.MapZoom + 1;
            if (next > WorldPlacesSettings.MaxMapZoom)
            {
                next = WorldPlacesSettings.MinMapZoom;
            }
            settings.MapZoom = next;
            settings.Save();
            SetZoomProperties();
            if (webcams != null && selectedIndex >= 0 && selectedIndex < webcams.Count)
            {
                WebcamInfo webcam = webcams[selectedIndex];
                // Keep the previous zoom level on screen until the new tiles are
                // composed; EnsureMap requests them because MapZoom differs.
                ApplyMapProperty(webcam);
                EnsureMap(selectedIndex);
            }
            if (OverlayShowsMap)
            {
                UpdateOverlayProperties();
            }
            Log.Info("WorldPlaces: map zoom " + settings.MapZoom.ToString(CultureInfo.InvariantCulture));
        }

        // Loads the map of the visible webcam on its own worker thread, so the
        // picture appears as soon as the map is composed. Results arrive via
        // OnMapLoaded; the same webcam is never requested twice at once.
        private void EnsureMap(int index)
        {
            if (!settings.ShowMap || webcams == null || index < 0 || index >= webcams.Count)
            {
                return;
            }
            WebcamInfo webcam = webcams[index];
            if (webcam.Latitude == 0 && webcam.Longitude == 0)
            {
                return;
            }
            if (webcam.MapZoom == settings.MapZoom && !string.IsNullOrEmpty(webcam.MapImage) && File.Exists(webcam.MapImage))
            {
                Set("LocationItemMapImage", webcam.MapImage);
                return;
            }
            lock (mapSync)
            {
                if (pendingMaps.Contains(webcam))
                {
                    return;
                }
                pendingMaps.Add(webcam);
            }
            WebcamInfo target = webcam;
            int zoom = settings.MapZoom;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string path = string.Empty;
                try
                {
                    using (WorldPlacesLoader worker = new WorldPlacesLoader())
                    {
                        path = worker.DownloadMap(target, zoom);
                    }
                }
                catch (Exception error)
                {
                    Log.Info("WorldPlaces: map error: " + target.Title + ": " + error.Message);
                }
                MapLoadResult result = new MapLoadResult();
                result.Webcam = target;
                result.Path = path;
                result.Zoom = zoom;
                try
                {
                    GUIWindowManager.SendThreadCallback(OnMapLoaded, 0, 0, result);
                }
                catch
                {
                }
            });
        }

        private int OnMapLoaded(int param1, int param2, object data)
        {
            MapLoadResult result = data as MapLoadResult;
            if (result == null)
            {
                return 0;
            }
            lock (mapSync)
            {
                pendingMaps.Remove(result.Webcam);
            }
            if (destroyed || webcams == null || string.IsNullOrEmpty(result.Path) || !File.Exists(result.Path))
            {
                return 0;
            }
            result.Webcam.MapImage = result.Path;
            result.Webcam.MapZoom = result.Zoom;
            for (int i = 0; i < webcams.Count; i++)
            {
                if (ReferenceEquals(webcams[i], result.Webcam))
                {
                    if (i == selectedIndex && result.Zoom == settings.MapZoom)
                    {
                        ApplyMapProperty(result.Webcam);
                        if (OverlayShowsMap)
                        {
                            UpdateOverlayProperties();
                        }
                    }
                    break;
                }
            }
            // A zoom step was requested while the previous tiles were still
            // loading (EnsureMap skips a webcam with a pending request); fetch
            // the current zoom level now that the request slot is free again.
            if (webcams != null && selectedIndex >= 0 && selectedIndex < webcams.Count &&
                ReferenceEquals(webcams[selectedIndex], result.Webcam) &&
                result.Zoom != settings.MapZoom)
            {
                EnsureMap(selectedIndex);
            }
            return 0;
        }

        private void CycleView()
        {
            // With a facadeview the "view" button switches the facade layouts the
            // original plugin offered (thumbnail panel, filmstrip, cover flow).
            GUIFacadeControl facade = Facade;
            if (facade != null)
            {
                CycleFacadeLayout();
                return;
            }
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

        // A click on a list entry or facade thumb selects the webcam and opens
        // the full-screen overlay right away (single press, no double click).
        private void HandleFacadeClick()
        {
            GUIFacadeControl facade = Facade;
            if (facade == null)
            {
                return;
            }
            int index = facade.SelectedListItemIndex;
            if (webcams == null || index < 0 || index >= webcams.Count)
            {
                return;
            }
            DisplayWebcam(index);
            OpenOverlay();
        }

        private void OpenOverlay()
        {
            if (webcams == null || webcams.Count == 0)
            {
                return;
            }
            if (settings != null && selectedIndex >= 0 && selectedIndex < webcams.Count)
            {
                // One view is counted per opened webcam image in the overlay;
                // the counter can be switched off in the settings.
                WebcamInfo webcam = webcams[selectedIndex];
                int before = settings.GetViews(webcam);
                int after = settings.CountView(webcam);
                if (after != before)
                {
                    settings.Save();
                    DisplayWebcam(selectedIndex);
                    Log.Info("WorldPlaces: views " + webcam.Title + " = " + after.ToString(CultureInfo.InvariantCulture));
                }
            }
            OverlayShowsMap = false;
            UpdateOverlayProperties();
            GUIWindowManager.ActivateWindow(79810);
        }

        // Clicking the map in the window opens the full-screen overlay with the
        // map; a click on the enlarged map advances one zoom level.
        private void OpenMapOverlay()
        {
            if (ShowOverlayMap())
            {
                GUIWindowManager.ActivateWindow(79810);
            }
        }

        // Switches the overlay back from the enlarged map to the webcam image
        // (with the small map next to it). Used by BACK in the map view.
        internal bool HideOverlayMap()
        {
            if (!OverlayShowsMap)
            {
                return false;
            }
            OverlayShowsMap = false;
            UpdateOverlayProperties();
            return true;
        }

        // Switches the overlay to the enlarged map of the selected webcam.
        // Returns false when no map can be shown (map off, no coordinates).
        internal bool ShowOverlayMap()
        {
            if (webcams == null || webcams.Count == 0 || settings == null || !settings.ShowMap)
            {
                return false;
            }
            if (selectedIndex < 0 || selectedIndex >= webcams.Count)
            {
                return false;
            }
            WebcamInfo webcam = webcams[selectedIndex];
            if (webcam.Latitude == 0 && webcam.Longitude == 0)
            {
                return false;
            }
            OverlayShowsMap = true;
            UpdateOverlayProperties();
            return true;
        }

        // Publishes what the overlay shows: the webcam image, or the enlarged
        // map of the selected webcam after a click on the map.
        internal void UpdateOverlayProperties()
        {
            string mode = "webcam";
            string image = string.Empty;
            string zoomText = string.Empty;
            string footer = T("BACK: zurück", "BACK: close");
            if (OverlayShowsMap)
            {
                mode = "map";
                int zoom = settings != null ? settings.MapZoom : WorldPlacesSettings.MinMapZoom;
                zoomText = "Zoom " + zoom.ToString(CultureInfo.InvariantCulture);
                footer = T("Zoom " + zoom.ToString(CultureInfo.InvariantCulture) +
                    "   Klick/OK: eine Zoomstufe weiter   BACK: kleine Karte",
                    "Zoom " + zoom.ToString(CultureInfo.InvariantCulture) +
                    "   Click/OK: one zoom level further   BACK: small map");
                if (webcams != null && selectedIndex >= 0 && selectedIndex < webcams.Count)
                {
                    WebcamInfo webcam = webcams[selectedIndex];
                    if (!string.IsNullOrEmpty(webcam.MapImage) && File.Exists(webcam.MapImage))
                    {
                        image = webcam.MapImage;
                    }
                }
            }
            else if (webcams != null && selectedIndex >= 0 && selectedIndex < webcams.Count)
            {
                image = webcams[selectedIndex].CurrentImage ?? string.Empty;
            }
            Set("OverlayMode", mode);
            Set("OverlayImage", image);
            Set("OverlayZoom", zoomText);
            Set("OverlayFooter", footer);
        }

        // Rectangle test in plain integers so it can be exercised without a
        // loaded MediaPortal window (see tests/MapClickProbe.cs).
        internal static bool PointInRectangle(int x, int y, int left, int top, int width, int height)
        {
            return x >= left && x < left + width && y >= top && y < top + height;
        }

        // True when a mouse click landed inside the map control (id 51).
        // GUIImage overrides CanFocus() to false, so GUIControl.HitTest() never
        // reports a hit for the map image; the control's rectangle is tested
        // directly instead.
        private bool IsMapClick(MediaPortal.GUI.Library.Action action)
        {
            try
            {
                GUIControl mapControl = GetControl(MapControlId);
                if (mapControl == null || !mapControl.IsVisible)
                {
                    return false;
                }
                return PointInRectangle((int)action.fAmount1, (int)action.fAmount2,
                    mapControl.XPosition, mapControl.YPosition, mapControl.Width, mapControl.Height);
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not hit test the map: " + ex.GetType().Name);
            }
            return false;
        }

        // True when the layout is Cover Flow and the click coordinates land inside
        // the facade. Only Cover Flow needs this: the thumbnail panel, the filmstrip
        // and the plain list send GUI_MSG_CLICKED for a click, Cover Flow does not.
        private bool IsCoverFlowFacadeClick(MediaPortal.GUI.Library.Action action)
        {
            GUIFacadeControl facade = Facade;
            if (facade == null || facade.Count == 0)
            {
                return false;
            }
            try
            {
                if (facade.CurrentLayout != GUIFacadeControl.Layout.CoverFlow)
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not read the facade layout: " + ex.GetType().Name);
                return false;
            }
            int controlId;
            bool focused;
            try
            {
                return facade.HitTest((int)action.fAmount1, (int)action.fAmount2, out controlId, out focused);
            }
            catch (Exception ex)
            {
                Log.Info("WorldPlaces: could not hit test the facade: " + ex.GetType().Name);
                return false;
            }
        }

        // "Ansicht" offers the facade layouts the skin provides instead of cycling
        // blindly through them.
        private void ShowViewDialog()
        {
            GUIFacadeControl facade = Facade;
            if (facade == null)
            {
                CycleView();
                return;
            }

            List<string> names = new List<string>();
            List<GUIFacadeControl.Layout> layouts = new List<GUIFacadeControl.Layout>();
            AddLayout(facade, names, layouts, "List", GUIFacadeControl.Layout.List);
            AddLayout(facade, names, layouts, "Thumbnail panel", GUIFacadeControl.Layout.SmallIcons);
            AddLayout(facade, names, layouts, "Filmstrip", GUIFacadeControl.Layout.Filmstrip);
            AddLayout(facade, names, layouts, "Cover flow", GUIFacadeControl.Layout.CoverFlow);
            if (names.Count == 0)
            {
                return;
            }

            GUIDialogSelect dialog = (GUIDialogSelect)GUIWindowManager.GetWindow(
                (int)GUIWindow.Window.WINDOW_DIALOG_SELECT);
            if (dialog == null)
            {
                return;
            }
            dialog.Reset();
            dialog.SetHeading(T("Ansicht", "View"));
            foreach (string name in names)
            {
                dialog.Add(name);
            }
            // The dialog button (skin control id 5) belongs to the video skin
            // dialogs and reads "IMDB"/"TMDB/IMDB" in several skins; the view
            // selection only uses the list. Disabling the button still draws
            // the label, so hide the control itself (and restore it afterwards).
            ShowSelectDialog(dialog, GetID);
            string selected = dialog.SelectedLabelText;
            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == selected)
                {
                    try
                    {
                        facade.CurrentLayout = layouts[i];
                        facade.SelectedListItemIndex = selectedIndex;
                        Log.Info("WorldPlaces: facade layout " + layouts[i]);
                        RememberLayout(facade);
                    }
                    catch (Exception ex)
                    {
                        Log.Info("WorldPlaces: could not set facade layout: " + ex.GetType().Name);
                    }
                    return;
                }
            }
        }

        private static void AddLayout(GUIFacadeControl facade, List<string> names,
            List<GUIFacadeControl.Layout> layouts, string name, GUIFacadeControl.Layout layout)
        {
            try
            {
                if (facade.IsNullLayout(layout))
                {
                    return;
                }
            }
            catch
            {
                // Older MediaPortal builds may not expose IsNullLayout; offer the layout anyway.
            }
            names.Add(name);
            layouts.Add(layout);
        }


        // Texts for the location menu, the catalog button and the favorites
        // button. One entry per MediaPortal language; TranslateLabel falls
        private static readonly Dictionary<string, Dictionary<string, string>> SearchTexts =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
            { "searchBy", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Suche nach" },
                { "en", "Search by" },
                { "bg", "\u0422\u044a\u0440\u0441\u0435\u043d\u0435 \u043f\u043e" },
                { "ca", "Cerca per" },
                { "cs", "Hledat podle" },
                { "cy", "Chwilio yn \u00f4l" },
                { "da", "S\u00f8g efter" },
                { "el", "\u0391\u03bd\u03b1\u03b6\u03ae\u03c4\u03b7\u03c3\u03b7 \u03ba\u03b1\u03c4\u03ac" },
                { "es", "Buscar por" },
                { "et", "Otsi" },
                { "eu", "Bilatu" },
                { "fi", "Hae" },
                { "fo", "Leita eftir" },
                { "fr", "Rechercher par" },
                { "he", "\u05d7\u05d9\u05e4\u05d5\u05e9 \u05dc\u05e4\u05d9" },
                { "hr", "Tra\u017ei po" },
                { "hu", "Keres\u00e9s" },
                { "id", "Cari berdasarkan" },
                { "is", "Leita eftir" },
                { "it", "Cerca per" },
                { "ko", "\uac80\uc0c9 \uae30\uc900" },
                { "mk", "\u041f\u0440\u0435\u0431\u0430\u0440\u0430\u0458 \u043f\u043e" },
                { "nl", "Zoeken op" },
                { "no", "S\u00f8k etter" },
                { "pl", "Szukaj wed\u0142ug" },
                { "pt", "Pesquisar por" },
                { "ro", "Caut\u0103 dup\u0103" },
                { "ru", "\u041f\u043e\u0438\u0441\u043a \u043f\u043e" },
                { "sk", "H\u013eada\u0165 pod\u013ea" },
                { "sl", "Iskanje po" },
                { "sv", "S\u00f6k efter" },
                { "tr", "\u015euna g\u00f6re ara" },
                { "uk", "\u041f\u043e\u0448\u0443\u043a \u0437\u0430" },
                { "zh", "\u641c\u7d22" }
                } },
            { "parameters", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Suchparameter" },
                { "en", "Search parameters" },
                { "bg", "\u041f\u0430\u0440\u0430\u043c\u0435\u0442\u0440\u0438 \u0437\u0430 \u0442\u044a\u0440\u0441\u0435\u043d\u0435" },
                { "ca", "Par\u00e0metres de cerca" },
                { "cs", "Parametry hled\u00e1n\u00ed" },
                { "cy", "Paramedrau chwilio" },
                { "da", "S\u00f8geparametre" },
                { "el", "\u03a0\u03b1\u03c1\u03ac\u03bc\u03b5\u03c4\u03c1\u03bf\u03b9 \u03b1\u03bd\u03b1\u03b6\u03ae\u03c4\u03b7\u03c3\u03b7\u03c2" },
                { "es", "Par\u00e1metros de b\u00fasqueda" },
                { "et", "Otsinguparameetrid" },
                { "eu", "Bilaketa-parametroak" },
                { "fi", "Hakuparametrit" },
                { "fo", "Leitiparametrar" },
                { "fr", "Param\u00e8tres de recherche" },
                { "he", "\u05e4\u05e8\u05de\u05d8\u05e8\u05d9 \u05d7\u05d9\u05e4\u05d5\u05e9" },
                { "hr", "Parametri pretrage" },
                { "hu", "Keres\u00e9si param\u00e9terek" },
                { "id", "Parameter pencarian" },
                { "is", "Leitarf\u00e6ribreytur" },
                { "it", "Parametri di ricerca" },
                { "ko", "\uac80\uc0c9 \ub9e4\uac1c\ubcc0\uc218" },
                { "mk", "\u041f\u0430\u0440\u0430\u043c\u0435\u0442\u0440\u0438 \u0437\u0430 \u043f\u0440\u0435\u0431\u0430\u0440\u0443\u0432\u0430\u045a\u0435" },
                { "nl", "Zoekparameters" },
                { "no", "S\u00f8keparametere" },
                { "pl", "Parametry wyszukiwania" },
                { "pt", "Par\u00e2metros de pesquisa" },
                { "ro", "Parametri de c\u0103utare" },
                { "ru", "\u041f\u0430\u0440\u0430\u043c\u0435\u0442\u0440\u044b \u043f\u043e\u0438\u0441\u043a\u0430" },
                { "sk", "Parametre h\u013eadania" },
                { "sl", "Parametri iskanja" },
                { "sv", "S\u00f6kparametrar" },
                { "tr", "Arama parametreleri" },
                { "uk", "\u041f\u0430\u0440\u0430\u043c\u0435\u0442\u0440\u0438 \u043f\u043e\u0448\u0443\u043a\u0443" },
                { "zh", "\u641c\u7d22\u53c2\u6570" }
                } },
            { "title", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Titel" },
                { "en", "Title" },
                { "bg", "\u0417\u0430\u0433\u043b\u0430\u0432\u0438\u0435" },
                { "ca", "T\u00edtol" },
                { "cs", "N\u00e1zev" },
                { "cy", "Teitl" },
                { "da", "Titel" },
                { "el", "\u03a4\u03af\u03c4\u03bb\u03bf\u03c2" },
                { "es", "T\u00edtulo" },
                { "et", "Pealkiri" },
                { "eu", "Izenburua" },
                { "fi", "Otsikko" },
                { "fo", "Heiti" },
                { "fr", "Titre" },
                { "he", "\u05db\u05d5\u05ea\u05e8\u05ea" },
                { "hr", "Naslov" },
                { "hu", "C\u00edm" },
                { "id", "Judul" },
                { "is", "Titill" },
                { "it", "Titolo" },
                { "ko", "\uc81c\ubaa9" },
                { "mk", "\u041d\u0430\u0441\u043b\u043e\u0432" },
                { "nl", "Titel" },
                { "no", "Tittel" },
                { "pl", "Tytu\u0142" },
                { "pt", "T\u00edtulo" },
                { "ro", "Titlu" },
                { "ru", "\u041d\u0430\u0437\u0432\u0430\u043d\u0438\u0435" },
                { "sk", "N\u00e1zov" },
                { "sl", "Naslov" },
                { "sv", "Titel" },
                { "tr", "Ba\u015fl\u0131k" },
                { "uk", "\u041d\u0430\u0437\u0432\u0430" },
                { "zh", "\u6807\u9898" }
                } },
            { "place", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Ort" },
                { "en", "Place" },
                { "bg", "\u041c\u044f\u0441\u0442\u043e" },
                { "ca", "Lloc" },
                { "cs", "M\u00edsto" },
                { "cy", "Lle" },
                { "da", "Sted" },
                { "el", "\u03a4\u03bf\u03c0\u03bf\u03b8\u03b5\u03c3\u03af\u03b1" },
                { "es", "Lugar" },
                { "et", "Koht" },
                { "eu", "Lekua" },
                { "fi", "Paikka" },
                { "fo", "Sta\u00f0ur" },
                { "fr", "Lieu" },
                { "he", "\u05de\u05e7\u05d5\u05dd" },
                { "hr", "Mjesto" },
                { "hu", "Hely" },
                { "id", "Tempat" },
                { "is", "Sta\u00f0ur" },
                { "it", "Luogo" },
                { "ko", "\uc7a5\uc18c" },
                { "mk", "\u041c\u0435\u0441\u0442\u043e" },
                { "nl", "Plaats" },
                { "no", "Sted" },
                { "pl", "Miejsce" },
                { "pt", "Local" },
                { "ro", "Loc" },
                { "ru", "\u041c\u0435\u0441\u0442\u043e" },
                { "sk", "Miesto" },
                { "sl", "Kraj" },
                { "sv", "Plats" },
                { "tr", "Yer" },
                { "uk", "\u041c\u0456\u0441\u0446\u0435" },
                { "zh", "\u5730\u70b9" }
                } },
            { "country", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Land" },
                { "en", "Country" },
                { "bg", "\u0414\u044a\u0440\u0436\u0430\u0432\u0430" },
                { "ca", "Pa\u00eds" },
                { "cs", "Zem\u011b" },
                { "cy", "Gwlad" },
                { "da", "Land" },
                { "el", "\u03a7\u03ce\u03c1\u03b1" },
                { "es", "Pa\u00eds" },
                { "et", "Riik" },
                { "eu", "Herrialdea" },
                { "fi", "Maa" },
                { "fo", "Land" },
                { "fr", "Pays" },
                { "he", "\u05de\u05d3\u05d9\u05e0\u05d4" },
                { "hr", "Dr\u017eava" },
                { "hu", "Orsz\u00e1g" },
                { "id", "Negara" },
                { "is", "Land" },
                { "it", "Paese" },
                { "ko", "\uad6d\uac00" },
                { "mk", "\u0417\u0435\u043c\u0458\u0430" },
                { "nl", "Land" },
                { "no", "Land" },
                { "pl", "Kraj" },
                { "pt", "Pa\u00eds" },
                { "ro", "\u021aar\u0103" },
                { "ru", "\u0421\u0442\u0440\u0430\u043d\u0430" },
                { "sk", "Krajina" },
                { "sl", "Dr\u017eava" },
                { "sv", "Land" },
                { "tr", "\u00dclke" },
                { "uk", "\u041a\u0440\u0430\u0457\u043d\u0430" },
                { "zh", "\u56fd\u5bb6" }
                } },
            { "rating", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Bewertung" },
                { "en", "Rating" },
                { "bg", "\u041e\u0446\u0435\u043d\u043a\u0430" },
                { "ca", "Valoraci\u00f3" },
                { "cs", "Hodnocen\u00ed" },
                { "cy", "Sg\u00f4r" },
                { "da", "Bed\u00f8mmelse" },
                { "el", "\u0392\u03b1\u03b8\u03bc\u03bf\u03bb\u03bf\u03b3\u03af\u03b1" },
                { "es", "Valoraci\u00f3n" },
                { "et", "Hinnang" },
                { "eu", "Balorazioa" },
                { "fi", "Arvio" },
                { "fo", "Met" },
                { "fr", "Note" },
                { "he", "\u05d3\u05d9\u05e8\u05d5\u05d2" },
                { "hr", "Ocjena" },
                { "hu", "\u00c9rt\u00e9kel\u00e9s" },
                { "id", "Penilaian" },
                { "is", "Einkunn" },
                { "it", "Valutazione" },
                { "ko", "\ud3c9\uc810" },
                { "mk", "\u041e\u0446\u0435\u043d\u043a\u0430" },
                { "nl", "Waardering" },
                { "no", "Vurdering" },
                { "pl", "Ocena" },
                { "pt", "Avalia\u00e7\u00e3o" },
                { "ro", "Evaluare" },
                { "ru", "\u041e\u0446\u0435\u043d\u043a\u0430" },
                { "sk", "Hodnotenie" },
                { "sl", "Ocena" },
                { "sv", "Betyg" },
                { "tr", "Puan" },
                { "uk", "\u041e\u0446\u0456\u043d\u043a\u0430" },
                { "zh", "\u8bc4\u5206" }
                } },
            { "noFilter", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Kein Filter" },
                { "en", "No filter" },
                { "bg", "\u0411\u0435\u0437 \u0444\u0438\u043b\u0442\u044a\u0440" },
                { "ca", "Sense filtre" },
                { "cs", "Bez filtru" },
                { "cy", "Dim hidlydd" },
                { "da", "Intet filter" },
                { "el", "\u03a7\u03c9\u03c1\u03af\u03c2 \u03c6\u03af\u03bb\u03c4\u03c1\u03bf" },
                { "es", "Sin filtro" },
                { "et", "Filtrita" },
                { "eu", "Iragazkirik gabe" },
                { "fi", "Ei suodatinta" },
                { "fo", "Eingin filter" },
                { "fr", "Aucun filtre" },
                { "he", "\u05dc\u05dc\u05d0 \u05e1\u05d9\u05e0\u05d5\u05df" },
                { "hr", "Bez filtra" },
                { "hu", "Nincs sz\u0171r\u0151" },
                { "id", "Tanpa filter" },
                { "is", "Enginn s\u00eda" },
                { "it", "Nessun filtro" },
                { "ko", "\ud544\ud130 \uc5c6\uc74c" },
                { "mk", "\u0411\u0435\u0437 \u0444\u0438\u043b\u0442\u0435\u0440" },
                { "nl", "Geen filter" },
                { "no", "Ingen filter" },
                { "pl", "Brak filtra" },
                { "pt", "Sem filtro" },
                { "ro", "F\u0103r\u0103 filtru" },
                { "ru", "\u0411\u0435\u0437 \u0444\u0438\u043b\u044c\u0442\u0440\u0430" },
                { "sk", "Bez filtra" },
                { "sl", "Brez filtra" },
                { "sv", "Inget filter" },
                { "tr", "Filtre yok" },
                { "uk", "\u0411\u0435\u0437 \u0444\u0456\u043b\u044c\u0442\u0440\u0430" },
                { "zh", "\u65e0\u7b5b\u9009" }
                } },
            { "atLeast", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "ab" },
                { "en", "at least" },
                { "bg", "\u043f\u043e\u043d\u0435" },
                { "ca", "almenys" },
                { "cs", "alespo\u0148" },
                { "cy", "o leiaf" },
                { "da", "mindst" },
                { "el", "\u03c4\u03bf\u03c5\u03bb\u03ac\u03c7\u03b9\u03c3\u03c4\u03bf\u03bd" },
                { "es", "al menos" },
                { "et", "v\u00e4hemalt" },
                { "eu", "gutxienez" },
                { "fi", "v\u00e4hint\u00e4\u00e4n" },
                { "fo", "minst" },
                { "fr", "au moins" },
                { "he", "\u05dc\u05e4\u05d7\u05d5\u05ea" },
                { "hr", "najmanje" },
                { "hu", "legal\u00e1bb" },
                { "id", "minimal" },
                { "is", "a\u00f0 minnsta kosti" },
                { "it", "almeno" },
                { "ko", "\uc774\uc0c1" },
                { "mk", "\u043d\u0430\u0458\u043c\u0430\u043b\u043a\u0443" },
                { "nl", "minimaal" },
                { "no", "minst" },
                { "pl", "co najmniej" },
                { "pt", "no m\u00ednimo" },
                { "ro", "cel pu\u021bin" },
                { "ru", "\u043d\u0435 \u043c\u0435\u043d\u0435\u0435" },
                { "sk", "aspo\u0148" },
                { "sl", "najmanj" },
                { "sv", "minst" },
                { "tr", "en az" },
                { "uk", "\u043d\u0435 \u043c\u0435\u043d\u0448\u0435" },
                { "zh", "\u81f3\u5c11" }
                } },
            { "noRating", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Ohne Bewertung" },
                { "en", "No rating" },
                { "bg", "\u0411\u0435\u0437 \u043e\u0446\u0435\u043d\u043a\u0430" },
                { "ca", "Sense valoraci\u00f3" },
                { "cs", "Bez hodnocen\u00ed" },
                { "cy", "Dim sg\u00f4r" },
                { "da", "Ingen bed\u00f8mmelse" },
                { "el", "\u03a7\u03c9\u03c1\u03af\u03c2 \u03b2\u03b1\u03b8\u03bc\u03bf\u03bb\u03bf\u03b3\u03af\u03b1" },
                { "es", "Sin valoraci\u00f3n" },
                { "et", "Hinnanguta" },
                { "eu", "Baloraziorik gabe" },
                { "fi", "Ei arviota" },
                { "fo", "Met ongar" },
                { "fr", "Sans note" },
                { "he", "\u05dc\u05dc\u05d0 \u05d3\u05d9\u05e8\u05d5\u05d2" },
                { "hr", "Bez ocjene" },
                { "hu", "Nincs \u00e9rt\u00e9kel\u00e9s" },
                { "id", "Tanpa penilaian" },
                { "is", "Engin einkunn" },
                { "it", "Nessuna valutazione" },
                { "ko", "\ud3c9\uc810 \uc5c6\uc74c" },
                { "mk", "\u0411\u0435\u0437 \u043e\u0446\u0435\u043d\u043a\u0430" },
                { "nl", "Geen waardering" },
                { "no", "Ingen vurdering" },
                { "pl", "Bez oceny" },
                { "pt", "Sem avalia\u00e7\u00e3o" },
                { "ro", "F\u0103r\u0103 evaluare" },
                { "ru", "\u0411\u0435\u0437 \u043e\u0446\u0435\u043d\u043a\u0438" },
                { "sk", "Bez hodnotenia" },
                { "sl", "Brez ocene" },
                { "sv", "Inget betyg" },
                { "tr", "Puan yok" },
                { "uk", "\u0411\u0435\u0437 \u043e\u0446\u0456\u043d\u043a\u0438" },
                { "zh", "\u65e0\u8bc4\u5206" }
                } },
            { "restoreList", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Volle Liste wiederherstellen" },
                { "en", "Restore full list" },
                { "bg", "\u0412\u044a\u0437\u0441\u0442\u0430\u043d\u043e\u0432\u044f\u0432\u0430\u043d\u0435 \u043d\u0430 \u043f\u044a\u043b\u043d\u0438\u044f \u0441\u043f\u0438\u0441\u044a\u043a" },
                { "ca", "Restaura la llista completa" },
                { "cs", "Obnovit cel\u00fd seznam" },
                { "cy", "Adfer y rhestr lawn" },
                { "da", "Gendan hele listen" },
                { "el", "\u0395\u03c0\u03b1\u03bd\u03b1\u03c6\u03bf\u03c1\u03ac \u03c0\u03bb\u03ae\u03c1\u03bf\u03c5\u03c2 \u03bb\u03af\u03c3\u03c4\u03b1\u03c2" },
                { "es", "Restaurar lista completa" },
                { "et", "Taasta kogu nimekiri" },
                { "eu", "Zerrenda osoa berrezarri" },
                { "fi", "Palauta koko luettelo" },
                { "fo", "Endurstovna heila listan" },
                { "fr", "R\u00e9tablir la liste compl\u00e8te" },
                { "he", "\u05e9\u05d7\u05d6\u05e8 \u05d0\u05ea \u05d4\u05e8\u05e9\u05d9\u05de\u05d4 \u05d4\u05de\u05dc\u05d0\u05d4" },
                { "hr", "Vrati cijeli popis" },
                { "hu", "Teljes lista vissza\u00e1ll\u00edt\u00e1sa" },
                { "id", "Pulihkan daftar lengkap" },
                { "is", "Endurheimta allan listann" },
                { "it", "Ripristina elenco completo" },
                { "ko", "\uc804\uccb4 \ubaa9\ub85d \ubcf5\uc6d0" },
                { "mk", "\u0412\u0440\u0430\u0442\u0438 \u0458\u0430 \u0446\u0435\u043b\u0430\u0442\u0430 \u043b\u0438\u0441\u0442\u0430" },
                { "nl", "Volledige lijst herstellen" },
                { "no", "Gjenopprett hele listen" },
                { "pl", "Przywr\u00f3\u0107 pe\u0142n\u0105 list\u0119" },
                { "pt", "Restaurar lista completa" },
                { "ro", "Restabile\u0219te lista complet\u0103" },
                { "ru", "\u0412\u043e\u0441\u0441\u0442\u0430\u043d\u043e\u0432\u0438\u0442\u044c \u043f\u043e\u043b\u043d\u044b\u0439 \u0441\u043f\u0438\u0441\u043e\u043a" },
                { "sk", "Obnovi\u0165 cel\u00fd zoznam" },
                { "sl", "Obnovi celoten seznam" },
                { "sv", "\u00c5terst\u00e4ll hela listan" },
                { "tr", "Tam listeyi geri y\u00fckle" },
                { "uk", "\u0412\u0456\u0434\u043d\u043e\u0432\u0438\u0442\u0438 \u043f\u043e\u0432\u043d\u0438\u0439 \u0441\u043f\u0438\u0441\u043e\u043a" },
                { "zh", "\u6062\u590d\u5b8c\u6574\u5217\u8868" }
                } },
            { "catalog", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Katalog..." },
                { "en", "Catalog..." },
                { "bg", "\u041a\u0430\u0442\u0430\u043b\u043e\u0433..." },
                { "ca", "Cat\u00e0leg..." },
                { "cs", "Katalog..." },
                { "cy", "Catalog..." },
                { "da", "Katalog..." },
                { "el", "\u039a\u03b1\u03c4\u03ac\u03bb\u03bf\u03b3\u03bf\u03c2..." },
                { "es", "Cat\u00e1logo..." },
                { "et", "Kataloog..." },
                { "eu", "Katalogoa..." },
                { "fi", "Luettelo..." },
                { "fo", "Katal\u00f3g..." },
                { "fr", "Catalogue..." },
                { "he", "\u05e7\u05d8\u05dc\u05d5\u05d2..." },
                { "hr", "Katalog..." },
                { "hu", "Katal\u00f3gus..." },
                { "id", "Katalog..." },
                { "is", "Skr\u00e1..." },
                { "it", "Catalogo..." },
                { "ko", "\uce74\ud0c8\ub85c\uadf8..." },
                { "mk", "\u041a\u0430\u0442\u0430\u043b\u043e\u0433..." },
                { "nl", "Catalogus..." },
                { "no", "Katalog..." },
                { "pl", "Katalog..." },
                { "pt", "Cat\u00e1logo..." },
                { "ro", "Catalog..." },
                { "ru", "\u041a\u0430\u0442\u0430\u043b\u043e\u0433..." },
                { "sk", "Katal\u00f3g..." },
                { "sl", "Katalog..." },
                { "sv", "Katalog..." },
                { "tr", "Katalog..." },
                { "uk", "\u041a\u0430\u0442\u0430\u043b\u043e\u0433..." },
                { "zh", "\u76ee\u5f55..." }
                } },
            };

        internal static string TranslateSearch(string key, string culture)
        {
            Dictionary<string, string> labels;
            if (!SearchTexts.TryGetValue(key, out labels))
            {
                return key;
            }
            return TranslateLabel(labels, culture);
        }

        private static string TranslateSearch(string key)
        {
            return TranslateSearch(key, CurrentLanguageCode());
        }

        // back to "en".
        private static readonly Dictionary<string, Dictionary<string, string>> UiTexts =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
            { "place", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Ort" },
                { "en", "Place" },
                { "bg", "\u041c\u044f\u0441\u0442\u043e" },
                { "ca", "Lloc" },
                { "cs", "M\u00edsto" },
                { "cy", "Lle" },
                { "da", "Sted" },
                { "el", "\u03a4\u03bf\u03c0\u03bf\u03b8\u03b5\u03c3\u03af\u03b1" },
                { "es", "Lugar" },
                { "et", "Koht" },
                { "eu", "Lekua" },
                { "fi", "Paikka" },
                { "fo", "Sta\u00f0ur" },
                { "fr", "Lieu" },
                { "he", "\u05de\u05e7\u05d5\u05dd" },
                { "hr", "Mjesto" },
                { "hu", "Hely" },
                { "id", "Tempat" },
                { "is", "Sta\u00f0ur" },
                { "it", "Luogo" },
                { "ko", "\uc7a5\uc18c" },
                { "mk", "\u041c\u0435\u0441\u0442\u043e" },
                { "nl", "Plaats" },
                { "no", "Sted" },
                { "pl", "Miejsce" },
                { "pt", "Local" },
                { "ro", "Loc" },
                { "ru", "\u041c\u0435\u0441\u0442\u043e" },
                { "sk", "Miesto" },
                { "sl", "Kraj" },
                { "sv", "Plats" },
                { "tr", "Yer" },
                { "uk", "\u041c\u0456\u0441\u0446\u0435" },
                { "zh", "\u5730\u70b9" }
                } },
            { "catalog", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Katalog..." },
                { "en", "Catalog..." },
                { "bg", "\u041a\u0430\u0442\u0430\u043b\u043e\u0433..." },
                { "ca", "Cat\u00e0leg..." },
                { "cs", "Katalog..." },
                { "cy", "Catalog..." },
                { "da", "Katalog..." },
                { "el", "\u039a\u03b1\u03c4\u03ac\u03bb\u03bf\u03b3\u03bf\u03c2..." },
                { "es", "Cat\u00e1logo..." },
                { "et", "Kataloog..." },
                { "eu", "Katalogoa..." },
                { "fi", "Luettelo..." },
                { "fo", "Katal\u00f3g..." },
                { "fr", "Catalogue..." },
                { "he", "\u05e7\u05d8\u05dc\u05d5\u05d2..." },
                { "hr", "Katalog..." },
                { "hu", "Katal\u00f3gus..." },
                { "id", "Katalog..." },
                { "is", "Skr\u00e1..." },
                { "it", "Catalogo..." },
                { "ko", "\uce74\ud0c8\ub85c\uadf8..." },
                { "mk", "\u041a\u0430\u0442\u0430\u043b\u043e\u0433..." },
                { "nl", "Catalogus..." },
                { "no", "Katalog..." },
                { "pl", "Katalog..." },
                { "pt", "Cat\u00e1logo..." },
                { "ro", "Catalog..." },
                { "ru", "\u041a\u0430\u0442\u0430\u043b\u043e\u0433..." },
                { "sk", "Katal\u00f3g..." },
                { "sl", "Katalog..." },
                { "sv", "Katalog..." },
                { "tr", "Katalog..." },
                { "uk", "\u041a\u0430\u0442\u0430\u043b\u043e\u0433..." },
                { "zh", "\u76ee\u5f55..." }
                } },
            { "addFavorite", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Zu Favoriten hinzuf\u00fcgen" },
                { "en", "Add to favorites" },
                { "bg", "\u0414\u043e\u0431\u0430\u0432\u044f\u043d\u0435 \u043a\u044a\u043c \u043b\u044e\u0431\u0438\u043c\u0438" },
                { "ca", "Afegeix als preferits" },
                { "cs", "P\u0159idat k obl\u00edben\u00fdm" },
                { "cy", "Ychwanegu at ffefrynnau" },
                { "da", "F\u00f8j til favoritter" },
                { "el", "\u03a0\u03c1\u03bf\u03c3\u03b8\u03ae\u03ba\u03b7 \u03c3\u03c4\u03b1 \u03b1\u03b3\u03b1\u03c0\u03b7\u03bc\u03ad\u03bd\u03b1" },
                { "es", "A\u00f1adir a favoritos" },
                { "et", "Lisa lemmikutesse" },
                { "eu", "Gehitu gogokoetara" },
                { "fi", "Lis\u00e4\u00e4 suosikkeihin" },
                { "fo", "Legg til \u00ed yndlingar" },
                { "fr", "Ajouter aux favoris" },
                { "he", "\u05d4\u05d5\u05e1\u05e3 \u05dc\u05de\u05d5\u05e2\u05d3\u05e4\u05d9\u05dd" },
                { "hr", "Dodaj u favorite" },
                { "hu", "Hozz\u00e1ad\u00e1s a kedvencekhez" },
                { "id", "Tambahkan ke favorit" },
                { "is", "B\u00e6ta vi\u00f0 upp\u00e1halds" },
                { "it", "Aggiungi ai preferiti" },
                { "ko", "\uc990\uaca8\ucc3e\uae30\uc5d0 \ucd94\uac00" },
                { "mk", "\u0414\u043e\u0434\u0430\u0458 \u0432\u043e \u043e\u043c\u0438\u043b\u0435\u043d\u0438" },
                { "nl", "Toevoegen aan favorieten" },
                { "no", "Legg til i favoritter" },
                { "pl", "Dodaj do ulubionych" },
                { "pt", "Adicionar aos favoritos" },
                { "ro", "Adaug\u0103 la favorite" },
                { "ru", "\u0414\u043e\u0431\u0430\u0432\u0438\u0442\u044c \u0432 \u0438\u0437\u0431\u0440\u0430\u043d\u043d\u043e\u0435" },
                { "sk", "Prida\u0165 k ob\u013e\u00faben\u00fdm" },
                { "sl", "Dodaj med priljubljene" },
                { "sv", "L\u00e4gg till i favoriter" },
                { "tr", "Favorilere ekle" },
                { "uk", "\u0414\u043e\u0434\u0430\u0442\u0438 \u0434\u043e \u043e\u0431\u0440\u0430\u043d\u043e\u0433\u043e" },
                { "zh", "\u6dfb\u52a0\u5230\u6536\u85cf\u5939" }
                } },
            { "removeFavorite", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Aus Favoriten entfernen" },
                { "en", "Remove from favorites" },
                { "bg", "\u041f\u0440\u0435\u043c\u0430\u0445\u0432\u0430\u043d\u0435 \u043e\u0442 \u043b\u044e\u0431\u0438\u043c\u0438" },
                { "ca", "Treu dels preferits" },
                { "cs", "Odebrat z obl\u00edben\u00fdch" },
                { "cy", "Tynnu o ffefrynnau" },
                { "da", "Fjern fra favoritter" },
                { "el", "\u0391\u03c6\u03b1\u03af\u03c1\u03b5\u03c3\u03b7 \u03b1\u03c0\u03cc \u03c4\u03b1 \u03b1\u03b3\u03b1\u03c0\u03b7\u03bc\u03ad\u03bd\u03b1" },
                { "es", "Quitar de favoritos" },
                { "et", "Eemalda lemmikutest" },
                { "eu", "Kendu gogokoetatik" },
                { "fi", "Poista suosikeista" },
                { "fo", "Strika \u00far yndlingum" },
                { "fr", "Retirer des favoris" },
                { "he", "\u05d4\u05e1\u05e8 \u05de\u05d4\u05de\u05d5\u05e2\u05d3\u05e4\u05d9\u05dd" },
                { "hr", "Ukloni iz favorita" },
                { "hu", "Elt\u00e1vol\u00edt\u00e1s a kedvencekb\u0151l" },
                { "id", "Hapus dari favorit" },
                { "is", "Fjarl\u00e6gja \u00far upp\u00e1haldi" },
                { "it", "Rimuovi dai preferiti" },
                { "ko", "\uc990\uaca8\ucc3e\uae30\uc5d0\uc11c \uc81c\uac70" },
                { "mk", "\u041e\u0442\u0441\u0442\u0440\u0430\u043d\u0438 \u043e\u0434 \u043e\u043c\u0438\u043b\u0435\u043d\u0438" },
                { "nl", "Verwijderen uit favorieten" },
                { "no", "Fjern fra favoritter" },
                { "pl", "Usu\u0144 z ulubionych" },
                { "pt", "Remover dos favoritos" },
                { "ro", "Elimin\u0103 din favorite" },
                { "ru", "\u0423\u0434\u0430\u043b\u0438\u0442\u044c \u0438\u0437 \u0438\u0437\u0431\u0440\u0430\u043d\u043d\u043e\u0433\u043e" },
                { "sk", "Odstr\u00e1ni\u0165 z ob\u013e\u00faben\u00fdch" },
                { "sl", "Odstrani iz priljubljenih" },
                { "sv", "Ta bort fr\u00e5n favoriter" },
                { "tr", "Favorilerden kald\u0131r" },
                { "uk", "\u0412\u0438\u0434\u0430\u043b\u0438\u0442\u0438 \u0437 \u043e\u0431\u0440\u0430\u043d\u043e\u0433\u043e" },
                { "zh", "\u4ece\u6536\u85cf\u5939\u79fb\u9664" }
                } },
            { "favorites", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Favoriten" },
                { "en", "Favorites" },
                { "bg", "\u041b\u044e\u0431\u0438\u043c\u0438" },
                { "ca", "Preferits" },
                { "cs", "Obl\u00edben\u00e9" },
                { "cy", "Ffefrynnau" },
                { "da", "Favoritter" },
                { "el", "\u0391\u03b3\u03b1\u03c0\u03b7\u03bc\u03ad\u03bd\u03b1" },
                { "es", "Favoritos" },
                { "et", "Lemmikud" },
                { "eu", "Gogokoak" },
                { "fi", "Suosikit" },
                { "fo", "Yndlingar" },
                { "fr", "Favoris" },
                { "he", "\u05de\u05d5\u05e2\u05d3\u05e4\u05d9\u05dd" },
                { "hr", "Favoriti" },
                { "hu", "Kedvencek" },
                { "id", "Favorit" },
                { "is", "Upp\u00e1hald" },
                { "it", "Preferiti" },
                { "ko", "\uc990\uaca8\ucc3e\uae30" },
                { "mk", "\u041e\u043c\u0438\u043b\u0435\u043d\u0438" },
                { "nl", "Favorieten" },
                { "no", "Favoritter" },
                { "pl", "Ulubione" },
                { "pt", "Favoritos" },
                { "ro", "Favorite" },
                { "ru", "\u0418\u0437\u0431\u0440\u0430\u043d\u043d\u043e\u0435" },
                { "sk", "Ob\u013e\u00faben\u00e9" },
                { "sl", "Priljubljene" },
                { "sv", "Favoriter" },
                { "tr", "Favoriler" },
                { "uk", "\u041e\u0431\u0440\u0430\u043d\u0435" },
                { "zh", "\u6536\u85cf\u5939" }
                } },
            { "rating", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Bewertung" },
                { "en", "Rating" },
                { "bg", "\u041e\u0446\u0435\u043d\u043a\u0430" },
                { "ca", "Valoraci\u00f3" },
                { "cs", "Hodnocen\u00ed" },
                { "cy", "Sg\u00f4r" },
                { "da", "Bed\u00f8mmelse" },
                { "el", "\u0392\u03b1\u03b8\u03bc\u03bf\u03bb\u03bf\u03b3\u03af\u03b1" },
                { "es", "Valoraci\u00f3n" },
                { "et", "Hinnang" },
                { "eu", "Balorazioa" },
                { "fi", "Arvio" },
                { "fo", "Met" },
                { "fr", "Note" },
                { "he", "\u05d3\u05d9\u05e8\u05d5\u05d2" },
                { "hr", "Ocjena" },
                { "hu", "\u00c9rt\u00e9kel\u00e9s" },
                { "id", "Penilaian" },
                { "is", "Einkunn" },
                { "it", "Valutazione" },
                { "ko", "\ud3c9\uc810" },
                { "mk", "\u041e\u0446\u0435\u043d\u043a\u0430" },
                { "nl", "Waardering" },
                { "no", "Vurdering" },
                { "pl", "Ocena" },
                { "pt", "Avalia\u00e7\u00e3o" },
                { "ro", "Evaluare" },
                { "ru", "\u041e\u0446\u0435\u043d\u043a\u0430" },
                { "sk", "Hodnotenie" },
                { "sl", "Ocena" },
                { "sv", "Betyg" },
                { "tr", "Puan" },
                { "uk", "\u041e\u0446\u0456\u043d\u043a\u0430" },
                { "zh", "\u8bc4\u5206" }
                } },
            { "noRating", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                { "de", "Ohne Bewertung" },
                { "en", "No rating" },
                { "bg", "\u0411\u0435\u0437 \u043e\u0446\u0435\u043d\u043a\u0430" },
                { "ca", "Sense valoraci\u00f3" },
                { "cs", "Bez hodnocen\u00ed" },
                { "cy", "Dim sg\u00f4r" },
                { "da", "Ingen bed\u00f8mmelse" },
                { "el", "\u03a7\u03c9\u03c1\u03af\u03c2 \u03b2\u03b1\u03b8\u03bc\u03bf\u03bb\u03bf\u03b3\u03af\u03b1" },
                { "es", "Sin valoraci\u00f3n" },
                { "et", "Hinnanguta" },
                { "eu", "Baloraziorik gabe" },
                { "fi", "Ei arviota" },
                { "fo", "Met ongar" },
                { "fr", "Sans note" },
                { "he", "\u05dc\u05dc\u05d0 \u05d3\u05d9\u05e8\u05d5\u05d2" },
                { "hr", "Bez ocjene" },
                { "hu", "Nincs \u00e9rt\u00e9kel\u00e9s" },
                { "id", "Tanpa penilaian" },
                { "is", "Engin einkunn" },
                { "it", "Nessuna valutazione" },
                { "ko", "\ud3c9\uc810 \uc5c6\uc74c" },
                { "mk", "\u0411\u0435\u0437 \u043e\u0446\u0435\u043d\u043a\u0430" },
                { "nl", "Geen waardering" },
                { "no", "Ingen vurdering" },
                { "pl", "Bez oceny" },
                { "pt", "Sem avalia\u00e7\u00e3o" },
                { "ro", "F\u0103r\u0103 evaluare" },
                { "ru", "\u0411\u0435\u0437 \u043e\u0446\u0435\u043d\u043a\u0438" },
                { "sk", "Bez hodnotenia" },
                { "sl", "Brez ocene" },
                { "sv", "Inget betyg" },
                { "tr", "Puan yok" },
                { "uk", "\u0411\u0435\u0437 \u043e\u0446\u0456\u043d\u043a\u0438" },
                { "zh", "\u65e0\u8bc4\u5206" }
                } },
            };

        internal static string TranslateUi(string key, string culture)
        {
            Dictionary<string, string> labels;
            if (!UiTexts.TryGetValue(key, out labels))
            {
                return key;
            }
            return TranslateLabel(labels, culture);
        }

        private static string TranslateUi(string key)
        {
            return TranslateUi(key, CurrentLanguageCode());
        }

        private static string TranslateLocationMenu()
        {
            return TranslateUi("place") + "...";
        }
        private static string TranslateView()
        {
            return TranslateLabel(ViewLabels, CurrentLanguageCode());
        }

        private static string TranslateRefresh()
        {
            return TranslateLabel(RefreshLabels, CurrentLanguageCode());
        }

        private static readonly Dictionary<string, string> ViewLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "bg", "\u0418\u0437\u0433\u043b\u0435\u0434..." },
                { "ca", "Vista..." },
                { "cs", "Zobrazen\u00ed..." },
                { "cy", "Golwg..." },
                { "da", "Visning..." },
                { "de", "Ansicht..." },
                { "el", "\u03a0\u03c1\u03bf\u03b2\u03bf\u03bb\u03ae..." },
                { "en", "View..." },
                { "es", "Vista..." },
                { "et", "Vaade..." },
                { "eu", "Ikuspegia..." },
                { "fi", "N\u00e4kym\u00e4..." },
                { "fo", "S\u00fdn..." },
                { "fr", "Affichage..." },
                { "he", "\u05ea\u05e6\u05d5\u05d2\u05d4..." },
                { "hr", "Prikaz..." },
                { "hu", "N\u00e9zet..." },
                { "id", "Tampilan..." },
                { "is", "Sko\u00f0un..." },
                { "it", "Vista..." },
                { "ko", "\ubcf4\uae30..." },
                { "mk", "\u041f\u0440\u0438\u043a\u0430\u0437..." },
                { "nl", "Weergave..." },
                { "no", "Visning..." },
                { "pl", "Widok..." },
                { "pt", "Vista..." },
                { "ro", "Vizualizare..." },
                { "ru", "\u041f\u0440\u043e\u0441\u043c\u043e\u0442\u0440..." },
                { "sk", "Zobrazenie..." },
                { "sl", "Prikaz..." },
                { "sv", "Visning..." },
                { "tr", "G\u00f6r\u00fcn\u00fcm..." },
                { "uk", "\u041f\u0435\u0440\u0435\u0433\u043b\u044f\u0434..." },
                { "zh", "\u89c6\u56fe..." }
            };

        private static readonly Dictionary<string, string> RefreshLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "bg", "\u041e\u043f\u0440\u0435\u0441\u043d\u0438" },
                { "ca", "Actualitza" },
                { "cs", "Obnovit" },
                { "cy", "Adnewyddu" },
                { "da", "Opdat\u00e9r" },
                { "de", "Aktualisieren" },
                { "el", "\u0391\u03bd\u03b1\u03bd\u03ad\u03c9\u03c3\u03b7" },
                { "en", "Refresh" },
                { "es", "Actualizar" },
                { "et", "V\u00e4rskenda" },
                { "eu", "Berirakurri" },
                { "fi", "P\u00e4ivit\u00e4" },
                { "fo", "Dagf\u00f8ra" },
                { "fr", "Actualiser" },
                { "he", "\u05e8\u05e2\u05e0\u05d5\u05df" },
                { "hr", "Osvje\u017ei" },
                { "hu", "Friss\u00edt\u00e9s" },
                { "id", "Segarkan" },
                { "is", "Gl\u00e6\u00f0a" },
                { "it", "Aggiorna" },
                { "ko", "\uc0c8\ub85c \uace0\uce68" },
                { "mk", "\u041e\u0441\u0432\u0435\u0436\u0438" },
                { "nl", "Verversen" },
                { "no", "Oppfrisk" },
                { "pl", "Od\u015bwie\u017c" },
                { "pt", "Atualizar" },
                { "ro", "Actualizare" },
                { "ru", "\u041e\u0431\u043d\u043e\u0432\u0438\u0442\u044c" },
                { "sk", "Obnovi\u0165" },
                { "sl", "Osve\u017ei" },
                { "sv", "Uppdatera" },
                { "tr", "Yenile" },
                { "uk", "\u041e\u043d\u043e\u0432\u0438\u0442\u0438" },
                { "zh", "\u5237\u65b0" }
            };

        private void UpdateFavoriteState(WebcamInfo webcam)
        {
            if (webcam == null)
            {
                Set("FavoriteSelected", "false");
                Set("FavoriteCount", "0");
                Set("TranslationFavorite", TranslateUi("addFavorite"));
                return;
            }
            WebcamCatalog favorites = WorldPlacesFavoritesStore.Load();
            bool active = WorldPlacesFavoritesStore.Contains(favorites, webcam);
            Set("FavoriteSelected", active ? "true" : "false");
            Set("FavoriteCount", favorites.Webcams.Count.ToString(CultureInfo.InvariantCulture));
            Set("TranslationFavorite", TranslateUi(active ? "removeFavorite" : "addFavorite"));
        }

        private void ToggleFavorite()
        {
            if (webcams == null || selectedIndex < 0 || selectedIndex >= webcams.Count)
            {
                return;
            }
            WebcamInfo webcam = webcams[selectedIndex];
            WebcamCatalog favorites = WorldPlacesFavoritesStore.Load();
            bool wasFavorite = WorldPlacesFavoritesStore.Contains(favorites, webcam);
            if (wasFavorite)
            {
                WorldPlacesFavoritesStore.Remove(favorites, webcam);
            }
            else
            {
                WorldPlacesFavoritesStore.Add(favorites, webcam);
            }
            if (!WorldPlacesFavoritesStore.Save(favorites))
            {
                Log.Info("WorldPlaces: could not save favorites.json");
                Set("Status", T("Favoriten konnten nicht gespeichert werden.", "Could not save favorites."));
                UpdateFavoriteState(webcam);
                return;
            }
            Log.Info("WorldPlaces: favorite " + (wasFavorite ? "removed: " : "added: ") + webcam.Title);
            UpdateFavoriteState(webcam);
            if (settings.IsCatalogSource && WorldPlacesFavoritesStore.IsFavoritesId(settings.Catalog))
            {
                LoadWebcams(true);
            }
            else
            {
                SetStatusText(settings.ActiveListName(german));
            }
        }

        // Rating dialog (button 11 or F9): a modal dialog window on the
        // MediaPortal dialog layer (window 79811) derived from the MediaPortal
        // rating dialog. It loads the stock dialogRating.xml of the active
        // skin, so no skin needs a WorldPlaces rating layout. The dialog layer
        // renders after the main window, so facade labels cannot draw over the
        // dialog panel. Rating 0 removes the personal rating, the catalog value
        // applies again. The stored value lives per image key in
        // MediaPortal.xml, same key as the view counters.
        private List<WebcamInfo> FilteredWebcams(List<WebcamInfo> source)

        {

            List<WebcamInfo> visible = new List<WebcamInfo>();

            if (source == null)

            {

                return visible;

            }

            foreach (WebcamInfo webcam in source)

            {

                if (MatchesFilter(webcam))

                {

                    visible.Add(webcam);

                }

            }

            return visible;

        }



        private bool MatchesFilter(WebcamInfo webcam)

        {

            if (webcam == null)

            {

                return false;

            }

            if (string.IsNullOrEmpty(filterField))

            {

                return true;

            }

            if (filterField == "rating")

            {

                return settings.GetRating(webcam) >= filterRating;

            }

            string value;

            switch (filterField)

            {

                case "title": value = webcam.Title; break;

                case "place": value = webcam.Place; break;

                case "country": value = webcam.Country; break;

                default: return true;

            }

            if (string.IsNullOrEmpty(value))

            {

                return false;

            }

            if (string.IsNullOrEmpty(filterText))

            {

                return true;

            }

            return value.IndexOf(filterText, StringComparison.OrdinalIgnoreCase) >= 0;

        }



        private static string FilterFieldLabel(string field)

        {

            if (field == "title") return TranslateSearch("title");

            if (field == "place") return TranslateSearch("place");

            if (field == "country") return TranslateSearch("country");

            if (field == "rating") return TranslateSearch("rating");

            return string.Empty;

        }



        private string FilterValueLabel()

        {

            if (filterField == "rating")

            {

                return TranslateSearch("atLeast") + " " + filterRating.ToString(CultureInfo.InvariantCulture);

            }

            return filterText;

        }



        private string BuildFilterStatus()

        {

            if (string.IsNullOrEmpty(filterField))

            {

                return string.Empty;

            }

            int visible = webcams != null ? webcams.Count : 0;

            int total = allWebcams != null ? allWebcams.Count : 0;

            return T("Filter: ", "Filter: ") + FilterFieldLabel(filterField) + " = " + FilterValueLabel() + " - " +

                   visible.ToString(CultureInfo.InvariantCulture) + T(" von ", " of ") + total.ToString(CultureInfo.InvariantCulture) +

                   T(" Webcams", " webcams");

        }



        private void SetFilterProperties()

        {

            bool active = !string.IsNullOrEmpty(filterField);

            Set("FilterActive", active ? "true" : "false");

            Set("FilterField", active ? FilterFieldLabel(filterField) : string.Empty);

            Set("FilterText", active

                ? (filterField == "rating" ? filterRating.ToString(CultureInfo.InvariantCulture) : filterText)

                : string.Empty);

            Set("FilterStatus", BuildFilterStatus());
            Set("ListEmpty", (active && webcams != null && webcams.Count == 0) ? "true" : "false");

        }



        private void SetStatusText(string listName)

        {

            if (!string.IsNullOrEmpty(filterField))

            {

                Set("Status", BuildFilterStatus());

                return;

            }

            int count = webcams != null ? webcams.Count : 0;

            Set("Status", listName + ", " + count + T(" Webcams", " webcams"));

        }



        private void ClearFilter()

        {

            filterField = string.Empty;

            filterText = string.Empty;

            filterRating = 0;

            ApplyFilterChange();

        }



        // Rebuilds the visible list after the filter changed: facade, counters,

        // the selected webcam and its image follow at once.

        private void ApplyFilterChange()

        {

            if (allWebcams == null)

            {

                return;

            }

            webcams = FilteredWebcams(allWebcams);

            FillList();

            string listName = settings.ActiveListName(german);

            Set("Count", webcams.Count.ToString(CultureInfo.InvariantCulture));

            Set("ListCount", allWebcams.Count.ToString(CultureInfo.InvariantCulture));

            Set("ItemCount", webcams.Count.ToString(CultureInfo.InvariantCulture));

            SetFilterProperties();

            SetStatusText(listName);

            Log.Info("WorldPlaces: search " + (string.IsNullOrEmpty(filterField) ? "cleared" : filterField + "=" + FilterValueLabel()) +

                " -> " + webcams.Count + " of " + allWebcams.Count + " webcam(s)");

            if (webcams.Count > 0)

            {

                // Discard any in-flight media batch for the previous filter.

                int generation = ++loadGeneration;

                selectedIndex = 0;

                SelectIndex(0);

                DisplayWebcam(0);

                GUIControl.FocusControl(GetID, 50);

                StartMediaLoad(generation, false);

            }

            else

            {

                ClearProperties();

                Set("Count", "0");

                Set("ItemCount", "0");

                Set("ListCount", allWebcams.Count.ToString(CultureInfo.InvariantCulture));

                SetFilterProperties();

                Set("ReportText", string.IsNullOrEmpty(filterField)

                    ? T("Keine Webcams konfiguriert. Einstellungen in der MediaPortal-Konfiguration.", "No webcams configured. Settings are in MediaPortal Configuration.")

                    : T("Keine Webcam passt zum Filter.", "No webcam matches the filter."));

                FocusLater(RestoreButtonId);

            }

        }



        // Dialog "Suchparameter": Titel, Ort, Land, Rating, Kein Filter.

        private void ShowSearchDialog()

        {

            GUIDialogSelect dialog = (GUIDialogSelect)GUIWindowManager.GetWindow(

                (int)GUIWindow.Window.WINDOW_DIALOG_SELECT);

            if (dialog == null)

            {

                return;

            }

            dialog.Reset();

            dialog.SetHeading(TranslateSearch("parameters"));

            dialog.Add(TranslateSearch("title"));

            dialog.Add(TranslateSearch("place"));

            dialog.Add(TranslateSearch("country"));

            dialog.Add(TranslateSearch("rating"));

            dialog.Add(TranslateSearch("noFilter"));

            ShowSelectDialog(dialog, GetID);

            int selected = dialog.SelectedLabel;

            if (selected < 0)

            {

                return;

            }

            switch (selected)

            {

                case 0:

                    ShowSearchTextDialog("title");

                    return;

                case 1:

                    ShowSearchTextDialog("place");

                    return;

                case 2:

                    ShowSearchTextDialog("country");

                    return;

                case 3:

                    ShowRatingFilterDialog();

                    return;

                case 4:

                    ClearFilter();

                    return;

            }

        }



        private void ShowSearchTextDialog(string field)

        {

            IStandardKeyboard keyboard = GUIWindowManager.GetWindow(

                (int)GUIWindow.Window.WINDOW_VIRTUAL_KEYBOARD) as IStandardKeyboard;

            if (keyboard == null)

            {

                Log.Info("WorldPlaces: virtual keyboard not available");

                return;

            }

            string value = filterField == field ? filterText : string.Empty;

            try

            {

                keyboard.IsSearchKeyboard = true;

                keyboard.Reset();

                keyboard.Text = value;

                keyboard.DoModal(GetID);

                if (!keyboard.IsConfirmed)

                {

                    return;

                }

                value = (keyboard.Text ?? string.Empty).Trim();

            }

            catch (Exception ex)

            {

                Log.Info("WorldPlaces: virtual keyboard failed: " + ex.GetType().Name);

                return;

            }

            if (value.Length == 0)

            {

                ClearFilter();

                return;

            }

            filterField = field;

            filterText = value;

            filterRating = 0;

            ApplyFilterChange();

        }



        // Rating as search parameter: at least N stars.

        private void ShowRatingFilterDialog()

        {

            GUIDialogSelect dialog = (GUIDialogSelect)GUIWindowManager.GetWindow(

                (int)GUIWindow.Window.WINDOW_DIALOG_SELECT);

            if (dialog == null)

            {

                return;

            }

            dialog.Reset();

            dialog.SetHeading(TranslateSearch("rating"));

            for (int value = 5; value >= 1; value--)

            {

                dialog.Add(TranslateSearch("atLeast") + " " + value.ToString(CultureInfo.InvariantCulture));

            }

            dialog.Add(TranslateSearch("noFilter"));

            ShowSelectDialog(dialog, GetID);

            int selected = dialog.SelectedLabel;

            if (selected < 0)

            {

                return;

            }

            if (selected == 5)

            {

                ClearFilter();

                return;

            }

            filterField = "rating";

            filterText = string.Empty;

            filterRating = 5 - selected;

            ApplyFilterChange();

        }

        private void ShowRatingDialog()
        {
            if (ratingDialogOpen || settings == null || !settings.EnableRating)
            {
                return;
            }
            if (webcams == null || webcams.Count == 0 || selectedIndex < 0 || selectedIndex >= webcams.Count)
            {
                return;
            }
            WebcamInfo webcam = webcams[selectedIndex];
            WorldPlacesRatingDialog dialog = GUIWindowManager.GetWindow(WorldPlacesRatingDialog.RatingWindowId)
                as WorldPlacesRatingDialog;
            if (dialog == null || !dialog.CanShow())
            {
                ShowRatingDialogLegacy(webcam);
                return;
            }
            int effective = settings.GetRating(webcam);
            ratingDialogOpen = true;
            ratingReturnFocus = GetFocusControlId();
            Log.Info("WorldPlaces: rating dialog opened for " + webcam.Title + ", value=" + effective);
            dialog.Prepare(TranslateUi("rating"), webcam.Title, effective);
            dialog.DoModal(GetID);
            CloseRatingDialog();
            if (!dialog.Accepted)
            {
                Log.Info("WorldPlaces: rating dialog cancelled for " + webcam.Title);
                return;
            }
            int selected = dialog.Rating;
            if (selected == effective && !settings.HasStoredRating(webcam))
            {
                Log.Info("WorldPlaces: rating unchanged for " + webcam.Title);
                return;
            }
            ApplyRating(webcam, selected > 0 ? selected : -1);
        }

        private void CloseRatingDialog()
        {
            if (!ratingDialogOpen)
            {
                return;
            }
            ratingDialogOpen = false;
            DisposeFocusTimer();
            int returnFocus = ratingReturnFocus > 0 ? ratingReturnFocus : 50;
            ratingReturnFocus = 0;
            GUIControl.FocusControl(GetID, returnFocus);
        }

        private void ApplyRating(WebcamInfo webcam, int value)
        {
            if (webcam == null)
            {
                return;
            }
            if (value < 0)
            {
                settings.ClearRating(webcam);
            }
            else
            {
                settings.SetRating(webcam, value);
            }
            settings.Save();
            Log.Info("WorldPlaces: rating " + (value < 0 ? "cleared" : value.ToString(CultureInfo.InvariantCulture)) +
                " for " + webcam.Title);
            DisplayWebcam(selectedIndex);
        }

        // Fallback for skins without a usable stock dialogRating.xml (missing
        // file, controls or star textures): the plain MediaPortal selection
        // dialog, ordered 0 / 5 to 5 / 5 and no rating.
        private void ShowRatingDialogLegacy(WebcamInfo webcam)
        {
            GUIDialogSelect dialog = (GUIDialogSelect)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_SELECT);
            if (dialog == null)
            {
                return;
            }
            dialog.Reset();
            dialog.SetHeading(TranslateUi("rating") + ": " + webcam.Title);
            for (int value = 0; value <= 5; value++)
            {
                dialog.Add(value.ToString(CultureInfo.InvariantCulture) + " / 5");
            }
            dialog.Add(TranslateUi("noRating"));
            ShowSelectDialog(dialog, GetID);
            int selected = dialog.SelectedLabel;
            if (selected < 0)
            {
                return;
            }
            int rating = selected <= 5 ? selected : -1;
            if (rating < 0)
            {
                settings.ClearRating(webcam);
            }
            else
            {
                settings.SetRating(webcam, rating);
            }
            settings.Save();
            Log.Info("WorldPlaces: rating " + (rating < 0 ? "cleared" : rating.ToString(CultureInfo.InvariantCulture)) +
                " for " + webcam.Title);
            DisplayWebcam(selectedIndex);
        }

        private void FocusLater(int controlId)
        {
            DisposeFocusTimer();
            focusTimer = new System.Windows.Forms.Timer();
            focusTimer.Interval = 150;
            focusTimer.Tick += delegate
            {
                DisposeFocusTimer();
                if (destroyed)
                {
                    return;
                }
                GUIControl.FocusControl(GetID, controlId);
            };
            focusTimer.Start();
        }

        private void DisposeFocusTimer()
        {
            if (focusTimer != null)
            {
                focusTimer.Stop();
                focusTimer.Dispose();
                focusTimer = null;
            }
        }

        private void SetTranslations()
        {
            Set("TranslationDate", T("Datum", "Date"));
            Set("TranslationTime", T("Zeit", "Time"));
            Set("TranslationLocation", T("Ort", "Location"));
            Set("TranslationLocationMenu", TranslateLocationMenu());
            Set("TranslationView", TranslateView());
            Set("TranslationRefresh", TranslateRefresh());
            Set("TranslationLatitude", T("Breite", "Latitude"));
            Set("TranslationLongitude", T("Länge", "Longitude"));
            Set("TranslationRating", TranslateSearch("rating"));
            Set("RatingEnabled", settings != null && settings.EnableRating ? "true" : "false");
            Set("CatalogOnRight", settings != null && settings.EnableRating ? "11" : "14");
            Set("FavoriteOnLeft", settings != null && settings.EnableRating ? "11" : "13");
            Set("TranslationViews", T("Aufrufe", "Views"));
            Set("TranslationFavorite", TranslateUi("addFavorite"));
            Set("TranslationFavorites", TranslateUi("favorites"));
            Set("TranslationSearch", TranslateSearch("searchBy"));
            Set("TranslationSearchParameters", TranslateSearch("parameters"));
            Set("TranslationSearchTitle", TranslateSearch("title"));
            Set("TranslationSearchPlace", TranslateSearch("place"));
            Set("TranslationSearchCountry", TranslateSearch("country"));
            Set("TranslationNoFilter", TranslateSearch("noFilter"));
            Set("TranslationRestoreList", TranslateSearch("restoreList"));
            Set("TranslationCatalog", TranslateUi("catalog"));
            SetFilterProperties();
            string translationMap = T("Karte", "Map");
            Set("TranslationMap", translationMap);
            GUIPropertyManager.SetProperty("WorldPlacesTranslationMap", translationMap);
            string translationZoomMap = TranslateZoomMap();
            Set("TranslationZoomMap", translationZoomMap);
            Set("TranslationZoomFactor", TranslateZoomFactor());
            // Legacy name, kept for skins that have not been updated yet.
            Set("TranslationZoom", translationZoomMap);
            Set("FooterText", T("INFO: Overlay   REC: Aktualisieren   ANSICHT: Ansicht   ZOOM: Zoom   BACK: zurück",
                "INFO: overlay   REC: refresh   VIEW: view   ZOOM: zoom   BACK: exit"));
        }

        private static readonly Dictionary<string, string> ZoomMapLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "bg", "\u0417\u0443\u0443\u043c \u043d\u0430 \u043a\u0430\u0440\u0442\u0430\u0442\u0430" },
                { "ca", "Zoom del mapa" },
                { "cs", "P\u0159ibl\u00ed\u017een\u00ed mapy" },
                { "cy", "Chwyddo'r map" },
                { "da", "Zoom p\u00e5 kort" },
                { "de", "Kartenzoom" },
                { "el", "\u0396\u03bf\u03c5\u03bc \u03c7\u03ac\u03c1\u03c4\u03b7" },
                { "en", "Map zoom" },
                { "es", "Zoom del mapa" },
                { "et", "Kaardi suurendus" },
                { "eu", "Maparen zooma" },
                { "fi", "Kartan zoomaus" },
                { "fo", "Kortzoom" },
                { "fr", "Zoom de la carte" },
                { "he", "\u05d6\u05d5\u05dd \u05d1\u05de\u05e4\u05d4" },
                { "hr", "Pove\u0107anje karte" },
                { "hu", "T\u00e9rk\u00e9p nagy\u00edt\u00e1sa" },
                { "id", "Zoom peta" },
                { "is", "Kortazoom" },
                { "it", "Zoom mappa" },
                { "ko", "\uc9c0\ub3c4 \uc90c" },
                { "mk", "\u0417\u0443\u043c\u0438\u0440\u0430\u045a\u0435 \u043d\u0430 \u043a\u0430\u0440\u0442\u0430\u0442\u0430" },
                { "nl", "Kaartzoom" },
                { "no", "Kartzoom" },
                { "pl", "Powi\u0119kszenie mapy" },
                { "pt", "Zoom do mapa" },
                { "ro", "Zoom hart\u0103" },
                { "ru", "\u041c\u0430\u0441\u0448\u0442\u0430\u0431 \u043a\u0430\u0440\u0442\u044b" },
                { "sk", "Pribl\u00ed\u017eenie mapy" },
                { "sl", "Pove\u010dava zemljevida" },
                { "sv", "Kartzoom" },
                { "tr", "Harita yak\u0131nla\u015ft\u0131rma" },
                { "uk", "\u041c\u0430\u0441\u0448\u0442\u0430\u0431 \u043a\u0430\u0440\u0442\u0438" },
                { "zh", "\u5730\u56fe\u7f29\u653e" }
            };

        private static string TranslateZoomMap()
        {
            return TranslateZoomMap(CurrentLanguageCode());
        }

        internal static string TranslateZoomMap(string culture)
        {
            return TranslateLabel(ZoomMapLabels, culture);
        }

        private static string TranslateZoomFactor()
        {
            return TranslateZoomFactor(CurrentLanguageCode());
        }

        internal static string TranslateZoomFactor(string culture)
        {
            return TranslateLabel(ZoomFactorLabels, culture);
        }

        // Current zoom level as a readable label, e.g. "Zoom-Faktor 12x".
        internal static string FormatZoomFactor(string culture, int zoom)
        {
            return TranslateZoomFactor(culture) + " " +
                zoom.ToString(CultureInfo.InvariantCulture) + "x";
        }

        // Labels for the zoom factor (#WorldPlaces.ZoomFactor /
        // #WorldPlaces.TranslationZoomFactor), one per MediaPortal language.
        private static readonly Dictionary<string, string> ZoomFactorLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "bg", "\u0424\u0430\u043a\u0442\u043e\u0440 \u043d\u0430 \u0443\u0432\u0435\u043b\u0438\u0447\u0435\u043d\u0438\u0435" },
                { "ca", "Factor de zoom" },
                { "cs", "Faktor p\u0159ibl\u00ed\u017een\u00ed" },
                { "cy", "Ffactor chwyddo" },
                { "da", "Zoomfaktor" },
                { "de", "Zoom-Faktor" },
                { "el", "\u03a3\u03c5\u03bd\u03c4\u03b5\u03bb\u03b5\u03c3\u03c4\u03ae\u03c2 \u03b6\u03bf\u03c5\u03bc" },
                { "en", "Zoom factor" },
                { "es", "Factor de zoom" },
                { "et", "Suurendustegur" },
                { "eu", "Zoom faktorea" },
                { "fi", "Zoomaustekij\u00e4" },
                { "fo", "Zoomfaktor" },
                { "fr", "Facteur de zoom" },
                { "he", "\u05d2\u05d5\u05e8\u05dd \u05d6\u05d5\u05dd" },
                { "hr", "Faktor pove\u0107anja" },
                { "hu", "Nagy\u00edt\u00e1si t\u00e9nyez\u0151" },
                { "id", "Faktor zoom" },
                { "is", "A\u00f0dr\u00e1ttarstu\u00f0ull" },
                { "it", "Fattore di zoom" },
                { "ko", "\uc90c \ubc30\uc728" },
                { "mk", "\u0424\u0430\u043a\u0442\u043e\u0440 \u043d\u0430 \u0437\u0443\u043c\u0438\u0440\u0430\u045a\u0435" },
                { "nl", "Zoomfactor" },
                { "no", "Zoomfaktor" },
                { "pl", "Wsp\u00f3\u0142czynnik powi\u0119kszenia" },
                { "pt", "Fator de zoom" },
                { "ro", "Factor de zoom" },
                { "ru", "\u041a\u043e\u044d\u0444\u0444\u0438\u0446\u0438\u0435\u043d\u0442 \u043c\u0430\u0441\u0448\u0442\u0430\u0431\u0438\u0440\u043e\u0432\u0430\u043d\u0438\u044f" },
                { "sk", "Faktor pribl\u00ed\u017eenia" },
                { "sl", "Faktor pove\u010dave" },
                { "sv", "Zoomfaktor" },
                { "tr", "Yak\u0131nla\u015ft\u0131rma fakt\u00f6r\u00fc" },
                { "uk", "\u041a\u043e\u0435\u0444\u0456\u0446\u0456\u0454\u043d\u0442 \u043c\u0430\u0441\u0448\u0442\u0430\u0431\u0443\u0432\u0430\u043d\u043d\u044f" },
                { "zh", "\u7f29\u653e\u7cfb\u6570" }
            };

        private static string TranslateMapStatus(bool showMap)
        {
            return TranslateLabel(showMap ? MapOnLabels : MapOffLabels, CurrentLanguageCode());
        }

        internal static string TranslateMapStatus(bool showMap, string culture)
        {
            return TranslateLabel(showMap ? MapOnLabels : MapOffLabels, culture);
        }

        private static string TranslateLabel(Dictionary<string, string> labels, string culture)
        {
            if (string.IsNullOrEmpty(culture))
            {
                return labels["en"];
            }
            string key = culture.Replace('_', '-').Trim();
            string primary = key;
            int dash = key.IndexOf('-');
            if (dash > 0)
            {
                primary = key.Substring(0, dash);
            }
            string value;
            if (labels.TryGetValue(key, out value))
            {
                return value;
            }
            if (labels.TryGetValue(primary, out value))
            {
                return value;
            }
            return labels["en"];
        }

        // Labels for the map on/off button (skin control 3), one pair per
        // MediaPortal language, so #WorldPlaces.MapStatus shows whether the
        // map is currently shown.
        private static readonly Dictionary<string, string> MapOnLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "bg", "\u041a\u0430\u0440\u0442\u0430 \u0432\u043a\u043b\u044e\u0447\u0435\u043d\u0430" },
                { "ca", "Mapa activat" },
                { "cs", "Mapa zapnuta" },
                { "cy", "Map ymlaen" },
                { "da", "Kort til" },
                { "de", "Karte ein" },
                { "el", "\u03a7\u03ac\u03c1\u03c4\u03b7\u03c2 \u03b5\u03bd\u03b5\u03c1\u03b3\u03cc\u03c2" },
                { "en", "Map on" },
                { "es", "Mapa activado" },
                { "et", "Kaart sees" },
                { "eu", "Mapa aktibatuta" },
                { "fi", "Kartta p\u00e4\u00e4ll\u00e4" },
                { "fo", "Kort \u00e1" },
                { "fr", "Carte activ\u00e9e" },
                { "he", "\u05de\u05e4\u05d4 \u05e4\u05e2\u05d9\u05dc\u05d4" },
                { "hr", "Karta uklju\u010dena" },
                { "hu", "T\u00e9rk\u00e9p be" },
                { "id", "Peta aktif" },
                { "is", "Kort \u00e1" },
                { "it", "Mappa attiva" },
                { "ko", "\uc9c0\ub3c4 \ucf1c\uc9d0" },
                { "mk", "\u041a\u0430\u0440\u0442\u0430 \u0432\u043a\u043b\u0443\u0447\u0435\u043d\u043e" },
                { "nl", "Kaart aan" },
                { "no", "Kart p\u00e5" },
                { "pl", "Mapa w\u0142\u0105czona" },
                { "pt", "Mapa ativado" },
                { "ro", "Hart\u0103 activat\u0103" },
                { "ru", "\u041a\u0430\u0440\u0442\u0430 \u0432\u043a\u043b\u044e\u0447\u0435\u043d\u0430" },
                { "sk", "Mapa zapnut\u00e1" },
                { "sl", "Zemljevid vklopljen" },
                { "sv", "Karta p\u00e5" },
                { "tr", "Harita a\u00e7\u0131k" },
                { "uk", "\u041a\u0430\u0440\u0442\u0430 \u0443\u0432\u0456\u043c\u043a\u043d\u0435\u043d\u0430" },
                { "zh", "\u5730\u56fe\u5f00" }
            };

        private static readonly Dictionary<string, string> MapOffLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "bg", "\u041a\u0430\u0440\u0442\u0430 \u0438\u0437\u043a\u043b\u044e\u0447\u0435\u043d\u0430" },
                { "ca", "Mapa desactivat" },
                { "cs", "Mapa vypnuta" },
                { "cy", "Map i ffwrdd" },
                { "da", "Kort fra" },
                { "de", "Karte aus" },
                { "el", "\u03a7\u03ac\u03c1\u03c4\u03b7\u03c2 \u03b1\u03bd\u03b5\u03bd\u03b5\u03c1\u03b3\u03cc\u03c2" },
                { "en", "Map off" },
                { "es", "Mapa desactivado" },
                { "et", "Kaart v\u00e4ljas" },
                { "eu", "Mapa desaktibatuta" },
                { "fi", "Kartta pois" },
                { "fo", "Kort av" },
                { "fr", "Carte d\u00e9sactiv\u00e9e" },
                { "he", "\u05de\u05e4\u05d4 \u05db\u05d1\u05d5\u05d9\u05d4" },
                { "hr", "Karta isklju\u010dena" },
                { "hu", "T\u00e9rk\u00e9p ki" },
                { "id", "Peta nonaktif" },
                { "is", "Kort af" },
                { "it", "Mappa disattivata" },
                { "ko", "\uc9c0\ub3c4 \uae30\uc9d0" },
                { "mk", "\u041a\u0430\u0440\u0442\u0430 \u0438\u0441\u043a\u043b\u0443\u0447\u0435\u043d\u043e" },
                { "nl", "Kaart uit" },
                { "no", "Kart av" },
                { "pl", "Mapa wy\u0142\u0105czona" },
                { "pt", "Mapa desativado" },
                { "ro", "Hart\u0103 dezactivat\u0103" },
                { "ru", "\u041a\u0430\u0440\u0442\u0430 \u043e\u0442\u043a\u043b\u044e\u0447\u0435\u043d\u0430" },
                { "sk", "Mapa vypnut\u00e1" },
                { "sl", "Zemljevid izklopljen" },
                { "sv", "Karta av" },
                { "tr", "Harita kapal\u0131" },
                { "uk", "\u041a\u0430\u0440\u0442\u0430 \u0432\u0438\u043c\u043a\u043d\u0435\u043d\u0430" },
                { "zh", "\u5730\u56fe\u5173" }
            };

        private static string CurrentLanguageCode()
        {
            try
            {
                string language = GUILocalizeStrings.CurrentLanguage();
                string culture = GUILocalizeStrings.GetCultureName(language);
                if (!string.IsNullOrEmpty(culture))
                {
                    return culture;
                }
                if (!string.IsNullOrEmpty(language))
                {
                    return language;
                }
            }
            catch
            {
            }
            return CultureInfo.CurrentUICulture.Name;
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
                OpenOverlay();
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
                // F9 (keymap id 106) and the remote's action menu open the rating
                // dialog; the settings live in MediaPortal Configuration only.
                ShowRatingDialog();
                return;
            }
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOUSE_CLICK &&
                IsMapClick(action))
            {
                OpenMapOverlay();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOUSE_CLICK &&
                IsCoverFlowFacadeClick(action))
            {
                // GUICoverFlow.OnAction only forwards clicks on its scrollbar, so
                // MediaPortal never sends GUI_MSG_CLICKED for a card and
                // OnClicked(50) stays silent in that layout. Take the click here,
                // after the base class moved the focus, and run the same double
                // click detector the other layouts use.
                base.OnAction(action);
                HandleFacadeClick();
                return;
            }

            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_LEFT ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOVE_RIGHT)
            {
                // Left/right stay free for skin navigation so the user can leave the
                // facade and reach the buttons (see <onleft>2</onleft> in the skins).
                base.OnAction(action);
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
                    ShowViewDialog();
                    return;
                case ZoomButtonId:
                    ZoomMap();
                    return;
                case MapControlId:
                    OpenMapOverlay();
                    return;
                case 50:
                    HandleFacadeClick();
                    return;
                case 9:
                    LoadWebcams(true);
                    return;
                case SearchButtonId:
                    // Skins from 2.1.42..2.1.45 have no button 14 and map
                    // favorites to button 10; keep those skins working.
                    if (GetControl(FavoriteButtonId) == null)
                    {
                        ToggleFavorite();
                    }
                    else
                    {
                        ShowSearchDialog();
                    }
                    return;
                case RatingButtonId:
                    ShowRatingDialog();
                    return;
                case RestoreButtonId:
                    ClearFilter();
                    return;
                case FavoriteButtonId:
                    ToggleFavorite();
                    return;
                case CatalogButtonId:
                    ShowListDialog();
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
                // MediaPortal Configuration can be used while MediaPortal runs
                // with "Always on top"; its render loop would take the focus
                // away from the dialog on every frame.
                using (WorldPlacesModalFocus.Suspend())
                {
                    form.ShowDialog();
                }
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
        internal const int OverlayId = 79810;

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

        public override string GetModuleName()
        {
            return "World Places";
        }

        protected override void OnPageLoad()
        {
            base.OnPageLoad();
            Publish();
        }

        // Mirrors the webcam image or, after a click on the map, the enlarged
        // map into the #WorldPlaces.Overlay* properties of the skin.
        private void Publish()
        {
            WorldPlacesWindow window = WorldPlacesWindow.Current;
            if (window != null)
            {
                window.UpdateOverlayProperties();
            }
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            WorldPlacesWindow window = WorldPlacesWindow.Current;
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU ||
                action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_INFO)
            {
                // In the enlarged map view BACK/INFO returns to the overlay's
                // webcam image (with the small map) first; only the next BACK
                // leaves the overlay.
                if (window != null && window.HideOverlayMap())
                {
                    Publish();
                    return;
                }
                GUIWindowManager.ShowPreviousWindow();
                return;
            }
            if (window == null)
            {
                if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOUSE_CLICK)
                {
                    MediaPortal.GUI.Library.Log.Info("WorldPlaces: overlay click without an active main window");
                }
                base.OnAction(action);
                return;
            }
            if (WorldPlacesWindow.OverlayShowsMap)
            {
                if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SELECT_ITEM ||
                    action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOUSE_CLICK ||
                    action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOUSE_DOUBLECLICK)
                {
                    window.ZoomMap();
                    Publish();
                    return;
                }
            }
            else if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_SELECT_ITEM)
            {
                // OK/Enter enlarges the map too, so the zoom is usable with a
                // remote control (a mouse click on the map control still works).
                if (window.ShowOverlayMap())
                {
                    Publish();
                    return;
                }
            }
            // The overlay may also show the map next to the webcam image while
            // it is in webcam mode; a click on that map (control 51) switches
            // the overlay to the enlarged map view.
            if (action.wID == MediaPortal.GUI.Library.Action.ActionType.ACTION_MOUSE_CLICK && IsMapClick(action))
            {
                if (window.ShowOverlayMap())
                {
                    Publish();
                    return;
                }
            }
            base.OnAction(action);
        }

        private bool IsMapClick(MediaPortal.GUI.Library.Action action)
        {
            try
            {
                GUIControl mapControl = GetControl(WorldPlacesWindow.MapControlId);
                if (mapControl == null || !mapControl.IsVisible)
                {
                    return false;
                }
                return WorldPlacesWindow.PointInRectangle((int)action.fAmount1, (int)action.fAmount2,
                    mapControl.XPosition, mapControl.YPosition, mapControl.Width, mapControl.Height);
            }
            catch (Exception ex)
            {
                MediaPortal.GUI.Library.Log.Info("WorldPlaces: could not hit test the overlay map: " + ex.GetType().Name);
            }
            return false;
        }
    }
}

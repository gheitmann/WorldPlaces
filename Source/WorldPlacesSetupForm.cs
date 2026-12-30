using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WorldPlaces
{
    internal sealed class WorldPlacesSetupForm : Form
    {
        private sealed class ListChoice
        {
            internal string Kind;
            internal string CatalogId;
            internal string ListId;
            internal string Label;

            public override string ToString()
            {
                return Label;
            }
        }

        private readonly WorldPlacesSettings settings;
        private readonly List<WebcamCatalog> catalogs = new List<WebcamCatalog>();
        private readonly ComboBox listBox;
        private readonly Button newListButton;
        private readonly Button renameListButton;
        private readonly Button deleteListButton;
        private readonly ListBox webcamList;
        private readonly GroupBox editorGroup;
        private readonly Button addButton;
        private readonly Button removeButton;
        private readonly Button duplicateButton;
        private readonly Button copyButton;
        private readonly Button copyAllButton;
        private readonly Label infoLabel;
        private readonly TextBox titleBox;
        private readonly TextBox placeBox;
        private readonly TextBox countryBox;
        private readonly NumericUpDown latitudeBox;
        private readonly NumericUpDown longitudeBox;
        private readonly ComboBox timezoneBox;
        private readonly TextBox imageBox;
        private readonly TextBox sourceBox;
        private readonly NumericUpDown ratingBox;
        private readonly NumericUpDown viewsBox;
        private readonly TextBox endpointBox;
        private readonly TextBox apiKeyBox;
        private readonly TextBox windyKeyBox;
        private readonly TextBox windyCountriesBox;
        private readonly NumericUpDown windyLimitBox;
        private readonly NumericUpDown refreshBox;
        private readonly CheckBox mapBox;
        private readonly CheckBox countViewsBox;
        private readonly CheckBox enableRatingBox;
        private readonly Button resetViewsButton;
        private readonly Button resetRatingsButton;
        private WebcamCatalog activeCatalog;
        private WebcamList activeList;
        private bool activeWindy;
        private int currentIndex;
        private bool loading;

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr windowHandle);

        /// <summary>
        /// A dialog opened from inside MediaPortal (MENU/F9) has to take the
        /// keyboard focus itself; otherwise MediaPortal keeps it and the dialog
        /// cannot be operated.
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TakeFocus();
            // MediaPortal keeps processing raw input in its own render loop
            // while the modal message loop runs; take the focus once more when
            // the first frame is through.
            try
            {
                BeginInvoke((MethodInvoker)TakeFocus);
            }
            catch
            {
            }
        }

        private void TakeFocus()
        {
            try
            {
                if (IsDisposed || !Visible)
                {
                    return;
                }
                Activate();
                BringToFront();
                SetForegroundWindow(Handle);
                if (ActiveControl == null)
                {
                    ActiveControl = webcamList;
                }
                webcamList.Focus();
            }
            catch
            {
            }
        }

        internal WorldPlacesSetupForm(WorldPlacesSettings settings)
        {
            this.settings = settings;
            settings.Normalize();
            currentIndex = 0;
            catalogs = WorldPlacesCatalogStore.LoadAll();
            catalogs.Insert(0, WorldPlacesFavoritesStore.Load());

            Text = "World Places Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(820, 760);

            GroupBox listGroup = new GroupBox();
            listGroup.Text = "Webcams";
            listGroup.SetBounds(12, 10, 240, 540);
            Controls.Add(listGroup);

            Label listLabel = new Label();
            listLabel.Text = "List:";
            listLabel.SetBounds(12, 23, 34, 20);
            listGroup.Controls.Add(listLabel);

            listBox = new ComboBox();
            listBox.DropDownStyle = ComboBoxStyle.DropDownList;
            listBox.SetBounds(48, 20, 192, 22);
            listBox.SelectedIndexChanged += delegate { OnSourceChanged(); };
            listGroup.Controls.Add(listBox);

            newListButton = new Button();
            newListButton.Text = "New list";
            newListButton.SetBounds(12, 47, 68, 24);
            newListButton.Click += delegate { NewList(); };
            listGroup.Controls.Add(newListButton);

            renameListButton = new Button();
            renameListButton.Text = "Rename";
            renameListButton.SetBounds(84, 47, 74, 24);
            renameListButton.Click += delegate { RenameList(); };
            listGroup.Controls.Add(renameListButton);

            deleteListButton = new Button();
            deleteListButton.Text = "Delete";
            deleteListButton.SetBounds(162, 47, 66, 24);
            deleteListButton.Click += delegate { DeleteList(); };
            listGroup.Controls.Add(deleteListButton);

            webcamList = new ListBox();
            webcamList.SetBounds(12, 78, 216, 336);
            webcamList.SelectedIndexChanged += delegate { OnWebcamSelected(); };
            listGroup.Controls.Add(webcamList);

            addButton = new Button();
            addButton.Text = "Add";
            addButton.SetBounds(12, 422, 100, 26);
            addButton.Click += delegate { AddWebcam(); };
            listGroup.Controls.Add(addButton);

            removeButton = new Button();
            removeButton.Text = "Remove";
            removeButton.SetBounds(120, 422, 108, 26);
            removeButton.Click += delegate { RemoveWebcam(); };
            listGroup.Controls.Add(removeButton);

            duplicateButton = new Button();
            duplicateButton.Text = "Duplicate";
            duplicateButton.SetBounds(12, 452, 100, 26);
            duplicateButton.Click += delegate { DuplicateWebcam(); };
            listGroup.Controls.Add(duplicateButton);

            copyButton = new Button();
            copyButton.Text = "Copy to own";
            copyButton.SetBounds(120, 452, 108, 26);
            copyButton.Click += delegate { CopySelectedToOwn(); };
            listGroup.Controls.Add(copyButton);

            copyAllButton = new Button();
            copyAllButton.Text = "Copy all to own list";
            copyAllButton.SetBounds(12, 482, 216, 26);
            copyAllButton.Click += delegate { CopyAllToOwn(); };
            listGroup.Controls.Add(copyAllButton);

            infoLabel = new Label();
            infoLabel.SetBounds(12, 512, 216, 28);
            infoLabel.ForeColor = Color.DimGray;
            listGroup.Controls.Add(infoLabel);

            editorGroup = new GroupBox();
            editorGroup.Text = "Webcam";
            editorGroup.SetBounds(264, 10, 544, 360);
            Controls.Add(editorGroup);

            Label titleLabel = new Label();
            titleLabel.Text = "Title:";
            titleLabel.SetBounds(14, 26, 80, 22);
            editorGroup.Controls.Add(titleLabel);

            titleBox = new TextBox();
            titleBox.SetBounds(100, 23, 200, 24);
            editorGroup.Controls.Add(titleBox);

            Label placeLabel = new Label();
            placeLabel.Text = "Place:";
            placeLabel.SetBounds(316, 26, 50, 22);
            editorGroup.Controls.Add(placeLabel);

            placeBox = new TextBox();
            placeBox.SetBounds(370, 23, 160, 24);
            editorGroup.Controls.Add(placeBox);

            Label countryLabel = new Label();
            countryLabel.Text = "Country:";
            countryLabel.SetBounds(14, 60, 80, 22);
            editorGroup.Controls.Add(countryLabel);

            countryBox = new TextBox();
            countryBox.SetBounds(100, 57, 200, 24);
            editorGroup.Controls.Add(countryBox);

            Label tzLabel = new Label();
            tzLabel.Text = "Timezone ID:";
            tzLabel.SetBounds(316, 60, 80, 22);
            editorGroup.Controls.Add(tzLabel);

            timezoneBox = new ComboBox();
            timezoneBox.DropDownStyle = ComboBoxStyle.DropDown;
            timezoneBox.SetBounds(400, 57, 130, 24);
            timezoneBox.DropDownWidth = 300;
            timezoneBox.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            timezoneBox.AutoCompleteSource = AutoCompleteSource.ListItems;
            PopulateTimezoneChoices();
            editorGroup.Controls.Add(timezoneBox);

            Label latLabel = new Label();
            latLabel.Text = "Latitude:";
            latLabel.SetBounds(14, 94, 80, 22);
            editorGroup.Controls.Add(latLabel);

            latitudeBox = new NumericUpDown();
            latitudeBox.DecimalPlaces = 4;
            latitudeBox.Minimum = -90;
            latitudeBox.Maximum = 90;
            latitudeBox.Increment = 0.1m;
            latitudeBox.SetBounds(100, 91, 120, 24);
            editorGroup.Controls.Add(latitudeBox);

            Label lonLabel = new Label();
            lonLabel.Text = "Longitude:";
            lonLabel.SetBounds(240, 94, 80, 22);
            editorGroup.Controls.Add(lonLabel);

            longitudeBox = new NumericUpDown();
            longitudeBox.DecimalPlaces = 4;
            longitudeBox.Minimum = -180;
            longitudeBox.Maximum = 180;
            longitudeBox.Increment = 0.1m;
            longitudeBox.SetBounds(320, 91, 120, 24);
            editorGroup.Controls.Add(longitudeBox);

            Label imageLabel = new Label();
            imageLabel.Text = "Image URL:";
            imageLabel.SetBounds(14, 128, 80, 22);
            editorGroup.Controls.Add(imageLabel);

            imageBox = new TextBox();
            imageBox.SetBounds(100, 125, 430, 24);
            editorGroup.Controls.Add(imageBox);

            Label sourceLabel = new Label();
            sourceLabel.Text = "Source URL:";
            sourceLabel.SetBounds(14, 162, 80, 22);
            editorGroup.Controls.Add(sourceLabel);

            sourceBox = new TextBox();
            sourceBox.SetBounds(100, 159, 430, 24);
            editorGroup.Controls.Add(sourceBox);

            Label ratingLabel = new Label();
            ratingLabel.Text = "Rating:";
            ratingLabel.SetBounds(14, 196, 60, 22);
            editorGroup.Controls.Add(ratingLabel);

            ratingBox = new NumericUpDown();
            ratingBox.Minimum = 0;
            ratingBox.Maximum = 5;
            ratingBox.SetBounds(80, 193, 60, 24);
            editorGroup.Controls.Add(ratingBox);

            Label viewsLabel = new Label();
            viewsLabel.Text = "Views:";
            viewsLabel.SetBounds(160, 196, 50, 22);
            editorGroup.Controls.Add(viewsLabel);

            viewsBox = new NumericUpDown();
            viewsBox.Minimum = 0;
            viewsBox.Maximum = int.MaxValue;
            viewsBox.SetBounds(212, 193, 90, 24);
            editorGroup.Controls.Add(viewsBox);

            Label hint = new Label();
            hint.Text = "Choose a built-in catalog, the favorites list or one of your own lists at the top left. \"New list\"/\"Rename\"/\"Delete\" manage your own lists; built-in catalogs are read-only (use \"Copy to own\" to edit an entry in the active own list). Image URL may be a local file or an HTTP image. The map uses OpenStreetMap tiles when coordinates are set. Rating and views can be edited for every list; switch the rating off below to hide stars, dialog and report line. While counting is on, opening a webcam image in the overlay adds one view.";
            hint.SetBounds(14, 230, 516, 110);
            hint.ForeColor = Color.DimGray;
            editorGroup.Controls.Add(hint);

            GroupBox sourceGroup = new GroupBox();
            sourceGroup.Text = "Sources and options";
            sourceGroup.SetBounds(264, 380, 544, 336);
            Controls.Add(sourceGroup);

            Label endpointLabel = new Label();
            endpointLabel.Text = "Endpoint:";
            endpointLabel.SetBounds(14, 26, 80, 22);
            sourceGroup.Controls.Add(endpointLabel);

            endpointBox = new TextBox();
            endpointBox.SetBounds(100, 23, 430, 24);
            sourceGroup.Controls.Add(endpointBox);

            Label apiLabel = new Label();
            apiLabel.Text = "API key:";
            apiLabel.SetBounds(14, 60, 80, 22);
            sourceGroup.Controls.Add(apiLabel);

            apiKeyBox = new TextBox();
            apiKeyBox.SetBounds(100, 57, 430, 24);
            apiKeyBox.UseSystemPasswordChar = true;
            sourceGroup.Controls.Add(apiKeyBox);

            Label refreshLabel = new Label();
            refreshLabel.Text = "Refresh (seconds):";
            refreshLabel.SetBounds(14, 94, 120, 22);
            sourceGroup.Controls.Add(refreshLabel);

            refreshBox = new NumericUpDown();
            refreshBox.Minimum = 0;
            refreshBox.Maximum = 86400;
            refreshBox.SetBounds(140, 91, 80, 24);
            sourceGroup.Controls.Add(refreshBox);

            mapBox = new CheckBox();
            mapBox.Text = "Show OpenStreetMap map";
            mapBox.SetBounds(240, 91, 260, 24);
            sourceGroup.Controls.Add(mapBox);

            countViewsBox = new CheckBox();
            countViewsBox.Text = "Count views when an image is shown in the overlay";
            countViewsBox.SetBounds(14, 120, 516, 24);
            sourceGroup.Controls.Add(countViewsBox);

            enableRatingBox = new CheckBox();
            enableRatingBox.Text = "Enable rating (stars and rating dialog)";
            enableRatingBox.SetBounds(14, 146, 516, 24);
            enableRatingBox.CheckedChanged += delegate { ratingBox.Enabled = enableRatingBox.Checked; };
            sourceGroup.Controls.Add(enableRatingBox);

            resetViewsButton = new Button();
            resetViewsButton.Text = "Reset all views";
            resetViewsButton.SetBounds(14, 176, 120, 26);
            resetViewsButton.Click += delegate { ResetAllViews(); };
            sourceGroup.Controls.Add(resetViewsButton);

            resetRatingsButton = new Button();
            resetRatingsButton.Text = "Reset all ratings";
            resetRatingsButton.SetBounds(144, 176, 135, 26);
            resetRatingsButton.Click += delegate { ResetAllRatings(); };
            sourceGroup.Controls.Add(resetRatingsButton);

            Label schema = new Label();
            schema.Text = "JSON: [ { \"Title\", \"Place\", \"Country\", \"Latitude\", \"Longitude\", \"Timezone\", \"ImageUrl\", \"SourceUrl\", \"Rating\", \"Views\" } ]";
            schema.SetBounds(14, 204, 516, 18);
            schema.ForeColor = Color.DimGray;
            sourceGroup.Controls.Add(schema);

            Label windyHint = new Label();
            windyHint.Text = "Windy Webcams API (free key at api.windy.com, list entry \"Windy Webcams\" above). Images are served with tokens that expire after about 10 minutes, so the list is reloaded on every window open.";
            windyHint.SetBounds(14, 222, 516, 30);
            windyHint.ForeColor = Color.DimGray;
            sourceGroup.Controls.Add(windyHint);

            Label windyKeyLabel = new Label();
            windyKeyLabel.Text = "Windy API key:";
            windyKeyLabel.SetBounds(14, 256, 90, 22);
            sourceGroup.Controls.Add(windyKeyLabel);

            windyKeyBox = new TextBox();
            windyKeyBox.SetBounds(104, 253, 400, 24);
            windyKeyBox.UseSystemPasswordChar = true;
            sourceGroup.Controls.Add(windyKeyBox);

            Label windyCountriesLabel = new Label();
            windyCountriesLabel.Text = "Countries:";
            windyCountriesLabel.SetBounds(14, 282, 90, 22);
            sourceGroup.Controls.Add(windyCountriesLabel);

            windyCountriesBox = new TextBox();
            windyCountriesBox.SetBounds(104, 279, 120, 24);
            sourceGroup.Controls.Add(windyCountriesBox);

            Label windyCountriesHint = new Label();
            windyCountriesHint.Text = "ISO codes, e.g. DE,AT,CH; empty = worldwide";
            windyCountriesHint.SetBounds(232, 282, 280, 22);
            windyCountriesHint.ForeColor = Color.DimGray;
            sourceGroup.Controls.Add(windyCountriesHint);

            Label windyLimitLabel = new Label();
            windyLimitLabel.Text = "Limit:";
            windyLimitLabel.SetBounds(14, 308, 90, 22);
            sourceGroup.Controls.Add(windyLimitLabel);

            windyLimitBox = new NumericUpDown();
            windyLimitBox.Minimum = 1;
            windyLimitBox.Maximum = 50;
            windyLimitBox.SetBounds(104, 305, 60, 24);
            sourceGroup.Controls.Add(windyLimitBox);

            Label windyLimitHint = new Label();
            windyLimitHint.Text = "webcams per load (1-50)";
            windyLimitHint.SetBounds(172, 308, 200, 22);
            windyLimitHint.ForeColor = Color.DimGray;
            sourceGroup.Controls.Add(windyLimitHint);

            windyKeyBox.Text = settings.WindyApiKey ?? string.Empty;
            windyCountriesBox.Text = settings.WindyCountries ?? string.Empty;
            windyLimitBox.Value = Math.Max(1, Math.Min(50, settings.WindyLimit));

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(612, 722, 90, 28);
            ok.Click += delegate { CommitAndClose(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(712, 722, 90, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;

            LoadChoices(string.Empty, string.Empty);
        }

        private List<WebcamInfo> ActiveWebcams
        {
            get
            {
                if (activeCatalog != null)
                {
                    return activeCatalog.Webcams;
                }
                if (activeWindy)
                {
                    // The Windy list is fetched fresh in the main window, not
                    // editable here.
                    return new List<WebcamInfo>();
                }
                if (activeList != null)
                {
                    return activeList.Webcams;
                }
                return settings.ActiveOwnList.Webcams;
            }
        }

        private void PopulateTimezoneChoices()
        {
            List<string> ids = new List<string>();
            try
            {
                foreach (TimeZoneInfo zone in TimeZoneInfo.GetSystemTimeZones())
                {
                    ids.Add(zone.Id);
                }
            }
            catch
            {
            }
            ids.Sort(StringComparer.OrdinalIgnoreCase);
            timezoneBox.Items.Clear();
            timezoneBox.Items.Add(string.Empty);
            foreach (string id in ids)
            {
                timezoneBox.Items.Add(id);
            }
        }

        /// <summary>
        /// Fills the list combo with the built-in catalogs and all own lists.
        /// preferredKind/preferredId select an entry explicitly (used after
        /// creating or renaming a list); an empty kind uses the saved setting.
        /// </summary>
        private void LoadChoices(string preferredKind, string preferredId)
        {
            loading = true;
            listBox.Items.Clear();
            ListChoice selectedChoice = null;
            string wantedKind = preferredKind;
            string wantedId = preferredId;
            if (string.IsNullOrEmpty(wantedKind))
            {
                if (settings.IsWindySource)
                {
                    wantedKind = "windy";
                    wantedId = "windy";
                }
                else
                {
                    wantedKind = settings.IsCatalogSource ? "catalog" : "own";
                    wantedId = settings.IsCatalogSource ? settings.Catalog : settings.OwnListId;
                }
            }
            foreach (WebcamCatalog catalog in catalogs)
            {
                ListChoice choice = new ListChoice();
                choice.Kind = "catalog";
                choice.CatalogId = catalog.Id;
                choice.Label = catalog.DisplayName(false) + " (" + catalog.Webcams.Count + ")";
                listBox.Items.Add(choice);
                if (wantedKind == "catalog" &&
                    string.Equals(wantedId, catalog.Id, StringComparison.OrdinalIgnoreCase))
                {
                    selectedChoice = choice;
                }
            }
            ListChoice windy = new ListChoice();
            windy.Kind = "windy";
            windy.ListId = "windy";
            windy.Label = "Windy Webcams (windy.com)";
            listBox.Items.Add(windy);
            if (wantedKind == "windy")
            {
                selectedChoice = windy;
            }
            foreach (WebcamList list in settings.OwnLists)
            {
                ListChoice choice = new ListChoice();
                choice.Kind = "own";
                choice.ListId = list.Id;
                choice.Label = list.DisplayName(false) + " (" + list.Webcams.Count + ")";
                listBox.Items.Add(choice);
                if (wantedKind == "own" &&
                    string.Equals(wantedId, list.Id, StringComparison.OrdinalIgnoreCase))
                {
                    selectedChoice = choice;
                }
            }
            if (selectedChoice == null && listBox.Items.Count > 0)
            {
                ListChoice own = FindChoice("own", settings.OwnListId);
                selectedChoice = own ?? (ListChoice)listBox.Items[0];
            }
            if (selectedChoice != null)
            {
                listBox.SelectedItem = selectedChoice;
            }
            loading = false;
            ApplyActiveChoice(-1);
        }

        private void OnSourceChanged()
        {
            if (loading)
            {
                return;
            }
            CommitEditor();
            CommitListFields();
            infoLabel.Text = string.Empty;
            ApplyActiveChoice(-1);
        }

        private void ApplyActiveChoice(int selectIndex)
        {
            ListChoice choice = listBox.SelectedItem as ListChoice;
            activeCatalog = null;
            activeList = null;
            activeWindy = false;
            loading = true;
            if (choice != null && choice.Kind == "catalog")
            {
                foreach (WebcamCatalog catalog in catalogs)
                {
                    if (string.Equals(catalog.Id, choice.CatalogId, StringComparison.OrdinalIgnoreCase))
                    {
                        activeCatalog = catalog;
                        break;
                    }
                }
            }
            else if (choice != null && choice.Kind == "windy")
            {
                activeWindy = true;
            }
            else
            {
                string listId = choice != null ? choice.ListId : settings.OwnListId;
                activeList = settings.FindOwnList(listId) ?? settings.ActiveOwnList;
            }
            bool readOnly = activeCatalog != null || activeWindy;
            ApplyEditorReadOnly(readOnly);
            newListButton.Enabled = true;
            renameListButton.Enabled = activeList != null;
            deleteListButton.Enabled = activeList != null;
            addButton.Enabled = !readOnly;
            removeButton.Enabled = !readOnly;
            duplicateButton.Enabled = !readOnly;
            copyButton.Enabled = activeCatalog != null;
            copyAllButton.Enabled = activeCatalog != null;
            endpointBox.Enabled = activeList != null;
            apiKeyBox.Enabled = activeList != null;
            endpointBox.Text = activeList != null ? activeList.JsonEndpoint : string.Empty;
            apiKeyBox.Text = activeList != null ? activeList.ApiKey : string.Empty;
            if (selectIndex >= 0)
            {
                currentIndex = selectIndex;
            }
            loading = false;
            LoadWebcams();
        }

        // Built-in catalogs are read-only: their fields are disabled, but the
        // view counter belongs to the image and can be edited and reset there too.
        private void ApplyEditorReadOnly(bool readOnly)
        {
            titleBox.Enabled = !readOnly;
            placeBox.Enabled = !readOnly;
            countryBox.Enabled = !readOnly;
            latitudeBox.Enabled = !readOnly;
            longitudeBox.Enabled = !readOnly;
            timezoneBox.Enabled = !readOnly;
            imageBox.Enabled = !readOnly;
            sourceBox.Enabled = !readOnly;
            ratingBox.Enabled = enableRatingBox.Checked;
            viewsBox.Enabled = true;
        }

        private void LoadWebcams()
        {
            loading = true;
            List<WebcamInfo> list = ActiveWebcams;
            webcamList.Items.Clear();
            foreach (WebcamInfo webcam in list)
            {
                webcamList.Items.Add(webcam.Title);
            }
            if (currentIndex < 0 || currentIndex >= list.Count)
            {
                currentIndex = list.Count > 0 ? 0 : -1;
            }
            if (currentIndex >= 0)
            {
                webcamList.SelectedIndex = currentIndex;
            }
            LoadWebcam(currentIndex);
            loading = true;
            // Keep the entry count in the list combo in step with the entries.
            ListChoice choice = listBox.SelectedItem as ListChoice;
            if (choice != null)
            {
                if (choice.Kind == "catalog" && activeCatalog != null)
                {
                    choice.Label = activeCatalog.DisplayName(false) + " (" + activeCatalog.Webcams.Count + ")";
                }
                else if (choice.Kind == "own" && activeList != null)
                {
                    choice.Label = activeList.DisplayName(false) + " (" + activeList.Webcams.Count + ")";
                }
                int selected = listBox.SelectedIndex;
                if (selected >= 0)
                {
                    listBox.Items[selected] = choice;
                    listBox.SelectedIndex = selected;
                }
            }
            refreshBox.Value = Math.Max(0, Math.Min(86400, settings.RefreshSeconds));
            mapBox.Checked = settings.ShowMap;
            countViewsBox.Checked = settings.CountViews;
            enableRatingBox.Checked = settings.EnableRating;
            loading = false;
        }

        private void OnWebcamSelected()
        {
            if (loading)
            {
                return;
            }
            int selected = webcamList.SelectedIndex;
            if (selected < 0 || selected == currentIndex)
            {
                return;
            }
            CommitEditor();
            currentIndex = selected;
            LoadWebcam(currentIndex);
        }

        private void LoadWebcam(int index)
        {
            loading = true;
            if (index >= 0 && index < ActiveWebcams.Count)
            {
                WebcamInfo webcam = ActiveWebcams[index];
                titleBox.Text = webcam.Title;
                placeBox.Text = webcam.Place;
                countryBox.Text = webcam.Country;
                latitudeBox.Value = Clamp((decimal)webcam.Latitude, -90, 90);
                longitudeBox.Value = Clamp((decimal)webcam.Longitude, -180, 180);
                timezoneBox.Text = webcam.Timezone;
                imageBox.Text = webcam.ImageUrl;
                sourceBox.Text = webcam.SourceUrl;
                ratingBox.Value = Math.Max(0, Math.Min(5, settings.GetRating(webcam)));
                viewsBox.Value = Math.Max(0, Math.Min(int.MaxValue, settings.GetViews(webcam)));
            }
            else
            {
                titleBox.Text = string.Empty;
                placeBox.Text = string.Empty;
                countryBox.Text = string.Empty;
                latitudeBox.Value = 0;
                longitudeBox.Value = 0;
                timezoneBox.Text = string.Empty;
                imageBox.Text = string.Empty;
                sourceBox.Text = string.Empty;
                ratingBox.Value = 0;
                viewsBox.Value = 0;
            }
            loading = false;
        }

        private static decimal Clamp(decimal value, decimal minimum, decimal maximum)
        {
            if (value < minimum)
            {
                return minimum;
            }
            if (value > maximum)
            {
                return maximum;
            }
            return value;
        }

        private void CommitEditor()
        {
            if (loading || (activeCatalog == null && activeList == null) || currentIndex < 0)
            {
                return;
            }
            List<WebcamInfo> list = ActiveWebcams;
            if (list == null || currentIndex >= list.Count)
            {
                return;
            }
            WebcamInfo webcam = list[currentIndex];
            // View counter and rating belong to the image, so they can be edited
            // for catalog entries too and are stored in the settings.
            settings.SetViews(webcam, (int)viewsBox.Value);
            // When rating is switched off the rating box is disabled and must
            // not clear stored RatingOverrides just because its value is 0.
            if (settings.EnableRating || enableRatingBox.Checked)
            {
                int rating = (int)ratingBox.Value;
                if (rating <= 0)
                {
                    settings.ClearRating(webcam);
                }
                else
                {
                    settings.SetRating(webcam, rating);
                }
            }
            if (activeCatalog != null || activeList == null)
            {
                return;
            }
            webcam.Title = titleBox.Text.Trim();
            webcam.Place = placeBox.Text.Trim();
            webcam.Country = countryBox.Text.Trim();
            webcam.Latitude = (double)latitudeBox.Value;
            webcam.Longitude = (double)longitudeBox.Value;
            webcam.Timezone = timezoneBox.Text.Trim();
            webcam.ImageUrl = imageBox.Text.Trim();
            webcam.SourceUrl = sourceBox.Text.Trim();
            webcam.Normalize();
        }

        private void ResetAllViews()
        {
            CommitEditor();
            CommitListFields();
            string message = "Set the views of all webcams in all lists and catalogs to 0?";
            if (MessageBox.Show(this, message, "World Places", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            settings.ResetAllViews();
            LoadWebcam(currentIndex);
            infoLabel.Text = "All views set to 0.";
        }

        private void ResetAllRatings()
        {
            CommitEditor();
            CommitListFields();
            string message = "Delete all user ratings for all webcams?";
            if (MessageBox.Show(this, message, "World Places", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            settings.ResetAllRatings();
            LoadWebcam(currentIndex);
            infoLabel.Text = "All ratings deleted.";
        }

        private void CommitListFields()
        {
            if (loading || activeList == null)
            {
                return;
            }
            activeList.JsonEndpoint = endpointBox.Text.Trim();
            activeList.ApiKey = apiKeyBox.Text.Trim();
        }

        private void AddWebcam()
        {
            if (activeCatalog != null || activeList == null)
            {
                return;
            }
            CommitEditor();
            WebcamInfo webcam = new WebcamInfo();
            webcam.Title = "New webcam";
            activeList.Webcams.Add(webcam);
            currentIndex = activeList.Webcams.Count - 1;
            infoLabel.Text = string.Empty;
            LoadWebcams();
        }

        private void RemoveWebcam()
        {
            if (activeCatalog != null || activeList == null || currentIndex < 0 || currentIndex >= activeList.Webcams.Count)
            {
                return;
            }
            activeList.Webcams.RemoveAt(currentIndex);
            if (currentIndex >= activeList.Webcams.Count)
            {
                currentIndex = activeList.Webcams.Count - 1;
            }
            infoLabel.Text = string.Empty;
            LoadWebcams();
        }

        private void DuplicateWebcam()
        {
            if (activeCatalog != null || activeList == null)
            {
                return;
            }
            CommitEditor();
            if (currentIndex < 0 || currentIndex >= activeList.Webcams.Count)
            {
                return;
            }
            WebcamInfo copy = activeList.Webcams[currentIndex].Clone();
            copy.Title = copy.Title + " copy";
            activeList.Webcams.Add(copy);
            currentIndex = activeList.Webcams.Count - 1;
            infoLabel.Text = string.Empty;
            LoadWebcams();
        }

        private WebcamInfo EnsureOwnEntry(WebcamList target, WebcamInfo source, out bool existed)
        {
            existed = false;
            foreach (WebcamInfo existing in target.Webcams)
            {
                if (string.Equals(existing.Title, source.Title, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(existing.ImageUrl, source.ImageUrl, StringComparison.OrdinalIgnoreCase) &&
                    existing.Latitude == source.Latitude &&
                    existing.Longitude == source.Longitude)
                {
                    existed = true;
                    return existing;
                }
            }
            WebcamInfo copy = source.Clone();
            target.Webcams.Add(copy);
            return copy;
        }

        private void SwitchToOwnList(string listId, int selectIndex)
        {
            loading = true;
            ListChoice own = FindChoice("own", listId);
            if (own != null)
            {
                listBox.SelectedItem = own;
            }
            loading = false;
            ApplyActiveChoice(selectIndex);
        }

        private ListChoice FindChoice(string kind, string id)
        {
            foreach (object item in listBox.Items)
            {
                ListChoice choice = item as ListChoice;
                if (choice != null && choice.Kind == kind &&
                    string.Equals(choice.Kind == "catalog" ? choice.CatalogId : choice.ListId,
                        id ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    return choice;
                }
            }
            return null;
        }

        private void NewList()
        {
            CommitEditor();
            CommitListFields();
            int number = settings.OwnLists.Count + 1;
            string name = Prompt("New list", "Name of the new list:", "New list " + number);
            if (name == null)
            {
                return;
            }
            WebcamList list = new WebcamList();
            list.Id = WorldPlacesSettings.NewListId();
            list.Name = name;
            settings.OwnLists.Add(list);
            infoLabel.Text = "List created.";
            LoadChoices("own", list.Id);
        }

        private void RenameList()
        {
            if (activeList == null)
            {
                return;
            }
            CommitEditor();
            CommitListFields();
            string name = Prompt("Rename list", "New name of the list:", activeList.DisplayName(false));
            if (name == null)
            {
                return;
            }
            activeList.Name = name;
            infoLabel.Text = "List renamed.";
            LoadChoices("own", activeList.Id);
        }

        private void DeleteList()
        {
            if (activeList == null)
            {
                return;
            }
            string message = "Delete the list \"" + activeList.DisplayName(false) + "\" with " +
                activeList.Webcams.Count + " webcam(s)?";
            if (MessageBox.Show(this, message, "World Places", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            string removedId = activeList.Id;
            settings.OwnLists.Remove(activeList);
            if (string.Equals(settings.OwnListId, removedId, StringComparison.OrdinalIgnoreCase))
            {
                settings.OwnListId = settings.OwnLists.Count > 0 ? settings.OwnLists[0].Id : string.Empty;
            }
            settings.Normalize();
            infoLabel.Text = "List deleted.";
            LoadChoices(string.Empty, string.Empty);
        }

        private string Prompt(string title, string prompt, string value)
        {
            using (WorldPlacesInputForm form = new WorldPlacesInputForm(title, prompt, value))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    return form.Value;
                }
            }
            return null;
        }

        private void CopySelectedToOwn()
        {
            if (activeCatalog == null)
            {
                return;
            }
            int index = webcamList.SelectedIndex;
            if (index < 0 || index >= activeCatalog.Webcams.Count)
            {
                return;
            }
            WebcamList target = settings.ActiveOwnList;
            bool existed;
            WebcamInfo copied = EnsureOwnEntry(target, activeCatalog.Webcams[index], out existed);
            int position = target.Webcams.IndexOf(copied);
            SwitchToOwnList(target.Id, position);
            infoLabel.Text = existed
                ? "Entry already exists in \"" + target.DisplayName(false) + "\"."
                : "Entry copied to \"" + target.DisplayName(false) + "\".";
        }

        private void CopyAllToOwn()
        {
            if (activeCatalog == null)
            {
                return;
            }
            WebcamList target = settings.ActiveOwnList;
            int added = 0;
            foreach (WebcamInfo source in activeCatalog.Webcams)
            {
                bool existed;
                EnsureOwnEntry(target, source, out existed);
                if (!existed)
                {
                    added++;
                }
            }
            SwitchToOwnList(target.Id, 0);
            infoLabel.Text = added == 0
                ? "All entries already exist in \"" + target.DisplayName(false) + "\"."
                : (added == 1 ? "1 entry copied to \"" + target.DisplayName(false) + "\"."
                    : added + " entries copied to \"" + target.DisplayName(false) + "\".");
        }

        private void CommitAndClose()
        {
            CommitEditor();
            CommitListFields();
            ListChoice choice = listBox.SelectedItem as ListChoice;
            if (choice != null && choice.Kind == "catalog" && activeCatalog != null)
            {
                settings.ListSource = "catalog";
                settings.Catalog = activeCatalog.Id;
            }
            else if (choice != null && choice.Kind == "windy")
            {
                settings.ListSource = "windy";
                settings.Catalog = string.Empty;
            }
            else if (activeList != null)
            {
                settings.ListSource = "own";
                settings.OwnListId = activeList.Id;
                settings.Catalog = string.Empty;
            }
            settings.WindyApiKey = windyKeyBox.Text.Trim();
            settings.WindyCountries = WorldPlacesSettings.NormalizeCountries(windyCountriesBox.Text);
            settings.WindyLimit = (int)windyLimitBox.Value;
            settings.RefreshSeconds = (int)refreshBox.Value;
            settings.ShowMap = mapBox.Checked;
            settings.CountViews = countViewsBox.Checked;
            settings.EnableRating = enableRatingBox.Checked;
            settings.Normalize();
            settings.Save();
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>
    /// Small modal text prompt for list names (New list / Rename).
    /// </summary>
    internal sealed class WorldPlacesInputForm : Form
    {
        private readonly TextBox box;

        internal WorldPlacesInputForm(string title, string prompt, string value)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(360, 124);

            Label label = new Label();
            label.Text = prompt;
            label.SetBounds(14, 14, 332, 20);
            Controls.Add(label);

            box = new TextBox();
            box.Text = value ?? string.Empty;
            box.SetBounds(14, 40, 332, 24);
            Controls.Add(box);

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(166, 82, 80, 28);
            ok.DialogResult = DialogResult.OK;
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(256, 82, 90, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        internal string Value
        {
            get { return box.Text.Trim(); }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            box.Focus();
            box.SelectAll();
        }
    }
}

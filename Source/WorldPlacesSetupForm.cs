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
            internal string Label;

            public override string ToString()
            {
                return Label;
            }
        }

        private readonly WorldPlacesSettings settings;
        private readonly List<WebcamCatalog> catalogs = new List<WebcamCatalog>();
        private readonly ComboBox listBox;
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
        private readonly NumericUpDown refreshBox;
        private readonly CheckBox mapBox;
        private WebcamCatalog activeCatalog;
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

            Text = "World Places Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(820, 620);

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

            webcamList = new ListBox();
            webcamList.SetBounds(12, 52, 216, 362);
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
            ratingLabel.SetBounds(14, 196, 80, 22);
            editorGroup.Controls.Add(ratingLabel);

            ratingBox = new NumericUpDown();
            ratingBox.Minimum = 0;
            ratingBox.Maximum = 5;
            ratingBox.SetBounds(100, 193, 60, 24);
            editorGroup.Controls.Add(ratingBox);

            Label viewsLabel = new Label();
            viewsLabel.Text = "Views:";
            viewsLabel.SetBounds(180, 196, 50, 22);
            editorGroup.Controls.Add(viewsLabel);

            viewsBox = new NumericUpDown();
            viewsBox.Minimum = 0;
            viewsBox.Maximum = int.MaxValue;
            viewsBox.SetBounds(230, 193, 90, 24);
            editorGroup.Controls.Add(viewsBox);

            Label hint = new Label();
            hint.Text = "Choose the list at the top left. Built-in catalogs are read-only; use \"Copy to own\" to edit an entry. Image URL may be a local file or an HTTP image. The map uses OpenStreetMap tiles when coordinates are set.";
            hint.SetBounds(14, 230, 516, 96);
            hint.ForeColor = Color.DimGray;
            editorGroup.Controls.Add(hint);

            GroupBox sourceGroup = new GroupBox();
            sourceGroup.Text = "Generic JSON source (optional)";
            sourceGroup.SetBounds(264, 380, 544, 170);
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

            Label schema = new Label();
            schema.Text = "JSON: [ { \"Title\", \"Place\", \"Country\", \"Latitude\", \"Longitude\", \"Timezone\", \"ImageUrl\", \"SourceUrl\", \"Rating\", \"Views\" } ]";
            schema.SetBounds(14, 126, 516, 36);
            schema.ForeColor = Color.DimGray;
            sourceGroup.Controls.Add(schema);

            Button ok = new Button();
            ok.Text = "OK";
            ok.SetBounds(612, 570, 90, 28);
            ok.Click += delegate { CommitAndClose(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.SetBounds(712, 570, 90, 28);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;

            LoadChoices();
        }

        private List<WebcamInfo> ActiveWebcams
        {
            get { return activeCatalog != null ? activeCatalog.Webcams : settings.Webcams; }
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

        private void LoadChoices()
        {
            loading = true;
            listBox.Items.Clear();
            ListChoice selectedChoice = null;
            foreach (WebcamCatalog catalog in catalogs)
            {
                ListChoice choice = new ListChoice();
                choice.Kind = "catalog";
                choice.CatalogId = catalog.Id;
                choice.Label = catalog.DisplayName(false) + " (" + catalog.Webcams.Count + ")";
                listBox.Items.Add(choice);
                if (settings.IsCatalogSource &&
                    string.Equals(settings.Catalog, catalog.Id, StringComparison.OrdinalIgnoreCase))
                {
                    selectedChoice = choice;
                }
            }
            ListChoice own = new ListChoice();
            own.Kind = "own";
            own.Label = "Own list";
            listBox.Items.Add(own);
            if (string.Equals(settings.ListSource, "own", StringComparison.OrdinalIgnoreCase))
            {
                selectedChoice = own;
            }
            ListChoice endpoint = new ListChoice();
            endpoint.Kind = "endpoint";
            endpoint.Label = "JSON endpoint";
            listBox.Items.Add(endpoint);
            if (settings.IsEndpointSource)
            {
                selectedChoice = endpoint;
            }
            if (selectedChoice == null && listBox.Items.Count > 0)
            {
                selectedChoice = (ListChoice)listBox.Items[0];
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
            infoLabel.Text = string.Empty;
            ApplyActiveChoice(-1);
        }

        private void ApplyActiveChoice(int selectIndex)
        {
            ListChoice choice = listBox.SelectedItem as ListChoice;
            activeCatalog = null;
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
            bool readOnly = activeCatalog != null;
            bool endpoint = choice != null && choice.Kind == "endpoint";
            editorGroup.Enabled = !readOnly;
            endpointBox.Enabled = endpoint;
            apiKeyBox.Enabled = endpoint;
            addButton.Enabled = !readOnly;
            removeButton.Enabled = !readOnly;
            duplicateButton.Enabled = !readOnly;
            copyButton.Enabled = readOnly;
            copyAllButton.Enabled = readOnly;
            if (selectIndex >= 0)
            {
                currentIndex = selectIndex;
            }
            LoadWebcams();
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
            endpointBox.Text = settings.JsonEndpoint;
            apiKeyBox.Text = settings.ApiKey;
            refreshBox.Value = Math.Max(0, Math.Min(86400, settings.RefreshSeconds));
            mapBox.Checked = settings.ShowMap;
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
                ratingBox.Value = Math.Max(0, Math.Min(5, webcam.Rating));
                viewsBox.Value = Math.Max(0, Math.Min(int.MaxValue, webcam.Views));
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
            if (loading || activeCatalog != null || currentIndex < 0 || currentIndex >= settings.Webcams.Count)
            {
                return;
            }
            WebcamInfo webcam = settings.Webcams[currentIndex];
            webcam.Title = titleBox.Text.Trim();
            webcam.Place = placeBox.Text.Trim();
            webcam.Country = countryBox.Text.Trim();
            webcam.Latitude = (double)latitudeBox.Value;
            webcam.Longitude = (double)longitudeBox.Value;
            webcam.Timezone = timezoneBox.Text.Trim();
            webcam.ImageUrl = imageBox.Text.Trim();
            webcam.SourceUrl = sourceBox.Text.Trim();
            webcam.Rating = (int)ratingBox.Value;
            webcam.Views = (int)viewsBox.Value;
            webcam.Normalize();
        }

        private void AddWebcam()
        {
            if (activeCatalog != null)
            {
                return;
            }
            CommitEditor();
            WebcamInfo webcam = new WebcamInfo();
            webcam.Title = "New webcam";
            settings.Webcams.Add(webcam);
            currentIndex = settings.Webcams.Count - 1;
            infoLabel.Text = string.Empty;
            LoadWebcams();
        }

        private void RemoveWebcam()
        {
            if (activeCatalog != null || currentIndex < 0 || currentIndex >= settings.Webcams.Count)
            {
                return;
            }
            settings.Webcams.RemoveAt(currentIndex);
            if (currentIndex >= settings.Webcams.Count)
            {
                currentIndex = settings.Webcams.Count - 1;
            }
            infoLabel.Text = string.Empty;
            LoadWebcams();
        }

        private void DuplicateWebcam()
        {
            if (activeCatalog != null)
            {
                return;
            }
            CommitEditor();
            if (currentIndex < 0 || currentIndex >= settings.Webcams.Count)
            {
                return;
            }
            WebcamInfo copy = settings.Webcams[currentIndex].Clone();
            copy.Title = copy.Title + " copy";
            settings.Webcams.Add(copy);
            currentIndex = settings.Webcams.Count - 1;
            infoLabel.Text = string.Empty;
            LoadWebcams();
        }

        private WebcamInfo EnsureOwnEntry(WebcamInfo source, out bool existed)
        {
            existed = false;
            foreach (WebcamInfo existing in settings.Webcams)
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
            settings.Webcams.Add(copy);
            return copy;
        }

        private void SwitchToOwnList(int selectIndex)
        {
            loading = true;
            ListChoice own = FindChoice("own", string.Empty);
            if (own != null)
            {
                listBox.SelectedItem = own;
            }
            loading = false;
            ApplyActiveChoice(selectIndex);
        }

        private ListChoice FindChoice(string kind, string catalogId)
        {
            foreach (object item in listBox.Items)
            {
                ListChoice choice = item as ListChoice;
                if (choice != null && choice.Kind == kind &&
                    string.Equals(choice.CatalogId ?? string.Empty, catalogId ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    return choice;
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
            bool existed;
            WebcamInfo target = EnsureOwnEntry(activeCatalog.Webcams[index], out existed);
            int position = settings.Webcams.IndexOf(target);
            SwitchToOwnList(position);
            infoLabel.Text = existed
                ? "Entry already exists in the own list."
                : "Entry copied to the own list.";
        }

        private void CopyAllToOwn()
        {
            if (activeCatalog == null)
            {
                return;
            }
            int added = 0;
            foreach (WebcamInfo source in activeCatalog.Webcams)
            {
                bool existed;
                EnsureOwnEntry(source, out existed);
                if (!existed)
                {
                    added++;
                }
            }
            SwitchToOwnList(0);
            infoLabel.Text = added == 0
                ? "All entries already exist in the own list."
                : (added == 1 ? "1 entry copied to the own list." : added + " entries copied to the own list.");
        }

        private void CommitAndClose()
        {
            CommitEditor();
            ListChoice choice = listBox.SelectedItem as ListChoice;
            string kind = choice != null ? choice.Kind : "own";
            if (kind == "catalog" && activeCatalog != null)
            {
                settings.ListSource = "catalog";
                settings.Catalog = activeCatalog.Id;
            }
            else if (kind == "endpoint")
            {
                settings.ListSource = "endpoint";
                settings.Catalog = string.Empty;
            }
            else
            {
                settings.ListSource = "own";
                settings.Catalog = string.Empty;
            }
            settings.JsonEndpoint = endpointBox.Text.Trim();
            settings.ApiKey = apiKeyBox.Text.Trim();
            settings.RefreshSeconds = (int)refreshBox.Value;
            settings.ShowMap = mapBox.Checked;
            settings.Normalize();
            settings.Save();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

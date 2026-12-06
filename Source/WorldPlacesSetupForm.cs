using System;
using System.Drawing;
using System.Windows.Forms;

namespace WorldPlaces
{
    internal sealed class WorldPlacesSetupForm : Form
    {
        private readonly WorldPlacesSettings settings;
        private readonly ListBox webcamList;
        private readonly TextBox titleBox;
        private readonly TextBox placeBox;
        private readonly TextBox countryBox;
        private readonly NumericUpDown latitudeBox;
        private readonly NumericUpDown longitudeBox;
        private readonly TextBox timezoneBox;
        private readonly TextBox imageBox;
        private readonly TextBox sourceBox;
        private readonly NumericUpDown ratingBox;
        private readonly NumericUpDown viewsBox;
        private readonly TextBox endpointBox;
        private readonly TextBox apiKeyBox;
        private readonly NumericUpDown refreshBox;
        private readonly CheckBox mapBox;
        private int currentIndex;
        private bool loading;

        internal WorldPlacesSetupForm(WorldPlacesSettings settings)
        {
            this.settings = settings;
            settings.Normalize();
            currentIndex = 0;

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

            webcamList = new ListBox();
            webcamList.SetBounds(12, 24, 216, 440);
            webcamList.SelectedIndexChanged += delegate { OnWebcamSelected(); };
            listGroup.Controls.Add(webcamList);

            Button add = new Button();
            add.Text = "Add";
            add.SetBounds(12, 474, 100, 28);
            add.Click += delegate { AddWebcam(); };
            listGroup.Controls.Add(add);

            Button remove = new Button();
            remove.Text = "Remove";
            remove.SetBounds(120, 474, 108, 28);
            remove.Click += delegate { RemoveWebcam(); };
            listGroup.Controls.Add(remove);

            Button duplicate = new Button();
            duplicate.Text = "Duplicate";
            duplicate.SetBounds(12, 508, 100, 28);
            duplicate.Click += delegate { DuplicateWebcam(); };
            listGroup.Controls.Add(duplicate);

            GroupBox editorGroup = new GroupBox();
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

            timezoneBox = new TextBox();
            timezoneBox.SetBounds(400, 57, 130, 24);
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
            hint.Text = "Image URL may be a local file or an HTTP image. The map uses OpenStreetMap tiles when coordinates are set.";
            hint.SetBounds(14, 230, 516, 44);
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

            LoadWebcams();
        }

        private void LoadWebcams()
        {
            loading = true;
            webcamList.Items.Clear();
            foreach (WebcamInfo webcam in settings.Webcams)
            {
                webcamList.Items.Add(webcam.Title);
            }
            if (currentIndex < 0 || currentIndex >= webcamList.Items.Count)
            {
                currentIndex = 0;
            }
            if (webcamList.Items.Count > 0)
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
            if (index >= 0 && index < settings.Webcams.Count)
            {
                WebcamInfo webcam = settings.Webcams[index];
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
            if (loading || currentIndex < 0 || currentIndex >= settings.Webcams.Count)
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
            CommitEditor();
            WebcamInfo webcam = new WebcamInfo();
            webcam.Title = "New webcam";
            settings.Webcams.Add(webcam);
            currentIndex = settings.Webcams.Count - 1;
            LoadWebcams();
        }

        private void RemoveWebcam()
        {
            if (currentIndex < 0 || currentIndex >= settings.Webcams.Count)
            {
                return;
            }
            settings.Webcams.RemoveAt(currentIndex);
            if (currentIndex >= settings.Webcams.Count)
            {
                currentIndex = settings.Webcams.Count - 1;
            }
            LoadWebcams();
        }

        private void DuplicateWebcam()
        {
            CommitEditor();
            if (currentIndex < 0 || currentIndex >= settings.Webcams.Count)
            {
                return;
            }
            WebcamInfo copy = settings.Webcams[currentIndex].Clone();
            copy.Title = copy.Title + " copy";
            settings.Webcams.Add(copy);
            currentIndex = settings.Webcams.Count - 1;
            LoadWebcams();
        }

        private void CommitAndClose()
        {
            CommitEditor();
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

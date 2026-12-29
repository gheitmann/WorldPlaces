using System;
using System.IO;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;
using Action = MediaPortal.GUI.Library.Action;

namespace WorldPlaces
{
    /// <summary>
    /// Rating dialog (window 79811), derived from the MediaPortal rating dialog.
    /// It loads the stock dialogRating.xml of the active skin, so no skin needs
    /// a WorldPlaces layout for it. The dialog runs on the MediaPortal dialog
    /// layer, which is rendered after the active window; facade labels and
    /// thumbnails of WorldPlaces.xml therefore stay below the dialog panel.
    /// Rating 0 removes the personal rating (falls back to the catalog value).
    /// </summary>
    public class WorldPlacesRatingDialog : GUIDialogSetRating
    {
        internal const int RatingWindowId = 79811;
        private const int HeadingLabelId = 2;
        private const int TitleLabelId = 4;
        private const int PlusButtonId = 10;
        private const int MinusButtonId = 11;
        private const int OkButtonId = 12;
        private const int PreviousItemButtonId = 15;
        private const int NextItemButtonId = 13;
        private const int PlayButtonId = 14;
        private const int BackdropControlId = 9000;
        private const int FirstStarId = 100;
        private const int LastStarId = 104;

        private bool accepted;
        private bool skinLoaded;
        private int initialRating;
        private string backdropPath;

        // The stock dialogRating.xml declares <id>2013</id>; GUIWindow.LoadSkinBool
        // overwrites the window id with it and creates the controls under that
        // id. Pin the plugin window id instead, otherwise PluginManager would
        // register the dialog under 2013 (taken by the built-in dialog) and
        // GetWindow(RatingWindowId) would fail.
        public override int GetID
        {
            get { return RatingWindowId; }
            set { }
        }

        public override bool Init()
        {
            skinLoaded = Load(GUIGraphicsContext.GetThemedSkinFile(@"\dialogRating.xml"));
            return skinLoaded;
        }

        // GUIDialogWindow (via GUIInternalWindow) fills #currentmodule from the
        // core language files with id 100000 + window id; 179811 does not exist,
        // so every open logged "No translation found for id 179811". The dialog
        // belongs to this plugin, so return its name instead of the lookup.
        public override string GetModuleName()
        {
            return "World Places";
        }

        // GUIDialogWindow defaults to delayed load: Load() only stores the file
        // name and no controls exist until OnMessage(WINDOW_INIT) triggers
        // LoadSkin (MediaPortal logs "Missing or invalid file" instead). The
        // dialog is initialized at plugin start, so load the skin immediately.
        public override bool SupportsDelayedLoad
        {
            get { return false; }
        }

        /// <summary>
        /// True when the active skin ships a dialogRating.xml that carries the
        /// controls the stock rating dialog binds. Skins without it fall back
        /// to the plugin's selection dialog.
        /// </summary>
        internal bool CanShow()
        {
            if (!skinLoaded)
            {
                return false;
            }
            // PageDestroy disposes all controls; AllocResources reloads the
            // skin before the dialog is shown a second time.
            AllocResources();
            EnsureOpaqueBackdrop();
            if (GetControl(HeadingLabelId) == null || GetControl(TitleLabelId) == null ||
                GetControl(PlusButtonId) == null || GetControl(MinusButtonId) == null ||
                GetControl(OkButtonId) == null)
            {
                return false;
            }
            for (int star = FirstStarId; star <= LastStarId; star++)
            {
                GUIControl starControl = GetControl(star);
                if (starControl == null || !TextureAvailable(starControl))
                {
                    return false;
                }
            }
            return true;
        }

        // Some shipped skins (DefaultWideHD in MediaPortal 1.39) reference
        // star textures in dialogRating.xml that they do not carry, so the
        // dialog would show no star feedback at all. Fall back to the selection
        // dialog there.
        private static bool TextureAvailable(GUIControl control)
        {
            GUIImage image = control as GUIImage;
            if (image == null)
            {
                return false;
            }
            string texture = image.FileName;
            if (string.IsNullOrEmpty(texture))
            {
                return false;
            }
            if (Path.IsPathRooted(texture))
            {
                return File.Exists(texture);
            }
            string skin = GUIGraphicsContext.Skin;
            if (string.IsNullOrEmpty(skin))
            {
                return true;
            }
            string relative = texture.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            return File.Exists(Path.Combine(Path.Combine(skin, "Media"), relative)) ||
                   File.Exists(Path.Combine(skin, relative));
        }

        internal void Prepare(string heading, string title, int rating)
        {
            accepted = false;
            AllocResources();
            if (rating < 0)
            {
                rating = 0;
            }
            if (rating > 5)
            {
                rating = 5;
            }
            initialRating = rating;
            SetHeading(heading ?? string.Empty);
            SetTitle(title ?? string.Empty);
            NormalizeControlWindowIds();
            EnsureOpaqueBackdrop();
            Rating = rating;
            // The stock dialog also carries the playlist buttons "previous item",
            // "next item" and "Play"; they have no meaning here.
            GUIControl.HideControl(GetID, PreviousItemButtonId);
            GUIControl.HideControl(GetID, NextItemButtonId);
            GUIControl.HideControl(GetID, PlayButtonId);
            RouteFocus();
        }

        // The stock dialog routes remote navigation through the playlist
        // buttons. With 13-15 hidden, GUIControl redirects focus requests along
        // their skin links; on some skins those links loop between the hidden
        // buttons (Titan: 14 -> 15 -> 14 on Down). Wire minus, plus and OK
        // directly instead.
        private void RouteFocus()
        {
            SetNavigation(PlusButtonId, OkButtonId, OkButtonId, MinusButtonId, MinusButtonId);
            SetNavigation(MinusButtonId, OkButtonId, OkButtonId, PlusButtonId, PlusButtonId);
            SetNavigation(OkButtonId, PlusButtonId, MinusButtonId, MinusButtonId, PlusButtonId);
        }

        // The stock dialog dims the window below with a translucent full-screen
        // image (texture and alpha differ per skin), so labels of the active
        // window would still show through behind the dialog. Add an opaque black
        // image as first child of the dialog window: the dialog layer renders
        // after the active window, so nothing of the window below remains
        // visible while the dialog is open.
        private void EnsureOpaqueBackdrop()
        {
            if (GetControl(BackdropControlId) != null)
            {
                return;
            }
            if (string.IsNullOrEmpty(backdropPath))
            {
                backdropPath = Path.Combine(Path.GetTempPath(), "WorldPlaces_rating_backdrop.png");
                using (var bitmap = new System.Drawing.Bitmap(8, 8))
                {
                    using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(System.Drawing.Color.Black);
                    }
                    bitmap.Save(backdropPath, System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            var skin = GUIGraphicsContext.SkinSize;
            int minWidth = skin.Width > 0 ? (skin.Width * 9) / 10 : 1728;
            int minHeight = skin.Height > 0 ? (skin.Height * 9) / 10 : 972;
            int width = 0;
            int height = 0;
            foreach (GUIControl control in Children)
            {
                GUIImage image = control as GUIImage;
                if (image != null && image.Width >= minWidth && image.Height >= minHeight)
                {
                    width = image.Width;
                    height = image.Height;
                    break;
                }
            }
            if (width <= 0 || height <= 0)
            {
                width = 1920;
                height = 1080;
            }
            GUIImage backdrop = new GUIImage(RatingWindowId, BackdropControlId, 0, 0, width, height, backdropPath, 0);
            backdrop.WindowId = RatingWindowId;
            backdrop.ColourDiffuse = 0xFFFFFFFFL;
            Children.Insert(0, backdrop);
            backdrop.AllocResources();
            Log.Info("WorldPlaces: rating dialog backdrop {0}x{1}", width, height);
        }

        // Controls keep the id from the skin file unless it is corrected after
        // loading (buttons use their WindowId for focus and hide messages).
        private void NormalizeControlWindowIds()
        {
            NormalizeControlWindowIds(Children);
        }

        private void NormalizeControlWindowIds(GUIControlCollection controls)
        {
            foreach (GUIControl control in controls)
            {
                control.WindowId = RatingWindowId;
                GUIGroup group = control as GUIGroup;
                if (group != null)
                {
                    NormalizeControlWindowIds(group.Children);
                }
            }
        }

        private void SetNavigation(int controlId, int up, int down, int left, int right)
        {
            GUIControl control = GetControl(controlId);
            if (control != null)
            {
                control.SetNavigation(up, down, left, right);
            }
        }

        public bool Accepted
        {
            get { return accepted; }
        }

        public int InitialRating
        {
            get { return initialRating; }
        }

        protected override void OnClicked(int controlId, GUIControl control, Action.ActionType actionType)
        {
            if (controlId == PreviousItemButtonId || controlId == NextItemButtonId || controlId == PlayButtonId)
            {
                return;
            }
            if (controlId == OkButtonId)
            {
                accepted = true;
            }
            base.OnClicked(controlId, control, actionType);
        }

        public override void OnAction(Action action)
        {
            if (action.wID == Action.ActionType.ACTION_PREVIOUS_MENU ||
                action.wID == Action.ActionType.ACTION_CLOSE_DIALOG ||
                action.wID == Action.ActionType.ACTION_CONTEXT_MENU)
            {
                accepted = false;
                PageDestroy();
                return;
            }
            base.OnAction(action);
        }
    }
}

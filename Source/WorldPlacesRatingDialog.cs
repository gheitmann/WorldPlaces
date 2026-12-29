using System;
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
        private const int OkButtonId = 12;
        private const int PreviousItemButtonId = 15;
        private const int NextItemButtonId = 13;
        private const int PlayButtonId = 14;

        private bool accepted;
        private int initialRating;

        public WorldPlacesRatingDialog()
        {
            GetID = RatingWindowId;
        }

        public override bool Init()
        {
            return Load(GUIGraphicsContext.GetThemedSkinFile(@"\dialogRating.xml"));
        }

        // GUIDialogWindow defaults to delayed load: Load() only stores the file
        // name and no controls exist until OnMessage(WINDOW_INIT) triggers
        // LoadSkin (MediaPortal logs "Missing or invalid file" instead). The
        // dialog is initialized at plugin start, so load the skin immediately.
        public override bool SupportsDelayedLoad
        {
            get { return false; }
        }

        internal void Prepare(string heading, string title, int rating)
        {
            accepted = false;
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
            Rating = rating;
            // The stock dialog also carries the playlist buttons "previous item",
            // "next item" and "Play"; they have no meaning here.
            GUIControl.HideControl(GetID, PreviousItemButtonId);
            GUIControl.HideControl(GetID, NextItemButtonId);
            GUIControl.HideControl(GetID, PlayButtonId);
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

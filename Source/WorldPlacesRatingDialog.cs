using System;
using System.Collections.Generic;
using System.Globalization;
using MediaPortal.Dialogs;
using MediaPortal.GUI.Library;

namespace WorldPlaces
{
    /// <summary>
    /// Rating dialog on the MediaPortal dialog layer (window 79811).
    /// The dialog layer is rendered after the active window, so the labels and
    /// thumbnails of the WorldPlaces facade stay below the dialog background.
    /// Skin layout: WorldPlacesRating.xml next to WorldPlaces.xml.
    /// </summary>
    public class WorldPlacesRatingDialog : GUIDialogWindow
    {
        internal const int RatingWindowId = 79811;
        private const int ListControlId = 60;
        private const int HeadingControlId = 71;

        private readonly List<GUIListItem> rows = new List<GUIListItem>();
        private string headingText = string.Empty;
        private int initialRow;

        public WorldPlacesRatingDialog()
        {
            GetID = RatingWindowId;
        }

        public override bool Init()
        {
            return Load(GUIGraphicsContext.Skin + @"\WorldPlacesRating.xml");
        }

        internal void Prepare(string heading, string noRatingLabel, int selectedRow)
        {
            headingText = heading ?? string.Empty;
            initialRow = selectedRow;
            rows.Clear();
            for (int value = 0; value <= 5; value++)
            {
                GUIListItem item = new GUIListItem(value.ToString(CultureInfo.InvariantCulture) + " / 5");
                item.ItemId = value;
                rows.Add(item);
            }
            GUIListItem none = new GUIListItem(noRatingLabel ?? string.Empty);
            none.ItemId = -1;
            rows.Add(none);
            _selectedLabel = -1;
        }

        protected override void OnPageLoad()
        {
            base.OnPageLoad();
            SetControlLabel(GetID, HeadingControlId, headingText);
            int index = initialRow >= 0 && initialRow < rows.Count ? initialRow : rows.Count - 1;
            GUIListControl list = GetControl(ListControlId) as GUIListControl;
            if (list != null)
            {
                list.Clear();
                for (int i = 0; i < rows.Count; i++)
                {
                    GUIListItem item = new GUIListItem(rows[i].Label);
                    item.ItemId = rows[i].ItemId;
                    list.Add(item);
                }
                list.SelectedListItemIndex = index;
            }
            UpdateStars(index);
        }

        public override void OnAction(MediaPortal.GUI.Library.Action action)
        {
            MediaPortal.GUI.Library.Action.ActionType type = action.wID;
            if (type == MediaPortal.GUI.Library.Action.ActionType.ACTION_SHOW_ACTIONMENU)
            {
                _selectedLabel = -1;
                PageDestroy();
                return;
            }
            if (type == MediaPortal.GUI.Library.Action.ActionType.ACTION_PREVIOUS_MENU ||
                type == MediaPortal.GUI.Library.Action.ActionType.ACTION_CLOSE_DIALOG ||
                type == MediaPortal.GUI.Library.Action.ActionType.ACTION_CONTEXT_MENU)
            {
                _selectedLabel = -1;
                base.OnAction(action);
                return;
            }
            base.OnAction(action);
            if (_running)
            {
                UpdateStarsFromSelection();
            }
        }

        public override bool OnMessage(GUIMessage message)
        {
            if (message.Message == GUIMessage.MessageType.GUI_MSG_CLICKED &&
                message.SenderControlId == ListControlId &&
                message.Param1 == (int)MediaPortal.GUI.Library.Action.ActionType.ACTION_SELECT_ITEM)
            {
                GUIListControl list = GetControl(ListControlId) as GUIListControl;
                int index = list != null ? list.SelectedListItemIndex : -1;
                _selectedLabel = index >= 0 && index < rows.Count ? index : -1;
                PageDestroy();
                return true;
            }
            return base.OnMessage(message);
        }

        private void UpdateStarsFromSelection()
        {
            GUIListControl list = GetControl(ListControlId) as GUIListControl;
            if (list == null)
            {
                return;
            }
            UpdateStars(list.SelectedListItemIndex);
        }

        // Row 0 to 5 = value 0 to 5, row 6 ("no rating") shows no star.
        private void UpdateStars(int index)
        {
            WorldPlacesWindow window = WorldPlacesWindow.Current;
            if (window == null)
            {
                return;
            }
            window.SetRatingStars(index >= 0 && index <= 5 ? index : 0);
        }
    }
}

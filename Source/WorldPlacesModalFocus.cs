using System;
using System.Reflection;
using System.Windows.Forms;
using MediaPortal.GUI.Library;

namespace WorldPlaces
{
    /// <summary>
    /// MediaPortal keeps the foreground while "Always on top" is enabled: its
    /// render loop calls Activate() for the main window on every idle pass as
    /// soon as another window of the process has the focus
    /// (D3D.FullRender: "if (ActiveForm != this && _alwaysOnTop) Activate();").
    /// A modal settings dialog opened from the plugin is then deactivated before
    /// it can receive a mouse click or a key. Suspend that behaviour for the
    /// lifetime of the dialog and restore both values afterwards.
    /// </summary>
    internal sealed class WorldPlacesModalFocus : IDisposable
    {
        private readonly Form mainForm;
        private readonly FieldInfo alwaysOnTopField;
        private readonly bool previousAlwaysOnTop;
        private readonly bool previousTopMost;

        private WorldPlacesModalFocus(Form mainForm, FieldInfo alwaysOnTopField, bool previousAlwaysOnTop, bool previousTopMost)
        {
            this.mainForm = mainForm;
            this.alwaysOnTopField = alwaysOnTopField;
            this.previousAlwaysOnTop = previousAlwaysOnTop;
            this.previousTopMost = previousTopMost;
        }

        internal static WorldPlacesModalFocus Suspend()
        {
            try
            {
                Form main = GUIGraphicsContext.form;
                if (main == null || main.IsDisposed)
                {
                    return null;
                }
                FieldInfo field = null;
                bool previousAlwaysOnTop = false;
                for (Type type = main.GetType(); type != null && field == null; type = type.BaseType)
                {
                    FieldInfo candidate = type.GetField("_alwaysOnTop",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    if (candidate != null && candidate.FieldType == typeof(bool))
                    {
                        field = candidate;
                    }
                }
                if (field != null)
                {
                    previousAlwaysOnTop = (bool)field.GetValue(main);
                    if (previousAlwaysOnTop)
                    {
                        field.SetValue(main, false);
                    }
                }
                bool previousTopMost = main.TopMost;
                if (previousTopMost)
                {
                    main.TopMost = false;
                }
                return new WorldPlacesModalFocus(main, field, previousAlwaysOnTop, previousTopMost);
            }
            catch
            {
                return null;
            }
        }

        public void Dispose()
        {
            try
            {
                if (alwaysOnTopField != null && previousAlwaysOnTop)
                {
                    alwaysOnTopField.SetValue(mainForm, true);
                }
                mainForm.TopMost = previousTopMost;
            }
            catch
            {
            }
        }
    }
}

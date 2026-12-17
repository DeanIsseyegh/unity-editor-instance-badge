using UnityEditor;
using UnityEngine;

namespace CavalierGameStudios.Editor
{
    /// <summary>
    /// The settings window of <see cref="EditorInstanceBadge"/>. It opens from
    /// Tools > Editor Instance Badge > Settings, or by clicking the badge on the toolbar.
    /// </summary>
    internal sealed class EditorInstanceBadgeWindow : EditorWindow
    {
        private const string _Title = "Editor Instance Badge";
        private const float _LabelWidth = 190f;
        private const int _Padding = 10;

        private static readonly Vector2 _size = new Vector2(500f, 290f);
        private static GUIStyle _contentStyle;

        internal static void Open()
        {
            if (HasOpenInstances<EditorInstanceBadgeWindow>())
            {
                FocusWindowIfItsOpen<EditorInstanceBadgeWindow>();
                return;
            }

            Rect mainWindow = EditorGUIUtility.GetMainWindowPosition();
            var position = new Rect(
                mainWindow.x + (mainWindow.width - _size.x) * 0.5f,
                mainWindow.y + (mainWindow.height - _size.y) * 0.5f,
                _size.x,
                _size.y);

            var window = CreateInstance<EditorInstanceBadgeWindow>();
            window.titleContent = new GUIContent(_Title);
            window.minSize = _size;
            window.position = position;
            window.ShowUtility();
            // Showing a utility window restores the size it had last time, so it is set again afterwards.
            window.position = position;
        }

        /// <summary>
        /// For when the settings change from the menu while the window is open.
        /// </summary>
        internal static void RepaintIfOpen()
        {
            if (!HasOpenInstances<EditorInstanceBadgeWindow>())
            {
                return;
            }

            foreach (EditorInstanceBadgeWindow window in Resources.FindObjectsOfTypeAll<EditorInstanceBadgeWindow>())
            {
                window.Repaint();
            }
        }

        private void OnGUI()
        {
            _contentStyle ??= new GUIStyle { padding = new RectOffset(_Padding, _Padding, _Padding, _Padding) };

            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = _LabelWidth;
            using (new EditorGUILayout.VerticalScope(_contentStyle))
            {
                EditorInstanceBadge.DrawSettingsGUI();
            }

            EditorGUIUtility.labelWidth = previousLabelWidth;
        }
    }
}

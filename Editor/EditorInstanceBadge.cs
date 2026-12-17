using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CavalierGameStudios.Editor
{
    /// <summary>
    /// Marks this checkout's editor so that several copies of the project open at once can be told apart.
    /// It can show a label and a colour on the main toolbar, and put the label at the front of the window
    /// title (which is what the taskbar and Alt+Tab show).
    ///
    /// It is off until it is turned on in Tools > Editor Instance Badge, and it does nothing while it is off.
    /// The settings are saved in UserSettings/, which is not version controlled, so they belong to one
    /// person's one checkout and nobody else on the team is affected.
    /// </summary>
    [InitializeOnLoad]
    internal static class EditorInstanceBadge
    {
        private const string _MenuRoot = "Tools/Editor Instance Badge/";
        private const string _EnabledMenu = _MenuRoot + "Enabled";
        private const string _LabelNoneMenu = _MenuRoot + "Label/None";
        private const string _LabelRepositoryFolderMenu = _MenuRoot + "Label/Repository Folder";
        private const string _LabelCustomMenu = _MenuRoot + "Label/Custom...";
        private const string _UseColourMenu = _MenuRoot + "Use Colour";
        private const string _ShowInWindowTitleMenu = _MenuRoot + "Show Label in Window Title";
        private const string _SettingsMenu = _MenuRoot + "Settings...";
        // A gap of more than ten between priorities draws a separator.
        private const int _EnabledMenuPriority = 2000;
        private const int _OptionsMenuPriority = 2020;
        private const int _SettingsMenuPriority = 2040;

        private const string _SettingsFileName = "EditorInstanceBadge.json";
        private const string _BadgeName = "EditorInstanceBadge";
        private const string _StripName = "EditorInstanceBadgeStrip";
        private const string _ToolbarTypeName = "UnityEditor.Toolbar";
        private const string _ToolbarLeftZoneName = "ToolbarZoneLeftAlign";
        private const float _StripHeight = 3f;
        private const double _AttachRetrySeconds = 1.0;

        private static readonly Color _neutralBadgeColour = new Color(0.5f, 0.5f, 0.5f, 0.3f);

        private static readonly Color[] _defaultColours =
        {
            new Color32(0xE5, 0x48, 0x4D, 0xFF), // red
            new Color32(0x00, 0x90, 0xFF, 0xFF), // blue
            new Color32(0x30, 0xA4, 0x6C, 0xFF), // green
            new Color32(0xF7, 0x6B, 0x15, 0xFF), // orange
            new Color32(0x8E, 0x4E, 0xC6, 0xFF), // violet
            new Color32(0xFF, 0xC5, 0x3D, 0xFF), // amber
            new Color32(0x12, 0xA5, 0x94, 0xFF), // teal
            new Color32(0xE9, 0x3D, 0x82, 0xFF), // pink
        };

        private enum LabelSource
        {
            None = 0,
            RepositoryFolder = 1,
            Custom = 2,
        }

        [Serializable]
        private sealed class Settings
        {
            public bool enabled;
            public LabelSource labelSource = LabelSource.RepositoryFolder;
            public string customLabel = string.Empty;
            public bool useColour = true;
            public Color colour;
            public bool showInWindowTitle = true;
        }

        private static Settings _settings;
        private static bool _active;
        private static string _repositoryFolderName;
        private static Label _badge;
        private static VisualElement _strip;
        private static double _nextAttachAttempt;

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        private static string SettingsFilePath => Path.Combine(ProjectRoot, "UserSettings", _SettingsFileName);
        private static string RepositoryFolderName => _repositoryFolderName ??= FindRepositoryFolderName();

        private static string CurrentLabel => _settings.labelSource switch
        {
            LabelSource.RepositoryFolder => RepositoryFolderName,
            LabelSource.Custom => _settings.customLabel?.Trim() ?? string.Empty,
            _ => string.Empty,
        };

        static EditorInstanceBadge()
        {
            _settings = LoadSettings();
            if (!_settings.enabled || Application.isBatchMode)
            {
                return;
            }

            SetActive(true);
            // The main window may not exist yet when the editor is starting up.
            EditorApplication.delayCall += EditorApplication.UpdateMainWindowTitle;
        }

        /// <summary>
        /// While inactive nothing is hooked into the editor at all.
        /// </summary>
        private static void SetActive(bool active)
        {
            if (_active == active)
            {
                return;
            }

            _active = active;
            if (active)
            {
                EditorApplication.updateMainWindowTitle += OnUpdateMainWindowTitle;
                EditorApplication.update += OnEditorUpdate;
            }
            else
            {
                EditorApplication.updateMainWindowTitle -= OnUpdateMainWindowTitle;
                EditorApplication.update -= OnEditorUpdate;
                RemoveToolbarElements();
            }
        }

        private static void OnUpdateMainWindowTitle(ApplicationTitleDescriptor descriptor)
        {
            string label = CurrentLabel;
            if (_settings.showInWindowTitle && label.Length > 0)
            {
                descriptor.title = $"[{label}] {descriptor.title}";
            }
        }

        /// <summary>
        /// The toolbar rebuilds its contents on a domain reload and on a layout change, which drops our elements,
        /// so this keeps checking that they are still there.
        /// </summary>
        private static void OnEditorUpdate()
        {
            if (_strip != null && _strip.panel != null)
            {
                return;
            }

            if (EditorApplication.timeSinceStartup < _nextAttachAttempt)
            {
                return;
            }

            _nextAttachAttempt = EditorApplication.timeSinceStartup + _AttachRetrySeconds;
            AttachToolbarElements();
        }

        private static void AttachToolbarElements()
        {
            VisualElement root = FindToolbarRoot();
            if (root == null)
            {
                return;
            }

            RemoveToolbarElements();
            root.Q(_BadgeName)?.RemoveFromHierarchy();
            root.Q(_StripName)?.RemoveFromHierarchy();

            _strip = new VisualElement { name = _StripName, pickingMode = PickingMode.Ignore };
            _strip.style.position = Position.Absolute;
            _strip.style.left = 0f;
            _strip.style.right = 0f;
            _strip.style.bottom = 0f;
            _strip.style.height = _StripHeight;
            root.Add(_strip);

            VisualElement leftZone = root.Q(_ToolbarLeftZoneName);
            if (leftZone != null)
            {
                _badge = new Label { name = _BadgeName };
                _badge.style.alignSelf = Align.Center;
                _badge.style.flexShrink = 0f;
                _badge.style.minWidth = 22f;
                _badge.style.minHeight = 18f;
                _badge.style.marginLeft = 6f;
                _badge.style.paddingLeft = 8f;
                _badge.style.paddingRight = 8f;
                _badge.style.paddingTop = 2f;
                _badge.style.paddingBottom = 2f;
                _badge.style.borderTopLeftRadius = 3f;
                _badge.style.borderTopRightRadius = 3f;
                _badge.style.borderBottomLeftRadius = 3f;
                _badge.style.borderBottomRightRadius = 3f;
                _badge.style.unityFontStyleAndWeight = FontStyle.Bold;
                _badge.style.unityTextAlign = TextAnchor.MiddleCenter;
                _badge.AddManipulator(new Clickable(EditorInstanceBadgeWindow.Open));
                leftZone.Add(_badge);
            }

            RefreshToolbarElements();
        }

        private static void RemoveToolbarElements()
        {
            _badge?.RemoveFromHierarchy();
            _strip?.RemoveFromHierarchy();
            _badge = null;
            _strip = null;
        }

        /// <summary>
        /// Label and colour: a coloured badge with the label, and the strip. Colour only: a blank coloured badge
        /// and the strip. Label only: a plain badge with the label and no strip.
        /// </summary>
        private static void RefreshToolbarElements()
        {
            string label = CurrentLabel;
            bool useColour = _settings.useColour;

            if (_strip != null)
            {
                _strip.style.backgroundColor = _settings.colour;
                _strip.style.display = useColour ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (_badge != null)
            {
                _badge.text = label;
                _badge.tooltip = $"{ProjectRoot}\nClick to change this checkout's badge.";
                _badge.style.backgroundColor = useColour ? _settings.colour : _neutralBadgeColour;
                _badge.style.color = useColour
                    ? new StyleColor(GetReadableTextColour(_settings.colour))
                    : new StyleColor(StyleKeyword.Null);
                _badge.style.display = label.Length > 0 || useColour ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>
        /// Unity 6.0 has no public way to add to the main toolbar, so this reaches into the internal Toolbar view.
        /// If a later Unity changes it, this returns null and only the window title is marked.
        /// </summary>
        private static VisualElement FindToolbarRoot()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            Type toolbarType = typeof(EditorApplication).Assembly.GetType(_ToolbarTypeName);
            if (toolbarType == null)
            {
                return null;
            }

            var toolbar = toolbarType.GetField("get", flags)?.GetValue(null) as UnityEngine.Object;
            if (toolbar == null)
            {
                UnityEngine.Object[] toolbars = Resources.FindObjectsOfTypeAll(toolbarType);
                toolbar = toolbars.Length > 0 ? toolbars[0] : null;
            }

            if (toolbar == null)
            {
                return null;
            }

            return toolbarType.GetField("m_Root", flags)?.GetValue(toolbar) as VisualElement;
        }

        private static void ApplySettings()
        {
            SetActive(_settings.enabled);
            RefreshToolbarElements();
            EditorApplication.UpdateMainWindowTitle();
        }

        private static Settings CreateDefaultSettings()
        {
            return new Settings { colour = GetDefaultColour() };
        }

        private static Settings LoadSettings()
        {
            Settings settings = CreateDefaultSettings();
            string path = SettingsFilePath;
            if (!File.Exists(path))
            {
                return settings;
            }

            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(path), settings);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Editor Instance Badge: could not read '{path}', so it stays off. {exception.Message}");
                settings = CreateDefaultSettings();
            }

            return settings;
        }

        private static void SaveSettings()
        {
            string path = SettingsFilePath;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonUtility.ToJson(_settings, true));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Editor Instance Badge: could not save '{path}'. {exception.Message}");
            }
        }

        /// <summary>
        /// The name of the working copy's root folder (the nearest folder at or above the project that holds .svn
        /// or .git), because the project folder itself has the same name in every checkout.
        /// </summary>
        private static string FindRepositoryFolderName()
        {
            var projectDirectory = new DirectoryInfo(ProjectRoot);
            for (DirectoryInfo directory = projectDirectory; directory != null; directory = directory.Parent)
            {
                // A git worktree or submodule has a .git file rather than a folder.
                string git = Path.Combine(directory.FullName, ".git");
                if (Directory.Exists(Path.Combine(directory.FullName, ".svn")) || Directory.Exists(git) || File.Exists(git))
                {
                    return directory.Name;
                }
            }

            return projectDirectory.Name;
        }

        private static Color GetDefaultColour()
        {
            // FNV-1a rather than string.GetHashCode, so a checkout gets the same colour in every editor session.
            string path = ProjectRoot.Replace('\\', '/').ToLowerInvariant();
            uint hash = 2166136261;
            foreach (char character in path)
            {
                hash = unchecked((hash ^ (uint)character) * 16777619u);
            }

            return _defaultColours[hash % (uint)_defaultColours.Length];
        }

        private static Color GetReadableTextColour(Color background)
        {
            float luminance = 0.299f * background.r + 0.587f * background.g + 0.114f * background.b;
            return luminance > 0.6f ? Color.black : Color.white;
        }

        private static void CommitSettings()
        {
            SaveSettings();
            ApplySettings();
            EditorInstanceBadgeWindow.RepaintIfOpen();
        }

        [MenuItem(_EnabledMenu, false, _EnabledMenuPriority)]
        private static void ToggleEnabled()
        {
            _settings.enabled = !_settings.enabled;
            CommitSettings();
        }

        [MenuItem(_EnabledMenu, true)]
        private static bool ValidateToggleEnabled()
        {
            Menu.SetChecked(_EnabledMenu, _settings.enabled);
            return true;
        }

        [MenuItem(_LabelNoneMenu, false, _OptionsMenuPriority)]
        private static void SetLabelNone() => SetLabelSource(LabelSource.None);

        [MenuItem(_LabelNoneMenu, true)]
        private static bool ValidateSetLabelNone() => ValidateLabelSource(_LabelNoneMenu, LabelSource.None);

        [MenuItem(_LabelRepositoryFolderMenu, false, _OptionsMenuPriority + 1)]
        private static void SetLabelRepositoryFolder() => SetLabelSource(LabelSource.RepositoryFolder);

        [MenuItem(_LabelRepositoryFolderMenu, true)]
        private static bool ValidateSetLabelRepositoryFolder() => ValidateLabelSource(_LabelRepositoryFolderMenu, LabelSource.RepositoryFolder);

        /// <summary>
        /// Also opens the settings window, which is where the custom text is typed.
        /// </summary>
        [MenuItem(_LabelCustomMenu, false, _OptionsMenuPriority + 2)]
        private static void SetLabelCustom()
        {
            SetLabelSource(LabelSource.Custom);
            EditorInstanceBadgeWindow.Open();
        }

        [MenuItem(_LabelCustomMenu, true)]
        private static bool ValidateSetLabelCustom() => ValidateLabelSource(_LabelCustomMenu, LabelSource.Custom);

        [MenuItem(_UseColourMenu, false, _OptionsMenuPriority + 3)]
        private static void ToggleUseColour()
        {
            _settings.useColour = !_settings.useColour;
            CommitSettings();
        }

        [MenuItem(_UseColourMenu, true)]
        private static bool ValidateToggleUseColour()
        {
            Menu.SetChecked(_UseColourMenu, _settings.useColour);
            return _settings.enabled;
        }

        [MenuItem(_ShowInWindowTitleMenu, false, _OptionsMenuPriority + 4)]
        private static void ToggleShowInWindowTitle()
        {
            _settings.showInWindowTitle = !_settings.showInWindowTitle;
            CommitSettings();
        }

        [MenuItem(_ShowInWindowTitleMenu, true)]
        private static bool ValidateToggleShowInWindowTitle()
        {
            Menu.SetChecked(_ShowInWindowTitleMenu, _settings.showInWindowTitle);
            return _settings.enabled && _settings.labelSource != LabelSource.None;
        }

        [MenuItem(_SettingsMenu, false, _SettingsMenuPriority)]
        private static void OpenSettingsWindow() => EditorInstanceBadgeWindow.Open();

        private static void SetLabelSource(LabelSource labelSource)
        {
            _settings.labelSource = labelSource;
            CommitSettings();
        }

        private static bool ValidateLabelSource(string menuPath, LabelSource labelSource)
        {
            Menu.SetChecked(menuPath, _settings.labelSource == labelSource);
            return _settings.enabled;
        }

        /// <summary>
        /// The body of <see cref="EditorInstanceBadgeWindow"/>.
        /// </summary>
        internal static void DrawSettingsGUI()
        {
            EditorGUILayout.HelpBox(
                "Tells this copy of the project apart from other copies open at the same time.\n"
                + $"Saved in UserSettings/{_SettingsFileName}, which is not version controlled, so it only affects this checkout on this machine.",
                MessageType.Info);
            EditorGUILayout.LabelField("Project", ProjectRoot);
            EditorGUILayout.Space();

            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enabled", _settings.enabled);
            LabelSource labelSource = _settings.labelSource;
            string customLabel = _settings.customLabel;
            bool useColour = _settings.useColour;
            Color colour = _settings.colour;
            bool showInWindowTitle = _settings.showInWindowTitle;

            using (new EditorGUI.DisabledScope(!enabled))
            {
                string[] labelOptions = { "None", $"Repository Folder ({RepositoryFolderName})", "Custom" };
                labelSource = (LabelSource)EditorGUILayout.Popup("Label", (int)labelSource, labelOptions);
                if (labelSource == LabelSource.Custom)
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        customLabel = EditorGUILayout.TextField("Custom Label", customLabel);
                    }
                }

                using (new EditorGUI.DisabledScope(labelSource == LabelSource.None))
                {
                    showInWindowTitle = EditorGUILayout.Toggle("Show Label in Window Title", showInWindowTitle);
                }

                useColour = EditorGUILayout.Toggle("Use Colour", useColour);
                if (useColour)
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        colour = EditorGUILayout.ColorField(new GUIContent("Colour"), colour, true, false, false);
                    }
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                _settings.enabled = enabled;
                _settings.labelSource = labelSource;
                _settings.customLabel = customLabel;
                _settings.useColour = useColour;
                _settings.colour = colour;
                _settings.showInWindowTitle = showInWindowTitle;
                CommitSettings();
            }

            if (enabled && !useColour && CurrentLabel.Length == 0)
            {
                EditorGUILayout.HelpBox("There is nothing to show: pick a label, a colour or both.", MessageType.Warning);
            }

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!enabled))
            {
                if (GUILayout.Button("Reset Label and Colour", GUILayout.Width(170f)))
                {
                    _settings = CreateDefaultSettings();
                    _settings.enabled = enabled;
                    SaveSettings();
                    ApplySettings();
                    GUI.FocusControl(null);
                }
            }
        }
    }
}

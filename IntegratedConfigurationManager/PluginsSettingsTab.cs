using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BepInEx.Configuration;
using ConfigurationManager;
using EFT.InputSystem;
using EFT.Settings;
using EFT.UI;
using EFT.UI.Settings;
using IntegratedConfigurationManager.Rows;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IntegratedConfigurationManager
{
    public class PluginsSettingsTab : SettingsTab
    {
        private static string _lastPluginGuid;

        private DropDownBox _picker;
        private Action _unsubscribePicker;
        private RectTransform _content;
        private ScrollRect _scroll;
        private RowTemplates _templates;

        private static string _search = string.Empty;
        private static bool _expandAll;
        private static bool _searchPluginOnly;

        private const float SearchDelay = 0.3f;
        private const float PluginHeaderFontBoost = 4f;

        private List<PluginEntry> _plugins = new List<PluginEntry>();
        private List<PluginEntry> _displayed = new List<PluginEntry>();
        private readonly Dictionary<string, RectTransform> _pluginAnchors = new Dictionary<string, RectTransform>();

        private readonly List<SettingRow> _rows = new List<SettingRow>();
        private readonly Dictionary<ConfigEntryBase, SettingRow> _rowsByEntry = new Dictionary<ConfigEntryBase, SettingRow>();
        private readonly List<ConfigFile> _watchedFiles = new List<ConfigFile>();

        private ConfigurationManager.ConfigurationManager _cm;

        private TabToolbar _toolbar;
        private float _searchDueAt = -1f;
        private int _searchEndedFrame = -10;

        private static bool Searching
        {
            get { return ConfigSource.SplitSearch(_search).Length > 0; }
        }

        internal void Init(DropDownBox picker, RectTransform content, ScrollRect scroll, RowTemplates templates, TabToolbar toolbar)
        {
            _picker = picker;
            _content = content;
            _scroll = scroll;
            _templates = templates;
            _toolbar = toolbar;
            _unsubscribePicker = _picker.OnValueChanged.Subscribe(OnPluginPicked);

            if (_toolbar != null)
            {
                _toolbar.Search.SetTextWithoutNotify(_search);
                _toolbar.Search.onValueChanged.AddListener(OnSearchTyped);
                _toolbar.Search.onEndEdit.AddListener(OnSearchEndEdit);
                _toolbar.Advanced.Bind(OnAdvancedToggled);
                _toolbar.PluginOnly.Bind(OnPluginOnlyToggled);
                _toolbar.Clear.OnClick.AddListener(ClearSearch);
                _toolbar.ExpandAll.OnClick.AddListener(ToggleExpandAll);
                _toolbar.OpenLog.OnClick.AddListener(OpenLog);
            }

            _cm = ConfigSource.GetCm();
            if (_cm != null)
            {
                _cm.DisplayingWindowChanged += OnCmWindowChanged;
            }
        }

        public override void OnTabSelected()
        {
            RefreshPicker();
        }

        private void Update()
        {
            if (_searchDueAt >= 0f && Time.unscaledTime >= _searchDueAt)
            {
                _searchDueAt = -1f;
                ShowCurrentView();
            }
        }

        private void OnSearchTyped(string text)
        {
            _search = text ?? string.Empty;
            _searchDueAt = Time.unscaledTime + SearchDelay;
        }

        private void OnSearchEndEdit(string text)
        {
            _searchEndedFrame = Time.frameCount;
            _search = text ?? string.Empty;
            if (_searchDueAt >= 0f)
            {
                _searchDueAt = -1f;
                ShowCurrentView();
            }
        }

        private void ClearSearch()
        {
            _searchDueAt = -1f;
            bool changed = _search.Length > 0;
            _search = string.Empty;
            if (_toolbar != null)
            {
                _toolbar.Search.SetTextWithoutNotify(string.Empty);
            }
            if (changed)
            {
                ShowCurrentView();
            }
        }

        private void ToggleExpandAll()
        {
            _expandAll = !_expandAll;
            ShowCurrentView();
        }

        private void OnAdvancedToggled(bool value)
        {
            if (value == ConfigSource.ShowAdvanced())
            {
                return;
            }
            ConfigSource.SetShowAdvanced(value);
            RefreshPicker();
        }

        private void OnPluginOnlyToggled(bool value)
        {
            if (value == _searchPluginOnly)
            {
                return;
            }
            _searchPluginOnly = value;
            if (Searching)
            {
                ShowCurrentView();
            }
            else
            {
                UpdateToolbar();
            }
        }

        private void OpenLog()
        {
            try
            {
                ConfigSource.OpenLog();
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("couldn't open the log: " + ex.Message);
            }
        }

        private void UpdateToolbar()
        {
            if (_toolbar == null)
            {
                return;
            }
            bool searching = Searching;
            _toolbar.Advanced.UpdateValue(ConfigSource.ShowAdvanced(), false);
            TabToolbar.SetEnabled(_toolbar.AdvancedGroup, !searching);
            _toolbar.PluginOnly.UpdateValue(_searchPluginOnly, false);
            TabToolbar.SetEnabled(_toolbar.PickerGroup, (!searching || _searchPluginOnly) && _plugins.Count > 0);
            _toolbar.ExpandAll.Interactable = !searching;
            _toolbar.Clear.Interactable = _search.Length > 0;
            TabToolbar.SetButtonText(_toolbar.ExpandAll, _expandAll ? TabToolbar.CollapseText : TabToolbar.ExpandText);
        }

        private void RefreshPicker()
        {
            try
            {
                _plugins = ConfigSource.Collect();
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("couldn't read the plugin list from Configuration Manager: " + ex);
                _plugins = new List<PluginEntry>();
            }

            List<string> names = new List<string>();
            int selected = 0;
            for (int i = 0; i < _plugins.Count; i++)
            {
                names.Add(_plugins[i].DisplayName);
                if (_plugins[i].Info.GUID == _lastPluginGuid)
                {
                    selected = i;
                }
            }

            _picker.Show(names);
            if (_plugins.Count == 0)
            {
                _picker.SetLabelText(string.Empty);
            }
            else
            {
                _picker.UpdateValue(selected, false);
                _lastPluginGuid = _plugins[selected].Info.GUID;
            }
            ShowCurrentView();
        }

        private void OnPluginPicked(int index)
        {
            if (index < 0 || index >= _plugins.Count)
            {
                return;
            }
            PluginEntry plugin = _plugins[index];
            _lastPluginGuid = plugin.Info.GUID;
            if (Searching)
            {
                if (_searchPluginOnly)
                {
                    ShowCurrentView();
                }
                return;
            }
            if (_expandAll)
            {
                ScrollTo(plugin.Info.GUID);
                return;
            }
            ShowPlugins(new List<PluginEntry> { plugin }, false);
        }

        // picks between the single plugin view, every plugin at once, and search results
        private void ShowCurrentView()
        {
            if (Searching)
            {
                List<PluginEntry> found;
                try
                {
                    found = ConfigSource.Collect(_search);
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError("search failed: " + ex);
                    found = new List<PluginEntry>();
                }
                if (_searchPluginOnly)
                {
                    // the picker already names the plugin, so no plugin header
                    found = found.FindAll(delegate (PluginEntry p) { return p.Info.GUID == _lastPluginGuid; });
                    ShowPlugins(found, false);
                }
                else
                {
                    ShowPlugins(found, true);
                }
            }
            else if (_expandAll)
            {
                ShowPlugins(_plugins, true);
                if (_lastPluginGuid != null)
                {
                    ScrollTo(_lastPluginGuid);
                }
            }
            else
            {
                PluginEntry plugin = null;
                foreach (PluginEntry candidate in _plugins)
                {
                    if (candidate.Info.GUID == _lastPluginGuid)
                    {
                        plugin = candidate;
                        break;
                    }
                }
                if (plugin == null && _plugins.Count > 0)
                {
                    plugin = _plugins[0];
                }
                ShowPlugins(plugin != null ? new List<PluginEntry> { plugin } : new List<PluginEntry>(), false);
            }
            UpdateToolbar();
        }

        private void ScrollTo(string guid)
        {
            RectTransform target;
            if (!_pluginAnchors.TryGetValue(guid, out target) || target == null)
            {
                return;
            }
            RectTransform viewport = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
            float scrollable = _content.rect.height - viewport.rect.height;
            if (scrollable <= 0f)
            {
                return;
            }
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float fromTop = _content.rect.yMax - _content.InverseTransformPoint(corners[1]).y;
            _scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(fromTop / scrollable);
        }

        private void ShowPlugins(List<PluginEntry> plugins, bool pluginHeaders)
        {
            if (plugins.Count == 1 && !Searching)
            {
                _lastPluginGuid = plugins[0].Info.GUID;
            }
            ClearRows();
            _displayed = plugins;
            SearchHighlight.SetTerms(Searching ? ConfigSource.SplitSearch(_search) : null);

            int skipped = 0;
            Transform lastSection = null;
            foreach (PluginEntry plugin in plugins)
            {
                bool showHeaders = plugin.Categories.Count > 1 || !ConfigSource.HideSingleSections();
                bool firstSection = true;

                foreach (CategoryEntry category in plugin.Categories)
                {
                    Transform section = Object.Instantiate(_templates.Section, _content, false).transform;
                    lastSection = section;

                    if (firstSection)
                    {
                        firstSection = false;
                        _pluginAnchors[plugin.Info.GUID] = (RectTransform)section;
                        if (pluginHeaders)
                        {
                            GameObject pluginHeader = Object.Instantiate(_templates.Header, section, false);
                            TextMeshProUGUI pluginText = pluginHeader.transform.Find("Text").GetComponent<TextMeshProUGUI>();
                            pluginText.richText = true;
                            pluginText.text = SearchHighlight.Apply(plugin.DisplayName);
                            pluginText.fontSize += PluginHeaderFontBoost;
                        }
                    }

                    if (showHeaders && !string.IsNullOrEmpty(category.Name))
                    {
                        GameObject header = Object.Instantiate(_templates.Header, section, false);
                        TextMeshProUGUI headerText = header.transform.Find("Text").GetComponent<TextMeshProUGUI>();
                        headerText.richText = true;
                        headerText.text = SearchHighlight.Apply(category.Name);
                    }

                    foreach (SettingEntryBase setting in category.Settings)
                    {
                        SettingRow row;
                        int childrenBefore = section.childCount;
                        try
                        {
                            row = CreateRow(setting, section);
                        }
                        catch (Exception ex)
                        {
                            string details = ex.ToString();
                            if (details.Length > 6000)
                            {
                                details = details.Substring(0, 6000) + "\n...";
                            }
                            Plugin.Log.LogError("couldn't draw " + plugin.Info.GUID + " [" + setting.Category + "] " + setting.DispName + ": " + details);
                            row = null;

                            for (int i = section.childCount - 1; i >= childrenBefore; i--)
                            {
                                GameObject broken = section.GetChild(i).gameObject;
                                broken.SetActive(false);
                                Object.Destroy(broken);
                            }
                        }
                        if (row == null)
                        {
                            skipped++;
                            continue;
                        }
                        _rows.Add(row);
                        if (row.Entry != null)
                        {
                            _rowsByEntry[row.Entry] = row;
                            WatchFile(row.Entry.ConfigFile);
                        }
                    }

                }
            }
            if (lastSection != null)
            {
                lastSection.Find("Separator").gameObject.SetActive(false);
            }

            if (skipped > 0)
            {
                string what = plugins.Count == 1 ? plugins[0].DisplayName : plugins.Count + " plugins";
                Plugin.Log.LogWarning(what + ": " + skipped + " settings couldn't be drawn, they're still editable in F12");
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            _scroll.verticalNormalizedPosition = 1f;
        }

        private SettingRow CreateRow(SettingEntryBase setting, Transform section)
        {
            ConfigEntryBase entry = ConfigSource.GetEntry(setting);
            Type type = setting.SettingType;

            if (setting.CustomDrawer != null || setting.CustomHotkeyDrawer != null)
            {
                return ReadOnly(setting, entry, section);
            }

            if (setting.ShowRangeAsPercent.HasValue && setting.AcceptableValueRange.Key != null)
            {
                SliderRow slider = new SliderRow(Object.Instantiate(_templates.Slider, section, false), setting, entry);
                _children.Add(slider.Slider);
                return slider;
            }

            if (setting.AcceptableValues != null)
            {
                return new DropdownRow(Object.Instantiate(_templates.Dropdown, section, false), setting, entry);
            }

            if (type == typeof(bool))
            {
                return new ToggleRow(Object.Instantiate(_templates.Toggle, section, false), setting, entry);
            }
            if (type == typeof(KeyboardShortcut) || type == typeof(KeyCode))
            {
                return new KeybindRow(Object.Instantiate(_templates.Keybind, section, false), setting, entry, this, _templates.KeySetColor, _templates.KeyEmptyColor);
            }
            if (type == typeof(Color) || type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4) || type == typeof(Quaternion))
            {
                return ReadOnly(setting, entry, section);
            }

            if (type.IsEnum)
            {
                if (type.IsDefined(typeof(FlagsAttribute), false))
                {
                    return ReadOnly(setting, entry, section);
                }
                return new DropdownRow(Object.Instantiate(_templates.Dropdown, section, false), setting, entry);
            }

            if (setting.ObjToStr != null && setting.StrToObj != null)
            {
                return new TextRow(Object.Instantiate(_templates.Text, section, false), setting, entry);
            }

            return ReadOnly(setting, entry, section);
        }

        private SettingRow ReadOnly(SettingEntryBase setting, ConfigEntryBase entry, Transform section)
        {
            return new ReadOnlyRow(Object.Instantiate(_templates.Text, section, false), setting, entry);
        }

        private void WatchFile(ConfigFile file)
        {
            if (file == null || _watchedFiles.Contains(file))
            {
                return;
            }
            file.SettingChanged += OnSettingChanged;
            file.ConfigReloaded += OnConfigReloaded;
            _watchedFiles.Add(file);
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs e)
        {
            SettingRow row;
            if (!_rowsByEntry.TryGetValue(e.ChangedSetting, out row))
            {
                return;
            }
            object pending;
            if (PendingEdits.TryGet(row.Entry, out pending))
            {
                return;
            }
            row.Refresh();
        }

        private void OnConfigReloaded(object sender, EventArgs e)
        {
            foreach (SettingRow row in _rows)
            {
                object pending;
                if (row.Entry == null || !PendingEdits.TryGet(row.Entry, out pending))
                {
                    row.Refresh();
                }
            }
        }

        private void OnCmWindowChanged(object sender, ValueChangedEventArgs<bool> e)
        {
            if (!e.NewValue && isActiveAndEnabled)
            {
                RefreshPicker();
            }
        }

        private void ClearRows()
        {
            foreach (ConfigFile file in _watchedFiles)
            {
                file.SettingChanged -= OnSettingChanged;
                file.ConfigReloaded -= OnConfigReloaded;
            }
            _watchedFiles.Clear();

            foreach (SettingRow row in _rows)
            {
                SliderRow slider = row as SliderRow;
                if (slider != null)
                {
                    _children.Remove(slider.Slider);
                }
                try
                {
                    row.Dispose();
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogDebug("row cleanup: " + ex.Message);
                }
            }
            _rows.Clear();
            _rowsByEntry.Clear();
            _pluginAnchors.Clear();
            _displayed = new List<PluginEntry>();

            if (_content == null)
            {
                return;
            }

            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                GameObject child = _content.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }
        }

        public override ETranslateResult TranslateCommand(ECommand command)
        {
            if (command.IsCommand(ECommand.Escape))
            {
                if (_toolbar != null)
                {
                    if (_toolbar.Search.isFocused)
                    {
                        _toolbar.Search.DeactivateInputField();
                        return ETranslateResult.BlockAll;
                    }
                    if (Time.frameCount - _searchEndedFrame <= 1)
                    {
                        return ETranslateResult.BlockAll;
                    }
                }
                foreach (SettingRow row in _rows)
                {
                    TextRow text = row as TextRow;
                    if (text != null && text.ConsumeEscape())
                    {
                        return ETranslateResult.BlockAll;
                    }
                    KeybindRow keybind = row as KeybindRow;
                    if (keybind != null && keybind.ConsumeEscape())
                    {
                        return ETranslateResult.BlockAll;
                    }
                }
            }
            return base.TranslateCommand(command);
        }

        public override Task TakeSettingsFrom(SettingsManager settingsManager)
        {
            foreach (PluginEntry plugin in _displayed)
            {
                foreach (CategoryEntry category in plugin.Categories)
                {
                    foreach (SettingEntryBase setting in category.Settings)
                    {
                        if (setting.ReadOnly == true || setting.HideDefaultButton)
                        {
                            continue;
                        }
                        if (setting.DefaultValue == null && !setting.SettingType.IsClass)
                        {
                            continue;
                        }
                        ConfigEntryBase entry = ConfigSource.GetEntry(setting);
                        if (entry != null)
                        {
                            PendingEdits.Set(entry, setting.DefaultValue);
                        }
                    }
                }
            }
            return Task.CompletedTask;
        }

        public override void Close()
        {
            if (_picker != null)
            {
                _picker.Close();
            }
            ClearRows();
            base.Close();
        }

        private void OnDisable()
        {
            foreach (SettingRow row in _rows)
            {
                KeybindRow keybind = row as KeybindRow;
                if (keybind != null)
                {
                    keybind.CancelCapture();
                }
            }
        }

        private void OnDestroy()
        {
            ClearRows();
            if (_unsubscribePicker != null)
            {
                _unsubscribePicker();
                _unsubscribePicker = null;
            }
            if (_cm != null)
            {
                _cm.DisplayingWindowChanged -= OnCmWindowChanged;
            }
            if (_toolbar != null && _toolbar.Search != null)
            {
                _toolbar.Search.onValueChanged.RemoveListener(OnSearchTyped);
                _toolbar.Search.onEndEdit.RemoveListener(OnSearchEndEdit);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using EFT.UI;
using EFT.UI.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IntegratedConfigurationManager
{
    internal static class PluginsTab
    {
        public const SettingsScreen.ESettingsGroup Group = (SettingsScreen.ESettingsGroup)5;

        private const string Caption = "PLUGINS";
        private const string PickerLabel = "Plugin";

        private static SettingsScreen _builtFor;
        private static PluginsSettingsTab _tab;
        private static UIAnimatedToggleSpawner _button;

        public static PluginsSettingsTab Tab
        {
            get { return _tab; }
        }

        public static void RegisterIfBuilt(SettingsScreen screen)
        {
            if (_builtFor == screen && _tab != null && _button != null)
            {
                Register();
            }
        }

        public static void Build(SettingsScreen screen)
        {
            if (_builtFor == screen && _tab != null && _button != null)
            {
                Register();
                return;
            }

            try
            {
                BuildTab(screen);
                BuildButton(screen);
                _builtFor = screen;
                Register();
                Plugin.Log.LogInfo("plugins tab added to settings screen");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("couldn't build the plugins tab, settings will work without it: " + ex);
                if (_tab != null)
                {
                    Object.Destroy(_tab.gameObject);
                }
                if (_button != null)
                {
                    Object.Destroy(_button.gameObject);
                }
                _tab = null;
                _button = null;
                _builtFor = null;
            }
        }

        private static void BuildTab(SettingsScreen screen)
        {
            GameObject source = screen._gameSettingsScreen.gameObject;
            Transform tabParent = source.transform.parent;

            GameObject holder = new GameObject("IntegratedConfigurationManager Holder");
            holder.SetActive(false);
            holder.transform.SetParent(tabParent, false);

            GameObject root = Object.Instantiate(source, holder.transform, false);
            root.name = "Plugins Settings";

            Object.DestroyImmediate(root.GetComponent<GameSettingsTab>());

            Transform topPanel = root.transform.Find(TopPanelPath);
            Transform scrollView = root.transform.Find(ScrollViewPath);
            ScrollRect scroll = scrollView != null ? scrollView.GetComponent<ScrollRect>() : null;
            RectTransform content = scroll != null ? scroll.content : null;
            if (topPanel == null || content == null)
            {
                Object.Destroy(holder);
                throw new Exception("Game tab layout changed, didn't find " + TopPanelPath + " or the " + ScrollViewPath + " list");
            }

            DestroyChildren(topPanel);
            DestroyChildren(content);
            VerticalLayoutGroup list = content.GetComponent<VerticalLayoutGroup>();
            if (list != null)
            {
                list.padding.bottom = list.padding.top;
            }

            GameObject templateHolder = Il2CppUtil.NewUiObject("Templates");
            templateHolder.SetActive(false);
            templateHolder.transform.SetParent(root.transform, false);
            TMP_Text tabLabel = screen._gameButton.SpawnableToggle._headerLabel;
            RowTemplates templates = RowTemplates.Create(screen._gameSettingsScreen, screen._controlsSettingsTabScreen, tabLabel, templateHolder.transform);

            DropDownBox picker = BuildPickerRow(templates, topPanel);

            TabToolbar toolbar = null;
            int childrenBefore = topPanel.childCount;
            try
            {
                toolbar = TabToolbar.Build(screen, topPanel.Rect(), topPanel.Find("PluginPicker").Rect(), templates);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("couldn't build the search/filter toolbar, the tab will work without it: " + ex);
                for (int i = topPanel.childCount - 1; i >= childrenBefore; i--)
                {
                    Object.DestroyImmediate(topPanel.GetChild(i).gameObject);
                }
                toolbar = null;
            }

            ShrinkTopPanel(topPanel, scrollView, toolbar != null ? toolbar.PanelHeight : DefaultPanelHeight);
            MatchTopEdge(screen, root.transform.Find("Container").Rect());

            _tab = root.AddComponent<PluginsSettingsTab>();
            _tab.Init(picker, content, scroll, templates, toolbar);

            root.SetActive(false);
            root.transform.SetParent(tabParent, false);
            root.transform.SetSiblingIndex(screen._controlsSettingsTabScreen.transform.GetSiblingIndex() + 1);

            Object.Destroy(holder);
        }

        private const string TopPanelPath = "Container/Nickname Panel";
        private const string ScrollViewPath = "Container/Scroll View";
        private const float DefaultPanelHeight = TabToolbar.TopPadding + TabToolbar.RowHeight + TabToolbar.BottomPadding;

        private static void ShrinkTopPanel(Transform topPanel, Transform scrollView, float newHeight)
        {
            RectTransform panel = topPanel.Rect();
            RectTransform scrollRect = scrollView.Rect();

            float freed = panel.sizeDelta.y - newHeight;

            panel.sizeDelta = new Vector2(panel.sizeDelta.x, newHeight);

            scrollRect.anchoredPosition = new Vector2(scrollRect.anchoredPosition.x, scrollRect.anchoredPosition.y + freed);
            scrollRect.sizeDelta = new Vector2(scrollRect.sizeDelta.x, scrollRect.sizeDelta.y + freed);
        }

        private static void MatchTopEdge(SettingsScreen screen, RectTransform container)
        {
            RectTransform gameTab = screen._gameSettingsScreen.Rect();
            RectTransform reference = screen._graphicsSettingsScreen != null ? screen._graphicsSettingsScreen.Rect() : null;
            if (container == null || reference == null)
            {
                return;
            }
            if (gameTab.anchorMax.y != 1f || container.anchorMax.y != 1f || reference.anchorMax.y != 1f)
            {
                Plugin.Log.LogWarning("settings tab anchors changed, leaving the PLUGINS panel's top edge where the Game tab has it");
                return;
            }

            float containerTop = -gameTab.offsetMax.y - container.offsetMax.y;
            float referenceTop = -reference.offsetMax.y;
            float raise = containerTop - referenceTop;
            if (raise > 0f)
            {
                container.offsetMax = new Vector2(container.offsetMax.x, container.offsetMax.y + raise);
            }
        }

        private static DropDownBox BuildPickerRow(RowTemplates templates, Transform topPanel)
        {
            GameObject row = Object.Instantiate(templates.Dropdown, topPanel, false);
            row.name = "PluginPicker";
            row.transform.Find("Text").GetComponent<TextMeshProUGUI>().text = PickerLabel;
            TabToolbar.PlaceRow(row.Rect(), -TabToolbar.TopPadding);

            DropDownBox picker = row.GetComponentInChildren<DropDownBox>(true);
            if (picker == null)
            {
                throw new Exception("dropdown row has no DropDownBox");
            }
            return picker;
        }

        private static void BuildButton(SettingsScreen screen)
        {
            UIAnimatedToggleSpawner source = screen._controlsButton;
            Transform buttonRow = source.transform.parent;

            GameObject holder = new GameObject("IntegratedConfigurationManager Holder");
            holder.SetActive(false);
            holder.transform.SetParent(buttonRow, false);

            GameObject clone = Object.Instantiate(source.gameObject, holder.transform, false);
            clone.name = "PluginsToggleSpawner";
            UIAnimatedToggleSpawner button = clone.GetComponent<UIAnimatedToggleSpawner>();

            if (button._preservedChildren != null && button._preservedChildren.Count > 0)
            {
                Plugin.Log.LogWarning("controls tab button has preserved children, leaving them alone");
            }
            else
            {
                DestroyChildren(clone.transform);
            }

            button._headerCaption = Caption;

            clone.transform.SetParent(buttonRow, false);
            clone.transform.SetAsLastSibling();
            Object.Destroy(holder);
            _button = button;

            AnimatedToggle toggle = button.SpawnedObject;
            toggle.onValueChanged.AddListener((Action<bool>)delegate (bool isOn)
            {
                if (isOn && screen != null)
                {
                    screen.ShowScreen(Group);
                }
            });
        }

        private static void Register()
        {
            SettingsScreen._tabs[Group] = new SettingsScreen.SettingsGroupObjects(_tab, _button);

            _builtFor.Add(_tab);
        }

        public static void FixCurrentGroup(SettingsScreen screen, SettingsScreen.SettingsScreenController controller)
        {
            if (controller == null || controller.CurrentGroup != Group)
            {
                return;
            }
            if (_builtFor != screen || _tab == null || _button == null)
            {
                controller.CurrentGroup = SettingsScreen.ESettingsGroup.Game;
            }
        }

        public static void OnScreenClosed()
        {
            if (_tab != null && _tab.gameObject.activeSelf)
            {
                _tab.Close();
            }
        }

        private static void DestroyChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }
    }
}

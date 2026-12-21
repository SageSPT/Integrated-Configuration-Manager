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
    internal class TabToolbar
    {
        public const string ExpandText = "Expand All";
        public const string CollapseText = "Collapse All";

        public const float TopPadding = 16f;
        public const float BottomPadding = 11f;
        public const float RowHeight = 38f;
        private const float RowGap = 10f;
        private const float BarSpacing = 36f;
        private const float CheckboxGap = 12f;
        private const float CheckboxWidth = 35f;
        private const float TopBoxWidth = 350f;
        private const float LabelGap = 20f;
        private const float ButtonHeight = 34f;
        private const int ButtonFontSize = 18;
        private const float ButtonPadding = 12f;

        public UpdatableToggle Advanced;
        public UpdatableToggle PluginOnly;
        public TMP_InputField Search;
        public DefaultUIButton Clear;
        public DefaultUIButton ExpandAll;
        public DefaultUIButton OpenLog;
        public CanvasGroup PickerGroup;
        public CanvasGroup AdvancedGroup;

        public float PanelHeight;

        public static TabToolbar Build(SettingsScreen screen, RectTransform topPanel, RectTransform pickerRow, RowTemplates templates)
        {
            TabToolbar toolbar = new TabToolbar();
            DefaultUIButton buttonSource = screen._backButton;
            if (buttonSource == null)
            {
                throw new Exception("settings screen has no back button to copy");
            }

            toolbar.PickerGroup = pickerRow.gameObject.GetComponent<CanvasGroup>() ?? pickerRow.gameObject.AddComponent<CanvasGroup>();

            float searchY = -(TopPadding + RowHeight + RowGap);
            float panelWidth = topPanel.rect.width;

            RectTransform searchRow = BuildSearchRow(toolbar, topPanel, templates, searchY);
            float labelWidth = Mathf.Max(LabelWidth(pickerRow), LabelWidth(searchRow));
            PlaceRow(pickerRow, pickerRow.anchoredPosition.y, labelWidth);
            PlaceRow(searchRow, searchY, labelWidth);

            RectTransform toggles = NewGroup("ToolbarToggles", topPanel, BarSpacing);
            toolbar.Advanced = BuildToggle(templates, toggles, "AdvancedSettingsToggle", "Advanced settings", out toolbar.AdvancedGroup);
            CanvasGroup unused;
            toolbar.PluginOnly = BuildToggle(templates, toggles, "PluginOnlyToggle", "Search this plugin only", out unused);

            RectTransform bar = NewGroup("ToolbarButtons", topPanel, BarSpacing);
            toolbar.Clear = MakeButton(buttonSource, bar, "ClearButton", "Clear Search");
            toolbar.ExpandAll = MakeButton(buttonSource, bar, "ExpandAllButton", ExpandText);
            toolbar.OpenLog = MakeButton(buttonSource, bar, "OpenLogButton", "Open Log");

            float togglesY = searchY - Height(searchRow) - RowGap;
            float barY = togglesY - RowHeight - RowGap;
            float togglesWidth = Center(toggles, togglesY, panelWidth);
            float barWidth = Center(bar, barY, panelWidth);

            toolbar.PanelHeight = -barY + RowHeight + BottomPadding;

            Plugin.Log.LogDebug("toolbar layout: panel width " + panelWidth + ", toggles width " + togglesWidth + ", buttons width " + barWidth);

            return toolbar;
        }

        public static void PlaceRow(RectTransform row, float y, float labelWidth = -1f)
        {
            TMP_Text label = row.Find("Text").GetComponent<TMP_Text>();
            Transform box = row.Find("Dropdown") ?? row.Find("Value Input");
            if (labelWidth < 0f)
            {
                labelWidth = LabelWidth(label);
            }

            label.enableWordWrapping = false;
            label.alignment = TextAlignmentOptions.MidlineRight;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(0f, 1f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(labelWidth, 0f);

            RectTransform boxRect = box.Rect();
            boxRect.sizeDelta = new Vector2(TopBoxWidth, boxRect.sizeDelta.y);

            row.anchorMin = new Vector2(0.5f, 1f);
            row.anchorMax = new Vector2(0.5f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.sizeDelta = new Vector2(labelWidth + LabelGap + TopBoxWidth, row.sizeDelta.y);
            row.anchoredPosition = new Vector2(0f, y);
        }

        public static float LabelWidth(RectTransform row)
        {
            return LabelWidth(row.Find("Text").GetComponent<TMP_Text>());
        }

        private static float LabelWidth(TMP_Text label)
        {
            return label.GetPreferredValues(label.text).x + 2f;
        }

        private static float Center(RectTransform group, float y, float panelWidth)
        {
            float width = GroupWidth(group, BarSpacing);
            group.anchorMin = new Vector2(0.5f, 1f);
            group.anchorMax = new Vector2(0.5f, 1f);
            group.sizeDelta = new Vector2(width, RowHeight);
            group.pivot = new Vector2(0.5f, 1f);
            group.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            group.anchoredPosition = new Vector2(0f, y);
            if (panelWidth > 0f && width > panelWidth)
            {
                Plugin.Log.LogWarning(group.name + " is wider than the settings panel (" + width + " > " + panelWidth + ")");
            }
            return width;
        }

        private static RectTransform BuildSearchRow(TabToolbar toolbar, RectTransform topPanel, RowTemplates templates, float y)
        {
            GameObject row = Object.Instantiate(templates.Text, topPanel, false);
            row.name = "SearchRow";

            row.transform.Find("Text").GetComponent<TextMeshProUGUI>().text = "Search";

            TMP_InputField input = row.GetComponentInChildren<TMP_InputField>(true);
            input.readOnly = false;
            input.characterLimit = 0;
            input.characterValidation = TMP_InputField.CharacterValidation.None;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.restoreOriginalTextOnEscape = false;
            input.SetTextWithoutNotify(string.Empty);
            toolbar.Search = input;

            RectTransform rect = row.Rect();
            PlaceRow(rect, y);
            return rect;
        }

        private static UpdatableToggle BuildToggle(RowTemplates templates, RectTransform parent, string name, string text, out CanvasGroup group)
        {
            GameObject row = Object.Instantiate(templates.Toggle, parent, false);
            row.name = name;

            TextMeshProUGUI label = row.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.enableWordWrapping = false;
            float labelWidth = label.GetPreferredValues(label.text).x + 4f;
            SetPreferredWidth(label.gameObject, labelWidth);

            Transform box = row.transform.Find("BG");
            if (box != null)
            {
                SetPreferredWidth(box.gameObject, CheckboxWidth);
                Image boxImage = box.GetComponent<Image>();
                if (boxImage != null)
                {
                    boxImage.color = new Color(0f, 0f, 0f, 0f);
                }
            }

            HorizontalLayoutGroup rowLayout = row.GetComponent<HorizontalLayoutGroup>();
            if (rowLayout != null)
            {
                rowLayout.spacing = CheckboxGap;
            }

            float width = labelWidth + CheckboxGap + CheckboxWidth;
            LayoutElement layout = row.GetComponent<LayoutElement>() ?? row.AddComponent<LayoutElement>();
            layout.minWidth = width;
            layout.preferredWidth = width;
            layout.flexibleWidth = 0f;
            layout.ignoreLayout = false;

            group = row.GetComponent<CanvasGroup>() ?? row.AddComponent<CanvasGroup>();

            UpdatableToggle toggle = row.GetComponent<UpdatableToggle>();
            if (toggle == null)
            {
                throw new Exception("toggle row has no UpdatableToggle");
            }
            return toggle;
        }

        private static void SetPreferredWidth(GameObject go, float width)
        {
            LayoutElement layout = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            layout.minWidth = width;
            layout.preferredWidth = width;
            layout.flexibleWidth = 0f;
        }

        private static DefaultUIButton MakeButton(DefaultUIButton source, Transform parent, string name, string text)
        {
            GameObject go = Object.Instantiate(source.gameObject, parent, false);
            go.name = name;
            go.SetActive(true);

            foreach (LocalizedText localized in go.GetComponentsInChildren<LocalizedText>(true))
            {
                Object.DestroyImmediate(localized);
            }
            ContentSizeFitter fitter = go.GetComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                Object.DestroyImmediate(fitter);
            }

            DefaultUIButton button = go.GetComponent<DefaultUIButton>();
            button._minWidth = -1f;
            button.SetIcon(null, null);
            button.SetTooltips(null, null);
            button.SetRawText(text, ButtonFontSize);

            RectTransform rect = go.Rect();

            LayoutElement layout = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            layout.flexibleWidth = 0f;
            layout.preferredHeight = ButtonHeight;
            FitToText(button, text);
            return button;
        }

        public static void SetButtonText(DefaultUIButton button, string text)
        {
            if (button != null && button.HeaderText != text)
            {
                button.SetRawText(text, ButtonFontSize);
                FitToText(button, text);
            }
        }

        private static void FitToText(DefaultUIButton button, string text)
        {
            float width = TextWidth(button, text) + ButtonPadding;
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minWidth = width;
                layout.preferredWidth = width;
            }
            RectTransform rect = button.Rect();
            rect.sizeDelta = new Vector2(width, ButtonHeight);
        }

        private static float TextWidth(DefaultUIButton button, string text)
        {
            if (button._headerLabel == null)
            {
                return text.Length * ButtonFontSize * 0.6f;
            }
            return button._headerLabel.GetPreferredValues(text.ToUpper()).x;
        }

        private static RectTransform NewGroup(string name, Transform parent, float spacing)
        {
            GameObject go = Il2CppUtil.NewUiObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.Rect();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);

            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return rect;
        }

        private static float GroupWidth(RectTransform group, float spacing)
        {
            List<float> widths = new List<float>();
            foreach (Transform child in group.Children())
            {
                LayoutElement layout = child.GetComponent<LayoutElement>();
                widths.Add(layout != null ? layout.preferredWidth : child.Rect().sizeDelta.x);
            }
            float total = 0f;
            foreach (float w in widths)
            {
                total += w;
            }
            if (widths.Count > 1)
            {
                total += spacing * (widths.Count - 1);
            }
            return total;
        }

        private static float Height(RectTransform row)
        {
            return row.sizeDelta.y > 0f ? row.sizeDelta.y : RowHeight;
        }

        public static void SetEnabled(CanvasGroup group, bool enabled)
        {
            if (group == null)
            {
                return;
            }
            group.interactable = enabled;
            group.blocksRaycasts = enabled;
            group.alpha = enabled ? 1f : 0.5f;
        }
    }
}

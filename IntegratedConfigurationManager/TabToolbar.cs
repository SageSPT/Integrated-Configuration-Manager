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
    // The Configuration Manager style header controls: advanced filter, open log, close, search, clear, expand all.
    internal class TabToolbar
    {
        public const string ExpandText = "Expand All";
        public const string CollapseText = "Collapse All";

        private const float RowLeft = 327f;
        private const float TopPadding = 16f;
        private const float BottomPadding = 11f;
        private const float RowHeight = 38f;
        private const float RowGap = 10f;
        private const float DefaultLabelGap = 20f;
        private const float BarSpacing = 36f;
        private const float ButtonHeight = 34f;
        private const int ButtonFontSize = 18;
        // EFT's screen buttons are plain text, so they only need a little breathing room
        private const float ButtonPadding = 12f;

        public UpdatableToggle Advanced;
        public UpdatableToggle PluginOnly;
        public TMP_InputField Search;
        public DefaultUIButton Clear;
        public DefaultUIButton ExpandAll;
        public DefaultUIButton OpenLog;
        public CanvasGroup PickerGroup;
        public CanvasGroup AdvancedGroup;

        // height the top panel needs to fit every toolbar row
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

            RectTransform searchRow = BuildSearchRow(toolbar, topPanel, templates, RowLeft, searchY);
            float rowLeft = CenterLabeledRows(panelWidth, pickerRow, pickerRow.Find("Text"), searchRow, searchRow.Find("Caption"));

            RectTransform toggles = NewGroup("ToolbarToggles", topPanel, BarSpacing);
            toolbar.Advanced = BuildToggle(templates, toggles, "AdvancedSettingsToggle", "Advanced settings", out toolbar.AdvancedGroup);
            CanvasGroup unused;
            toolbar.PluginOnly = BuildToggle(templates, toggles, "PluginOnlyToggle", "Search this plugin only", out unused);

            // Clear lives with the other buttons so nothing hangs off the side of the search row
            RectTransform bar = NewGroup("ToolbarButtons", topPanel, BarSpacing);
            toolbar.Clear = MakeButton(buttonSource, bar, "ClearButton", "Clear Search");
            toolbar.ExpandAll = MakeButton(buttonSource, bar, "ExpandAllButton", ExpandText);
            toolbar.OpenLog = MakeButton(buttonSource, bar, "OpenLogButton", "Open Log");

            float togglesY = searchY - Height(searchRow) - RowGap;
            float barY = togglesY - RowHeight - RowGap;
            float togglesWidth = Center(toggles, togglesY, panelWidth);
            float barWidth = Center(bar, barY, panelWidth);

            toolbar.PanelHeight = -barY + RowHeight + BottomPadding;

            Plugin.Log.LogInfo("toolbar layout: panel width " + panelWidth + ", rows start at " + rowLeft + ", box width " + searchRow.sizeDelta.x
                + ", toggles width " + togglesWidth + ", buttons width " + barWidth);

            return toolbar;
        }

        // The picker and search rows are a box with its label hanging off the left. Center label and box together,
        // using the wider label for both rows so the labels share a right edge and the boxes stay lined up.
        private static float CenterLabeledRows(float panelWidth, RectTransform pickerRow, Transform pickerLabel, RectTransform searchRow, Transform searchLabel)
        {
            float boxWidth = pickerRow.sizeDelta.x;
            if (panelWidth <= 0f)
            {
                return RowLeft;
            }

            float labelWidth = Mathf.Max(LabelWidth(pickerLabel), LabelWidth(searchLabel));
            float gap = LabelGap(pickerRow, pickerLabel);
            float unitWidth = labelWidth + gap + boxWidth;
            float rowLeft = (panelWidth - unitWidth) / 2f + labelWidth + gap;

            pickerRow.anchoredPosition = new Vector2(rowLeft, pickerRow.anchoredPosition.y);
            searchRow.anchoredPosition = new Vector2(rowLeft, searchRow.anchoredPosition.y);
            Plugin.Log.LogInfo("label column: widest label " + labelWidth + ", gap " + gap);
            return rowLeft;
        }

        private static float LabelWidth(Transform label)
        {
            TMP_Text text = label != null ? label.GetComponent<TMP_Text>() : null;
            return text != null ? text.GetPreferredValues(text.text).x : 0f;
        }

        // distance from the label's right edge to the box, which starts at the row's left edge
        private static float LabelGap(RectTransform row, Transform label)
        {
            RectTransform rect = label as RectTransform;
            if (rect == null)
            {
                return DefaultLabelGap;
            }
            float labelRight = rect.anchorMax.x * row.rect.width + rect.offsetMax.x;
            return labelRight < 0f ? -labelRight : DefaultLabelGap;
        }

        private static float Center(RectTransform group, float y, float panelWidth)
        {
            float width = GroupWidth(group, BarSpacing);
            group.sizeDelta = new Vector2(width, RowHeight);
            group.pivot = new Vector2(0.5f, 1f);
            group.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            group.anchoredPosition = new Vector2(panelWidth > 0f ? panelWidth / 2f : RowLeft + width / 2f, y);
            if (panelWidth > 0f && width > panelWidth)
            {
                Plugin.Log.LogWarning(group.name + " is wider than the settings panel (" + width + " > " + panelWidth + ")");
            }
            return width;
        }

        private static RectTransform BuildSearchRow(TabToolbar toolbar, RectTransform topPanel, RowTemplates templates, float x, float y)
        {
            GameObject row = Object.Instantiate(templates.Text, topPanel, false);
            row.name = "SearchRow";
            RowTemplates.StripHoverTriggers(row);

            row.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text = "Search";

            TMP_InputField input = row.GetComponentInChildren<TMP_InputField>(true);
            input.readOnly = false;
            input.characterLimit = 0;
            input.characterValidation = TMP_InputField.CharacterValidation.None;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.restoreOriginalTextOnEscape = false;
            input.SetTextWithoutNotify(string.Empty);
            toolbar.Search = input;

            RectTransform rect = (RectTransform)row.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private static UpdatableToggle BuildToggle(RowTemplates templates, RectTransform parent, string name, string text, out CanvasGroup group)
        {
            GameObject row = Object.Instantiate(templates.Toggle, parent, false);
            row.name = name;
            RowTemplates.StripHoverTriggers(row);

            TextMeshProUGUI label = row.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.enableWordWrapping = false;

            // shrink the full width settings row down to the checkbox and its label:
            // pin the label to the row's left edge where it already sits, sized to its text
            RectTransform rowRect = (RectTransform)row.transform;
            RectTransform labelRect = label.rectTransform;
            float labelLeft = labelRect.anchorMin.x * rowRect.rect.width + labelRect.offsetMin.x;
            float labelWidth = label.GetPreferredValues(label.text).x + 4f;

            labelRect.anchorMin = new Vector2(0f, labelRect.anchorMin.y);
            labelRect.anchorMax = new Vector2(0f, labelRect.anchorMax.y);
            labelRect.pivot = new Vector2(0f, labelRect.pivot.y);
            labelRect.anchoredPosition = new Vector2(labelLeft, labelRect.anchoredPosition.y);
            labelRect.sizeDelta = new Vector2(labelWidth, labelRect.sizeDelta.y);

            float width = labelLeft + labelWidth;
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(0f, 1f);
            rowRect.sizeDelta = new Vector2(width, rowRect.sizeDelta.y);
            Plugin.Log.LogDebug(name + ": label starts at " + labelLeft + ", text " + labelWidth + ", total " + width);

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

            RectTransform rect = (RectTransform)go.transform;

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

        // sized to the text it shows right now, so a centered row stays centered when the text changes
        private static void FitToText(DefaultUIButton button, string text)
        {
            float width = TextWidth(button, text) + ButtonPadding;
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minWidth = width;
                layout.preferredWidth = width;
            }
            RectTransform rect = (RectTransform)button.transform;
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
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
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
            foreach (Transform child in group)
            {
                LayoutElement layout = child.GetComponent<LayoutElement>();
                widths.Add(layout != null ? layout.preferredWidth : ((RectTransform)child).sizeDelta.x);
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

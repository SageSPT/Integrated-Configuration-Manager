using System;
using EFT.UI;
using EFT.UI.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IntegratedConfigurationManager
{
    internal class RowTemplates
    {
        public const float RowWidth = 750f;

        private const float HeaderFontSize = 22f;
        private const float HeaderHeight = 45f;
        private const float SeparatorHeight = 1f;
        private const float TextInset = 8f;
        private static readonly Color HeaderColor = new Color(0.937f, 0.910f, 0.820f, 1f);
        private static readonly Color SeparatorColor = new Color(0.361f, 0.376f, 0.380f, 0.5f);

        public GameObject Header;
        public GameObject Separator;
        public GameObject Toggle;
        public GameObject Dropdown;
        public GameObject Slider;
        public GameObject Text;
        public GameObject Keybind;
        public Color KeySetColor;
        public Color KeyEmptyColor;

        public static RowTemplates Create(GameSettingsTab gameTab, ControlSettingsTab controlsTab, TMP_Text tabLabel, Transform holder)
        {
            if (gameTab._dropDownTemplate == null || gameTab._floatSliderTemplate == null || gameTab._toggleTemplate == null)
            {
                throw new Exception("Game tab is missing one of its row prefabs");
            }

            RowTemplates templates = new RowTemplates();
            templates.Dropdown = Clone(gameTab._dropDownTemplate, holder, "DropdownRow");
            templates.Slider = Clone(gameTab._floatSliderTemplate, holder, "SliderRow");
            templates.Toggle = Clone(gameTab._toggleTemplate, holder, "ToggleRow");

            templates.Text = Clone(gameTab._dropDownTemplate, holder, "TextRow");
            MakeTextRow(templates.Text, gameTab._floatSliderTemplate);

            templates.Header = Clone(gameTab._dropDownTemplate, holder, "CategoryHeader");
            MakeHeader(templates.Header, tabLabel);

            templates.Separator = MakeSeparator(holder);

            MakeKeybindRow(templates, gameTab._dropDownTemplate, controlsTab, holder);
            return templates;
        }

        private static void MakeTextRow(GameObject row, SettingFloatSlider sliderPrefab)
        {
            Transform source = sliderPrefab.transform.Find("NumberSlider/Value Input");
            if (source == null)
            {
                throw new Exception("float slider prefab has no NumberSlider/Value Input");
            }

            RectTransform dropdown = row.transform.Find("Dropdown").Rect();
            GameObject input = Object.Instantiate(source.gameObject, row.transform, false);
            input.name = "Value Input";
            input.transform.SetSiblingIndex(dropdown.GetSiblingIndex());
            CopyRect(dropdown, input.Rect());
            Object.DestroyImmediate(dropdown.gameObject);

            Transform textArea = input.transform.Find("Text Area");
            if (textArea != null)
            {
                textArea.Rect().sizeDelta = new Vector2(-2f * TextInset, 0f);
            }

            TMP_InputField field = input.GetComponent<TMP_InputField>();
            if (field.textComponent != null)
            {
                field.textComponent.enableAutoSizing = false;
                field.textComponent.fontSize = field.textComponent.fontSizeMax;
                field.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }

        private static void MakeHeader(GameObject header, TMP_Text tabLabel)
        {
            Object.DestroyImmediate(header.transform.Find("Dropdown").gameObject);

            TextMeshProUGUI text = header.transform.Find("Text").GetComponent<TextMeshProUGUI>();
            text.font = tabLabel.font;
            text.fontSharedMaterial = tabLabel.fontSharedMaterial;
            text.fontStyle = FontStyles.Bold;
            text.fontSize = HeaderFontSize;
            text.color = HeaderColor;
            text.alignment = TextAlignmentOptions.Bottom;
            text.enableWordWrapping = false;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;

            LayoutElement layout = header.GetComponent<LayoutElement>();
            layout.minHeight = HeaderHeight;
            layout.preferredHeight = HeaderHeight;
        }

        private static GameObject MakeSeparator(Transform holder)
        {
            GameObject separator = Il2CppUtil.NewUiObject("Separator");
            separator.transform.SetParent(holder, false);
            Image image = separator.AddComponent<Image>();
            image.color = SeparatorColor;
            image.raycastTarget = false;
            LayoutElement layout = separator.AddComponent<LayoutElement>();
            layout.minHeight = SeparatorHeight;
            layout.preferredHeight = SeparatorHeight;
            layout.preferredWidth = RowWidth;
            return separator;
        }

        private static void MakeKeybindRow(RowTemplates templates, SettingDropDown dropdownPrefab, ControlSettingsTab controlsTab, Transform holder)
        {
            CommandKeyPair pair = controlsTab._commandKeyPairTemplate;
            if (pair == null || pair._keyButton == null)
            {
                throw new Exception("Controls tab has no command key pair template");
            }

            templates.Keybind = Clone(dropdownPrefab, holder, "KeybindRow");
            RectTransform dropdown = templates.Keybind.transform.Find("Dropdown").Rect();

            GameObject cell = Object.Instantiate(pair._keyButton.gameObject, templates.Keybind.transform, false);
            cell.name = "Key";
            cell.transform.SetSiblingIndex(dropdown.GetSiblingIndex());
            CopyRect(dropdown, cell.Rect());
            Object.DestroyImmediate(dropdown.gameObject);

            templates.KeySetColor = pair._defaultBackgroundColor;
            templates.KeyEmptyColor = pair._resetBackgroundColor;
        }

        private static void CopyRect(RectTransform from, RectTransform to)
        {
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.anchoredPosition = from.anchoredPosition;
            to.sizeDelta = from.sizeDelta;
        }

        private static void StripHoverTriggers(GameObject row)
        {
            foreach (HoverTrigger trigger in row.GetComponentsInChildren<HoverTrigger>(true))
            {
                Object.DestroyImmediate(trigger);
            }
        }

        private static GameObject Clone(Component prefab, Transform holder, string name)
        {
            GameObject copy = Object.Instantiate(prefab.gameObject, holder, false);
            copy.name = name;
            copy.SetActive(true);

            foreach (LocalizedText text in copy.GetComponentsInChildren<LocalizedText>(true))
            {
                Object.DestroyImmediate(text);
            }

            Transform blocker = copy.transform.Find("Blocker");
            if (blocker != null)
            {
                Object.DestroyImmediate(blocker.gameObject);
            }
            StripHoverTriggers(copy);
            return copy;
        }
    }
}

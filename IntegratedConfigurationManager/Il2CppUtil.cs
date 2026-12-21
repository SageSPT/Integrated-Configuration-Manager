using System.Collections.Generic;
using EFT.UI;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace IntegratedConfigurationManager
{
    internal static class Il2CppUtil
    {
        public static RectTransform Rect(this Component component)
        {
            return component == null ? null : component.transform.Cast<RectTransform>();
        }

        public static RectTransform Rect(this GameObject gameObject)
        {
            return gameObject == null ? null : gameObject.transform.Cast<RectTransform>();
        }

        public static void SetValueSilently(this UpdatableToggle toggle, bool value)
        {
            toggle.UpdateValue(value, false, new Il2CppSystem.Nullable<bool>(), new Il2CppSystem.Nullable<bool>());
        }

        public static void SetValueSilently(this DropDownBox dropdown, int index)
        {
            dropdown.UpdateValue(index, false, new Il2CppSystem.Nullable<int>(), new Il2CppSystem.Nullable<int>());
        }

        public static Il2CppStructArray<Vector3> WorldCorners(RectTransform rect)
        {
            Il2CppStructArray<Vector3> corners = new Il2CppStructArray<Vector3>(4);
            rect.GetWorldCorners(corners);
            return corners;
        }

        public static GameObject NewUiObject(string name)
        {
            return new GameObject(name, new Il2CppReferenceArray<Il2CppSystem.Type>(new[] { Il2CppType.Of<RectTransform>() }));
        }

        public static Il2CppSystem.Collections.Generic.List<string> ToIl2CppList(IEnumerable<string> values)
        {
            Il2CppSystem.Collections.Generic.List<string> list = new Il2CppSystem.Collections.Generic.List<string>();
            foreach (string value in values)
            {
                list.Add(value);
            }
            return list;
        }

        public static List<Transform> Children(this Transform parent)
        {
            List<Transform> children = new List<Transform>(parent.childCount);
            for (int i = 0; i < parent.childCount; i++)
            {
                children.Add(parent.GetChild(i));
            }
            return children;
        }
    }
}

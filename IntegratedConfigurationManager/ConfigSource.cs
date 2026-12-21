using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ConfigurationManager;
using UnityEngine;

#pragma warning disable CS0618

namespace IntegratedConfigurationManager
{
    internal class PluginEntry
    {
        public BepInPlugin Info;
        public string DisplayName;
        public List<CategoryEntry> Categories = new List<CategoryEntry>();
    }

    internal class CategoryEntry
    {
        public string Name;
        public List<SettingEntryBase> Settings = new List<SettingEntryBase>();
    }

    internal static class ConfigSource
    {
        public const string CmGuid = "com.bepis.bepinex.configurationmanager";

        private static MethodInfo _collectSettings;
        private static PropertyInfo _entryProperty;

        public static ConfigEntryBase GetEntry(SettingEntryBase setting)
        {
            if (_entryProperty == null)
            {
                Type type = typeof(SettingEntryBase).Assembly.GetType("ConfigurationManager.ConfigSettingEntry");
                _entryProperty = type.GetProperty("Entry", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
            if (!_entryProperty.DeclaringType.IsInstanceOfType(setting))
            {
                return null;
            }
            return (ConfigEntryBase)_entryProperty.GetValue(setting, null);
        }

        public static bool IsCmLoaded()
        {
            PluginInfo info;
            return IL2CPPChainloader.Instance.Plugins.TryGetValue(CmGuid, out info) && info.Instance is BasePlugin;
        }

        private static BasePlugin CmPlugin()
        {
            return (BasePlugin)IL2CPPChainloader.Instance.Plugins[CmGuid].Instance;
        }

        public static bool HideSingleSections()
        {
            BasePlugin cm = CmPlugin();
            ConfigEntry<bool> entry;
            if (cm.Config.TryGetEntry<bool>("General", "Hide single sections", out entry))
            {
                return entry.Value;
            }
            return false;
        }

        private static MethodInfo _toProperCase;

        public static string ValueLabel(object value)
        {
            if (value == null)
            {
                return string.Empty;
            }
            if (value is Enum)
            {
                MemberInfo[] members = value.GetType().GetMember(value.ToString());
                if (members.Length > 0)
                {
                    object[] attributes = members[0].GetCustomAttributes(typeof(System.ComponentModel.DescriptionAttribute), false);
                    if (attributes.Length > 0)
                    {
                        return ((System.ComponentModel.DescriptionAttribute)attributes[0]).Description;
                    }
                }
                return ToProperCase(value.ToString());
            }
            return value.ToString();
        }

        private static string ToProperCase(string text)
        {
            if (_toProperCase == null)
            {
                Type utils = typeof(SettingEntryBase).Assembly.GetType("ConfigurationManager.Utilities.Utils");
                _toProperCase = utils.GetMethod("ToProperCase", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            }
            return (string)_toProperCase.Invoke(null, new object[] { text });
        }

        public static ConfigurationManager.ConfigurationManager GetCm()
        {
            return CmPlugin() as ConfigurationManager.ConfigurationManager;
        }

        public static string[] SplitSearch(string search)
        {
            if (string.IsNullOrEmpty(search))
            {
                return new string[0];
            }
            return search.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static bool MatchesSearch(SettingEntryBase setting, string[] terms)
        {
            object current = null;
            try
            {
                current = setting.Get();
            }
            catch (Exception)
            {
            }
            string target = setting.PluginInfo.Name + "\n" + setting.PluginInfo.GUID + "\n" + setting.DispName + "\n" + setting.Category + "\n"
                + setting.Description + "\n" + (setting.DefaultValue != null ? setting.DefaultValue.ToString() : string.Empty) + "\n" + current;
            foreach (string term in terms)
            {
                if (target.IndexOf(term, StringComparison.InvariantCultureIgnoreCase) < 0)
                {
                    return false;
                }
            }
            return true;
        }

        public static bool ShowAdvanced()
        {
            return ReadFilter(CmPlugin(), "Show advanced", false);
        }

        public static void SetShowAdvanced(bool value)
        {
            ConfigEntry<bool> entry;
            if (CmPlugin().Config.TryGetEntry<bool>("Filtering", "Show advanced", out entry))
            {
                entry.Value = value;
            }
        }

        public static void OpenLog()
        {
            string path = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "LogOutput.log");
            if (!System.IO.File.Exists(path))
            {
                Plugin.Log.LogWarning("no log file found to open at " + path);
                return;
            }

            System.Threading.Tasks.Task.Run(delegate
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogWarning("couldn't open " + path + ": " + ex.Message);
                }
            });
        }

        public static List<PluginEntry> Collect(string search = null)
        {
            List<PluginEntry> result = new List<PluginEntry>();
            string[] terms = SplitSearch(search);

            BasePlugin cm = CmPlugin();
            bool showAdvanced = ReadFilter(cm, "Show advanced", false);
            bool showKeybinds = ReadFilter(cm, "Show keybinds", true);
            bool showSettings = ReadFilter(cm, "Show settings", true);

            if (_collectSettings == null)
            {
                Type searcher = typeof(SettingEntryBase).Assembly.GetType("ConfigurationManager.SettingSearcher");
                _collectSettings = searcher.GetMethod("CollectSettings", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            }
            object[] args = new object[] { null, null, false };
            _collectSettings.Invoke(null, args);
            IEnumerable<SettingEntryBase> all = (IEnumerable<SettingEntryBase>)args[0];

            Dictionary<BepInPlugin, PluginEntry> byPlugin = new Dictionary<BepInPlugin, PluginEntry>();
            Dictionary<PluginEntry, Dictionary<string, CategoryEntry>> categoriesByName = new Dictionary<PluginEntry, Dictionary<string, CategoryEntry>>();

            foreach (SettingEntryBase setting in all)
            {
                if (terms.Length > 0)
                {
                    if (!MatchesSearch(setting, terms))
                    {
                        continue;
                    }
                }
                else if (!PassesFilter(setting, showAdvanced, showKeybinds, showSettings))
                {
                    continue;
                }

                PluginEntry plugin;
                if (!byPlugin.TryGetValue(setting.PluginInfo, out plugin))
                {
                    plugin = new PluginEntry();
                    plugin.Info = setting.PluginInfo;
                    plugin.DisplayName = plugin.Info.Name.TrimStart('!') + " " + plugin.Info.Version;
                    byPlugin[setting.PluginInfo] = plugin;
                    categoriesByName[plugin] = new Dictionary<string, CategoryEntry>();
                    result.Add(plugin);
                }

                string categoryName = setting.Category ?? string.Empty;
                CategoryEntry category;
                if (!categoriesByName[plugin].TryGetValue(categoryName, out category))
                {
                    category = new CategoryEntry();
                    category.Name = setting.Category;
                    categoriesByName[plugin][categoryName] = category;
                    plugin.Categories.Add(category);
                }
                category.Settings.Add(setting);
            }

            result.Sort(delegate (PluginEntry a, PluginEntry b) { return string.Compare(a.Info.Name, b.Info.Name); });
            foreach (PluginEntry plugin in result)
            {
                foreach (CategoryEntry category in plugin.Categories)
                {
                    category.Settings.Sort(CompareSettings);
                }
            }

            return result;
        }

        private static int CompareSettings(SettingEntryBase a, SettingEntryBase b)
        {
            int byOrder = b.Order.CompareTo(a.Order);
            if (byOrder != 0)
            {
                return byOrder;
            }
            return string.Compare(a.DispName, b.DispName);
        }

        private static bool PassesFilter(SettingEntryBase setting, bool showAdvanced, bool showKeybinds, bool showSettings)
        {
            bool advanced = setting.IsAdvanced == true;
            bool keybind = IsKeyboardShortcut(setting);

            if (!showAdvanced && advanced)
            {
                return false;
            }
            if (!showKeybinds && keybind)
            {
                return false;
            }
            if (!showSettings && !advanced && !keybind)
            {
                return false;
            }
            return true;
        }

        public static bool IsKeyboardShortcut(SettingEntryBase setting)
        {
            return IsShortcutType(setting.SettingType) || setting.SettingType == typeof(KeyCode);
        }

        private const string Il2CppShortcutName = "BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut";

        public static bool IsShortcutType(Type type)
        {
            return type == typeof(KeyboardShortcut) || (type != null && type.FullName == Il2CppShortcutName);
        }

        public static List<KeyCode> ShortcutKeys(object shortcut)
        {
            List<KeyCode> keys = new List<KeyCode>();
            if (shortcut == null || !IsShortcutType(shortcut.GetType()))
            {
                return keys;
            }
            Type type = shortcut.GetType();
            KeyCode main = (KeyCode)type.GetProperty("MainKey").GetValue(shortcut, null);
            if (main == KeyCode.None)
            {
                return keys;
            }
            keys.Add(main);
            IEnumerable<KeyCode> modifiers = (IEnumerable<KeyCode>)type.GetProperty("Modifiers").GetValue(shortcut, null);
            if (modifiers != null)
            {
                keys.AddRange(modifiers);
            }
            return keys;
        }

        public static object CreateShortcut(Type type, KeyCode main, KeyCode[] modifiers)
        {
            return Activator.CreateInstance(type, main, modifiers);
        }

        private static bool ReadFilter(BasePlugin cm, string key, bool fallback)
        {
            ConfigEntry<bool> entry;
            if (cm.Config.TryGetEntry<bool>("Filtering", key, out entry))
            {
                return entry.Value;
            }
            return fallback;
        }
    }
}

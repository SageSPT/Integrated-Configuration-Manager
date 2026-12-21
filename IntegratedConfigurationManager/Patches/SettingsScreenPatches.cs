using EFT.UI.Settings;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace IntegratedConfigurationManager.Patches
{
    internal class SettingsScreenAwakePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SettingsScreen), nameof(SettingsScreen.Awake), Type.EmptyTypes);
        }

        [PatchPostfix]
        private static void Postfix(SettingsScreen __instance)
        {
            PluginsTab.RegisterIfBuilt(__instance);
        }
    }

    internal class SettingsScreenShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SettingsScreen), nameof(SettingsScreen.Show), new Type[] { typeof(SettingsScreen.SettingsScreenController) });
        }

        [PatchPrefix]
        private static void Prefix(SettingsScreen __instance, SettingsScreen.SettingsScreenController controller)
        {
            PendingEdits.Clear();
            PluginsTab.RegisterIfBuilt(__instance);
            PluginsTab.FixCurrentGroup(__instance, controller);
        }

        [PatchPostfix]
        private static void Postfix(SettingsScreen __instance)
        {
            PluginsTab.Build(__instance);
        }
    }

    internal class SettingsScreenClosePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SettingsScreen), nameof(SettingsScreen.Close), Type.EmptyTypes);
        }

        [PatchPostfix]
        private static void Postfix()
        {
            PluginsTab.OnScreenClosed();
        }
    }

    internal class EnsureTabInitializedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SettingsScreen), nameof(SettingsScreen.EnsureTabInitialized), new[] { typeof(SettingsScreen.ESettingsGroup) });
        }

        [PatchPrefix]
        private static bool Prefix(SettingsScreen.ESettingsGroup group)
        {
            return group != PluginsTab.Group;
        }
    }
}

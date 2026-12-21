using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using IntegratedConfigurationManager.Patches;
using Il2CppInterop.Runtime.Injection;
using SPTushonka.Reflection.Patching;

namespace IntegratedConfigurationManager
{
    [BepInPlugin(Guid, "Integrated Configuration Manager", "2.0.0")]
    [BepInDependency(ConfigSource.CmGuid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(SptCoreGuid)]
    public class Plugin : BasePlugin
    {
        public const string Guid = "com.sage.integratedconfigurationmanager";

        private const string SptCoreGuid = "com.sptushonka.core";

        internal static new ManualLogSource Log;

        public override void Load()
        {
            Log = base.Log;

            if (!ConfigSource.IsCmLoaded())
            {
                Log.LogWarning("Configuration Manager isn't loaded, so there's no PLUGINS tab this session");
                return;
            }

            List<ModulePatch> tried = new List<ModulePatch>();
            try
            {
                ClassInjector.RegisterTypeInIl2Cpp<PluginsSettingsTab>();

                Enable(new SettingsScreenAwakePatch(), tried);
                Enable(new SettingsScreenShowPatch(), tried);
                Enable(new SettingsScreenClosePatch(), tried);
                Enable(new EnsureTabInitializedPatch(), tried);
                Enable(new HasSameSettingsPatch(), tried);
                Enable(new SaveSettingsPatch(), tried);
                Enable(new ApplyOldSettingsPatch(), tried);
                Enable(new NumberSliderPercentPatch(), tried);
                Enable(new NumberSliderRecursionGuardPatch(), tried);
            }
            catch (Exception ex)
            {
                DisableAll(tried);
                Log.LogError("couldn't set up the PLUGINS tab, the settings screen is left as it is: " + ex);
            }
        }

        private static void Enable(ModulePatch patch, List<ModulePatch> tried)
        {
            tried.Add(patch);
            patch.Enable();
        }

        private static void DisableAll(List<ModulePatch> patches)
        {
            foreach (ModulePatch patch in patches)
            {
                if (patch.TargetMethod == null)
                {
                    continue;
                }
                try
                {
                    patch.Disable();
                }
                catch (Exception ex)
                {
                    Log.LogError("couldn't undo " + patch.GetType().Name + ": " + ex);
                }
            }
        }
    }
}

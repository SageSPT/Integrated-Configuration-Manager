using EFT.UI;
using HarmonyLib;
using IntegratedConfigurationManager.Rows;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace IntegratedConfigurationManager.Patches
{
    internal class NumberSliderPercentPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(NumberSlider), nameof(NumberSlider.SetStringValue), new[] { typeof(string) });
        }

        [PatchPrefix]
        private static void Prefix(NumberSlider __instance, ref string value)
        {
            if (__instance._format != SliderRow.PercentFormat)
            {
                return;
            }
            if (value != null)
            {
                value = value.Replace("%", string.Empty).Trim();
            }
            string cached = __instance._cachedOriginalText;
            if (cached != null)
            {
                __instance._cachedOriginalText = cached.Replace("%", string.Empty).Trim();
            }
        }
    }

    internal class NumberSliderRecursionGuardPatch : ModulePatch
    {
        private const int MaxDepth = 8;

        private static int _depth;
        private static bool _logged;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(NumberSlider), nameof(NumberSlider.SetCurrentValue), new[] { typeof(float) });
        }

        [PatchPrefix]
        private static bool Prefix(NumberSlider __instance, float value)
        {
            _depth++;
            if (_depth <= MaxDepth)
            {
                return true;
            }

            if (!_logged)
            {
                _logged = true;
                Plugin.Log.LogError("NumberSlider.SetCurrentValue looped on '" + __instance.name + "' (value " + value + "), stopped it. call chain:\n" + Environment.StackTrace);
            }
            return false;
        }

        [PatchFinalizer]
        private static Exception Finalizer(Exception __exception)
        {
            _depth--;
            return __exception;
        }
    }
}

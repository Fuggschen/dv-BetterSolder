using System;
using DV.Customization.Gadgets;
using DV.JObjectExtstensions;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace BetterSolder.Patches
{
    // The gun swaps any loaded reel for an empty reel on its first soldering tick and keeps the solder
    // as a unit count. These patches size that count for our reels, hand out empty reels in the reel's
    // color and drive the coil visuals.
    [HarmonyPatch(typeof(GadgetSolderingTool))]
    public static class SolderingToolPatches
    {
        private const string SaveKey = "BetterSolder_Variant";

        // Runs after the vanilla reload filled the gun for one gadget. ReloadResource itself is small
        // enough for the JIT to inline, which would bypass a patch on it.
        [HarmonyPatch(nameof(GadgetSolderingTool.OnMagazineDataChanged))]
        [HarmonyPostfix]
        private static void OnMagazineDataChangedPostfix(GadgetSolderingTool __instance, int sourceIndex, int destinationIndex)
        {
            var spool = __instance.currentSpool;
            if (__instance.ignoreMagazineDataChange || sourceIndex != 0 || destinationIndex != -1 || spool == null)
            {
                return;
            }

            var marker = spool.GetComponent<SolderVariantMarker>();
            if (marker == null)
            {
                var state = __instance.GetComponent<GunVariantState>();
                if (state != null)
                {
                    state.Clear();
                }
                return;
            }

            State(__instance).Set(marker.variant);
            if (!spool.isSpent)
            {
                __instance.remainingUnits = SolderVariantInfo.Get(marker.variant).LoadedUnits;
            }
            __instance.OnUnitsChanged();
        }

        public struct SolderingTick
        {
            public int UnitsBefore;
            public GameObject? VanillaEmptyReel;
        }

        // The first tick replaces the loaded reel with emptyCoilItemPrefab, so ours points at an empty reel in the same color.
        [HarmonyPatch(nameof(GadgetSolderingTool.ProcessSoldering))]
        [HarmonyPrefix]
        private static void ProcessSolderingPrefix(GadgetSolderingTool __instance, out SolderingTick __state)
        {
            __state = new SolderingTick
            {
                UnitsBefore = __instance.remainingUnits,
                VanillaEmptyReel = __instance.emptyCoilItemPrefab,
            };
            var info = Info(__instance);
            var empty = info == null ? null : ReelFactory.EmptyPrefab(info);
            if (empty != null)
            {
                __instance.emptyCoilItemPrefab = empty;
            }
        }

        // Infinite reels spin by what was soldered, then get their units back.
        [HarmonyPatch(nameof(GadgetSolderingTool.ProcessSoldering))]
        [HarmonyPostfix]
        private static void ProcessSolderingPostfix(GadgetSolderingTool __instance, SolderingTick __state)
        {
            __instance.emptyCoilItemPrefab = __state.VanillaEmptyReel;
            var info = Info(__instance);
            if (info == null || !info.IsInfinite)
            {
                return;
            }

            var state = State(__instance);
            int used = __state.UnitsBefore - __instance.remainingUnits;
            state.InfiniteAngle -= (float)used / SolderVariantInfo.UnitsPerGadget * __instance.coilRevolutionsPerDose * 360f;
            state.InfiniteAngle %= 360f;
            __instance.remainingUnits = info.LoadedUnits;
            __instance.OnUnitsChanged();
        }

        // Vanilla sizes the wire for one gadget, so bigger reels would render oversized and never visibly shrink.
        // The rotation stays vanilla: the coil turns the same amount per gadget for every reel.
        [HarmonyPatch(nameof(GadgetSolderingTool.OnUnitsChanged))]
        [HarmonyPostfix]
        private static void OnUnitsChangedPostfix(GadgetSolderingTool __instance)
        {
            var state = __instance.GetComponent<GunVariantState>();
            if (state == null || state.Variant == null)
            {
                return;
            }
            // 0 means no reel; -1 is a spent reel, which keeps its color.
            if (__instance.remainingUnits == 0)
            {
                state.Clear();
                return;
            }
            state.TintCoil(__instance.coil.gameObject);
            if (__instance.remainingUnits < 0)
            {
                return;
            }

            var info = SolderVariantInfo.Get(state.Variant.Value);

            float fill;
            if (info.Gadgets is int gadgets)
            {
                fill = Mathf.Clamp01((float)__instance.remainingUnits / (gadgets * SolderVariantInfo.UnitsPerGadget));
            }
            else
            {
                fill = 1f;
                __instance.coil.localRotation = Quaternion.AngleAxis(state.InfiniteAngle, Vector3.left);
            }
            float size = __instance.coilEmptySize + Mathf.Sqrt(fill) * (1f - __instance.coilEmptySize);
            __instance.coilWire.localScale = new Vector3(1f, size, size);
        }

        // The gun's own save holds only the unit count, so the reel type is saved next to it.
        [HarmonyPatch(nameof(GadgetSolderingTool.OnSaveDataRequested))]
        [HarmonyPostfix]
        private static void OnSaveDataRequestedPostfix(GadgetSolderingTool __instance, JObject __result)
        {
            var variant = __instance.GetComponent<GunVariantState>()?.Variant;
            if (variant != null)
            {
                __result.SetString(SaveKey, variant.Value.ToString());
            }
        }

        [HarmonyPatch(nameof(GadgetSolderingTool.OnAfterMagazineDataLoaded))]
        [HarmonyPostfix]
        private static void OnAfterMagazineDataLoadedPostfix(GadgetSolderingTool __instance, JObject data)
        {
            var saved = data?.GetString(SaveKey);
            if (saved == null || __instance.remainingUnits == 0
                || !Enum.TryParse<SolderVariant>(saved, out var variant))
            {
                return;
            }

            State(__instance).Set(variant);
            __instance.OnUnitsChanged();
        }

        private static SolderVariantInfo? Info(GadgetSolderingTool tool)
        {
            var variant = tool.GetComponent<GunVariantState>()?.Variant;
            return variant == null ? null : SolderVariantInfo.Get(variant.Value);
        }

        private static GunVariantState State(GadgetSolderingTool tool)
        {
            var state = tool.GetComponent<GunVariantState>();
            return state != null ? state : tool.gameObject.AddComponent<GunVariantState>();
        }
    }
}

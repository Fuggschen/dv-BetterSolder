using System.Collections.Generic;
using UnityEngine;

namespace BetterSolder
{
    // Builds the item prefabs for our full and empty reels as recolored copies of the vanilla reels.
    public static class ReelFactory
    {
        public const string VanillaReelPrefabName = "SolderingWireReel";
        private const string VanillaEmptyReelPrefabName = "SolderingWireReelEmpty";

        private static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        private static GameObject? holder;

        public static bool IsOurs(string prefabName)
        {
            foreach (var info in SolderVariantInfo.All)
            {
                if (prefabName == info.PrefabName || prefabName == info.EmptyPrefabName)
                {
                    return true;
                }
            }
            return false;
        }

        public static GameObject? Load(string prefabName)
        {
            foreach (var info in SolderVariantInfo.All)
            {
                if (prefabName == info.PrefabName)
                {
                    return Prefab(info);
                }
                if (prefabName == info.EmptyPrefabName)
                {
                    return EmptyPrefab(info);
                }
            }
            return null;
        }

        public static GameObject? Prefab(SolderVariantInfo info)
        {
            var prefab = Build(VanillaReelPrefabName, info.PrefabName, info.Variant);
            if (prefab != null)
            {
                var spec = prefab.GetComponent<InventoryItemSpec>();
                spec.localizationKeyName = info.NameKey;
                spec.localizationKeyDescription = info.DescriptionKey;
            }
            return prefab;
        }

        // Keeps the vanilla "Empty Reel" name; only the housing color tells them apart.
        public static GameObject? EmptyPrefab(SolderVariantInfo info) =>
            Build(VanillaEmptyReelPrefabName, info.EmptyPrefabName, info.Variant);

        private static GameObject? Build(string vanillaName, string prefabName, SolderVariant variant)
        {
            if (prefabs.TryGetValue(prefabName, out var cached) && cached != null)
            {
                return cached;
            }

            var vanilla = Resources.Load(vanillaName) as GameObject;
            if (vanilla == null)
            {
                Main.Error($"Vanilla prefab {vanillaName} not found, cannot build {prefabName}");
                return null;
            }

            // Copies made from a prefab under an inactive parent stay dormant, and copies of
            // the prefab made by the game start active, like vanilla items do.
            if (holder == null)
            {
                holder = new GameObject("BetterSolder_Prefabs");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
            }

            var prefab = Object.Instantiate(vanilla, holder.transform);
            prefab.name = prefabName;

            var spec = prefab.GetComponent<InventoryItemSpec>();
            spec.itemPrefabName = prefabName;

            // A failed icon recolor only costs the colored icon, not the item.
            try
            {
                var icon = HousingTint.Sprite(spec.itemIconSpriteStandard, variant);
                if (icon != null)
                {
                    spec.itemIconSpriteStandard = icon;
                }
            }
            catch (System.Exception exception)
            {
                Main.Error($"Could not recolor the icon of {prefabName}, keeping the vanilla one: {exception}");
            }

            prefab.AddComponent<SolderVariantMarker>().variant = variant;
            HousingTint.Apply(prefab, variant);

            prefabs[prefabName] = prefab;
            Main.Log($"Built prefab {prefabName}");
            return prefab;
        }
    }
}

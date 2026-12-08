using System.Collections.Generic;
using System.Linq;
using DV.Shops;
using HarmonyLib;
using UnityEngine;

namespace BetterSolder.Patches
{
    // Sells our reels wherever the vanilla reel is sold, on recolored copies of its shelf display.
    [HarmonyPatch(typeof(GlobalShopController), nameof(GlobalShopController.Awake))]
    public static class ShopPatch
    {
        private static void Postfix(GlobalShopController __instance)
        {
            var vanillaData = __instance.shopItemsData.FirstOrDefault(data =>
                data.item != null && data.item.ItemPrefabName == ReelFactory.VanillaReelPrefabName);
            if (vanillaData == null)
            {
                Main.Error("Vanilla solder reel is not in the shop data, our reels are not sold");
                return;
            }

            __instance.SetupListeners(false);
            foreach (var info in SolderVariantInfo.All)
            {
                var spec = ReelFactory.Prefab(info)?.GetComponent<InventoryItemSpec>();
                if (spec == null || __instance.GetShopItemData(spec) != null)
                {
                    continue;
                }

                __instance.shopItemsData.Add(new ShopItemData
                {
                    item = spec,
                    shelfItem = vanillaData.shelfItem,
                    amount = vanillaData.amount,
                    basePrice = info.Price,
                    isGlobal = vanillaData.isGlobal,
                    careerOnly = vanillaData.careerOnly,
                    soldOnlyAt = vanillaData.soldOnlyAt?.ToList() ?? new List<Shop>(),
                });

                foreach (var shop in __instance.globalShopList)
                {
                    AddShelfItem(shop, vanillaData.item, spec, info.Variant);
                }
            }
            // Same order as Awake: stock and prices for the new entries, then purchase listeners for the new modules.
            __instance.InitializeShopData();
            __instance.SetupListeners(true);
        }

        private static void AddShelfItem(Shop shop, InventoryItemSpec vanillaSpec, InventoryItemSpec spec, SolderVariant variant)
        {
            var vanillaModule = shop.scanItemResourceModules.FirstOrDefault(module =>
                module != null && module.sellingItemSpec == vanillaSpec);
            if (vanillaModule == null)
            {
                return;
            }

            // The copy is made under an inactive parent so its Awake runs only after it sells our reel.
            var staging = new GameObject("BetterSolder_Staging");
            staging.SetActive(false);
            var copy = Object.Instantiate(vanillaModule.gameObject, staging.transform);
            copy.name = $"{spec.ItemPrefabName}_ShelfItem";

            // ShelfItem.Awake adds the box collider; the vanilla one may have done so already.
            foreach (var collider in copy.GetComponents<BoxCollider>())
            {
                Object.DestroyImmediate(collider);
            }

            var module = copy.GetComponent<ScanItemCashRegisterModule>();
            module.sellingItemSpec = spec;
            HousingTint.Apply(copy, variant);

            // Same local pose as the vanilla display, in case the shelves have no free spot left.
            copy.transform.SetParent(vanillaModule.transform.parent, false);
            Object.Destroy(staging);

            // ShopShelves places every module of the shop on a free shelf spot a frame after loading.
            shop.scanItemResourceModules = shop.scanItemResourceModules.AddItem(module).ToArray();
            shop.cashRegister.registerModules = shop.cashRegister.registerModules.AddItem(module).ToArray();
        }
    }

    // On quit our prefabs can be destroyed before the shop, which then trips over their entries.
    [HarmonyPatch(typeof(GlobalShopController), nameof(GlobalShopController.OnDestroy))]
    public static class ShopDestroyPatch
    {
        private static void Prefix(GlobalShopController __instance)
        {
            __instance.shopItemsData.RemoveAll(data => data.item == null);
        }
    }
}

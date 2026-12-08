using HarmonyLib;
using I2.Loc;

namespace BetterSolder.Patches
{
    // English only: the item names and descriptions come from SolderVariantInfo.
    [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.TryGetTranslation))]
    public static class LocalizationPatch
    {
        private static bool Prefix(string Term, out string? Translation, ref bool __result)
        {
            Translation = null;
            var info = Term == null ? null : SolderVariantInfo.FindByKey(Term);
            if (info == null)
            {
                return true;
            }

            Translation = Term == info.NameKey ? info.DisplayName : info.Description;
            __result = true;
            return false;
        }
    }
}

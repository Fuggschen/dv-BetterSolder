using System.Collections.Generic;
using UnityEngine;

namespace BetterSolder
{
    // Added to a soldering gun once one of our reels is loaded. The gun itself only tracks units.
    public class GunVariantState : MonoBehaviour
    {
        public SolderVariant? Variant { get; private set; }

        // Coil angle for infinite reels, whose unit count never moves.
        public float InfiniteAngle { get; set; }

        private readonly Dictionary<Renderer, Material[]> originalMaterials = new Dictionary<Renderer, Material[]>();

        public void Set(SolderVariant variant)
        {
            if (Variant != variant)
            {
                RestoreMaterials();
            }
            Variant = variant;
        }

        public void Clear()
        {
            RestoreMaterials();
            Variant = null;
        }

        public void TintCoil(GameObject coil)
        {
            if (Variant == null || originalMaterials.Count > 0)
            {
                return;
            }

            foreach (var renderer in HousingTint.HousingRenderers(coil))
            {
                originalMaterials[renderer] = renderer.sharedMaterials;
            }
            HousingTint.Apply(coil, Variant.Value);
        }

        private void RestoreMaterials()
        {
            foreach (var entry in originalMaterials)
            {
                if (entry.Key != null)
                {
                    entry.Key.sharedMaterials = entry.Value;
                }
            }
            originalMaterials.Clear();
        }
    }
}

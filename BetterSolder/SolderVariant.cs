using System.Linq;
using UnityEngine;

namespace BetterSolder
{
    public enum SolderVariant
    {
        Premium,
        Super,
        Infinite,
    }

    public sealed class SolderVariantInfo
    {
        // One gadget takes 65536 units; vanilla reels add a tenth on top (GadgetSolderingTool.SOLDERING_BONUS_UNITS).
        public const int UnitsPerGadget = 65536;
        public const int BonusUnits = 6553;
        private const float VanillaPrice = 200f;

        public static readonly SolderVariantInfo[] All =
        {
            new SolderVariantInfo(SolderVariant.Premium, "Premium Solder",
                "A blue reel holding enough wire to solder five gadgets.",
                5, 5f, new Color(0.16f, 0.42f, 0.95f)),
            new SolderVariantInfo(SolderVariant.Super, "Super Solder",
                "A red reel holding enough wire to solder twenty-five gadgets.",
                25, 25f, new Color(0.86f, 0.12f, 0.1f)),
            new SolderVariantInfo(SolderVariant.Infinite, "Infinite Solder",
                "A gold reel that never runs out. Once loaded, it stays in the soldering gun for good.",
                null, 1000f, new Color(1f, 0.76f, 0.2f)),
        };

        public SolderVariant Variant { get; }
        public string DisplayName { get; }
        public string Description { get; }

        // Null means the reel never runs out.
        public int? Gadgets { get; }
        public float Price { get; }
        public Color HousingColor { get; }

        public string PrefabName => $"BetterSolder_{Variant}";
        public string EmptyPrefabName => $"BetterSolder_{Variant}Empty";
        public string NameKey => $"bettersolder/{Variant}/name";
        public string DescriptionKey => $"bettersolder/{Variant}/description";
        public bool IsInfinite => Gadgets == null;

        // Infinite reels sit at one full gadget plus bonus, so the gun treats them as a full vanilla coil.
        public int LoadedUnits => (Gadgets ?? 1) * UnitsPerGadget + BonusUnits;

        private SolderVariantInfo(SolderVariant variant, string displayName, string description,
            int? gadgets, float priceFactor, Color housingColor)
        {
            Variant = variant;
            DisplayName = displayName;
            Description = description;
            Gadgets = gadgets;
            Price = VanillaPrice * priceFactor;
            HousingColor = housingColor;
        }

        public static SolderVariantInfo Get(SolderVariant variant) => All.First(info => info.Variant == variant);

        public static SolderVariantInfo? FindByKey(string key) =>
            All.FirstOrDefault(info => info.NameKey == key || info.DescriptionKey == key);
    }

    // Marks a reel item as one of ours, so the soldering gun knows what it was loaded with.
    public class SolderVariantMarker : MonoBehaviour
    {
        public SolderVariant variant;
    }
}

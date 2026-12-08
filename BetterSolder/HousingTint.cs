using System.Collections.Generic;
using UnityEngine;

namespace BetterSolder
{
    // Recolors the teal reel housing in copies of the game's own textures; no game asset ships with the mod.
    public static class HousingTint
    {
        // Renderers of the reel body on the reel item, its shop previews and the gun's loaded coil.
        // The wire renderers are named SolderingWire*, so they keep the copper look.
        private const string HousingRendererPrefix = "SolderingReel";

        // The vanilla housing teal, measured on SolderingGun_01d.png and SolderingWireReel_Icon.png.
        // Pixels within FullHueDistance of the teal hue are fully recolored, fading out by ZeroHueDistance,
        // which keeps the blue-grey label and wire out. Saturation fades in the same way.
        private const float TealHue = 0.49f;
        private const float FullHueDistance = 0.04f;
        private const float ZeroHueDistance = 0.08f;
        private const float MinSaturation = 0.12f;
        private const float FullSaturation = 0.28f;

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private static readonly Dictionary<(Material, SolderVariant), Material> materials =
            new Dictionary<(Material, SolderVariant), Material>();

        private static readonly Dictionary<(Texture, SolderVariant), Texture2D> textures =
            new Dictionary<(Texture, SolderVariant), Texture2D>();

        public static void Apply(GameObject root, SolderVariant variant)
        {
            foreach (var renderer in HousingRenderers(root))
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] != null)
                    {
                        shared[i] = Material(shared[i], variant);
                    }
                }
                renderer.sharedMaterials = shared;
            }
        }

        public static IEnumerable<Renderer> HousingRenderers(GameObject root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.StartsWith(HousingRendererPrefix))
                {
                    yield return renderer;
                }
            }
        }

        public static Material Material(Material vanilla, SolderVariant variant)
        {
            if (materials.TryGetValue((vanilla, variant), out var cached) && cached != null)
            {
                return cached;
            }

            var material = new Material(vanilla) { name = $"{vanilla.name}_{variant}" };
            var source = vanilla.GetTexture(MainTexId);
            if (source != null)
            {
                material.SetTexture(MainTexId, Texture(source, variant, icon: false));
            }
            materials[(vanilla, variant)] = material;
            return material;
        }

        public static Sprite? Sprite(Sprite? vanilla, SolderVariant variant)
        {
            if (vanilla == null)
            {
                return null;
            }

            // Built on a recolored copy of the whole texture, using rect, not textureRect: textureRect is only
            // the trimmed area around the reel, and the inventory would stretch that crop over the whole slot.
            var atlas = Texture(vanilla.texture, variant, icon: true);
            var rect = vanilla.rect;
            var pivot = new Vector2(vanilla.pivot.x / rect.width, vanilla.pivot.y / rect.height);
            var sprite = UnityEngine.Sprite.Create(atlas, rect, pivot, vanilla.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = $"{vanilla.name}_{variant}";
            return sprite;
        }

        private static Texture2D Texture(Texture source, SolderVariant variant, bool icon)
        {
            if (textures.TryGetValue((source, variant), out var cached) && cached != null)
            {
                return cached;
            }

            var pixels = ReadPixels(source, new Rect(0, 0, source.width, source.height));
            Recolor(pixels, SolderVariantInfo.Get(variant).HousingColor);
            // The inventory shows the icon at about two thirds of its size. Without mipmaps that
            // minification aliases, which the bright housing colors make plainly visible.
            bool mipmaps = icon || (source is Texture2D source2D && source2D.mipmapCount > 1);
            var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, mipmaps)
            {
                name = $"{source.name}_{variant}",
                filterMode = icon ? FilterMode.Trilinear : source.filterMode,
                anisoLevel = source.anisoLevel,
                wrapMode = source.wrapMode,
            };
            texture.SetPixels(pixels);
            texture.Apply(mipmaps);
            textures[(source, variant)] = texture;
            return texture;
        }

        // Game textures are not readable, so they are copied through a RenderTexture first.
        private static Color[] ReadPixels(Texture source, Rect region)
        {
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, target);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var copy = new Texture2D((int)region.width, (int)region.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(region, 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);

            var pixels = copy.GetPixels();
            Object.Destroy(copy);
            return pixels;
        }

        // Final brightness of the recolored housing. The icon's teal sits at about 0.29, so this doubles it.
        private const float HousingValue = 0.57f;

        // Teal pixels get the housing hue and keep their own shading. The texture's typical housing
        // brightness differs between the dark icon and the model texture, so it is measured per texture
        // and scaled to HousingValue; icon and model then show the same color.
        private static void Recolor(Color[] pixels, Color housing)
        {
            var weights = new float[pixels.Length];
            var housingValues = new List<float>();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color.RGBToHSV(pixels[i], out float hue, out float saturation, out float value);
                weights[i] = TealWeight(hue, saturation);
                if (weights[i] >= 0.99f)
                {
                    housingValues.Add(value);
                }
            }
            if (housingValues.Count == 0)
            {
                return;
            }
            housingValues.Sort();
            float brightness = HousingValue / Mathf.Max(housingValues[housingValues.Count / 2], 0.01f);

            Color.RGBToHSV(housing, out float housingHue, out float housingSaturation, out _);
            for (int i = 0; i < pixels.Length; i++)
            {
                if (weights[i] <= 0f)
                {
                    continue;
                }
                var pixel = pixels[i];
                Color.RGBToHSV(pixel, out _, out float saturation, out float value);
                var shifted = Color.HSVToRGB(housingHue, Mathf.Max(saturation, housingSaturation * 0.8f),
                    Mathf.Clamp01(value * brightness));
                shifted.a = pixel.a;
                pixels[i] = Color.Lerp(pixel, shifted, weights[i]);
            }
        }

        private static float TealWeight(float hue, float saturation)
        {
            float hueDistance = Mathf.Abs(hue - TealHue);
            float hueWeight = 1f - Mathf.Clamp01((hueDistance - FullHueDistance) / (ZeroHueDistance - FullHueDistance));
            float saturationWeight = Mathf.Clamp01((saturation - MinSaturation) / (FullSaturation - MinSaturation));
            return hueWeight * saturationWeight;
        }
    }
}

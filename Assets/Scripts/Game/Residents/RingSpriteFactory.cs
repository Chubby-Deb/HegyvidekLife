using UnityEngine;

namespace HL.Game.Residents
{
    /// <summary>
    /// Generates the anti-aliased white ring used by the mood ring and the selection marker. The editor builder writes it
    /// to a PNG once; at runtime it is only used as a fallback when the generated sprite is missing.
    /// </summary>
    public static class RingSpriteFactory
    {
        /// <summary>Texture size in pixels.</summary>
        public const int Size = 128;
        /// <summary>Outer radius as a fraction of half the size.</summary>
        public const float OuterFraction = 0.94f;
        /// <summary>Inner radius as a fraction of half the size.</summary>
        public const float InnerFraction = 0.70f;
        /// <summary>Alpha of the filled disc inside the ring (a soft backdrop for the feeling icon).</summary>
        public const float InnerFillAlpha = 0.55f;

        /// <summary>Creates the RGBA pixels of the ring: white ring, translucent dark disc inside.</summary>
        public static Color32[] CreatePixels()
        {
            var pixels = new Color32[Size * Size];
            float half = Size * 0.5f;
            float outer = half * OuterFraction;
            float inner = half * InnerFraction;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ringAlpha = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                    float discAlpha = Mathf.Clamp01(inner - d + 0.5f) * InnerFillAlpha;
                    // ring is white; the inner disc is dark grey so a tinted ring keeps a readable icon backdrop
                    float a = Mathf.Max(ringAlpha, discAlpha);
                    float shade = a > 0f ? Mathf.Lerp(0.12f, 1f, ringAlpha / a) : 1f;
                    byte c = (byte)Mathf.RoundToInt(shade * 255f);
                    pixels[y * Size + x] = new Color32(c, c, c, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            return pixels;
        }

        /// <summary>Creates a texture with the ring (mipmapped, clamped, bilinear).</summary>
        public static Texture2D CreateTexture()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            texture.name = "HL_MoodRing";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels32(CreatePixels());
            texture.Apply(true, false);
            return texture;
        }

        private static Sprite runtimeSprite;

        /// <summary>Runtime fallback sprite (created once per session).</summary>
        public static Sprite RuntimeSprite()
        {
            if (runtimeSprite == null)
            {
                Texture2D texture = CreateTexture();
                runtimeSprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
                runtimeSprite.name = "HL_MoodRing";
            }
            return runtimeSprite;
        }
    }
}

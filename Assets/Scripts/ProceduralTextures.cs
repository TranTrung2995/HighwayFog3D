using UnityEngine;

namespace HighwayFog3D
{
    public static class ProceduralTextures
    {
        private static Texture2D asphaltTex;
        private static Texture2D wastelandTex;
        private static Texture2D armorMetalTex;

        public static Texture2D GetAsphaltTexture()
        {
            if (asphaltTex != null) return asphaltTex;
            int size = 256;
            asphaltTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            asphaltTex.wrapMode = TextureWrapMode.Repeat;
            asphaltTex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.14f, y * 0.14f);
                    float fine = Mathf.PerlinNoise(x * 0.55f + 17f, y * 0.55f + 31f);
                    float v = Mathf.Lerp(0.14f, 0.25f, n * 0.65f + fine * 0.35f);

                    // Subtle tire wear tracks along lanes
                    float laneDist = Mathf.Abs((x / (float)size) - 0.33f);
                    float laneDist2 = Mathf.Abs((x / (float)size) - 0.66f);
                    if (laneDist < 0.06f || laneDist2 < 0.06f) v *= 0.86f;

                    asphaltTex.SetPixel(x, y, new Color(v, v + 0.008f, v + 0.018f, 1f));
                }
            }
            asphaltTex.Apply();
            return asphaltTex;
        }

        public static Texture2D GetWastelandTexture()
        {
            if (wastelandTex != null) return wastelandTex;
            int size = 256;
            wastelandTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            wastelandTex.wrapMode = TextureWrapMode.Repeat;
            wastelandTex.filterMode = FilterMode.Bilinear;

            Color dryEarth = new Color(0.42f, 0.33f, 0.22f);
            Color crackedSand = new Color(0.54f, 0.43f, 0.28f);
            Color dryGrass = new Color(0.32f, 0.31f, 0.20f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float broad = Mathf.PerlinNoise(x * 0.05f, y * 0.05f);
                    float detail = Mathf.PerlinNoise(x * 0.22f + 43f, y * 0.22f + 19f);
                    Color c = Color.Lerp(dryEarth, crackedSand, broad);
                    if (detail > 0.68f) c = Color.Lerp(c, dryGrass, 0.45f);
                    wastelandTex.SetPixel(x, y, c);
                }
            }
            wastelandTex.Apply();
            return wastelandTex;
        }

        public static Texture2D GetArmorMetalTexture()
        {
            if (armorMetalTex != null) return armorMetalTex;
            int size = 128;
            armorMetalTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            armorMetalTex.wrapMode = TextureWrapMode.Repeat;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.25f, y * 0.08f);
                    float v = Mathf.Lerp(0.18f, 0.34f, n);
                    bool seam = (x % 32 == 0 || y % 32 == 0);
                    if (seam) v *= 0.62f;
                    armorMetalTex.SetPixel(x, y, new Color(v, v + 0.02f, v + 0.04f, 1f));
                }
            }
            armorMetalTex.Apply();
            return armorMetalTex;
        }
    }
}

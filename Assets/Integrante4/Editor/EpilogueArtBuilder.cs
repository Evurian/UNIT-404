using System.IO;
using UnityEditor;
using UnityEngine;

// Illustrated pages of the epilogue (GDD 11.8): each culture's level render (Art/Screens/Fondo_*.png) turned into an
// ink-and-wash drawing on parchment: sepia wash in a few tones, ink lines from the edges of the image, paper grain and
// a ragged border that fades into the page. Output: Resources/Epilogo/Pagina_<n>.png (800x600), loaded by EpilogueBook.
public static class EpilogueArtBuilder
{
    const string Source = "Assets/Integrante4/Art/Screens/Fondo_";
    public const string Folder = "Assets/Integrante4/Resources/Epilogo/";
    public const int W = 800, H = 600;
    static readonly string[] Cultures = { "Mesopotamia", "Egipto", "Grecia", "China", "Mayas", "Aztecas", "Incas" };

    static readonly Color Paper = new Color(0.93f, 0.86f, 0.70f);
    static readonly Color Ink = new Color(0.20f, 0.12f, 0.06f);

    [MenuItem("UNIT-404/Integrante 4/Ilustrar páginas del epílogo")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        for (int i = 0; i < Cultures.Length; i++)
        {
            var src = new Texture2D(2, 2);
            src.LoadImage(File.ReadAllBytes(Source + Cultures[i] + ".png"));
            Color[] page = Illustrate(src, 1234 + i);
            Object.DestroyImmediate(src);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(page);
            tex.Apply();
            string path = Folder + "Pagina_" + (i + 1) + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 1024;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        AssetDatabase.Refresh();
        Debug.Log("EPILOGO_OK " + Cultures.Length);
    }

    static Color[] Illustrate(Texture2D src, int seed)
    {
        // 4:3 crop from the centre of the 16:9 render, sampled down to W x H.
        float cropW = src.height * 4f / 3f, x0 = (src.width - cropW) / 2f;
        var lum = new float[W * H];
        var col = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = src.GetPixelBilinear((x0 + (x + 0.5f) / W * cropW) / src.width, (y + 0.5f) / H);
                col[y * W + x] = c;
                lum[y * W + x] = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            }
        float[] soft = Blur(lum, 2);
        var rnd = new System.Random(seed);
        var grain = new float[W * H];
        for (int k = 0; k < grain.Length; k++) grain[k] = (float)rnd.NextDouble();
        grain = Blur(grain, 1);
        float[] fibres = Blur(Noise(seed + 7, 0.02f), 6);

        var outp = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                // ink: Sobel on the softened luminance
                float gx = S(soft, x + 1, y) - S(soft, x - 1, y), gy = S(soft, x, y + 1) - S(soft, x, y - 1);
                float edge = Mathf.Clamp01((Mathf.Sqrt(gx * gx + gy * gy) - 0.022f) * 14f);
                // wash: few tones of the luminance, tinted sepia with a hint of the original colour
                float l = Mathf.Floor(Mathf.Pow(soft[i], 0.85f) * 5f + 0.5f) / 5f;
                Color sepia = Color.Lerp(Ink, Paper, 0.25f + 0.75f * l);
                Color hint = Color.Lerp(sepia, col[i], 0.22f);
                Color c = Color.Lerp(hint, Ink, edge * 0.92f);
                c *= 0.94f + 0.1f * grain[i];
                // ragged vignette into the paper
                float dx = Mathf.Min(x, W - 1 - x) / (float)W, dy = Mathf.Min(y, H - 1 - y) / (float)H;
                float border = Mathf.Min(dx * 1.3f, dy) + (fibres[i] - 0.5f) * 0.05f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.08f, border));
                c.a = a;
                outp[i] = c;
            }
        return outp;
    }

    static float[] Noise(int seed, float density)
    {
        var r = new System.Random(seed);
        var n = new float[W * H];
        for (int k = 0; k < n.Length; k++) n[k] = r.NextDouble() < density ? 1f : 0f;
        return n;
    }

    static float S(float[] a, int x, int y) => a[Mathf.Clamp(y, 0, H - 1) * W + Mathf.Clamp(x, 0, W - 1)];

    // Box blur of radius r, twice (close to a gaussian).
    static float[] Blur(float[] a, int r)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            var b = new float[a.Length];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float s = 0f;
                    for (int k = -r; k <= r; k++) s += S(a, x + k, y);
                    b[y * W + x] = s / (2 * r + 1);
                }
            var c = new float[a.Length];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float s = 0f;
                    for (int k = -r; k <= r; k++) s += S(b, x, y + k);
                    c[y * W + x] = s / (2 * r + 1);
                }
            a = c;
        }
        return a;
    }
}

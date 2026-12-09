using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Renk başına paylaşılan malzemeler. Temel malzemeler kurulumda üretilir (shader'lar derlemeye girsin diye).</summary>
    public static class Malzeme
    {
        public static KarakterKatalogu kat;
        static readonly Dictionary<long, Material> onbellek = new Dictionary<long, Material>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Smooth = Shader.PropertyToID("_Smoothness"), Metal = Shader.PropertyToID("_Metallic"), BaseMap = Shader.PropertyToID("_BaseMap");

        static long Anahtar(Color32 c, int tur, int ek) => ((long)tur << 56) | ((long)ek << 32) | ((long)c.r << 24) | ((long)c.g << 16) | ((long)c.b << 8) | c.a;

        public static Material Al(Color renk, float puruzsuz = 0.15f, float metal = 0f)
        {
            long k = Anahtar(renk, 0, Mathf.RoundToInt(puruzsuz * 20) * 32 + Mathf.RoundToInt(metal * 20));
            if (onbellek.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(kat.temelMat) { name = "Renk" }; m.SetColor(BaseColor, renk); m.SetFloat(Smooth, puruzsuz); m.SetFloat(Metal, metal); m.enableInstancing = true;
            onbellek[k] = m; return m;
        }
        public static Material Dokulu(Texture2D doku, Color renk, float puruzsuz = 0.2f)
        {
            var m = new Material(kat.temelMat) { name = "Dokulu" }; m.SetColor(BaseColor, renk); m.SetTexture(BaseMap, doku); m.SetFloat(Smooth, puruzsuz); return m;
        }
        public static Material Isiksiz(Color renk)
        {
            long k = Anahtar(renk, 1, 0);
            if (onbellek.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(kat.isiksizMat) { name = "Isiksiz" }; m.SetColor(BaseColor, renk); onbellek[k] = m; return m;
        }
        public static Material Cam(Color renk)
        {
            long k = Anahtar(renk, 2, 0);
            if (onbellek.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(kat.camMat) { name = "Cam" }; m.SetColor(BaseColor, renk); onbellek[k] = m; return m;
        }
        public static void Temizle() { onbellek.Clear(); }

        /// <summary>Karo dokusu: derz çizgili, hafif gürültülü.</summary>
        public static Texture2D KaroDoku(int boyut, int karo, Color zemin, Color derz, float gurultu, int tohum)
        {
            var t = new Texture2D(boyut, boyut, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, filterMode = FilterMode.Trilinear };
            var px = new Color32[boyut * boyut]; var r = new System.Random(tohum); int adim = boyut / karo;
            var ton = new float[karo * karo]; for (int i = 0; i < ton.Length; i++) ton[i] = 1f + ((float)r.NextDouble() - 0.5f) * gurultu * 2f;
            for (int y = 0; y < boyut; y++) for (int x = 0; x < boyut; x++)
            {
                bool d = x % adim < 2 || y % adim < 2; float k = ton[(y / adim) % karo * karo + (x / adim) % karo] * (1f + ((float)r.NextDouble() - 0.5f) * gurultu * 0.5f);
                px[y * boyut + x] = d ? (Color32)derz : (Color32)(zemin * k);
            }
            t.SetPixels32(px); t.Apply(true); return t;
        }
    }
}

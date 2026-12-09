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

    /// <summary>Kutulardan ve silindirlerden model kuran küçük yardımcı. Her malzeme bir alt mesh olur.</summary>
    public class Yapici
    {
        class Grup { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>(); }
        readonly Dictionary<Material, Grup> gruplar = new Dictionary<Material, Grup>();
        readonly List<Material> sira = new List<Material>();
        public Matrix4x4 m = Matrix4x4.identity;
        public float uvOlcek = 1f;

        Grup G(Material mat) { if (!gruplar.TryGetValue(mat, out var g)) { g = new Grup(); gruplar[mat] = g; sira.Add(mat); } return g; }

        public void Dortgen(Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var g = G(mat); a = m.MultiplyPoint3x4(a); b = m.MultiplyPoint3x4(b); c = m.MultiplyPoint3x4(c); d = m.MultiplyPoint3x4(d);
            var nrm = Vector3.Cross(b - a, c - a).normalized; int i = g.v.Count;
            g.v.Add(a); g.v.Add(b); g.v.Add(c); g.v.Add(d); for (int k = 0; k < 4; k++) g.n.Add(nrm);
            float ax = Mathf.Abs(nrm.x), ay = Mathf.Abs(nrm.y), az = Mathf.Abs(nrm.z);
            foreach (var p in new[] { a, b, c, d }) g.uv.Add((ay >= ax && ay >= az ? new Vector2(p.x, p.z) : ax >= az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * uvOlcek);
            g.t.Add(i); g.t.Add(i + 1); g.t.Add(i + 2); g.t.Add(i); g.t.Add(i + 2); g.t.Add(i + 3);
        }

        public void Kutu(Material mat, Vector3 merkez, Vector3 boyut) => Kutu(mat, merkez, boyut, Quaternion.identity);
        public void Kutu(Material mat, Vector3 merkez, Vector3 boyut, Quaternion rot)
        {
            var h = boyut * 0.5f; var p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = merkez + rot * new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            Dortgen(mat, p[4], p[5], p[7], p[6]); Dortgen(mat, p[1], p[0], p[2], p[3]);   // +z, -z
            Dortgen(mat, p[5], p[1], p[3], p[7]); Dortgen(mat, p[0], p[4], p[6], p[2]);   // +x, -x
            Dortgen(mat, p[6], p[7], p[3], p[2]); Dortgen(mat, p[0], p[1], p[5], p[4]);   // +y, -y
        }
        /// <summary>İki x, y, z sınırı arasında kutu.</summary>
        public void Aralik(Material mat, float x0, float x1, float y0, float y1, float z0, float z1) =>
            Kutu(mat, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)));

        public void Silindir(Material mat, Vector3 a, Vector3 b, float r, int kenar = 10, bool kapak = true, float r2 = -1f)
        {
            if (r2 < 0) r2 = r; var eksen = (b - a).normalized; var u = Vector3.Cross(eksen, Mathf.Abs(eksen.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var w = Vector3.Cross(eksen, u);
            var g = G(mat);
            for (int i = 0; i < kenar; i++)
            {
                float a0 = i * Mathf.PI * 2 / kenar, a1 = (i + 1) * Mathf.PI * 2 / kenar;
                var d0 = u * Mathf.Cos(a0) + w * Mathf.Sin(a0); var d1 = u * Mathf.Cos(a1) + w * Mathf.Sin(a1);
                int k = g.v.Count;
                g.v.Add(m.MultiplyPoint3x4(a + d0 * r)); g.v.Add(m.MultiplyPoint3x4(a + d1 * r)); g.v.Add(m.MultiplyPoint3x4(b + d1 * r2)); g.v.Add(m.MultiplyPoint3x4(b + d0 * r2));
                g.n.Add(m.MultiplyVector(d0).normalized); g.n.Add(m.MultiplyVector(d1).normalized); g.n.Add(m.MultiplyVector(d1).normalized); g.n.Add(m.MultiplyVector(d0).normalized);
                g.uv.Add(new Vector2(0, 0)); g.uv.Add(new Vector2(1, 0)); g.uv.Add(new Vector2(1, 1)); g.uv.Add(new Vector2(0, 1));
                g.t.Add(k); g.t.Add(k + 2); g.t.Add(k + 1); g.t.Add(k); g.t.Add(k + 3); g.t.Add(k + 2);
                if (kapak)
                {
                    k = g.v.Count; var na = m.MultiplyVector(-eksen).normalized; var nb = -na;
                    g.v.Add(m.MultiplyPoint3x4(a)); g.v.Add(m.MultiplyPoint3x4(a + d0 * r)); g.v.Add(m.MultiplyPoint3x4(a + d1 * r)); g.n.Add(na); g.n.Add(na); g.n.Add(na);
                    g.v.Add(m.MultiplyPoint3x4(b)); g.v.Add(m.MultiplyPoint3x4(b + d0 * r2)); g.v.Add(m.MultiplyPoint3x4(b + d1 * r2)); g.n.Add(nb); g.n.Add(nb); g.n.Add(nb);
                    for (int q = 0; q < 6; q++) g.uv.Add(Vector2.zero);
                    g.t.Add(k); g.t.Add(k + 1); g.t.Add(k + 2); g.t.Add(k + 3); g.t.Add(k + 5); g.t.Add(k + 4);
                }
            }
        }

        public Mesh MeshUret(string ad, out Material[] mats)
        {
            var mesh = new Mesh { name = ad }; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            foreach (var mat in sira) { var g = gruplar[mat]; v.AddRange(g.v); n.AddRange(g.n); uv.AddRange(g.uv); }
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.subMeshCount = sira.Count; int taban = 0;
            for (int i = 0; i < sira.Count; i++) { var g = gruplar[sira[i]]; var t = new int[g.t.Count]; for (int k = 0; k < t.Length; k++) t[k] = g.t[k] + taban; mesh.SetTriangles(t, i); taban += g.v.Count; }
            mesh.RecalculateBounds(); mats = sira.ToArray(); return mesh;
        }

        public GameObject Bitir(string ad, Transform ebeveyn, bool golge = true)
        {
            var go = new GameObject(ad); if (ebeveyn != null) go.transform.SetParent(ebeveyn, false);
            var mesh = MeshUret(ad, out var mats);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
            mr.shadowCastingMode = golge ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}

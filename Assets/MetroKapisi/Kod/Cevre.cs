using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Dünyadaki ve arayüzdeki yazılar için işletim sistemi yazı tipi (Japonca ve Türkçe harfler birlikte).</summary>
    public static class Yazilar
    {
        public static Font font; static Material mat;
        public static void Hazirla(KarakterKatalogu kat)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Helvetica Neue", "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Arial Unicode MS", "Arial" }, 48);
            mat = new Material(kat.yaziMat); mat.mainTexture = font.material.mainTexture;
        }
        public static TextMesh Dunya(Transform ebeveyn, string s, Vector3 konum, Quaternion rot, float boy, Color renk, TextAnchor capa = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Yazi"); go.transform.SetParent(ebeveyn, false); go.transform.localPosition = konum; go.transform.localRotation = rot;
            var tm = go.AddComponent<TextMesh>(); tm.font = font; tm.fontSize = 64; tm.characterSize = boy * 10f / 64f; tm.anchor = capa; tm.alignment = TextAlignment.Center; tm.color = renk; tm.text = s;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return tm;
        }
    }

    /// <summary>İstasyon ve tren. Bütün geometri kutu ve silindirlerden kodla üretilir (özgün, dış varlık yok).</summary>
    public class Cevre
    {
        public readonly Transform kok, trenKok;
        readonly DengeAyarlari A; readonly Transform[] kanatSol, kanatSag; readonly MeshRenderer[] lamba; readonly GameObject[] esya; readonly TextMesh[] pano;
        readonly Material lambaKapali, lambaKirmizi, lambaBeyaz; string panoYazi = "";
        static Color H(uint h) => KarakterKatalogu.H(h);

        public Cevre(Transform ebeveyn, DengeAyarlari ayar)
        {
            A = ayar; kok = new GameObject("Cevre").transform; kok.SetParent(ebeveyn, false);
            trenKok = new GameObject("Tren").transform; trenKok.SetParent(kok, false);
            lambaKapali = Malzeme.Isiksiz(H(0x30262a)); lambaKirmizi = Malzeme.Isiksiz(H(0xff3b30)); lambaBeyaz = Malzeme.Isiksiz(H(0xfff3d0));
            PeronKur(out pano);
            int n = A.KapiSayisi; kanatSol = new Transform[n]; kanatSag = new Transform[n]; lamba = new MeshRenderer[n]; esya = new GameObject[n];
            TrenKur();
        }

        /* ------------------------------------------------------------ peron */
        static Texture2D NoktaDoku()
        {
            const int b = 96; var t = new Texture2D(b, b, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; var px = new Color32[b * b];
            Color32 zemin = H(0xf2c200), nokta = H(0xc99700), parlak = H(0xffdc45);
            for (int y = 0; y < b; y++) for (int x = 0; x < b; x++)
            {
                float fx = (x % 32) - 15.5f, fy = (y % 32) - 15.5f, d = Mathf.Sqrt(fx * fx + fy * fy);
                px[y * b + x] = d < 8f ? (fy > 2f ? parlak : (Color32)Color.Lerp(parlak, nokta, 0.5f)) : d < 10.5f ? nokta : zemin;
            }
            t.SetPixels32(px); t.Apply(true); return t;
        }

        void PeronKur(out TextMesh[] panolar)
        {
            float half = A.YariBoy; Color hat = A.hatRengi;
            var karo = Malzeme.Dokulu(Malzeme.KaroDoku(256, 2, H(0xcbc8c0), H(0x9d9a93), 0.035f, 7), Color.white, 0.32f);
            var duvarKaro = Malzeme.Dokulu(Malzeme.KaroDoku(256, 4, H(0xe9e4d6), H(0xbdb7a8), 0.02f, 11), Color.white, 0.4f);
            var beton = Malzeme.Al(H(0x8d8f93), 0.1f); var beyaz = Malzeme.Al(H(0xf4f4f0), 0.3f); var hatM = Malzeme.Al(hat, 0.3f); var koyu = Malzeme.Al(H(0x3a3d44), 0.2f);
            var sari = Malzeme.Dokulu(NoktaDoku(), Color.white, 0.25f); var basamak = Malzeme.Al(H(0x9a9c9f), 0.15f); var sariDuz = Malzeme.Al(H(0xf2c200), 0.2f);
            var celik = Malzeme.Al(H(0xc4c8cc), 0.6f, 0.25f);

            // zemin ve kenar
            var y = new Yapici { uvOlcek = 1f / 1.2f };
            y.Aralik(karo, -half, half, -0.3f, 0f, -2.08f, 4.5f);
            y.Aralik(beton, -half, half, -1.5f, -0.3f, -2.08f, -1.8f);
            y.Aralik(beyaz, -half, half, 0f, 0.004f, -1.99f, -1.88f);
            // kapı önü sıra işaretleri
            for (int i = 0; i < A.KapiSayisi; i++)
            {
                float dx = A.KapiX(i);
                foreach (float sx in new[] { -0.6f, 0.6f })
                {
                    float a = dx + sx - 0.27f, b = dx + sx + 0.27f;
                    y.Aralik(hatM, a, a + 0.05f, 0, 0.003f, -1.1f, 3.1f); y.Aralik(hatM, b - 0.05f, b, 0, 0.003f, -1.1f, 3.1f); y.Aralik(hatM, a, b, 0, 0.003f, 3.05f, 3.1f);
                    for (int k = 0; k < 4; k++)
                    {
                        float cz = -0.55f + k * 0.95f;
                        y.Kutu(hatM, new Vector3(dx + sx - 0.085f, 0.0025f, cz), new Vector3(0.2f, 0.003f, 0.05f), Quaternion.Euler(0, -38, 0));
                        y.Kutu(hatM, new Vector3(dx + sx + 0.085f, 0.0025f, cz), new Vector3(0.2f, 0.003f, 0.05f), Quaternion.Euler(0, 38, 0));
                    }
                }
                y.Aralik(beyaz, dx - 0.62f, dx + 0.62f, 0, 0.003f, -1.2f, -1.15f);
            }
            // merdivenler
            const int adim = 15; float bh = A.merdivenYukseklik / adim, bz = (A.merdivenZ1 - A.merdivenZ0) / adim;
            foreach (float sx in A.merdivenX)
            {
                for (int i = 0; i < adim; i++)
                {
                    float z0 = A.merdivenZ0 + i * bz;
                    y.Aralik(basamak, sx - 1.7f, sx + 1.7f, 0f, (i + 1) * bh, z0, z0 + bz);
                    y.Aralik(sariDuz, sx - 1.7f, sx + 1.7f, (i + 1) * bh, (i + 1) * bh + 0.004f, z0, z0 + 0.045f);
                }
                y.Aralik(karo, sx - 1.7f, sx + 1.7f, 0f, A.merdivenYukseklik, A.merdivenZ1, 10.2f);
                foreach (float rx in new[] { -1.62f, 0f, 1.62f })
                {
                    y.Silindir(celik, new Vector3(sx + rx, 0.92f, 4.62f), new Vector3(sx + rx, 0.92f + A.merdivenYukseklik, A.merdivenZ1), 0.025f, 8);
                    for (int k = 0; k <= 3; k++) { float ko = k / 3f, zz = Mathf.Lerp(4.62f, A.merdivenZ1, ko), yy = ko * A.merdivenYukseklik; y.Silindir(celik, new Vector3(sx + rx, yy, zz), new Vector3(sx + rx, yy + 0.92f, zz), 0.018f, 6); }
                }
            }
            y.Bitir("Peron", kok, false).GetComponent<MeshRenderer>().receiveShadows = true;

            // sarı kabartmalı şerit (kendi doku ölçeği)
            var ys = new Yapici { uvOlcek = 1f / 0.36f };
            ys.Aralik(sari, -half, half, 0f, 0.012f, A.sariCizgiZ - 0.28f, A.sariCizgiZ + 0.08f);
            ys.Bitir("SariSerit", kok, false);

            // duvarlar, tavan, hat yatağı
            var d = new Yapici { uvOlcek = 1f / 1.6f };
            var tavan = Malzeme.Al(H(0x5c5f66), 0.05f); var karsi = Malzeme.Al(H(0x4b4e56), 0.1f); var balast = Malzeme.Al(H(0x3b3833), 0f); var ray = Malzeme.Al(H(0x9aa0a8), 0.7f, 0.3f); var travers = Malzeme.Al(H(0x5a4a3c), 0f);
            float onceki = -half - 0.3f;
            for (int i = 0; i <= A.merdivenX.Length; i++)
            {
                float son = i < A.merdivenX.Length ? A.merdivenX[i] - 1.9f : half + 0.3f;
                d.Aralik(duvarKaro, onceki, son, 0f, 4.4f, 4.5f, 4.75f); d.Aralik(hatM, onceki, son, 1.12f, 1.26f, 4.49f, 4.5f); d.Aralik(koyu, onceki, son, 0f, 0.14f, 4.47f, 4.5f);
                if (i < A.merdivenX.Length)
                {
                    float sx = A.merdivenX[i]; onceki = sx + 1.9f;
                    d.Aralik(duvarKaro, sx - 1.95f, sx - 1.7f, 0f, 6.6f, 4.5f, 10.4f); d.Aralik(duvarKaro, sx + 1.7f, sx + 1.95f, 0f, 6.6f, 4.5f, 10.4f);
                    d.Aralik(duvarKaro, sx - 1.95f, sx + 1.95f, 0f, 6.6f, 10.2f, 10.45f); d.Aralik(tavan, sx - 1.95f, sx + 1.95f, 6.4f, 6.6f, 4.5f, 10.4f);
                    d.Aralik(koyu, sx - 1.95f, sx + 1.95f, 3.95f, 4.4f, 4.44f, 4.5f);
                }
            }
            for (float px = -half + 3.4f; px < half - 2f; px += 7.1f)
            {
                bool merdiven = false; foreach (float sx in A.merdivenX) if (Mathf.Abs(sx - px) < 2.5f) merdiven = true;
                if (!merdiven) d.Aralik(beyaz, px - 0.25f, px + 0.25f, 0f, 4.4f, 4.3f, 4.5f);
            }
            d.Aralik(duvarKaro, -half - 0.3f, -half, 0f, 4.4f, -2.08f, 4.5f); d.Aralik(duvarKaro, half, half + 0.3f, 0f, 4.4f, -2.08f, 4.5f);
            d.Aralik(tavan, -110f, 110f, 4.4f, 4.6f, -7.1f, 4.75f);
            for (float kx = -half; kx <= half; kx += 6.4f) d.Aralik(koyu, kx - 0.15f, kx + 0.15f, 4.18f, 4.4f, -6.9f, 4.5f);
            d.Aralik(balast, -110f, 110f, -1.5f, -1.2f, -7.1f, -2.08f);
            foreach (float dz in new[] { -0.72f, 0.72f }) d.Aralik(ray, -110f, 110f, -1.15f, -1.01f, A.rayZ + dz - 0.035f, A.rayZ + dz + 0.035f);
            for (float tx = -64f; tx <= 64f; tx += 0.8f) d.Aralik(travers, tx - 0.14f, tx + 0.14f, -1.2f, -1.12f, A.rayZ - 1.15f, A.rayZ + 1.15f);
            d.Aralik(karsi, -110f, 110f, -1.5f, 4.4f, -7.1f, -6.9f); d.Aralik(hatM, -110f, 110f, 0.2f, 0.34f, -6.9f, -6.89f);
            d.Bitir("Yapi", kok, false);

            // ışıklar, karşı duvar afişleri, otomatlar (ışıksız malzeme: kendi kendine parlar)
            var isik = new Yapici(); var ampul = Malzeme.Isiksiz(H(0xfff6e0));
            for (float lx = -half + 1.6f; lx < half; lx += 3.2f) foreach (float lz in new[] { -1.0f, 1.5f, 3.7f }) isik.Aralik(ampul, lx - 0.8f, lx + 0.8f, 4.34f, 4.4f, lz - 0.1f, lz + 0.1f);
            foreach (float sx in A.merdivenX) isik.Aralik(ampul, sx - 0.8f, sx + 0.8f, 6.34f, 6.4f, 7f, 7.2f);
            uint[] afis = { 0xe76f51, 0x2a9d8f, 0xe9c46a, 0x457b9d, 0xf4a261, 0x8ecae6, 0xd62828, 0x6a4c93 }; var r = new System.Random(5);
            int ai = 0;
            for (float ax = -half + 2f; ax < half - 2f; ax += 5.6f, ai++)
            {
                Color c1 = H(afis[ai % afis.Length]), c2 = H(afis[(ai + 3) % afis.Length]);
                isik.Aralik(Malzeme.Isiksiz(H(0x22242a)), ax - 1.56f, ax + 1.56f, 1.0f, 2.92f, -6.9f, -6.87f);
                isik.Aralik(Malzeme.Isiksiz(c1 * 0.85f), ax - 1.5f, ax + 1.5f, 1.06f, 2.86f, -6.87f, -6.86f);
                isik.Aralik(Malzeme.Isiksiz(c2 * 0.9f), ax - 1.5f + (float)r.NextDouble() * 1.2f, ax + 0.2f + (float)r.NextDouble() * 1.2f, 1.06f, 1.5f + (float)r.NextDouble() * 0.6f, -6.86f, -6.855f);
                isik.Kutu(Malzeme.Isiksiz(H(0xf7f3e8)), new Vector3(ax + (float)r.NextDouble() - 0.5f, 2.25f, -6.855f), new Vector3(0.7f, 0.7f, 0.01f), Quaternion.Euler(0, 0, (float)r.NextDouble() * 45f));
            }
            foreach (float vx in new[] { -7.6f, 7.6f, -22.4f, 22.4f })
            {
                Color govde = H(vx < 0 ? 0xc0392bu : 0x1f5fa8u);
                isik.Aralik(Malzeme.Al(govde, 0.4f), vx - 0.55f, vx + 0.55f, 0f, 1.85f, 3.85f, 4.5f); isik.Aralik(Malzeme.Isiksiz(H(0xe8f0f2)), vx - 0.47f, vx + 0.47f, 0.75f, 1.72f, 3.84f, 3.85f);
                for (int sr = 0; sr < 3; sr++) for (int k = 0; k < 6; k++) isik.Aralik(Malzeme.Isiksiz(H(afis[(k * 3 + sr) % afis.Length])), vx - 0.42f + k * 0.145f, vx - 0.32f + k * 0.145f, 0.84f + sr * 0.3f, 1.05f + sr * 0.3f, 3.835f, 3.84f);
                isik.Aralik(Malzeme.Al(H(0x18181b), 0.3f), vx - 0.35f, vx + 0.35f, 0.2f, 0.45f, 3.84f, 3.85f);
            }
            isik.Bitir("Isiklar", kok, false);

            // asılı tabelalar
            var t = new Yapici(); var tabela = Malzeme.Isiksiz(H(0xf6f6f2)); var siyah = Malzeme.Isiksiz(H(0x101114)); var cikis = Malzeme.Isiksiz(H(0xf2c200));
            var liste = new System.Collections.Generic.List<TextMesh>(); Quaternion yuz = Quaternion.Euler(0, 180, 0);
            foreach (float tx in new[] { -21f, -7f, 7f, 21f })
            {
                t.Aralik(tabela, tx - 1.6f, tx + 1.6f, 3.0f, 3.66f, -0.66f, -0.58f); t.Aralik(Malzeme.Isiksiz(hat), tx - 1.6f, tx + 1.6f, 3.0f, 3.09f, -0.58f, -0.575f);
                foreach (float hx in new[] { -1.3f, 1.3f }) t.Aralik(koyu, tx + hx - 0.02f, tx + hx + 0.02f, 3.66f, 4.4f, -0.64f, -0.6f);
                Yazilar.Dunya(kok, "新宿", new Vector3(tx - 0.62f, 3.4f, -0.57f), yuz, 0.36f, H(0x15171c));
                Yazilar.Dunya(kok, "Shinjuku", new Vector3(tx + 0.75f, 3.47f, -0.57f), yuz, 0.2f, H(0x15171c));
                Yazilar.Dunya(kok, "しんじゅく", new Vector3(tx + 0.75f, 3.24f, -0.57f), yuz, 0.12f, H(0x4a4d55));
            }
            foreach (float tx in new[] { -14f, 0f, 14f })
            {
                t.Aralik(siyah, tx - 1.45f, tx + 1.45f, 3.05f, 3.6f, -0.68f, -0.58f);
                foreach (float hx in new[] { -1.2f, 1.2f }) t.Aralik(koyu, tx + hx - 0.02f, tx + hx + 0.02f, 3.6f, 4.4f, -0.65f, -0.61f);
                liste.Add(Yazilar.Dunya(kok, "", new Vector3(tx, 3.32f, -0.57f), yuz, 0.15f, H(0xffa52a)));
            }
            foreach (float sx in A.merdivenX)
            {
                t.Aralik(cikis, sx - 1.1f, sx + 1.1f, 3.5f, 3.92f, 4.38f, 4.44f);
                Yazilar.Dunya(kok, "出口  Çıkış ↑", new Vector3(sx, 3.71f, 4.37f), yuz, 0.22f, H(0x101114));
            }
            for (int i = 0; i < A.KapiSayisi; i++)
                Yazilar.Dunya(kok, (i + 1).ToString(), new Vector3(A.KapiX(i), 0.006f, 3.5f), Quaternion.LookRotation(Vector3.down, Vector3.back), 0.42f, hat);
            t.Bitir("Tabelalar", kok, false);
            panolar = liste.ToArray();
        }

        /* ------------------------------------------------------------ tren */
        void TrenKur()
        {
            Color hat = A.hatRengi; float L = A.vagonBoy / 2f, W = A.vagonGenislik / 2f, y0 = A.zeminY, kY = y0 + A.kapiYukseklik, tav = 2.78f, ust = A.vagonUst;
            float k0 = A.kapiYerelX - A.kapiGenislik / 2f, k1 = A.kapiYerelX + A.kapiGenislik / 2f, ic = W - 0.07f;
            var govde = Malzeme.Al(H(0xcdd2d6), 0.55f, 0.2f); var serit = Malzeme.Al(hat, 0.4f); var koyu = Malzeme.Al(H(0x2b2e33), 0.2f); var koyu2 = Malzeme.Al(H(0x1f2125), 0.15f);
            var zemin = Malzeme.Al(H(0x9aa39a), 0.25f); var cam = Malzeme.Cam(new Color(0.62f, 0.82f, 0.86f, 0.2f)); var celik = Malzeme.Al(H(0xd9dcdf), 0.7f, 0.3f);
            var koltuk = Malzeme.Al(Color.Lerp(hat, H(0x2f6b3a), 0.55f), 0.1f); var gri = Malzeme.Al(H(0x8b9096), 0.3f); var icBeyaz = Malzeme.Al(H(0xecebe6), 0.3f);
            var ampul = Malzeme.Isiksiz(H(0xfffbef)); var kayis = Malzeme.Al(H(0xf3f1ea), 0.3f); var sari = Malzeme.Al(H(0xf2c200), 0.3f); var kapiM = Malzeme.Al(H(0xbfc5ca), 0.6f, 0.25f);
            uint[] afis = { 0xe76f51, 0x2a9d8f, 0xe9c46a, 0x457b9d, 0xd62828, 0x6a4c93 };

            var y = new Yapici();
            // şasi ve tekerlekler
            y.Aralik(koyu, -L + 0.15f, L - 0.15f, -0.5f, 0.02f, -W + 0.12f, W - 0.12f); y.Aralik(koyu2, -1.7f, 1.7f, -0.82f, -0.5f, -1.1f, 1.1f);
            foreach (float bx in new[] { -3.6f, 3.6f })
            {
                y.Aralik(koyu2, bx - 1.15f, bx + 1.15f, -0.8f, -0.5f, -0.98f, 0.98f);
                foreach (float wx in new[] { bx - 0.72f, bx + 0.72f }) foreach (float wz in new[] { -0.72f, 0.72f }) y.Silindir(celik, new Vector3(wx, -0.58f, wz - 0.06f), new Vector3(wx, -0.58f, wz + 0.06f), 0.43f, 14);
            }
            y.Aralik(zemin, -L, L, 0.02f, y0, -W, W);
            // yan duvarlar
            foreach (int yan in new[] { 1, -1 })
            {
                float zo = yan * W, zi = yan * ic;
                foreach (var seg in new[] { new Vector2(-L, -k1), new Vector2(-k0, k0), new Vector2(k1, L) })
                {
                    float a = seg.x, b = seg.y;
                    y.Aralik(govde, a, b, y0 - 0.12f, 1.0f, zi, zo); y.Aralik(govde, a, b, 2.0f, tav, zi, zo);
                    y.Aralik(serit, a, b, 0.84f, 0.98f, zo, zo + yan * 0.006f); y.Aralik(serit, a, b, 2.46f, 2.58f, zo, zo + yan * 0.006f);
                    y.Aralik(govde, a, a + 0.14f, 1.0f, 2.0f, zi, zo); y.Aralik(govde, b - 0.14f, b, 1.0f, 2.0f, zi, zo);
                    if (b - a > 3f) y.Aralik(govde, (a + b) / 2 - 0.06f, (a + b) / 2 + 0.06f, 1.0f, 2.0f, zi, zo);
                    y.Aralik(cam, a + 0.14f, b - 0.14f, 1.0f, 2.0f, yan * (W - 0.045f), yan * (W - 0.03f));
                }
                foreach (int ds in new[] { -1, 1 })
                {
                    float a = ds > 0 ? k0 : -k1, b = ds > 0 ? k1 : -k0;
                    y.Aralik(govde, a, b, kY, tav, zi, zo); y.Aralik(sari, a, b, y0, y0 + 0.012f, yan * (W - 0.16f), zo);
                    if (yan < 0)
                    {
                        y.Aralik(kapiM, a, b, y0, kY, -W + 0.02f, -W + 0.06f); y.Aralik(koyu2, (a + b) / 2 - 0.012f, (a + b) / 2 + 0.012f, y0, kY, -W + 0.015f, -W + 0.065f);
                    }
                    foreach (float px in new[] { a - 0.08f, b + 0.08f }) y.Silindir(celik, new Vector3(px, y0, yan * (W - 0.42f)), new Vector3(px, 2.66f, yan * (W - 0.42f)), 0.018f, 8, false);
                }
                // oturaklar: kapı yanları ayakta durma alanı olarak boş kalır
                var koltuklar = yan > 0 ? new[] { new Vector2(-1.15f, 1.15f), new Vector2(4.5f, L - 0.15f), new Vector2(-L + 0.15f, -4.5f) } : new[] { new Vector2(-1.9f, 1.9f), new Vector2(3.7f, L - 0.15f), new Vector2(-L + 0.15f, -3.7f) };
                foreach (var kl in koltuklar)
                {
                    y.Aralik(gri, kl.x, kl.y, y0, y0 + 0.36f, yan * (ic - 0.4f), zi); y.Aralik(koltuk, kl.x, kl.y, y0 + 0.36f, y0 + 0.46f, yan * (ic - 0.46f), zi);
                    y.Aralik(koltuk, kl.x, kl.y, y0 + 0.46f, y0 + 0.9f, yan * (ic - 0.1f), zi);
                    y.Aralik(icBeyaz, kl.x - 0.03f, kl.x, y0, y0 + 1.25f, yan * (ic - 0.5f), zi); y.Aralik(icBeyaz, kl.y, kl.y + 0.03f, y0, y0 + 1.25f, yan * (ic - 0.5f), zi);
                    y.Aralik(celik, kl.x, kl.y, 1.86f, 1.88f, yan * (ic - 0.32f), zi);
                }
                // tutunma borusu ve askılar
                float rz = yan * 0.72f;
                y.Silindir(celik, new Vector3(-L + 0.3f, 1.95f, rz), new Vector3(L - 0.3f, 1.95f, rz), 0.018f, 8, false);
                for (float hx = -L + 0.5f; hx < L - 0.3f; hx += 1.7f) y.Silindir(celik, new Vector3(hx, 1.95f, rz), new Vector3(hx, 2.66f, rz), 0.012f, 6, false);
                for (float sx = -L + 0.62f; sx < L - 0.5f; sx += 0.34f)
                {
                    y.Kutu(kayis, new Vector3(sx, 1.84f, rz), new Vector3(0.028f, 0.2f, 0.006f));
                    y.Kutu(kayis, new Vector3(sx, 1.655f, rz), new Vector3(0.11f, 0.014f, 0.016f));
                    y.Kutu(kayis, new Vector3(sx - 0.03f, 1.70f, rz), new Vector3(0.014f, 0.105f, 0.016f), Quaternion.Euler(0, 0, -32));
                    y.Kutu(kayis, new Vector3(sx + 0.03f, 1.70f, rz), new Vector3(0.014f, 0.105f, 0.016f), Quaternion.Euler(0, 0, 32));
                }
                // tavan ışığı
                for (float lx = -L + 0.9f; lx < L - 0.6f; lx += 1.5f) y.Aralik(ampul, lx - 0.6f, lx + 0.6f, 2.63f, 2.66f, yan * 0.55f - 0.06f, yan * 0.55f + 0.06f);
            }
            // çatı, tavan, uç duvarlar, körük
            y.Aralik(govde, -L, L, tav, 2.92f, -W, W); y.Aralik(gri, -L + 0.05f, L - 0.05f, 2.92f, ust, -W + 0.25f, W - 0.25f);
            foreach (float cx in new[] { -2.6f, 2.6f }) y.Aralik(koyu, cx - 1.1f, cx + 1.1f, ust, ust + 0.2f, -0.75f, 0.75f);
            y.Aralik(icBeyaz, -L + 0.07f, L - 0.07f, 2.66f, 2.7f, -ic, ic);
            foreach (int uc in new[] { -1, 1 })
            {
                float xa = uc * (L - 0.07f), xb = uc * L;
                y.Aralik(govde, xa, xb, y0 - 0.12f, tav, -W, -0.45f); y.Aralik(govde, xa, xb, y0 - 0.12f, tav, 0.45f, W); y.Aralik(govde, xa, xb, 2.1f, tav, -0.45f, 0.45f);
                y.Aralik(koyu2, xb, uc * (L + 0.3f), 0.05f, 2.2f, -0.6f, 0.6f);
            }
            // tavandan asılı afişler
            for (int i = 0; i < 7; i++) y.Kutu(Malzeme.Isiksiz(H(afis[i % afis.Length])), new Vector3(-4.2f + i * 1.4f, 2.42f, 0f), new Vector3(0.012f, 0.34f, 0.5f));
            var vagonMesh = y.MeshUret("Vagon", out var vagonMat);

            // sürücü kabini burnu (+x yönüne bakar)
            var kb = new Yapici(); var siyahCam = Malzeme.Al(H(0x15181c), 0.85f);
            kb.Aralik(govde, L, L + 0.95f, y0 - 0.12f, 2.92f, -W, W); kb.Aralik(koyu, L, L + 0.9f, -0.6f, 0.02f, -W + 0.1f, W - 0.1f);
            kb.Aralik(siyahCam, L + 0.95f, L + 0.97f, 1.2f, 2.62f, -W + 0.12f, W - 0.12f); kb.Aralik(serit, L + 0.95f, L + 0.965f, 0.55f, 1.2f, -W + 0.05f, W - 0.05f);
            kb.Aralik(siyahCam, L + 0.2f, L + 0.8f, 1.25f, 2.1f, W, W + 0.006f); kb.Aralik(siyahCam, L + 0.2f, L + 0.8f, 1.25f, 2.1f, -W - 0.006f, -W);
            foreach (float fz in new[] { -0.95f, 0.95f }) { kb.Aralik(Malzeme.Isiksiz(H(0xfff3c4)), L + 0.965f, L + 0.98f, 0.66f, 0.8f, fz - 0.16f, fz + 0.16f); kb.Aralik(Malzeme.Isiksiz(H(0xff4a3d)), L + 0.965f, L + 0.98f, 0.86f, 0.94f, fz - 0.1f, fz + 0.1f); }
            kb.Aralik(Malzeme.Isiksiz(H(0x1a1208)), L + 0.97f, L + 0.985f, 2.3f, 2.56f, -0.6f, 0.6f); kb.Aralik(gri, L, L + 0.9f, 2.92f, ust, -W + 0.25f, W - 0.25f);
            var kabinMesh = kb.MeshUret("Kabin", out var kabinMat);

            for (int v = 0; v < A.vagonSayisi; v++)
            {
                var go = new GameObject("Vagon" + v); go.transform.SetParent(trenKok, false); go.transform.localPosition = new Vector3(A.VagonMerkezX(v), 0, A.rayZ);
                go.AddComponent<MeshFilter>().sharedMesh = vagonMesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = vagonMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (v == 0 || v == A.vagonSayisi - 1)
                {
                    var k = new GameObject("Kabin"); k.transform.SetParent(go.transform, false); k.transform.localRotation = Quaternion.Euler(0, v == 0 ? 180 : 0, 0);
                    k.AddComponent<MeshFilter>().sharedMesh = kabinMesh; var kr = k.AddComponent<MeshRenderer>(); kr.sharedMaterials = kabinMat; kr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            // kayar kapı kanatları (peron tarafı)
            Mesh[] kanatMesh = new Mesh[2]; Material[][] kanatMat = new Material[2][];
            for (int s = 0; s < 2; s++)
            {
                float yon = s == 0 ? -1 : 1, g = A.kapiGenislik / 2f, kh = A.kapiYukseklik; var kn = new Yapici();
                float xa = Mathf.Min(0, yon * g), xb = Mathf.Max(0, yon * g);
                kn.Aralik(kapiM, xa, xb, 0f, 1.0f, -0.02f, 0.02f); kn.Aralik(kapiM, xa, xb, 1.95f, kh, -0.02f, 0.02f);
                kn.Aralik(kapiM, xa, xa + 0.13f, 1.0f, 1.95f, -0.02f, 0.02f); kn.Aralik(kapiM, xb - 0.13f, xb, 1.0f, 1.95f, -0.02f, 0.02f);
                kn.Aralik(cam, xa + 0.13f, xb - 0.13f, 1.0f, 1.95f, -0.008f, 0.008f);
                kn.Aralik(koyu2, yon > 0 ? 0f : -0.018f, yon > 0 ? 0.018f : 0f, 0f, kh, -0.026f, 0.026f);
                kn.Aralik(sari, yon * 0.1f - 0.04f, yon * 0.1f + 0.04f, 1.2f, 1.32f, 0.02f, 0.023f);
                kanatMesh[s] = kn.MeshUret("Kanat" + s, out kanatMat[s]);
            }
            var cantaY = new Yapici(); var deri = Malzeme.Al(H(0x6b3f22), 0.3f);
            cantaY.Kutu(deri, new Vector3(0, 0, 0.1f), new Vector3(0.36f, 0.26f, 0.12f)); cantaY.Kutu(Malzeme.Al(H(0x3a2212), 0.3f), new Vector3(0, 0.1f, -0.08f), new Vector3(0.05f, 0.03f, 0.3f)); cantaY.Kutu(Malzeme.Al(H(0xc9a94a), 0.6f, 0.4f), new Vector3(0, 0.05f, 0.165f), new Vector3(0.06f, 0.04f, 0.01f));
            var cantaMesh = cantaY.MeshUret("SikisanCanta", out var cantaMat);
            for (int i = 0; i < A.KapiSayisi; i++)
            {
                float dx = A.KapiX(i);
                for (int s = 0; s < 2; s++)
                {
                    var go = new GameObject("Kanat" + i + (s == 0 ? "L" : "R")); go.transform.SetParent(trenKok, false); go.transform.localPosition = new Vector3(dx, y0, A.YanZ - 0.03f);
                    go.AddComponent<MeshFilter>().sharedMesh = kanatMesh[s]; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = kanatMat[s]; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (s == 0) kanatSol[i] = go.transform; else kanatSag[i] = go.transform;
                }
                var lg = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(lg.GetComponent<Collider>()); lg.name = "KapiLambasi" + i; lg.transform.SetParent(trenKok, false);
                lg.transform.localPosition = new Vector3(dx, kY + 0.13f, A.YanZ + 0.008f); lg.transform.localScale = new Vector3(0.2f, 0.07f, 0.02f);
                lamba[i] = lg.GetComponent<MeshRenderer>(); lamba[i].sharedMaterial = lambaKapali; lamba[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var cg = new GameObject("SikisanCanta" + i); cg.transform.SetParent(trenKok, false); cg.transform.localPosition = new Vector3(dx, 1.0f, A.YanZ + 0.02f);
                cg.AddComponent<MeshFilter>().sharedMesh = cantaMesh; cg.AddComponent<MeshRenderer>().sharedMaterials = cantaMat; cg.SetActive(false); esya[i] = cg;
            }
        }

        /* ------------------------------------------------------------ kare güncellemesi */
        public void Guncelle(Simulasyon sim, float gercekZaman)
        {
            var T = sim.tren; bool gorunur = T.durum != TrenDurum.Uzakta && T.durum != TrenDurum.Bitti;
            if (trenKok.gameObject.activeSelf != gorunur) trenKok.gameObject.SetActive(gorunur);
            if (gorunur) trenKok.localPosition = new Vector3(T.x, 0, 0);
            float g = A.kapiGenislik / 2f;
            for (int i = 0; i < sim.kapilar.Length && i < kanatSol.Length; i++)
            {
                var d = sim.kapilar[i];
                float kay = Mathf.Clamp01(d.acik) * A.kanatKayma + Mathf.Sin(gercekZaman * 41f + i * 1.7f) * 0.014f * Mathf.Min(1.6f, d.salinim);
                float it = -Mathf.Min(1.6f, d.salinim) * 0.012f;
                kanatSol[i].localPosition = new Vector3(d.x - Mathf.Max(0, kay), A.zeminY, A.YanZ - 0.03f + it); kanatSag[i].localPosition = new Vector3(d.x + Mathf.Max(0, kay), A.zeminY, A.YanZ - 0.03f + it);
                bool kirmizi = T.durum == TrenDurum.Kapaniyor && !d.kapandi && Mathf.Repeat(gercekZaman * 4f, 1f) < 0.6f;
                var m = kirmizi ? lambaKirmizi : (T.durum == TrenDurum.Indirme || T.durum == TrenDurum.Bindirme) ? lambaBeyaz : lambaKapali;
                if (lamba[i].sharedMaterial != m) lamba[i].sharedMaterial = m;
                if (esya[i].activeSelf != d.esya) esya[i].SetActive(d.esya);
                if (d.esya) esya[i].transform.localRotation = Quaternion.Euler(Mathf.Sin(gercekZaman * 9f) * 8f, Mathf.Sin(gercekZaman * 13f) * 10f, 12f);
            }
            string s;
            switch (T.durum)
            {
                case TrenDurum.Uzakta: s = "次の電車  Sonraki tren yolda"; break;
                case TrenDurum.Geliyor: s = "電車がまいります  Tren geliyor"; break;
                case TrenDurum.Indirme: s = "降りる方が先  Önce inenler"; break;
                case TrenDurum.Bindirme: s = "発車まで " + Mathf.Max(0, Mathf.CeilToInt(T.kalkisSayaci)) + " 秒  Kalkışa " + Mathf.Max(0, Mathf.CeilToInt(T.kalkisSayaci)) + " sn"; break;
                case TrenDurum.Kapaniyor: s = "ドアが閉まります  Kapılar kapanıyor"; break;
                case TrenDurum.Kalkiyor: s = "発車しました  Tren kalktı"; break;
                default: s = "新宿  Shinjuku"; break;
            }
            if (s != panoYazi) { panoYazi = s; foreach (var p in pano) p.text = s; }
        }
    }
}

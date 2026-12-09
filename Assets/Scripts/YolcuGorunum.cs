using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Havuzda tutulan iskeletli model örneği.</summary>
    public class Beden
    {
        public KarakterModeli km; public GameObject go; public Animation anim; public SkinnedMeshRenderer[] cizerler;
        public AnimationState sBos, sYuru, sKos;
        public Transform torso, boyun, kafa, kafaUcu, ustKolL, ustKolR, altKolL, altKolR, bilekL, bilekR, kalca, gogus, ayakL, ayakR;
        // Elle düzeltilen kemikler: animasyon o karede pozu yeniden yazmadıysa (ör. zaman durmuşken) düzeltme üst üste binmesin diye ham poz saklanır.
        public Transform[] duz; public Quaternion[] ham, son; public bool[] dokunuldu;
        public void DuzeltmeOncesi()
        {
            for (int i = 0; i < duz.Length; i++) { var t = duz[i]; if (t == null) continue; if (dokunuldu[i] && t.localRotation == son[i]) t.localRotation = ham[i]; ham[i] = t.localRotation; }
        }
        public void DuzeltmeSonrasi()
        {
            for (int i = 0; i < duz.Length; i++) { var t = duz[i]; if (t == null) continue; son[i] = t.localRotation; dokunuldu[i] = Quaternion.Dot(son[i], ham[i]) < 0.999999f; }
        }
        public Beden(KarakterModeli m)
        {
            km = m; go = Object.Instantiate(m.prefab); go.name = m.ad; anim = go.GetComponent<Animation>(); cizerler = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var d = new Dictionary<string, Transform>(); foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (!d.ContainsKey(t.name)) d[t.name] = t;
            Transform B(string ad) => d.TryGetValue(ad, out var t) ? t : null;
            torso = B("Torso"); boyun = B("Neck"); kafa = B("Head"); kafaUcu = B("Head_end"); gogus = B("Chest"); kalca = B("Hips");
            ustKolL = B("UpperArm.L"); ustKolR = B("UpperArm.R"); altKolL = B("LowerArm.L"); altKolR = B("LowerArm.R"); bilekL = B("Wrist.L"); bilekR = B("Wrist.R"); ayakL = B("Foot.L"); ayakR = B("Foot.R");
            duz = new[] { torso, boyun, kafa, ustKolL, ustKolR, altKolL, altKolR }; ham = new Quaternion[duz.Length]; son = new Quaternion[duz.Length]; dokunuldu = new bool[duz.Length];
            if (anim != null)
            {
                sBos = anim[m.klipBos]; sYuru = anim[m.klipYuru]; sKos = anim[m.klipKos];
                foreach (var s in new[] { sBos, sYuru, sKos }) if (s != null) s.wrapMode = WrapMode.Loop;
                anim.playAutomatically = false; anim.cullingType = AnimationCullingType.AlwaysAnimate;
            }
            foreach (var c in cizerler) c.updateWhenOffscreen = false;
        }
    }

    public class YolcuGorunum
    {
        public Yolcu p; public Beden b; public GameObject kok; public Transform donus, govde;
        public float olcek = 1f, ez, ezHiz, camK, yawGor, faz, egiklik, hizGor, hareketSure; public bool kos, yeni = true; public int damga;
        public readonly List<GameObject> ekler = new List<GameObject>();
        public Transform valiz;
        public Vector3 KafaDunya => b.kafa != null ? b.kafa.position + Vector3.up * 0.12f * olcek : kok.transform.position + Vector3.up * 1.6f;
    }

    /// <summary>Simülasyondaki yolcuları iskeletli modellerle çizer: renk, eklenti, yürüyüş eşleme, yaylı eğilme ve ezilme.</summary>
    public class YolcuGorunumleri
    {
        readonly Dictionary<int, YolcuGorunum> harita = new Dictionary<int, YolcuGorunum>();
        readonly Dictionary<string, Stack<Beden>> havuz = new Dictionary<string, Stack<Beden>>();
        readonly List<int> silinecek = new List<int>();
        readonly Transform kok; readonly KarakterKatalogu kat; readonly DengeAyarlari A; int damga;
        public int Adet => harita.Count;
        public IEnumerable<YolcuGorunum> Hepsi => harita.Values;

        public YolcuGorunumleri(Transform ebeveyn, KarakterKatalogu katalog, DengeAyarlari ayar)
        {
            kok = new GameObject("Yolcular").transform; kok.SetParent(ebeveyn, false); kat = katalog; A = ayar;
        }

        public YolcuGorunum Bul(int id) => harita.TryGetValue(id, out var g) ? g : null;

        /* ------------------------------------------------------------ yaratma */
        static readonly Color[] kravatlar = { KarakterKatalogu.H(0x8c1c2c), KarakterKatalogu.H(0x1f3f7a), KarakterKatalogu.H(0x4a4f57), KarakterKatalogu.H(0x2f6b4a), KarakterKatalogu.H(0xb08a2e) };
        static readonly Color[] valizRenkleri = { KarakterKatalogu.H(0xe4572e), KarakterKatalogu.H(0x17a2b8), KarakterKatalogu.H(0xffc914), KarakterKatalogu.H(0x8e44ad), KarakterKatalogu.H(0x2ecc71) };

        YolcuGorunum Yarat(Yolcu p)
        {
            var r = new System.Random(p.tohum); float R() => (float)r.NextDouble(); T Sec<T>(T[] d) => d[r.Next(d.Length)];
            var tip = kat.tipler[Mathf.Clamp(p.tip, 0, kat.tipler.Length - 1)];
            var km = kat.Model(Sec(tip.modeller));
            if (!havuz.TryGetValue(km.ad, out var yigin)) havuz[km.ad] = yigin = new Stack<Beden>();
            var b = yigin.Count > 0 ? yigin.Pop() : new Beden(km);
            var g = new YolcuGorunum { p = p, b = b, egiklik = tip.egiklik, faz = R() * 10f };
            g.kok = new GameObject("Yolcu" + p.id); g.kok.transform.SetParent(kok, false);
            g.donus = new GameObject("donus").transform; g.donus.SetParent(g.kok.transform, false);
            g.govde = new GameObject("govde").transform; g.govde.SetParent(g.donus, false);
            float hedefBoy = 1.66f * tip.boyCarpani * (0.96f + R() * 0.08f); g.olcek = hedefBoy / Mathf.Max(0.5f, km.boy);
            b.go.SetActive(true); b.go.transform.SetParent(g.govde, false); b.go.transform.localPosition = Vector3.zero;
            b.go.transform.localRotation = Quaternion.Euler(0, km.modelYaw, 0); b.go.transform.localScale = Vector3.one * g.olcek;

            // renkler
            Color ust = Sec(tip.ust), alt = p.tip == 0 ? ust : Sec(tip.alt), sac = Sec(tip.sac), ten = Sec(kat.tenler), aks = Sec(kravatlar);
            var mats = new List<Material>();
            for (int ci = 0; ci < b.cizerler.Length; ci++)
            {
                var c = b.cizerler[ci]; mats.Clear(); int n = c.sharedMesh.subMeshCount;
                for (int yi = 0; yi < n; yi++)
                {
                    Color renk = Color.gray;
                    foreach (var y in km.yuvalar) if (y.renderer == ci && y.yuva == yi)
                        {
                            switch (y.rol)
                            {
                                case RenkRolu.Ust: renk = ust; break; case RenkRolu.Ust2: renk = ust * 0.78f; break; case RenkRolu.Alt: renk = alt; break;
                                case RenkRolu.Ten: renk = ten; break; case RenkRolu.Sac: renk = sac; break; case RenkRolu.Kas: renk = sac * 0.75f; break;
                                case RenkRolu.Aksesuar: renk = aks; break; default: renk = y.renk; break;
                            }
                            break;
                        }
                    renk.a = 1f; mats.Add(Malzeme.Al(renk, 0.12f));
                }
                c.sharedMaterials = mats.ToArray();
            }

            // eklentiler: boşta duruşta dünyaya yerleştir, sonra kemiğe bağla
            if (b.anim != null && b.sBos != null) { b.anim.Stop(); b.sBos.enabled = true; b.sBos.weight = 1f; b.sBos.time = 0f; b.anim.Sample(); b.sBos.enabled = false; }
            float s = g.olcek; var kt = g.kok.transform;
            if (p.tip == 0 && R() < 0.8f && b.bilekL != null) Ekle(g, CantaKur(KarakterKatalogu.H(R() < 0.5f ? 0x1c1c1fu : 0x4a2f1cu), s), b.bilekL, b.bilekL.position + Vector3.down * 0.25f * s, Quaternion.Euler(0, 90, 0));
            if (p.tip == 1 && R() < 0.55f && b.kalca != null) Ekle(g, OmuzCantasiKur(Sec(tip.alt) * 1.2f, s), b.kalca, b.kalca.position + kt.right * 0.27f * s + Vector3.up * 0.02f * s, Quaternion.identity);
            if (p.tip == 2 && R() < 0.65f && b.gogus != null) Ekle(g, SirtCantasiKur(Sec(valizRenkleri) * 0.7f, s), b.gogus, b.gogus.position - kt.forward * 0.23f * s - Vector3.up * 0.05f * s, Quaternion.identity);
            if (p.tip == 3 && R() < 0.85f && b.bilekR != null) { float h = b.bilekR.position.y - kt.position.y; Ekle(g, BastonKur(h), b.bilekR, b.bilekR.position + kt.forward * 0.1f * s, Quaternion.identity); }
            if (p.ozellik == Ozellik.Kulaklik && b.kafa != null && b.kafaUcu != null)
            {
                Vector3 m = (b.kafa.position + b.kafaUcu.position) * 0.5f; float yr = Mathf.Max(0.08f, (b.kafaUcu.position - b.kafa.position).magnitude * 0.62f);
                Ekle(g, KulaklikKur(yr, Sec(valizRenkleri)), b.kafa, m, Quaternion.identity);
            }
            if (p.ozellik == Ozellik.Valiz)
            {
                var v = ValizKur(Sec(valizRenkleri)); v.transform.SetParent(g.donus, false); v.transform.localPosition = new Vector3(0.36f, 0, -0.22f); g.valiz = v.transform; g.ekler.Add(v);
            }
            return g;
        }

        void Ekle(YolcuGorunum g, GameObject ek, Transform kemik, Vector3 dunya, Quaternion yerelRot)
        {
            ek.transform.position = dunya; ek.transform.rotation = g.kok.transform.rotation * yerelRot; ek.transform.SetParent(kemik, true); g.ekler.Add(ek);
        }

        static GameObject CantaKur(Color renk, float s)
        {
            var y = new Yapici(); var m = Malzeme.Al(renk, 0.3f); var metal = Malzeme.Al(KarakterKatalogu.H(0xb8a160), 0.6f, 0.4f);
            y.Kutu(m, new Vector3(0, -0.02f, 0) * s, new Vector3(0.38f, 0.26f, 0.09f) * s); y.Kutu(m, new Vector3(0, 0.14f, 0) * s, new Vector3(0.14f, 0.03f, 0.03f) * s);
            y.Kutu(metal, new Vector3(0, 0.06f, 0.047f) * s, new Vector3(0.05f, 0.03f, 0.01f) * s);
            return y.Bitir("Canta", null);
        }
        static GameObject OmuzCantasiKur(Color renk, float s)
        {
            var y = new Yapici(); renk.a = 1; var m = Malzeme.Al(renk, 0.25f);
            y.Kutu(m, Vector3.zero, new Vector3(0.1f, 0.24f, 0.3f) * s); y.Kutu(Malzeme.Al(renk * 0.6f + Color.black * 0.4f, 0.2f), new Vector3(-0.05f, 0.34f, 0) * s, new Vector3(0.02f, 0.46f, 0.04f) * s, Quaternion.Euler(0, 0, -14));
            return y.Bitir("OmuzCantasi", null);
        }
        static GameObject SirtCantasiKur(Color renk, float s)
        {
            var y = new Yapici(); renk.a = 1; var m = Malzeme.Al(renk, 0.2f);
            y.Kutu(m, Vector3.zero, new Vector3(0.32f, 0.38f, 0.17f) * s); y.Kutu(Malzeme.Al(renk * 0.7f, 0.2f), new Vector3(0, -0.07f, -0.1f) * s, new Vector3(0.22f, 0.16f, 0.05f) * s);
            return y.Bitir("SirtCantasi", null);
        }
        static GameObject BastonKur(float boy)
        {
            var y = new Yapici(); var m = Malzeme.Al(KarakterKatalogu.H(0x5a3b22), 0.4f);
            y.Silindir(m, new Vector3(0, 0.03f, 0), new Vector3(0, -boy, 0), 0.014f, 6); y.Silindir(m, new Vector3(0, 0.03f, -0.07f), new Vector3(0, 0.03f, 0.05f), 0.017f, 6);
            return y.Bitir("Baston", null);
        }
        static GameObject KulaklikKur(float r, Color renk)
        {
            var y = new Yapici(); var siyah = Malzeme.Al(KarakterKatalogu.H(0x18181b), 0.4f); renk.a = 1; var rm = Malzeme.Al(renk, 0.4f);
            const int parca = 6; float rr = r * 1.04f;
            for (int i = 0; i < parca; i++)
            {
                float a0 = Mathf.PI * i / parca, a1 = Mathf.PI * (i + 1) / parca, am = (a0 + a1) / 2;
                y.Kutu(siyah, new Vector3(Mathf.Cos(am) * rr, Mathf.Sin(am) * rr, 0), new Vector3(rr * Mathf.PI / parca * 1.08f, 0.022f, 0.05f), Quaternion.Euler(0, 0, am * Mathf.Rad2Deg + 90f));
            }
            y.Silindir(rm, new Vector3(-rr - 0.02f, -0.02f, 0), new Vector3(-rr + 0.035f, -0.02f, 0), r * 0.42f, 10);
            y.Silindir(rm, new Vector3(rr + 0.02f, -0.02f, 0), new Vector3(rr - 0.035f, -0.02f, 0), r * 0.42f, 10);
            return y.Bitir("Kulaklik", null);
        }
        static GameObject ValizKur(Color renk)
        {
            var y = new Yapici(); renk.a = 1; var m = Malzeme.Al(renk, 0.45f); var koyu = Malzeme.Al(KarakterKatalogu.H(0x26262a), 0.3f); var metal = Malzeme.Al(KarakterKatalogu.H(0xb9bcc2), 0.6f, 0.3f);
            y.Kutu(m, new Vector3(0, 0.40f, 0), new Vector3(0.40f, 0.62f, 0.25f));
            for (int i = -1; i <= 1; i++) y.Kutu(Malzeme.Al(renk * 0.8f, 0.45f), new Vector3(i * 0.11f, 0.40f, 0), new Vector3(0.02f, 0.6f, 0.262f));
            y.Kutu(koyu, new Vector3(0, 0.73f, 0), new Vector3(0.14f, 0.03f, 0.05f));
            y.Kutu(metal, new Vector3(-0.1f, 0.87f, -0.09f), new Vector3(0.015f, 0.34f, 0.015f)); y.Kutu(metal, new Vector3(0.1f, 0.87f, -0.09f), new Vector3(0.015f, 0.34f, 0.015f));
            y.Kutu(koyu, new Vector3(0, 1.04f, -0.09f), new Vector3(0.24f, 0.03f, 0.03f));
            foreach (float sx in new[] { -0.15f, 0.15f }) foreach (float sz in new[] { -0.09f, 0.09f }) y.Silindir(koyu, new Vector3(sx - 0.015f, 0.045f, sz), new Vector3(sx + 0.015f, 0.045f, sz), 0.045f, 8);
            return y.Bitir("Valiz", null);
        }

        void Birak(YolcuGorunum g)
        {
            foreach (var e in g.ekler) if (e != null) Object.Destroy(e);
            g.b.go.transform.SetParent(kok, false); g.b.go.SetActive(false); havuz[g.b.km.ad].Push(g.b); Object.Destroy(g.kok);
        }

        /// <summary>İtişte hedef yolcuya aynı karede görünür tepki verir.</summary>
        public void Vur(int id, float guc) { var g = Bul(id); if (g != null) { g.ez = Mathf.Max(g.ez, guc * 0.55f); g.ezHiz += guc * 6f; } }

        /* ------------------------------------------------------------ kare güncellemesi */
        public void Guncelle(Simulasyon sim, float dt)
        {
            damga++; float trenX = sim.tren.x; float zaman = sim.G.zaman;
            foreach (var p in sim.yolcular)
            {
                if (p.olu) continue;
                if (!harita.TryGetValue(p.id, out var g)) { g = Yarat(p); harita[p.id] = g; }
                g.damga = damga; Ciz(g, sim, trenX, zaman, dt);
            }
            silinecek.Clear(); foreach (var kv in harita) if (kv.Value.damga != damga) silinecek.Add(kv.Key);
            foreach (int id in silinecek) { Birak(harita[id]); harita.Remove(id); }
        }

        void Ciz(YolcuGorunum g, Simulasyon sim, float trenX, float zaman, float dt)
        {
            var p = g.p; var b = g.b; bool icerde = p.durum == YolcuDurum.Icerde; var d = p.kapi;
            float x = p.x + (icerde ? trenX : 0f), z = p.z, yaw = p.yon * Mathf.Rad2Deg;
            float y = z < -1.9f ? Mathf.InverseLerp(-1.95f, -2.25f, z) * A.zeminY : A.MerdivenY(z);
            Vector3 kokOlcek = Vector3.one; float onEgim = 0f;

            // cama yaslanma (tekme): içeridekiler pencere önüne itilir, kolları camda
            float camHedef = icerde ? Mathf.Clamp01(p.cam * 1.6f) : 0f;
            g.camK = g.yeni ? camHedef : Mathf.MoveTowards(g.camK, camHedef, dt * (camHedef > g.camK ? 7f : 1.6f));
            if (icerde && d != null)
            {
                int over = Mathf.Max(0, d.dolu - d.kapasite);
                kokOlcek = new Vector3(1f - A.ezilmeX * over, 1f, 1f - A.ezilmeZ * over);
                float k = Mathf.Clamp01(p.icTekme); z -= Mathf.Sin(k * Mathf.PI) * A.icTekmeMesafe; onEgim = -p.icTekme * 7f;
                if (g.camK > 0.001f)
                {
                    float e = Mathf.SmoothStep(0, 1, g.camK); int yan = p.slot % 2 == 0 ? -1 : 1; int sira = (p.slot / 2) % 4; bool arka = p.slot >= 8;
                    float px = d.x + trenX + yan * (0.95f + sira * 0.27f), pz = A.YanZ - (arka ? 0.66f : 0.30f);
                    x = Mathf.Lerp(x, px, e); z = Mathf.Lerp(z, pz, e); yaw = Mathf.LerpAngle(yaw, 0f, e); onEgim = Mathf.Lerp(onEgim, 9f, e);
                }
                // dolu vagonda hafif salınım
                x += Mathf.Sin(zaman * 1.3f + g.faz) * 0.012f;
            }
            if (p.durum == YolcuDurum.Sikisti) { z -= Mathf.Clamp01(p.itilme) * 0.22f; yaw += Mathf.Sin(zaman * 11f + g.faz) * 9f; x += Mathf.Sin(zaman * 23f + g.faz) * 0.012f; }

            g.kok.transform.localPosition = new Vector3(x, y, z); g.kok.transform.localScale = kokOlcek;
            g.yawGor = g.yeni ? yaw : Mathf.LerpAngle(g.yawGor, yaw, 1f - Mathf.Exp(-14f * dt));
            g.donus.localRotation = Quaternion.Euler(0, g.yawGor, 0);

            // yaylı eğilme (dünya ekseninde) ve ezilme
            Vector2 e2 = p.egim; float buyukluk = e2.magnitude; Quaternion egim = Quaternion.identity;
            if (buyukluk > 0.0005f) egim = Quaternion.AngleAxis(Mathf.Min(34f, buyukluk * Mathf.Rad2Deg * 0.75f), new Vector3(e2.y, 0, -e2.x) / buyukluk);
            if (Mathf.Abs(onEgim) > 0.01f) egim = Quaternion.AngleAxis(onEgim, g.donus.right) * egim;
            g.govde.rotation = egim * g.donus.rotation;
            float hedef = p.ezilme; g.ezHiz += (320f * (hedef - g.ez) - 17f * g.ezHiz) * dt; g.ez += g.ezHiz * dt; g.ez = Mathf.Clamp(g.ez, -0.25f, 0.45f);
            g.govde.localScale = new Vector3(1f + g.ez * 0.5f, 1f + g.ez * 0.22f, 1f - g.ez * 1.05f);

            // yürüyüş: klip hızı gerçek hıza eşlenir, ayak kaymaz
            float v = icerde || p.durum == YolcuDurum.Sikisti ? 0f : p.anlikHiz; g.hizGor = v; g.hareketSure = v > 0.9f ? g.hareketSure + dt : 0f;
            if (b.anim != null && b.sBos != null)
            {
                if (v < 0.12f) { if (!b.anim.IsPlaying(b.km.klipBos)) b.anim.CrossFade(b.km.klipBos, 0.18f); b.sBos.speed = 0.8f + (g.faz % 1f) * 0.4f; g.kos = false; }
                else
                {
                    float oy = v / Mathf.Max(0.1f, b.km.yuruyusHizi * g.olcek), ok = v / Mathf.Max(0.1f, b.km.kosuHizi * g.olcek);
                    float sy = Mathf.Abs(Mathf.Log(oy)) * (g.kos ? 1.15f : 1f), sk = Mathf.Abs(Mathf.Log(ok)) * (g.kos ? 1f : 1.15f);
                    g.kos = b.sKos != null && sk < sy;
                    var s = g.kos ? b.sKos : b.sYuru; string ad = g.kos ? b.km.klipKos : b.km.klipYuru;
                    if (!b.anim.IsPlaying(ad))
                    {
                        // yürüyüş ile koşu arasında adım fazı korunur; geçişte ayak kaymaz
                        var eski = g.kos ? b.sYuru : b.sKos;
                        if (eski != null && eski.enabled) s.normalizedTime = Mathf.Repeat(eski.normalizedTime, 1f);
                        b.anim.CrossFade(ad, 0.14f);
                    }
                    s.speed = Mathf.Clamp(g.kos ? ok : oy, 0.2f, 2.4f);
                }
            }
            if (g.valiz != null) g.valiz.localRotation = Quaternion.Slerp(g.valiz.localRotation, Quaternion.Euler(v > 0.3f ? -16f : 0f, 0, 0), 1f - Mathf.Exp(-10f * dt));
            g.yeni = false;
        }

        /// <summary>Animasyon uygulandıktan sonra (LateUpdate sonunda) kemik düzeltmeleri.</summary>
        public void KemikDuzelt(Simulasyon sim)
        {
            float zaman = sim.G.zaman;
            foreach (var g in harita.Values)
            {
                var p = g.p; var b = g.b; Vector3 sag = g.donus.right;
                b.DuzeltmeOncesi();
                if (g.egiklik > 0.1f && b.torso != null) { b.torso.rotation = Quaternion.AngleAxis(g.egiklik, sag) * b.torso.rotation; if (b.boyun != null) b.boyun.rotation = Quaternion.AngleAxis(-g.egiklik * 0.7f, sag) * b.boyun.rotation; }
                if (p.durum == YolcuDurum.Icerde)
                {
                    float c = g.camK;
                    if (c > 0.01f)
                    {
                        float tit = Mathf.Sin(zaman * 17f + g.faz) * 5f * c;
                        Kol(b.ustKolL, b.altKolL, sag, -105f * c + tit, -55f * c); Kol(b.ustKolR, b.altKolR, sag, -105f * c - tit, -55f * c);
                        if (b.kafa != null) b.kafa.rotation = Quaternion.AngleAxis((g.p.id % 2 == 0 ? 24f : -24f) * c, g.donus.forward) * b.kafa.rotation;
                    }
                    else if (p.tutunuyor) Kol(b.ustKolR, b.altKolR, sag, -158f, -12f);
                }
                else if (p.durum == YolcuDurum.Sikisti)
                {
                    float a = Mathf.Sin(zaman * 15f + g.faz) * 32f;
                    Kol(b.ustKolL, b.altKolL, sag, -95f + a, -35f); Kol(b.ustKolR, b.altKolR, sag, -95f - a, -35f);
                    if (b.torso != null) b.torso.rotation = Quaternion.AngleAxis(12f, sag) * b.torso.rotation;
                }
                else if (p.durum == YolcuDurum.Engellendi)
                {
                    Kol(b.ustKolL, b.altKolL, sag, -40f, -60f); Kol(b.ustKolR, b.altKolR, sag, -40f, -60f);
                }
                b.DuzeltmeSonrasi();
            }
        }

        static void Kol(Transform ust, Transform alt, Vector3 sag, float ustAci, float altAci)
        {
            if (ust != null) ust.rotation = Quaternion.AngleAxis(ustAci, sag) * ust.rotation;
            if (alt != null) alt.rotation = Quaternion.AngleAxis(altAci, sag) * alt.rotation;
        }

        /// <summary>Ayak kayması ölçümü: yürüyen yolcularda yerdeki ayağın dünya hızı ile gövde hızı.</summary>
        /// <summary>Ayak kayması ölçümü (test). Yere basan ayak: gövde köküne göre en alçak ayak, o yolcunun gördüğü en alçak
        /// ayak yüksekliğinin 2 cm içinde ve iki ardışık karede aynı ayak. Dünya üzerindeki yatay hızı kaymadır.</summary>
        public void AyakOlc(Dictionary<int, Vector4> onceki, Dictionary<int, float> taban, float dt, double[] kayma, double[] hiz, int[] ornek)
        {
            if (dt <= 0) return;
            foreach (var g in harita.Values)
            {
                var b = g.b; if (b.ayakL == null || b.ayakR == null) continue;
                bool sol = b.ayakL.position.y <= b.ayakR.position.y; Vector3 a = sol ? b.ayakL.position : b.ayakR.position;
                var p = g.p; float yy = a.y - g.kok.transform.position.y;
                if (!taban.TryGetValue(p.id, out float tb) || yy < tb) { tb = yy; taban[p.id] = yy; }
                bool uygun = p.yuruyor && g.hizGor > 0.9f && p.durum != YolcuDurum.Icerde && p.z < 4.4f && !g.yeni && p.egim.sqrMagnitude < 0.0025f && yy <= tb + 0.02f * g.olcek;
                if (uygun && onceki.TryGetValue(p.id, out var o) && (o.w > 0) == sol)
                {
                    int k = g.kos ? 1 : 0; float ky = new Vector2(a.x - o.x, a.z - o.z).magnitude / dt;
                    kayma[k] += ky; hiz[k] += g.hizGor; ornek[k]++;
                    if (g.hareketSure > 0.5f) { kayma[k + 2] += ky; hiz[k + 2] += g.hizGor; ornek[k + 2]++; }
                }
                if (uygun) onceki[p.id] = new Vector4(a.x, a.y, a.z, sol ? 1 : -1); else onceki.Remove(p.id);
            }
        }
    }
}

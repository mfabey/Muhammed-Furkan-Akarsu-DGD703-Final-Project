using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MetroKapisi
{
    /// <summary>
    /// "-otomatikTest klasör" ile çalışır. Oyunu bir bot oynar, ekran görüntüsü alır, sayısal ölçümleri rapor.txt'ye yazar.
    /// Tuş basışları gerçek girdi yolundan geçsin diye klavyeye sanal olay olarak eklenir.
    /// </summary>
    public class OtoTest : IKomutKaynagi
    {
        class Cekim { public string ad; public float zaman; public Func<bool> poz; }
        readonly Oyun oy; readonly string klasor; readonly StringBuilder akis = new StringBuilder();
        readonly List<Cekim> sira = new List<Cekim>(); readonly HashSet<string> cekilen = new HashSet<string>(); int cekimNo;
        float t0, asamaT, sonBasis = -9f, sonE = -9f, seviye2T = -1f, bitisT = -1f; int asama; bool bitti;
        // sanal klavye
        bool enjeksiyon = true; Tus beklenen, dogrudan; int beklenenKare = -1, birakKare = -1; int enjeksiyonTamam, dogrudanSayisi;
        // bot
        Kapi hedefKapi; int tekmeTren = -1, dudukTren = -1, kalkisTren = -1; float botYaw = Mathf.PI, botPitch = -0.04f; Vector2 botHareket; bool botKosu;
        // sayaçlar
        int kareSayisi, hata, iceriGiren, tekmeyleGiren, duduk, kosucuGorulen, popJp, erkenKalkis; double sureTop, enUzunKare;
        readonly Dictionary<int, Vector4> ayakOnceki = new Dictionary<int, Vector4>(); readonly Dictionary<int, float> ayakTaban = new Dictionary<int, float>(); readonly double[] kaymaTop = new double[4], hizTop = new double[4]; readonly int[] ayakOrnek = new int[4];
        float sikismaSure, sikismaEnAz = 9f, sikismaEnCok = -9f, enAzIcOlcek = 1f, enCokCam, kosucuEnAzHiz = 99f, kosucuEnCokHiz, enCokEgim, enCokDalga; int enCokTasan;
        readonly int[] tipGorulen = new int[8]; readonly HashSet<int> sayilan = new HashSet<int>(); readonly HashSet<string> modelGorulen = new HashSet<string>(); int iskeletsiz, ekliGorulen;
        readonly Dictionary<string, float> ilkDurum = new Dictionary<string, float>(); readonly bool[] donguTamam = new bool[2];
        int tekmeKare = -1, itisCekim; Kapi tekmeKapi;

        public OtoTest(Oyun oyun, string yol)
        {
            oy = oyun; klasor = yol; Directory.CreateDirectory(klasor); t0 = Time.realtimeSinceStartup;
            foreach (var f in Directory.GetFiles(klasor, "*.png")) File.Delete(f);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sesli") < 0) AudioListener.volume = 0f;   // test sessiz çalışır; kullanıcıyı rahatsız etmesin
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            Application.logMessageReceived += (m, iz, tur) => { if (tur == LogType.Exception || tur == LogType.Error || tur == LogType.Assert) { hata++; if (hata <= 8) akis.AppendLine("HATA: " + m + " | " + (iz ?? "").Split('\n')[0]); } };
        }

        float Simdi => Time.realtimeSinceStartup - t0;

        /* ---------------------------------------------------------- çekim */
        void Sonra(string ad, float gecikme, Func<bool> poz = null) { if (cekilen.Add(ad)) sira.Add(new Cekim { ad = ad, zaman = Simdi + gecikme, poz = poz }); }
        void Hemen(string ad, Func<bool> poz = null)
        {
            if (!cekilen.Add(ad) && !sira.Exists(c => c.ad == ad)) return;
            sira.RemoveAll(c => c.ad == ad); Cek(ad, poz);
        }
        bool cekildiBuKare;
        void Cek(string ad, Func<bool> poz)
        {
            if (cekildiBuKare) { sira.Add(new Cekim { ad = ad, zaman = Simdi, poz = poz }); return; }
            if (poz != null && !poz()) return;
            cekimNo++; cekildiBuKare = true;
            ScreenCapture.CaptureScreenshot(Path.Combine(klasor, cekimNo.ToString("00") + "_" + ad + ".png"));
            akis.AppendLine("cekim " + cekimNo.ToString("00") + " " + ad + " @" + Simdi.ToString("0.00") + " kare " + Time.frameCount);
        }
        bool Bak(Vector3 konum, Vector3 hedef, float fov = 55f)
        {
            oy.serbestKamera = true; oy.serbestKonum = konum; oy.serbestRot = Quaternion.LookRotation(hedef - konum, Vector3.up); oy.serbestFov = fov; return true;
        }
        Kapi DoluKapi()
        {
            Kapi en = null; int enS = -1;
            foreach (var d in oy.sim.kapilar) { int sk = d.kuyruk.Count * 2 + d.icerdekiler.Count + (d.sikisan != null ? 4 : 0); if (sk > enS) { enS = sk; en = d; } }
            return en;
        }

        /* ---------------------------------------------------------- kare başı: akış */
        public bool KareBasi()
        {
            cekildiBuKare = false; oy.serbestKamera = false;
            var sim = oy.sim; var G = sim.G; float t = Simdi; bool baslat = false;
            if (birakKare >= 0 && Time.frameCount >= birakKare && Keyboard.current != null) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); birakKare = -1; }
            if (asama == 0)
            {
                if (t > 1.2f) Sonra("menu", 0f);
                if (t > 2.0f) { baslat = true; asama = 1; asamaT = t; }
            }
            else if (asama == 1)
            {
                if (t - asamaT > 1.6f) Sonra("peron_bekleme", 0f);
                if (t - asamaT > 2.4f) Sonra("karakterler", 0f, () => { var d = DoluKapi(); return Bak(new Vector3(d.x + 2.3f, 1.45f, 1.0f), new Vector3(d.x - 0.2f, 1.0f, -0.4f), 42f); });
                if (t - asamaT > 3.0f) Sonra("merdiven", 0f, () => Bak(new Vector3(-9.5f, 2.1f, 1.6f), new Vector3(-15f, 1.6f, 6.2f), 50f));
                if (G.trenSayaci >= 1 && !donguTamam[0]) { donguTamam[0] = true; seviye2T = t + 0.8f; akis.AppendLine("seviye1 dongu tamam @" + t.ToString("0.00")); }
                if (seviye2T > 0 && t > seviye2T)
                {
                    asama = 2; asamaT = t; sim.SeviyeBaslat(1); oy.his.SifirlaZaman(); hedefKapi = null; tekmeTren = dudukTren = kalkisTren = -1;
                    oy.A.seviyeler[1].esyaSansi = 0.7f;   // yalnızca test: tek trenlik koşuda eşya olayı kesin görülsün (asıl değer dosyada 0,15)
                    akis.AppendLine("seviye2 basladi @" + t.ToString("0.00"));
                }
                if (t - asamaT > 110f) { akis.AppendLine("ZAMAN ASIMI seviye1"); Bitir(); }
            }
            else if (asama == 2)
            {
                if (G.trenSayaci >= 1 && !donguTamam[1]) { donguTamam[1] = true; bitisT = t + 0.6f; akis.AppendLine("seviye2 dongu tamam @" + t.ToString("0.00")); }
                if ((bitisT > 0 && t > bitisT) || t - asamaT > 110f || G.mod != OyunModu.Oynaniyor) { asama = 3; asamaT = t; Sonra("son", 0f); }
            }
            else if (asama == 3 && !bitti && t - asamaT > 0.6f && sira.Count == 0) Bitir();

            for (int i = 0; i < sira.Count; i++) if (sira[i].zaman <= t) { var c = sira[i]; sira.RemoveAt(i); Cek(c.ad, c.poz); break; }
            return baslat;
        }

        /* ---------------------------------------------------------- bot */
        void Bas(Tus tus, Key anahtar)
        {
            if (enjeksiyon && Keyboard.current != null && beklenen == Tus.Yok)
            { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(anahtar)); beklenen = tus; beklenenKare = Time.frameCount; }
            else if (!enjeksiyon) dogrudan |= tus;
        }

        public OyuncuKomutu Uret(OyuncuDurumu o)
        {
            var k = oy.girdi.Uret(o);                       // gerçek girdi yolu: sanal klavye olayları buradan okunur
            var sim = oy.sim;
            if (beklenen != Tus.Yok)
            {
                if ((k.basilan & beklenen) != 0) { enjeksiyonTamam++; beklenen = Tus.Yok; birakKare = Time.frameCount + 1; }
                else if (Time.frameCount - beklenenKare > 5 && oy.girdi.etkin) { enjeksiyon = false; dogrudan |= beklenen; beklenen = Tus.Yok; akis.AppendLine("UYARI: sanal klavye olayı okunmadı; doğrudan komuta geçildi @" + Simdi.ToString("0.00")); }
                else if (!oy.girdi.etkin) { beklenen = Tus.Yok; birakKare = Time.frameCount + 1; }
            }
            if (sim.G.mod == OyunModu.Oynaniyor && !oy.duraklat) Dusun(o);
            if (dogrudan != Tus.Yok && oy.girdi.etkin) { k.basilan |= dogrudan; dogrudanSayisi++; oy.girdi.sonBasisZaman = Time.realtimeSinceStartup; dogrudan = Tus.Yok; }
            k.yaw = botYaw; k.pitch = botPitch; k.hareket = botHareket; k.tutulan = botKosu ? Tus.Kosu : Tus.Yok;
            return k;
        }

        float sonTani = -99f;
        void Dusun(OyuncuDurumu o)
        {
            var sim = oy.sim; var T = sim.tren; var A = sim.A; float simdi = Simdi;
            bool acik = T.durum == TrenDurum.Indirme || T.durum == TrenDurum.Bindirme || T.durum == TrenDurum.Kapaniyor;
            bool tekmeBekliyor = tekmeTren != T.sira && T.durum != TrenDurum.Kalkiyor;

            // koşucu önceliği (2. seviye)
            Yolcu kosucu = null; float enYakin = 1e9f;
            foreach (var p in sim.yolcular) if (!p.olu && p.kosucu && p.durum == YolcuDurum.Kosucu) { float dd = (p.x - o.x) * (p.x - o.x) + (p.z - o.z) * (p.z - o.z); if (dd < enYakin) { enYakin = dd; kosucu = p; } }
            if (kosucu != null)
            {
                float uzak = Mathf.Sqrt(enYakin);
                botYaw = Mathf.Atan2(kosucu.x - o.x, kosucu.z - o.z); botPitch = -0.02f;
                Yuru(o, new Vector2(kosucu.x, Mathf.Clamp(kosucu.z - 1.2f, -0.6f, 3.6f)), true);
                if (uzak < 9f) Sonra("kosucu", 0f);
                if (kosucu.ozellik != Ozellik.Kulaklik && uzak < A.dudukMenzil - 1f && o.dudukBekleme <= 0 && simdi - sonBasis > 0.25f) { Bas(Tus.Duduk, Key.F); sonBasis = simdi; }
                else if (uzak < 2.0f && simdi - sonE > 0.3f) { Bas(Tus.Etkilesim, Key.E); sonE = simdi; }
                return;
            }

            // kapı seçimi
            Kapi en = null; float enSkor = -1e9f;
            foreach (var d in sim.kapilar)
            {
                float uz = Mathf.Abs(d.x - o.x), skor = d.kuyruk.Count * (tekmeBekliyor ? 4f : 1.5f) - uz * 0.55f;
                bool dolu = d.kuyruk.Count > 0 || d.sikisan != null;
                if (acik && d.sikisan != null) skor += tekmeBekliyor ? 8f : 14f;
                if (acik && d.esya) skor += 40f;
                if (d == hedefKapi) skor += dolu || !acik ? 7f : 1.5f;   // boşalan kapıda beklemez
                if (skor > enSkor) { enSkor = skor; en = d; }
            }
            hedefKapi = en; if (en == null) { botHareket = Vector2.zero; return; }
            float yan = o.x >= en.x ? 1.55f : -1.55f;
            var dur = new Vector2(en.x + yan, -1.12f);
            float kalan = Yuru(o, dur, false);
            botYaw = Mathf.Atan2(en.x - o.x, -2.2f - o.z); botPitch = -0.06f;
            if (acik && simdi - sonTani > 4f) { sonTani = simdi; akis.AppendLine("  bot @" + simdi.ToString("0.0") + " " + T.durum + " konum=(" + o.x.ToString("0.0") + "," + o.z.ToString("0.0") + ") kalan=" + kalan.ToString("0.0") + " kapi=" + en.i + " kuyruk=" + en.kuyruk.Count + " sikisan=" + (en.sikisan != null) + " ic=" + en.icerdekiler.Count + " enerji=" + o.dayaniklilik.ToString("0") + " tekmeB=" + o.tekmeBekleme.ToString("0.0") + " sayac=" + T.kalkisSayaci.ToString("0.0")); }
            if (!acik || kalan > 0.9f) return;

            if (en.esya) { if (simdi - sonE > 0.35f) { Bas(Tus.Etkilesim, Key.E); sonE = simdi; } return; }
            bool binis = T.durum == TrenDurum.Bindirme || T.durum == TrenDurum.Kapaniyor;
            // tekme: kuyruk uzunken bir kez
            if (binis && tekmeBekliyor && o.tekmeBekleme <= 0)
            {
                bool uzun = en.kuyruk.Count >= 3 || (T.kalkisSayaci < 13f && en.kuyruk.Count + (en.sikisan != null ? 1 : 0) >= 2) || (T.kalkisSayaci < 8f && (en.kuyruk.Count > 0 || en.sikisan != null));
                if (uzun && T.durum == TrenDurum.Bindirme && T.kalkisSayaci < sim.Sv.bekleme - 1.5f)
                {
                    if (o.dayaniklilik >= A.dayaniklilik * A.tekmeDayaniklilikOran + 1f) { if (simdi - sonBasis > 0.3f && !oy.his.Donuk) { Bas(Tus.Tekme, Key.C); sonBasis = simdi; } }
                    return; // enerji dolsun
                }
            }
            if (dudukTren != T.sira && T.durum == TrenDurum.Bindirme && T.kalkisSayaci < sim.Sv.bekleme - 9f && o.dudukBekleme <= 0 && simdi - sonBasis > 0.3f) { Bas(Tus.Duduk, Key.F); dudukTren = T.sira; sonBasis = simdi; return; }
            if (sim.G.seviye == 0 && kalkisTren != T.sira && tekmeTren == T.sira && T.durum == TrenDurum.Bindirme && T.kalkisSayaci < 3.5f && simdi - sonBasis > 0.3f) { Bas(Tus.Kalkis, Key.Q); kalkisTren = T.sira; sonBasis = simdi; return; }
            if (en.sikisan != null && simdi - sonBasis > 0.22f && !oy.his.Donuk) { Bas(Tus.It, Key.Space); sonBasis = simdi; }
        }

        float Yuru(OyuncuDurumu o, Vector2 hedef, bool kos)
        {
            var d = hedef - new Vector2(o.x, o.z); float uz = d.magnitude;
            if (uz < 0.12f) { botHareket = Vector2.zero; botKosu = false; return uz; }
            d /= uz; float s = Mathf.Sin(botYaw), c = Mathf.Cos(botYaw); float guc = Mathf.Clamp01(uz / 0.6f);
            botHareket = new Vector2(d.x * c - d.y * s, d.x * s + d.y * c) * guc; botKosu = kos || uz > 4f; return uz;
        }

        /* ---------------------------------------------------------- olaylar */
        public void Olay(SimOlay e)
        {
            var sim = oy.sim; int sv = sim.G.seviye; string on = sv == 0 ? "" : "s2_";
            switch (e.tur)
            {
                case OlayTuru.Durum:
                    string anahtar = "s" + (sv + 1) + "." + e.metin; if (!ilkDurum.ContainsKey(anahtar)) ilkDurum[anahtar] = Simdi;
                    if (e.metin == "geliyor") Sonra(on + "tren_geliyor", 2.7f);
                    if (e.metin == "durdu") { Sonra(on + "inis", 1.1f); if (sv == 0) Sonra("tren_disi", 0.5f, () => Bak(new Vector3(-7.5f, 2.3f, 3.4f), new Vector3(2.5f, 1.5f, -3.6f), 58f)); }
                    if (e.metin == "binis")
                    {
                        Sonra(on + "binis", 1.0f);
                        if (sv == 0) Sonra("ic_kalabalik", 6.0f, () => { var d = DoluKapi(); return Bak(new Vector3(d.x + 2.6f, 1.72f, oy.A.rayZ - 0.25f), new Vector3(d.x - 0.4f, 1.35f, oy.A.rayZ + 0.1f), 68f); });
                        if (sv == 0) Sonra("peron_genel", 9.0f, () => Bak(new Vector3(-19f, 3.5f, 3.7f), new Vector3(-2f, 0.6f, -2.2f), 56f));
                    }
                    if (e.metin == "kapaniyor")
                    {
                        Sonra(on + "kapaniyor", 0.5f);
                        if (sv == 0) Sonra("kapi_sikisma", 1.3f, () => { Kapi s = null; foreach (var d in sim.kapilar) if (!d.kapandi && (s == null || d.sikisan != null)) s = d; if (s == null) return false; return Bak(new Vector3(s.x + 1.5f, 1.5f, -0.55f), new Vector3(s.x, 1.25f, -2.25f), 46f); });
                    }
                    if (e.metin == "kalkiyor") Sonra(on + "kalkiyor", 1.3f);
                    if (e.metin == "kosucu") kosucuGorulen++;
                    break;
                case OlayTuru.Itis:
                    itisCekim++;
                    if (sv == 0)
                    {
                        if (itisCekim == 2) { Hemen("itis_kare"); Sonra("itis_arti3kare", 0.05f); }
                        if (itisCekim == 5) { var d = sim.kapilar[e.kapi]; Hemen("itis_yandan", () => Bak(new Vector3(d.x + 2.5f, 1.5f, -0.7f), new Vector3(d.x + 0.1f, 1.2f, -2.0f), 48f)); }
                    }
                    else if (itisCekim >= 2) Hemen("s2_itis");
                    break;
                case OlayTuru.IceriGirdi: iceriGiren++; break;
                case OlayTuru.Tekme:
                    tekmeTren = sim.tren.sira; tekmeyleGiren += e.sayi; tekmeKare = Time.frameCount; tekmeKapi = sim.kapilar[e.kapi];
                    if (sv == 0)
                    {
                        Hemen("tekme_kare"); Sonra("tekme_arti4kare", 0.07f); Sonra("tekme_dalga", 0.24f);
                        var d = tekmeKapi; Sonra("tekme_yandan", 0.40f, () => Bak(new Vector3(d.x + 2.6f, 1.55f, -0.5f), new Vector3(d.x, 1.2f, -2.1f), 50f));
                        Sonra("cam_baski", 0.75f, () => Bak(new Vector3(d.x + 1.5f, 1.5f, -0.85f), new Vector3(d.x + 1.5f, 1.45f, -2.4f), 52f));
                    }
                    else Hemen("s2_tekme");
                    break;
                case OlayTuru.Duduk: duduk++; Sonra(on + "duduk", 0.05f); break;
                case OlayTuru.Popup:
                    if (e.sinif == "jp") popJp++;
                    if (e.metin == Loc.T("sim.departNow")) erkenKalkis++;
                    if (e.metin != null && e.metin == Loc.T("sim.bagStuck")) { var kx = e.konum.x; Sonra("esya_sikisti", 0.5f, () => Bak(new Vector3(kx + 1.3f, 1.4f, -0.7f), new Vector3(kx, 1.1f, -2.25f), 44f)); }
                    if (e.metin != null && e.metin.StartsWith(Loc.T("sim.itemSaved"))) Sonra("esya_kurtarildi", 0.1f);
                    if (e.metin == "+¥" + sim.A.kosucuOdul) Sonra("kosucu_durdu", 0.15f);
                    break;
            }
        }

        /* ---------------------------------------------------------- kare sonu: ölçüm */
        public void KareSonu(float dt)
        {
            var sim = oy.sim; kareSayisi++; double ud = Time.unscaledDeltaTime; sureTop += ud; if (kareSayisi > 30 && ud > enUzunKare) enUzunKare = ud;
            if (sim.G.mod != OyunModu.Oynaniyor) return;
            oy.gorunumler.AyakOlc(ayakOnceki, ayakTaban, dt, kaymaTop, hizTop, ayakOrnek);
            foreach (var d in sim.kapilar)
            {
                enCokTasan = Mathf.Max(enCokTasan, d.Tasan);
                if (sim.tren.durum == TrenDurum.Kapaniyor && d.sikisan != null) { sikismaSure += dt / Mathf.Max(1, sim.kapilar.Length) * sim.kapilar.Length; sikismaEnAz = Mathf.Min(sikismaEnAz, d.acik); sikismaEnCok = Mathf.Max(sikismaEnCok, d.acik); }
            }
            foreach (var g in oy.gorunumler.Hepsi)
            {
                var p = g.p;
                if (sayilan.Add(p.id))
                {
                    if (p.tip >= 0 && p.tip < tipGorulen.Length) tipGorulen[p.tip]++;
                    modelGorulen.Add(g.b.km.ad);
                    if (g.b.anim == null || g.b.sBos == null || g.b.sYuru == null || g.b.sKos == null || g.b.cizerler == null || g.b.cizerler.Length == 0 || g.b.kalca == null) iskeletsiz++;
                    if (g.ekler.Count > 0 || g.valiz != null) ekliGorulen++;
                }
                if (p.durum == YolcuDurum.Icerde) enAzIcOlcek = Mathf.Min(enAzIcOlcek, g.kok.transform.localScale.x);
                enCokCam = Mathf.Max(enCokCam, g.camK);
                enCokEgim = Mathf.Max(enCokEgim, p.egim.magnitude);
                if (p.durum == YolcuDurum.Kuyruk) enCokDalga = Mathf.Max(enCokDalga, p.dalgaGuc);
                if (p.kosucu && p.durum == YolcuDurum.Kosucu && p.yuruyor) { kosucuEnAzHiz = Mathf.Min(kosucuEnAzHiz, p.anlikHiz); kosucuEnCokHiz = Mathf.Max(kosucuEnCokHiz, p.anlikHiz); }
            }
        }

        static string Ozet(List<float> l, string bicim = "0.0")
        {
            if (l.Count == 0) return "n=0";
            float mn = 1e9f, mx = -1e9f, top = 0; foreach (var v in l) { mn = Mathf.Min(mn, v); mx = Mathf.Max(mx, v); top += v; }
            return "n=" + l.Count + " en_az=" + mn.ToString(bicim) + " ort=" + (top / l.Count).ToString(bicim) + " en_cok=" + mx.ToString(bicim);
        }

        void Bitir()
        {
            if (bitti) return; bitti = true;
            var sb = new StringBuilder(); var sim = oy.sim; var ist = sim.G.ist; var inv = System.Globalization.CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = inv;
            bool tam = donguTamam[0];
            string[] gerek = { "s1.geliyor", "s1.durdu", "s1.binis", "s1.kapaniyor", "s1.kalkiyor" };
            foreach (var g in gerek) tam &= ilkDurum.ContainsKey(g);
            tam &= oy.doluItisOlay > 0 && oy.tekmeOlay > 0;
            sb.AppendLine("DONGU_TAMAM=" + (tam ? 1 : 0) + "  (gelis, inis, binis, itis, tekme, kalkis)");
            sb.AppendLine("SEVIYE2_DONGU=" + (donguTamam[1] ? 1 : 0));
            sb.Append("durum_zamanlari:"); foreach (var kv in ilkDurum) sb.Append(" " + kv.Key + "@" + kv.Value.ToString("0.0")); sb.AppendLine();
            sb.AppendLine("sure_sn=" + Simdi.ToString("0.0") + " kare=" + kareSayisi + " ort_fps=" + (kareSayisi / Math.Max(0.001, sureTop)).ToString("0.0") + " ort_kare_ms=" + (sureTop / Math.Max(1, kareSayisi) * 1000).ToString("0.00") + " en_uzun_kare_ms=" + (enUzunKare * 1000).ToString("0.0"));
            sb.AppendLine("ekran=" + Screen.width + "x" + Screen.height + " yenileme_hz=" + Screen.currentResolution.refreshRateRatio.value.ToString("0.0"));
            sb.AppendLine("itis: toplam=" + oy.itisOlay + " dolu=" + oy.doluItisOlay + " iceri_giren=" + iceriGiren + " | tekme=" + oy.tekmeOlay + " tekmeyle_giren=" + tekmeyleGiren + " | duduk=" + duduk + " erken_kalkis=" + erkenKalkis);
            sb.AppendLine("ITIS_DONMA_MS " + Ozet(oy.his.itisDonmaOlcum) + "  (hedef 50-80)");
            sb.AppendLine("TEKME_DONMA_MS " + Ozet(oy.his.tekmeDonmaOlcum) + "  (itisten belirgin uzun)");
            var kf = new List<float>(); foreach (var v in oy.tepkiKare) kf.Add(v);
            sb.AppendLine("GIRDI_TEPKI_KARE " + Ozet(kf, "0") + "  (hedef <= 1) | donma sirasinda tamponlanan basis=" + oy.tamponlanan);
            sb.AppendLine("GIRDI_TEPKI_MS " + Ozet(oy.tepkiMs, "0.000") + "  (girdinin okunmasi ile his/gorsel durumun guncellenmesi arasi, ayni kare icinde)");
            sb.AppendLine("girdi_yolu: sanal_klavye_basisi=" + enjeksiyonTamam + " dogrudan_komut=" + dogrudanSayisi + (enjeksiyon ? "" : "  (UYARI: sanal klavye okunamadi, dogrudan komuta gecildi)"));
            sb.AppendLine("ayni_karede: hedef_ezilme_en_az=" + (oy.enAzEzAyniKare > 90 ? "yok" : oy.enAzEzAyniKare.ToString("0.00")) + " kol_uzanma_en_az=" + (oy.enAzKolAyniKare > 90 ? "yok" : oy.enAzKolAyniKare.ToString("0.00")));
            { int n = ayakOrnek[0] + ayakOrnek[1]; double kt = kaymaTop[0] + kaymaTop[1], ht = hizTop[0] + hizTop[1];
              string Par(int k) => ayakOrnek[k] > 0 ? "n=" + ayakOrnek[k] + " ayak=" + (kaymaTop[k] / ayakOrnek[k]).ToString("0.00") + " govde=" + (hizTop[k] / ayakOrnek[k]).ToString("0.00") + " oran=" + (kaymaTop[k] / hizTop[k]).ToString("0.00") : "n=0";
              sb.AppendLine("AYAK_KAYMA ornek=" + n + " yerdeki_ayak_hizi_ort=" + (n > 0 ? (kt / n).ToString("0.000") : "yok") + " m/s govde_hizi_ort=" + (n > 0 ? (ht / n).ToString("0.000") : "yok") + " m/s oran=" + (ht > 0 ? (kt / ht).ToString("0.000") : "yok") + " | yuruyus_klibi: " + Par(0) + " | kosu_klibi: " + Par(1) + " | duzenli_yuruyus(>0.5sn): " + Par(2) + " | duzenli_kosu: " + Par(3)); }
            sb.AppendLine("kapi_sikisma: sure_sn=" + sikismaSure.ToString("0.0") + " aciklik_en_az=" + (sikismaEnAz > 8 ? "yok" : sikismaEnAz.ToString("0.00")) + " en_cok=" + (sikismaEnCok < -8 ? "yok" : sikismaEnCok.ToString("0.00")) + " | en_cok_tasan=" + enCokTasan + " ic_olcek_en_az=" + enAzIcOlcek.ToString("0.00"));
            sb.AppendLine("kalabalik: cama_yaslanma_en_cok=" + enCokCam.ToString("0.00") + " egilme_en_cok_rad=" + enCokEgim.ToString("0.00") + " kuyruk_dalga_en_cok=" + enCokDalga.ToString("0.00"));
            sb.AppendLine("kosucu: gorulen=" + kosucuGorulen + " durdurulan=" + ist.durdurulanKosucu + " hiz_en_az=" + (kosucuEnAzHiz > 90 ? "yok" : kosucuEnAzHiz.ToString("0.0")) + " hiz_en_cok=" + kosucuEnCokHiz.ToString("0.0") + " | esya_kurtarilan=" + ist.kurtarilanEsya);
            sb.Append("yolcu_tipleri:"); for (int i = 0; i < oy.kat.tipler.Length && i < tipGorulen.Length; i++) sb.Append(" " + oy.kat.tipler[i].ad + "=" + tipGorulen[i]); sb.AppendLine();
            sb.Append("modeller(" + modelGorulen.Count + "):"); foreach (var m in modelGorulen) sb.Append(" " + m); sb.AppendLine();
            sb.AppendLine("gorulen_yolcu=" + sayilan.Count + " iskeletsiz_ya_da_animasyonsuz=" + iskeletsiz + " eklentili=" + ekliGorulen);
            sb.AppendLine("yazi: japonca_popup=" + popJp + " toplam_popup=" + oy.hud.PopupCount + " pankart=" + oy.hud.BannerCount + " en_yuksek_kombo=" + oy.hud.MaxCombo + " son_jp=" + oy.hud.LastJapanesePopup);
            sb.AppendLine("ses: klip=" + oy.ses.KlipSayisi + " calinan=" + oy.ses.calinan);
            sb.AppendLine("seviye2_istatistik: binen=" + ist.binen + " itilen=" + ist.itilen + " kusursuz=" + ist.kusursuzItis + " para=" + sim.G.para + " memnuniyet=" + sim.G.memnuniyet.ToString("0") + " guvenlik=" + sim.G.guvenlik.ToString("0"));
            sb.AppendLine("HATA_SAYISI=" + hata + " ekran_goruntusu=" + cekimNo);
            sb.AppendLine("--- akis ---"); sb.Append(akis);
            File.WriteAllText(Path.Combine(klasor, "rapor.txt"), sb.ToString());
            Time.timeScale = 1f; Application.Quit();
        }
    }
}

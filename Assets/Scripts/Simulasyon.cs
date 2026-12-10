using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>
    /// Oyunun kuralları. Girdi okumaz, ekrana çizmez, ses çalmaz: yalnızca komut alır, durumu ilerletir, olay üretir.
    /// Çok oyunculu sürümde bu sınıf yalnızca sunucuda (host) çalışır.
    /// </summary>
    public class Simulasyon
    {
        public readonly DengeAyarlari A;
        public readonly List<Yolcu> yolcular = new List<Yolcu>();
        public readonly List<OyuncuDurumu> oyuncular = new List<OyuncuDurumu>();
        public readonly List<SimOlay> olaylar = new List<SimOlay>();
        public Kapi[] kapilar = new Kapi[0];
        public readonly Tren tren = new Tren();
        public readonly OyunDurumu G = new OyunDurumu();
        System.Random rng;
        int sonId;

        static readonly string[] ItisYazilari = { "ギュッ!", "グイッ!", "ムギュッ!", "押す!" };
        static readonly string[] ItisBalonlari = { "ムギュ…", "Uff!", "Sıkıştık!", "すみません!", "Ahh!" };
        static readonly string[] KacirmaBalonlari = { "Ah, kaçırdım...", "Hay aksi!", "もう…" };
        static readonly string[] BeklemeBalonlari = { "Of...", "Geç kalacağım!", "混んでる…", "Hadi ama...", "まだ?" };

        public Simulasyon(DengeAyarlari ayar, int tohum) { A = ayar; rng = new System.Random(tohum); }

        public Seviye Sv => A.seviyeler[Mathf.Clamp(G.seviye, 0, A.seviyeler.Length - 1)];
        public Vardiya Vd => Sv.vardiyalar[Mathf.Clamp(G.vardiya, 0, Sv.vardiyalar.Length - 1)];
        public int PeronKapasite => Mathf.Max(A.peronKapasiteTaban, A.KapiSayisi * A.peronKapasiteKapiBasi);

        float R() => (float)rng.NextDouble();
        float Ar(float a, float b) => a + (b - a) * R();
        int Tam(int a, int b) => a + rng.Next(Mathf.Max(1, b - a + 1));
        T Sec<T>(T[] d) => d[rng.Next(d.Length)];

        /* ------------------------------------------------------------ olaylar */
        void Olay(SimOlay o) { olaylar.Add(o); }
        void Popup(string metin, float x, float y, float z, string sinif = "") => Olay(new SimOlay { tur = OlayTuru.Popup, metin = metin, konum = new Vector3(x, y, z), sinif = sinif });
        void Pankart(string jp, string tr, string sinif = "") => Olay(new SimOlay { tur = OlayTuru.Pankart, metin = jp, metin2 = tr, sinif = sinif });
        void Balon(Yolcu p, string metin) => Olay(new SimOlay { tur = OlayTuru.Balon, yolcu = p.id, metin = metin });
        void Ses(string ad, float x = float.NaN, float siddet = 1f) => Olay(new SimOlay { tur = OlayTuru.Ses, metin = ad, konum = new Vector3(x, 1.4f, A.YanZ), deger = siddet });
        void ParaEkle(int n) { G.para += n; }

        /* ------------------------------------------------------------ akış */
        public OyuncuDurumu OyuncuEkle()
        {
            var o = new OyuncuDurumu { no = oyuncular.Count, x = oyuncular.Count * 1.2f, dayaniklilik = A.dayaniklilik };
            oyuncular.Add(o); return o;
        }

        public void SeviyeBaslat(int seviye)
        {
            G.seviye = Mathf.Clamp(seviye, 0, A.seviyeler.Length - 1);
            G.ist = new Istatistik(); G.memnuniyet = 100; G.guvenlik = 100; G.para = 0; G.basarisiz = false; G.sonucMetni = "";
            G.hedefTamam = new bool[Sv.hedefler.Length];
            foreach (var o in oyuncular) { o.dayaniklilik = A.dayaniklilik; o.kombo = 0; o.komboT = 0; o.tekmeBekleme = 0; o.dudukBekleme = 0; o.x = o.no * 1.2f; o.z = 1.5f; }
            VardiyaBaslat(0);
        }

        public void VardiyaBaslat(int si)
        {
            G.vardiya = si; G.trenSayaci = 0; G.saat = Vd.saat * 3600 + Vd.dakika * 60; G.mod = OyunModu.Oynaniyor;
            G.kalabalikT = 0; G.dogmaBirikim = 0; G.kosucuBirikim = 0;
            yolcular.Clear();
            kapilar = new Kapi[A.KapiSayisi];
            for (int i = 0; i < kapilar.Length; i++) kapilar[i] = new Kapi { i = i, x = A.KapiX(i), kapasite = A.kapiKapasite, azami = A.kapiKapasite + Sv.tasma, kapandi = true };
            tren.durum = TrenDurum.Uzakta; tren.t = A.ilkTrenBekleme; tren.x = 200f; tren.sira = 0;
            for (int k = 0; k < Sv.onYolcu; k++)
            {
                var d = kapilar[rng.Next(kapilar.Length)]; if (d.kuyruk.Count >= A.azamiKuyruk) continue;
                var q = KuyrukYeri(d, d.kuyruk.Count);
                var p = YolcuYarat(TipSec(false), q.x, q.y, YolcuDurum.Kuyruk); p.kapi = d; p.yon = Mathf.PI; d.kuyruk.Add(p);
            }
            Olay(new SimOlay { tur = OlayTuru.Durum, metin = "vardiya" });
        }

        /// <summary>Ara ekranından ya da sonuç ekranından devam.</summary>
        public void Devam()
        {
            if (G.mod == OyunModu.Ara) VardiyaBaslat(G.vardiya + 1);
            else if (G.mod == OyunModu.Sonuc) { if (!G.basarisiz && G.seviye + 1 < A.seviyeler.Length) SeviyeBaslat(G.seviye + 1); else SeviyeBaslat(G.seviye); }
        }

        void VardiyaBitti()
        {
            tren.durum = TrenDurum.Bitti;
            if (G.vardiya < Sv.vardiyalar.Length - 1) { G.mod = OyunModu.Ara; return; }
            SeviyeBitir(false, "");
        }

        void SeviyeBitir(bool basarisiz, string neden)
        {
            G.mod = OyunModu.Sonuc; G.basarisiz = basarisiz; tren.durum = TrenDurum.Bitti;
            bool hepsi = true;
            for (int i = 0; i < Sv.hedefler.Length; i++) { G.hedefTamam[i] = HedefTamam(Sv.hedefler[i]); hepsi &= G.hedefTamam[i]; }
            if (!basarisiz && !hepsi) G.basarisiz = true;
            G.sonucMetni = basarisiz ? neden : hepsi ? "Bütün hedefler tamam." : "Bazı hedefler eksik kaldı.";
        }

        public float HedefIlerleme(Hedef h)
        {
            switch (h.tur)
            {
                case HedefTuru.Binen: return G.ist.binen;
                case HedefTuru.Itilen: return G.ist.itilen;
                case HedefTuru.AzamiGecikme: return G.ist.azamiGecikme;
                case HedefTuru.DurdurulanKosucu: return G.ist.durdurulanKosucu;
                default: return G.ist.kusursuzItis;
            }
        }
        public bool HedefTamam(Hedef h) => h.tur == HedefTuru.AzamiGecikme ? G.ist.azamiGecikme <= h.deger : HedefIlerleme(h) >= h.deger;

        /* ------------------------------------------------------------ ana adım */
        public void Adim(float dt, IList<OyuncuKomutu> komutlar)
        {
            if (G.mod != OyunModu.Oynaniyor || dt <= 0f) { for (int i = 0; i < komutlar.Count; i++) BakisUygula(komutlar[i]); return; }
            G.zaman += dt; G.saat += dt * A.saatHizi;
            for (int i = 0; i < komutlar.Count; i++) OyuncuAdim(komutlar[i], dt);
            TrenAdim(dt);
            foreach (var d in kapilar) KapiAdim(d, dt);
            DogmaAdim(dt);
            for (int i = 0; i < yolcular.Count; i++) { var p = yolcular[i]; if (!p.olu) YolcuAdim(p, dt); }
            Carpisma(dt);
            for (int i = yolcular.Count - 1; i >= 0; i--)
            {
                var p = yolcular[i];
                if (p.olu) { yolcular.RemoveAt(i); continue; }
                float dx = p.x - p.oncekiX, dz = p.z - p.oncekiZ;
                p.anlikHiz = Mathf.Lerp(p.anlikHiz, Mathf.Sqrt(dx * dx + dz * dz) / dt, 0.35f);
                p.oncekiX = p.x; p.oncekiZ = p.z;
            }
            GenelAdim(dt);
        }

        void BakisUygula(OyuncuKomutu k) { if (k.oyuncu < oyuncular.Count) { oyuncular[k.oyuncu].yaw = k.yaw; oyuncular[k.oyuncu].pitch = k.pitch; } }

        /* ------------------------------------------------------------ oyuncu */
        void OyuncuAdim(OyuncuKomutu k, float dt)
        {
            if (k.oyuncu < 0 || k.oyuncu >= oyuncular.Count) return;
            var o = oyuncular[k.oyuncu];
            o.yaw = k.yaw; o.pitch = Mathf.Clamp(k.pitch, A.bakisSinir.x, A.bakisSinir.y);
            var h = Vector2.ClampMagnitude(k.hareket, 1f);
            bool kosu = (k.tutulan & Tus.Kosu) != 0 && h.sqrMagnitude > 0.01f && o.dayaniklilik > 1f;
            float hiz = A.oyuncuHiz * (kosu ? A.kosuCarpani : 1f);
            if (kosu) { o.dayaniklilik = Mathf.Max(0, o.dayaniklilik - A.kosuDayaniklilik * dt); o.dinlenmeT = Mathf.Max(o.dinlenmeT, 0.3f); }
            float s = Mathf.Sin(o.yaw), c = Mathf.Cos(o.yaw);
            var hedef = new Vector2(s * h.y + c * h.x, c * h.y - s * h.x) * hiz;
            o.hizVektor = Vector2.Lerp(o.hizVektor, hedef, 1f - Mathf.Exp(-14f * dt));
            o.x += o.hizVektor.x * dt; o.z += o.hizVektor.y * dt;
            foreach (var p in yolcular)
            {
                if (p.olu) continue;
                if (!(p.durum == YolcuDurum.Kuyruk || p.durum == YolcuDurum.Dolanma || p.durum == YolcuDurum.Engellendi || p.durum == YolcuDurum.Sikisti)) continue;
                float dx = o.x - p.x, dz = o.z - p.z, dd = Mathf.Sqrt(dx * dx + dz * dz);
                if (dd < A.yolcudanItilme && dd > 0.001f)
                {
                    float gir = A.yolcudanItilme - dd;
                    o.x += dx / dd * gir; o.z += dz / dd * gir;
                    if (p.durum != YolcuDurum.Sikisti) p.egimHiz -= new Vector2(dx, dz) / dd * Mathf.Min(1.5f, gir * 30f * dt * 60f * 0.1f);
                }
            }
            o.x = Mathf.Clamp(o.x, -A.YariBoy + 1.2f, A.YariBoy - 1.2f); o.z = Mathf.Clamp(o.z, A.oyuncuZMin, A.oyuncuZMax);
            if (o.dinlenmeT > 0) o.dinlenmeT -= dt; else o.dayaniklilik = Mathf.Min(A.dayaniklilik, o.dayaniklilik + (A.yenilenmeTaban + A.dayaniklilik * A.yenilenmeOran) * dt);
            o.itT = Mathf.Max(0, o.itT - dt); o.tekmeBekleme = Mathf.Max(0, o.tekmeBekleme - dt); o.dudukBekleme = Mathf.Max(0, o.dudukBekleme - dt);
            if (o.komboT > 0) { o.komboT -= dt; if (o.komboT <= 0) o.kombo = 0; }

            if ((k.basilan & Tus.It) != 0) ItisYap(o, k.kare);
            if ((k.basilan & Tus.Tekme) != 0) TekmeYap(o, k.kare);
            if ((k.basilan & Tus.Duduk) != 0) DudukCal(o);
            if ((k.basilan & Tus.Etkilesim) != 0) Etkilesim(o);
            if ((k.basilan & Tus.Kalkis) != 0) ErkenKalkis(o);
        }

        public Kapi EnYakinKapi(OyuncuDurumu o)
        {
            if (!(tren.durum == TrenDurum.Indirme || tren.durum == TrenDurum.Bindirme || tren.durum == TrenDurum.Kapaniyor)) return null;
            float fx = Mathf.Sin(o.yaw), fz = Mathf.Cos(o.yaw); Kapi en = null; float enSkor = 1e9f;
            foreach (var d in kapilar)
            {
                float vx = d.x - o.x, vz = -2.2f - o.z, dd = Mathf.Sqrt(vx * vx + vz * vz); if (dd > A.itisMenzil) continue;
                float dot = (vx * fx + vz * fz) / Mathf.Max(dd, 0.0001f); if (dot < A.itisAci) continue;
                float skor = dd - dot * 1.5f; if (skor < enSkor) { enSkor = skor; en = d; }
            }
            return en;
        }

        void ItisYap(OyuncuDurumu o, int kare)
        {
            o.itT = A.itisSuresi; o.sonItisKare = kare;
            var d = EnYakinKapi(o); var p = d != null ? d.sikisan : null;
            if (p == null)
            {
                o.itK = 0.5f; Olay(new SimOlay { tur = OlayTuru.BosItis, oyuncu = o.no, kare = kare, kapi = d != null ? d.i : -1 });
                if (d != null && d.kuyruk.Count > 0 && d.kuyruk[0].z < 0.2f) d.kuyruk[0].egimHiz += new Vector2(0, -1.2f);
                return;
            }
            if (o.dayaniklilik < A.itisDayaniklilik) { Popup("Yorgun!", o.x, 2.4f, o.z, "kotu"); Ses("hata"); o.itK = 0.3f; Olay(new SimOlay { tur = OlayTuru.BosItis, oyuncu = o.no, kare = kare, kapi = -1 }); return; }
            o.dayaniklilik -= A.itisDayaniklilik; o.dinlenmeT = A.itisDinlenme; o.itK = 0.95f;
            p.itilme += A.itisGucu / Mathf.Max(A.itisEnAzAgirlik, p.agirlik);
            p.ezilme = A.itisEzilme; p.egimHiz += new Vector2(0, -A.itisYatisDurtusu);
            d.salinim = 1f; d.sikismaT = Mathf.Max(0, d.sikismaT - A.itisSikismaAzalt);
            // his: kapıdaki kalabalık topluca esner (kuyruk sırayla öne yaylanır, içeridekiler sıkışır)
            for (int i = 0; i < d.kuyruk.Count; i++) { var q = d.kuyruk[i]; q.dalgaT = 0.03f + (i / 2) * A.itisDalgaGecikme; q.dalgaGuc = 2.4f / (1f + (i / 2) * 0.55f); }
            foreach (var m in d.icerdekiler) m.icTekme = Mathf.Max(m.icTekme, 0.5f);
            Olay(new SimOlay { tur = OlayTuru.Itis, oyuncu = o.no, kare = kare, kapi = d.i, yolcu = p.id, konum = new Vector3(d.x, 1.2f, -2.2f), deger = 1f });
            Popup(Sec(ItisYazilari), d.x + Ar(-0.4f, 0.4f), 2.6f, -1.9f, "jp");
            if (p.itilme >= 1f)
            {
                d.sikisan = null;
                G.ist.itilen++; G.memnuniyet = Mathf.Min(100, G.memnuniyet + A.itisMemnuniyet);
                o.kombo = o.komboT > 0 ? o.kombo + 1 : 1; o.komboT = A.komboSuresi; G.ist.azamiKombo = Mathf.Max(G.ist.azamiKombo, o.kombo);
                if (o.kombo >= 2) G.ist.kusursuzItis++;
                float carpan = 1f + A.komboCarpanArtis * Mathf.Max(0, o.kombo - 1); int odul = Mathf.RoundToInt(A.itisOdul * Mathf.Min(carpan, A.komboAzamiCarpan)); ParaEkle(odul);
                IceriAl(p, d); Balon(p, Sec(ItisBalonlari)); Popup("+¥" + odul, d.x, 3.2f, -1.9f, "para");
                foreach (var m in d.icerdekiler) m.icTekme = 1f;
                bool sonSaniye = (tren.durum == TrenDurum.Kapaniyor || tren.durum == TrenDurum.Bindirme) && tren.kalkisSayaci < A.sonSaniyeEsik;
                Olay(new SimOlay { tur = OlayTuru.IceriGirdi, oyuncu = o.no, kapi = d.i, yolcu = p.id, sayi = o.kombo, deger = odul, konum = new Vector3(d.x, 1.2f, -2.2f) });
                if (sonSaniye) { Olay(new SimOlay { tur = OlayTuru.AgirCekim, deger = A.sonSaniyeAgirCekim }); Pankart("ギリギリ!", "Son saniye kurtarışı!", "iyi"); Popup("+¥" + A.sonSaniyeOdul, d.x, 3.7f, -1.9f, "para"); ParaEkle(A.sonSaniyeOdul); }
            }
        }

        void TekmeYap(OyuncuDurumu o, int kare)
        {
            if (o.tekmeBekleme > 0) { Ses("hata"); Popup("Tekme hazır değil", o.x, 2.4f, o.z, "kotu"); return; }
            var d = EnYakinKapi(o);
            if (d == null || !(tren.durum == TrenDurum.Bindirme || tren.durum == TrenDurum.Kapaniyor)) { Popup("Bir trenin kapısına bak!", o.x, 2.4f, o.z, "kotu"); Ses("hata"); return; }
            if (d.sikisan == null && d.kuyruk.Count == 0) { Popup("Kuyruk boş", d.x, 2.4f, -1.9f, "kotu"); Ses("hata"); return; }
            if (o.dayaniklilik < A.dayaniklilik * A.tekmeDayaniklilikOran) { Popup("Enerji yetersiz!", o.x, 2.4f, o.z, "kotu"); Ses("hata"); return; }
            int n = 0;
            foreach (var m in d.icerdekiler) { m.icTekme = A.tekmeIcTekme; m.cam = 1f + R() * 0.25f; }
            if (d.sikisan != null) { var p = d.sikisan; d.sikisan = null; TekmeyleAl(p, d, n); n++; }
            int yer = Mathf.Max(0, (d.azami + A.tekmeEkYer) - d.dolu), al = Mathf.Min(d.kuyruk.Count, yer);
            for (int k = 0; k < al; k++) { var p = d.kuyruk[0]; TekmeyleAl(p, d, n); n++; }
            o.dayaniklilik = Mathf.Min(o.dayaniklilik, A.dayaniklilik * A.tekmeSonraDayaniklilikOran); o.dinlenmeT = A.tekmeDinlenme;
            o.tekmeBekleme = A.tekmeBekleme; d.salinim = A.tekmeSalinim; d.sikismaT = 0; d.acik = Mathf.Max(d.acik, A.tekmeAciklik); d.kapandi = false;
            o.itT = A.tekmeItisSuresi; o.itK = 1.6f; o.sonItisKare = kare; G.ist.tekme++;
            Olay(new SimOlay { tur = OlayTuru.Tekme, oyuncu = o.no, kare = kare, kapi = d.i, sayi = n, konum = new Vector3(d.x, 1.0f, -2.2f) });
            if (n > 0)
            {
                G.guvenlik = Mathf.Min(100, G.guvenlik + Mathf.Min(A.tekmeGuvenlikAzami, n * A.tekmeGuvenlikBirim));
                int odul = n * A.tekmeOdulBirim; ParaEkle(odul);
                o.kombo = o.komboT > 0 ? o.kombo + n : n; o.komboT = A.komboSuresi; G.ist.azamiKombo = Mathf.Max(G.ist.azamiKombo, o.kombo);
                G.ist.itilen += n;
                Pankart("ドーン!", "Tekme: " + n + " yolcu içeri sıkıştı", "iyi");
                Popup("Tekme!", d.x, 3.2f, -1.9f, "kusursuz"); Popup("+¥" + odul, d.x, 3.7f, -1.9f, "para");
            }
        }

        void TekmeyleAl(Yolcu p, Kapi d, int sira)
        {
            IceriAl(p, d); p.egimHiz += new Vector2(0, -A.tekmeYatis); p.ezilme = A.tekmeEzilme; p.gecikme = sira * 0.075f;
        }

        void DudukCal(OyuncuDurumu o)
        {
            if (o.dudukBekleme > 0) { Ses("hata"); return; }
            o.dudukBekleme = A.dudukBekleme; Popup("ピーッ!", o.x, 2.8f, o.z, "jp");
            Olay(new SimOlay { tur = OlayTuru.Duduk, oyuncu = o.no, konum = new Vector3(o.x, 1.6f, o.z) });
            foreach (var p in yolcular)
            {
                if (p.olu) continue; float dd = Mathf.Sqrt((p.x - o.x) * (p.x - o.x) + (p.z - o.z) * (p.z - o.z)); if (dd > A.dudukMenzil) continue;
                if (p.ozellik == Ozellik.Kulaklik) { if (p.kosucu) Balon(p, "♪ ..."); continue; }
                if (p.kosucu && p.durum == YolcuDurum.Kosucu) KosucuDurdur(p, "Durdu!");
                else if (p.durum != YolcuDurum.Icerde && p.durum != YolcuDurum.Giris) p.egimHiz += new Vector2(p.x - o.x, p.z - o.z).normalized * 0.9f;
            }
        }

        void Etkilesim(OyuncuDurumu o)
        {
            var d = EnYakinKapi(o);
            if (d != null && d.esya)
            {
                d.esya = false; d.esyaBakildi = true; ParaEkle(A.esyaOdul); G.ist.kurtarilanEsya++;
                Popup("Eşya kurtarıldı! +¥" + A.esyaOdul, d.x, 2.8f, -1.8f, "para"); Ses("pop", d.x); return;
            }
            foreach (var p in yolcular)
                if (!p.olu && p.kosucu && p.durum == YolcuDurum.Kosucu && Mathf.Sqrt((p.x - o.x) * (p.x - o.x) + (p.z - o.z) * (p.z - o.z)) < 2.2f) { KosucuDurdur(p, "Engellendi!"); return; }
        }

        void ErkenKalkis(OyuncuDurumu o)
        {
            if (tren.durum != TrenDurum.Bindirme) { Ses("hata"); return; }
            if (tren.kalkisSayaci > Sv.bekleme - A.erkenKalkisEnAz) { Popup("Daha erken!", o.x, 2.4f, o.z, "kotu"); Ses("hata"); return; }
            Popup("Kalkış!", o.x, 2.6f, o.z); KapanmaBaslat();
        }

        /* ------------------------------------------------------------ tren */
        void TrenAdim(float dt)
        {
            var T = tren;
            switch (T.durum)
            {
                case TrenDurum.Uzakta:
                    T.t -= dt; if (T.t <= 0) TrenCagir(); break;
                case TrenDurum.Geliyor:
                {
                    T.t += dt; float k = Mathf.Min(1f, T.t / A.gelisSuresi); T.x = A.gelisMesafe * Mathf.Pow(1f - k, A.gelisUs);
                    if (!T.sariCizgiCezasi) foreach (var o in oyuncular) if (o.z < A.sariCizgiZ) { T.sariCizgiCezasi = true; G.guvenlik -= A.sariCizgiCeza; Popup("Sarı çizginin gerisine!", o.x, 2.4f, o.z, "kotu"); Ses("hata"); break; }
                    if (k >= 1f) { T.x = 0; T.durum = TrenDurum.Indirme; T.t = 0; Ses("zil", 0); Ses("kapi_ac", 0); InisBaslat(); Olay(new SimOlay { tur = OlayTuru.Durum, metin = "durdu" }); }
                    break;
                }
                case TrenDurum.Indirme:
                {
                    T.t += dt; bool bitti = true; foreach (var d in kapilar) if (d.inecek > 0) bitti = false;
                    if ((T.t > 1f && bitti) || T.t > A.inisAzami) { T.durum = TrenDurum.Bindirme; T.kalkisSayaci = Sv.bekleme; foreach (var d in kapilar) d.inecek = 0; Olay(new SimOlay { tur = OlayTuru.Durum, metin = "binis" }); }
                    break;
                }
                case TrenDurum.Bindirme:
                    T.kalkisSayaci -= dt;
                    if (!T.melodi && T.kalkisSayaci <= A.melodiEsigi) { T.melodi = true; Ses("melodi", 0); Pankart("発車メロディー", "Kalkış melodisi: son yolcular!", ""); }
                    if (T.kalkisSayaci <= A.tikEsigi) { int sn = Mathf.CeilToInt(T.kalkisSayaci); if (sn < T.sonTik) { T.sonTik = sn; if (sn <= 3 && sn > 0) Ses("tik"); } }
                    if (T.kalkisSayaci <= 0) KapanmaBaslat();
                    break;
                case TrenDurum.Kapaniyor:
                {
                    T.kalkisSayaci -= dt;
                    if (T.kalkisSayaci < 0) { T.gecikme += dt; G.memnuniyet -= A.gecikmeMemnuniyetCeza * dt; }
                    bool hepsi = true; foreach (var d in kapilar) if (!d.kapandi) hepsi = false;
                    if (hepsi && !GuvenlikKilidi()) Kalkis();
                    break;
                }
                case TrenDurum.Kalkiyor:
                    T.t += dt; T.x = -A.kalkisMesafe * Mathf.Pow(T.t / A.kalkisSuresi, 2f);
                    if (T.t >= A.kalkisSuresi)
                    {
                        foreach (var d in kapilar) { foreach (var m in d.icerdekiler) m.olu = true; d.icerdekiler.Clear(); d.dolu = 0; d.sonrakiSlot = 0; d.tamDolu = false; }
                        T.x = 200f; G.trenSayaci++;
                        if (G.trenSayaci >= Vd.trenSayisi) VardiyaBitti(); else { T.durum = TrenDurum.Uzakta; T.t = A.trenArasi; }
                    }
                    break;
            }
        }

        bool GuvenlikKilidi() { if (G.guvenlik >= A.kilitGuvenlik) return false; foreach (var d in kapilar) if (d.dolu > d.kapasite + 1) return true; return false; }

        void TrenCagir()
        {
            var T = tren; T.durum = TrenDurum.Geliyor; T.t = 0; T.gecikme = 0; T.melodi = false; T.sikisma = 0; T.sonTik = 99; T.sariCizgiCezasi = false; T.x = A.gelisMesafe; T.sira++;
            foreach (var d in kapilar)
            {
                int lo = Sv.ilkDoluluk.x, hi = Sv.ilkDoluluk.y; if (G.vardiya == 1) { lo = Mathf.Max(3, lo - 1); hi = Mathf.Max(3, hi - 1); }
                int n = Tam(lo, hi);
                d.icerdekiler.Clear(); d.dolu = n; d.sonrakiSlot = n; d.acik = 0; d.kapandi = true; d.tamDolu = false; d.sikisan = null; d.binen = null; d.esya = false; d.esyaBakildi = false; d.sikismaT = 0; d.inecek = 0; d.binisT = 0;
                for (int k = 0; k < n; k++)
                {
                    var p = YolcuYarat(TipSec(true), 0, 0, YolcuDurum.Icerde); p.kapi = d; p.slot = k; IcYerlestir(p, d);
                    p.yon = R() < 0.55f ? Mathf.PI * (R() < 0.5f ? 0.5f : -0.5f) + Ar(-0.5f, 0.5f) : Ar(-0.6f, 0.6f);
                    d.icerdekiler.Add(p);
                }
            }
            Ses("tren_gelis", 20f); Olay(new SimOlay { tur = OlayTuru.Durum, metin = "geliyor" });
        }

        void IcYerlestir(Yolcu p, Kapi d)
        {
            var s = A.icYerler[Mathf.Min(p.slot, A.icYerler.Length - 1)];
            p.x = d.x + s.x + Ar(-0.08f, 0.08f); p.z = s.y; p.durum = YolcuDurum.Icerde; p.yuruyor = false; p.v = 0; p.tutunuyor = R() < 0.6f;
            p.oncekiX = p.x; p.oncekiZ = p.z;
        }

        void InisBaslat()
        {
            foreach (var d in kapilar) { d.inecek = Mathf.Min(Tam(Sv.inen.x, Sv.inen.y), Mathf.Max(0, d.icerdekiler.Count - 1)); d.inisT = Ar(A.ilkInisGecikme.x, A.ilkInisGecikme.y); }
        }

        void BirIndir(Kapi d)
        {
            if (d.icerdekiler.Count == 0) return;
            var p = d.icerdekiler[d.icerdekiler.Count - 1]; d.icerdekiler.RemoveAt(d.icerdekiler.Count - 1);
            d.dolu = Mathf.Max(0, d.dolu - 1); d.sonrakiSlot = Mathf.Max(0, d.sonrakiSlot - 1);
            float enYakin = A.merdivenX[0]; foreach (var mx in A.merdivenX) if (Mathf.Abs(mx - d.x) < Mathf.Abs(enYakin - d.x)) enYakin = mx;
            p.durum = YolcuDurum.Iniyor; p.x = d.x; p.z = -2.4f; p.oncekiX = p.x; p.oncekiZ = p.z; p.kapi = null; p.tx = enYakin + Ar(-1.1f, 1.1f); p.tz = 4.3f; p.hiz *= 1.1f; p.v = p.hiz * 0.6f; p.yon = 0; p.icTekme = 0; p.cam = 0;
        }

        void KapanmaBaslat()
        {
            tren.durum = TrenDurum.Kapaniyor; Ses("kapi_uyari", 0); Pankart("ドアが閉まります", "Kapılar kapanıyor!", "");
            foreach (var d in kapilar)
            {
                d.sikismaT = 0; d.kapandi = false;
                if (d.binen != null && d.binen.durum == YolcuDurum.Binis) { var p = d.binen; p.durum = YolcuDurum.Kuyruk; p.carpan = 1; if (!d.kuyruk.Contains(p)) d.kuyruk.Insert(0, p); }
                d.binen = null;
            }
            Olay(new SimOlay { tur = OlayTuru.Durum, metin = "kapaniyor" });
        }

        void Kalkis()
        {
            var T = tren; var st = G.ist; float gecikme = T.gecikme;
            st.tren++; st.toplamGecikme += gecikme; st.azamiGecikme = Mathf.Max(st.azamiGecikme, gecikme);
            int tasan = 0; foreach (var d in kapilar) tasan += d.Tasan; G.guvenlik -= tasan * A.tasmaGuvenlikCeza;
            bool dakik = gecikme < A.dakikGecikme;
            if (dakik) { st.dakik++; ParaEkle(A.dakikOdul); G.memnuniyet = Mathf.Min(100, G.memnuniyet + A.dakikMemnuniyet); }
            bool kusursuz = gecikme < A.kusursuzGecikme && T.sikisma == 0 && tasan <= kapilar.Length && G.guvenlik >= A.kusursuzGuvenlik;
            if (kusursuz) { st.kusursuzKalkis++; ParaEkle(A.kusursuzOdul); Pankart("完璧な発車!", "Kusursuz kalkış!", "kusursuz"); Ses("kusursuz"); Olay(new SimOlay { tur = OlayTuru.AgirCekim, deger = A.kusursuzAgirCekim }); }
            else if (dakik) { Pankart("定時発車!", "Dakik kalkış!", "iyi"); Ses("para"); }
            else { int sn = Mathf.Max(1, Mathf.RoundToInt(gecikme)); Pankart("遅延 " + sn + "秒", "Gecikme: " + sn + " sn", "uyari"); }
            foreach (var p in yolcular) if (!p.olu && p.durum == YolcuDurum.Giris) IcerideOl(p);
            T.durum = TrenDurum.Kalkiyor; T.t = 0; Ses("tren_kalkis", 0);
            Olay(new SimOlay { tur = OlayTuru.Durum, metin = "kalkiyor", deger = gecikme });
        }

        /* ------------------------------------------------------------ kapı */
        void KapiAdim(Kapi d, float dt)
        {
            var st = tren.durum;
            d.salinim = Mathf.Max(0, d.salinim - dt * 2.2f);
            if (st == TrenDurum.Indirme || st == TrenDurum.Bindirme) d.acik = Mathf.Min(1f, d.acik + dt * A.kapiAcmaHizi);
            if ((st == TrenDurum.Indirme || st == TrenDurum.Bindirme) && d.acik > 0.8f && d.inecek > 0)
            {
                d.inisT -= dt; if (d.inisT <= 0) { BirIndir(d); d.inecek--; d.inisT = A.inisAraligi; }
            }
            if (st == TrenDurum.Bindirme && d.inecek == 0 && d.acik > 0.8f)
            {
                d.binisT -= dt; var on = d.kuyruk.Count > 0 ? d.kuyruk[0] : null;
                if (on != null)
                {
                    if (d.dolu + on.boyut > d.azami) d.tamDolu = true;
                    if (d.sikisan == null && d.binen == null && d.binisT <= 0 && !d.tamDolu && on.durum == YolcuDurum.Kuyruk)
                    {
                        d.kuyruk.RemoveAt(0); on.durum = YolcuDurum.Binis; on.kapi = d; d.binen = on; d.binisT = A.binisTaban + ((float)d.dolu / d.kapasite) * A.binisDolulukEk;
                    }
                }
            }
            if (st == TrenDurum.Kapaniyor)
            {
                if (d.sikisan != null)
                {
                    d.acik = Mathf.Lerp(d.acik, A.sikismaAciklik + Mathf.Sin(G.zaman * A.sikismaFrekans + d.i) * A.sikismaTitreme, Mathf.Min(1f, dt * 8f)); d.sikismaT += dt; d.kapandi = false;
                    if (d.sikismaT > A.sikisanVazgecme)
                    {
                        var p = d.sikisan; d.sikisan = null; p.durum = YolcuDurum.Kuyruk; p.kapi = d; d.kuyruk.Insert(0, p);
                        G.memnuniyet -= A.vazgecmeCeza; G.ist.sikisma++; tren.sikisma++; Popup("Vazgeçti...", d.x, 2.6f, -1.8f, "kotu"); Ses("hata");
                    }
                }
                else if (d.esya)
                {
                    d.acik = A.esyaAciklik + Mathf.Sin(G.zaman * A.esyaFrekans) * A.esyaTitreme; d.esyaT += dt; d.kapandi = false;
                    if (d.esyaT > A.esyaOtoKurtarma) { d.esya = false; G.memnuniyet -= A.esyaCeza; tren.sikisma++; Popup("Kondüktör kurtardı (gecikme!)", d.x, 2.6f, -1.8f, "kotu"); }
                }
                else if (d.dolu > d.kapasite + 1 && G.guvenlik < A.kilitGuvenlik) { d.acik = Mathf.Lerp(d.acik, 0.35f, dt * 4f); d.kapandi = false; }
                else if (!d.kapandi)
                {
                    d.acik -= dt * A.kapiKapamaHizi;
                    if (d.acik <= 0)
                    {
                        d.acik = 0;
                        if (!d.esyaBakildi)
                        {
                            d.esyaBakildi = true; float ic = Sv.esyaSansi;
                            if (ic > 0 && d.dolu >= d.kapasite - 1 && R() < ic * 0.6f)
                            {
                                d.esya = true; d.esyaT = 0; d.acik = A.esyaAciklik; tren.sikisma++;
                                Ses("sikisma", d.x); Popup("Çanta sıkıştı! (E)", d.x, 2.8f, -1.8f, "kotu"); return;
                            }
                        }
                        d.kapandi = true; Ses("kapi_kapan", d.x);
                    }
                }
            }
            if (st == TrenDurum.Geliyor || st == TrenDurum.Kalkiyor) d.acik = 0;
            foreach (var m in d.icerdekiler)
            {
                if (m.icTekme > 0) m.icTekme = Mathf.Max(0, m.icTekme - dt * A.icTekmeSonum);
                if (m.cam > 0) m.cam = Mathf.Max(0, m.cam - dt * 0.6f);
            }
        }

        /* ------------------------------------------------------------ yolcu */
        int TipSec(bool iceride)
        {
            float top = 0; for (int i = 0; i < A.tipler.Length; i++) if (!(iceride && i == 4)) top += A.tipler[i].karisim;
            float r = R() * top;
            for (int i = 0; i < A.tipler.Length; i++) { if (iceride && i == 4) continue; r -= A.tipler[i].karisim; if (r <= 0) return i; }
            return 0;
        }

        Yolcu YolcuYarat(int tip, float x, float z, YolcuDurum durum, bool ozellikSec = true)
        {
            var td = A.tipler[tip];
            var p = new Yolcu { id = ++sonId, tip = tip, tohum = rng.Next(1 << 30), x = x, z = z, oncekiX = x, oncekiZ = z, durum = durum, hiz = Ar(td.hiz.x, td.hiz.y), agirlik = td.agirlik, t2 = Ar(8f, 16f) };
            if (ozellikSec)
            {
                if (tip == 4 && R() < A.turistValizOrani) { p.ozellik = Ozellik.Valiz; p.boyut = A.valizBoyut; p.agirlik = A.valizAgirlik; }
                else if (tip == 2 && R() < 0.3f) p.ozellik = Ozellik.Kulaklik;
            }
            yolcular.Add(p); return p;
        }

        public Vector2 KuyrukYeri(Kapi d, int i) { int sutun = i % 2, satir = i / 2; return new Vector2(d.x + (sutun == 0 ? -0.6f : 0.6f), -0.78f + satir * 0.6f); }

        Kapi KapiSec(Yolcu p)
        {
            Kapi en = null; float enSkor = 1e9f;
            foreach (var d in kapilar) { if (d.kuyruk.Count >= A.azamiKuyruk) continue; float sc = d.kuyruk.Count + Mathf.Abs(d.x - p.x) * 0.13f + R() * 1.6f; if (sc < enSkor) { enSkor = sc; en = d; } }
            return en;
        }

        void KuyrugaAta(Yolcu p, bool one = false, Kapi kapi = null)
        {
            var d = kapi ?? KapiSec(p);
            if (p.kapi != null) p.kapi.kuyruk.Remove(p);
            if (d != null) { p.kapi = d; p.durum = YolcuDurum.Kuyruk; if (one) d.kuyruk.Insert(0, p); else d.kuyruk.Add(p); }
            else { p.durum = YolcuDurum.Dolanma; p.kapi = null; p.tx = Ar(-A.YariBoy + 4, A.YariBoy - 4); p.tz = Ar(3.2f, 4.2f); p.t2 = 1.5f; }
        }

        bool Yuru(Yolcu p, float tx, float tz, float hedefHiz, float dt, bool fren = false, float ivme = -1f)
        {
            if (ivme < 0) ivme = A.yuruyusIvme;
            float dx = tx - p.x, dz = tz - p.z, dd = Mathf.Sqrt(dx * dx + dz * dz);
            if (dd < 0.04f) { p.yuruyor = false; p.v = 0; return true; }
            float ust = fren ? Mathf.Min(hedefHiz, Mathf.Sqrt(2f * ivme * dd) + 0.35f) : hedefHiz;
            p.v = Mathf.MoveTowards(p.v, ust, ivme * dt);
            float s = Mathf.Min(dd, p.v * dt); p.x += dx / dd * s; p.z += dz / dd * s;
            if (dd > 0.12f) p.yon = Mathf.Atan2(dx, dz);
            p.yuruyor = true; return dd - s < 0.04f;
        }

        void IceriAl(Yolcu p, Kapi d)
        {
            d.kuyruk.Remove(p); if (d.binen == p) d.binen = null;
            p.durum = YolcuDurum.Giris; p.kapi = d; p.slot = d.sonrakiSlot; d.sonrakiSlot += p.boyut; d.dolu += p.boyut; p.kosucu = false;
            G.ist.binen++; ParaEkle(A.binisOdul);
        }

        void IcerideOl(Yolcu p)
        {
            var d = p.kapi; IcYerlestir(p, d); d.icerdekiler.Add(p);
            p.yon = Mathf.PI + Ar(-0.5f, 0.5f); p.icTekme = Mathf.Max(p.icTekme, 0.3f);
        }

        void BinisSonucu(Yolcu p, Kapi d)
        {
            if (d.binen == p) d.binen = null;
            if (d.dolu + p.boyut <= d.kapasite) IceriAl(p, d);
            else if (d.dolu + p.boyut <= d.azami && d.sikisan == null)
            {
                p.durum = YolcuDurum.Sikisti; p.kapi = d; d.sikisan = p; p.itilme = 0; d.kuyruk.Remove(p);
                Ses("sikisma", d.x); Balon(p, "Sığmıyorum!");
            }
            else { p.durum = YolcuDurum.Kuyruk; p.kapi = d; if (!d.kuyruk.Contains(p)) d.kuyruk.Insert(0, p); d.tamDolu = true; }
        }

        void KosucuDurdur(Yolcu p, string neden)
        {
            if (!p.kosucu) return; p.kosucu = false;
            p.durum = YolcuDurum.Engellendi; p.t3 = 0.7f; p.yuruyor = false; p.v = 0; p.egimHiz += new Vector2(Mathf.Sin(p.yon), Mathf.Cos(p.yon)) * 3.5f;
            G.ist.durdurulanKosucu++; ParaEkle(A.kosucuOdul); Popup("+¥" + A.kosucuOdul, p.x, 2.0f, p.z, "para");
            Popup(neden, p.x, 2.4f, p.z); Balon(p, Sec(KacirmaBalonlari)); Ses("pop", p.x);
        }

        void YolcuAdim(Yolcu p, float dt)
        {
            p.t += dt;
            p.egimHiz += (-A.yatisYay * p.egim - A.yatisSonum * p.egimHiz) * dt; p.egim += p.egimHiz * dt;
            if (p.dalgaT > 0) { p.dalgaT -= dt; if (p.dalgaT <= 0) { p.egimHiz += new Vector2(0, -p.dalgaGuc); p.ezilme = Mathf.Max(p.ezilme, p.dalgaGuc * 0.04f); } }
            if (p.durum != YolcuDurum.Sikisti) p.ezilme = Mathf.Max(0, p.ezilme - dt * 0.9f);
            float hiz = p.hiz * p.carpan;
            switch (p.durum)
            {
                case YolcuDurum.Inis:
                    if (Yuru(p, p.tx, p.tz, hiz, dt)) KuyrugaAta(p); break;
                case YolcuDurum.Kuyruk:
                {
                    var d = p.kapi; if (d == null) { KuyrugaAta(p); break; }
                    p.sira = d.kuyruk.IndexOf(p); var q = KuyrukYeri(d, Mathf.Max(0, p.sira));
                    // kuyrukta hafif kıpırdanma: yer değiştirir gibi küçük salınım
                    float kx = Mathf.Sin(p.t * 0.9f + p.id * 1.7f) * 0.05f, kz = Mathf.Cos(p.t * 0.7f + p.id * 2.3f) * 0.04f;
                    if (Yuru(p, q.x + kx, q.y + kz, hiz, dt, true)) p.yon = Mathf.PI;
                    else if (p.v < 0.5f) p.yon = Mathf.LerpAngle(p.yon * Mathf.Rad2Deg, 180f, dt * 6f) * Mathf.Deg2Rad;
                    if (p.sira > 4) { p.t2 -= dt; if (p.t2 <= 0) { p.t2 = Ar(8f, 16f); if (R() < 0.25f) Balon(p, Sec(BeklemeBalonlari)); } }
                    break;
                }
                case YolcuDurum.Dolanma:
                    Yuru(p, p.tx, p.tz, hiz * 0.6f, dt, true); p.t2 -= dt; if (p.t2 <= 0) { p.t2 = 1.5f; KuyrugaAta(p); } break;
                case YolcuDurum.Engellendi:
                    p.t3 -= dt; p.yon = Mathf.PI; p.yuruyor = false; if (p.t3 <= 0) KuyrugaAta(p); break;
                case YolcuDurum.Binis:
                    if (Yuru(p, p.kapi.x, -1.95f, hiz * A.binisHizCarpani, dt)) { p.carpan = 1; BinisSonucu(p, p.kapi); } break;
                case YolcuDurum.Sikisti:
                {
                    var d = p.kapi; float k = Mathf.Min(1f, dt * 10f); p.x = Mathf.Lerp(p.x, d.x, k); p.z = Mathf.Lerp(p.z, -2.3f, k); p.yon = Mathf.PI; p.yuruyor = false; p.v = 0;
                    p.ezilme = Mathf.Max(0, p.ezilme - dt); break;
                }
                case YolcuDurum.Giris:
                {
                    if (p.gecikme > 0) { p.gecikme -= dt; break; }
                    var s = A.icYerler[Mathf.Min(p.slot, A.icYerler.Length - 1)];
                    if (Yuru(p, p.kapi.x + s.x, s.y, A.giristeHiz, dt, false, 40f)) IcerideOl(p); break;
                }
                case YolcuDurum.Icerde: break;
                case YolcuDurum.Iniyor:
                    if (Yuru(p, p.tx, p.tz, hiz, dt)) { p.durum = YolcuDurum.Cikis; p.tz = 9.2f; } break;
                case YolcuDurum.Cikis:
                    if (Yuru(p, p.tx, p.tz, hiz, dt)) p.olu = true; break;
                case YolcuDurum.Kosucu:
                {
                    var d = p.kapi; bool durdu = false;
                    foreach (var o in oyuncular) if (Mathf.Sqrt((p.x - o.x) * (p.x - o.x) + (p.z - o.z) * (p.z - o.z)) < A.kosucuDurdurmaMesafe) { KosucuDurdur(p, "Engellendi!"); durdu = true; break; }
                    if (durdu) break;
                    if (Yuru(p, d.x, -1.95f, hiz, dt, false, A.kosucuIvme))
                    {
                        var st = tren.durum; p.kosucu = false;
                        if (st == TrenDurum.Bindirme && !d.tamDolu && d.sikisan == null && d.binen == null) BinisSonucu(p, d);
                        else if (st == TrenDurum.Kapaniyor && !d.kapandi && d.sikisan == null && d.dolu + p.boyut <= d.azami)
                        {
                            p.durum = YolcuDurum.Sikisti; d.sikisan = p; p.itilme = 0; d.acik = Mathf.Max(d.acik, 0.5f); d.sikismaT = 0;
                            Pankart("駆け込み乗車!", "Son saniye koşucusu!", "uyari"); G.memnuniyet -= A.kosucuSikismaCeza; G.ist.sikisma++; tren.sikisma++; Ses("sikisma", d.x);
                        }
                        else { p.kapi = null; KuyrugaAta(p); Balon(p, Sec(KacirmaBalonlari)); }
                    }
                    break;
                }
            }
        }

        /// <summary>Peronda birbirini iten yerel çarpışma. Kuyruk yerine geri çekildiği için itişme olarak görünür.</summary>
        void Carpisma(float dt)
        {
            float cap = A.yolcuYaricap * 2f; int n = yolcular.Count;
            for (int i = 0; i < n; i++)
            {
                var a = yolcular[i]; if (a.olu || !Carpisir(a)) continue;
                for (int j = i + 1; j < n; j++)
                {
                    var b = yolcular[j]; if (b.olu || !Carpisir(b)) continue;
                    float dx = b.x - a.x; if (dx > cap || dx < -cap) continue; float dz = b.z - a.z; if (dz > cap || dz < -cap) continue;
                    float dd = Mathf.Sqrt(dx * dx + dz * dz); if (dd >= cap) continue;
                    if (dd < 0.0001f) { dx = 0.01f; dz = 0.003f * (a.id % 3 - 1); dd = Mathf.Sqrt(dx * dx + dz * dz); }
                    float gir = (cap - dd) * A.carpismaSertlik, wa = Kutle(a), wb = Kutle(b), ta = wb / (wa + wb), tb = wa / (wa + wb);
                    float nx = dx / dd, nz = dz / dd;
                    a.x -= nx * gir * ta; a.z -= nz * gir * ta; b.x += nx * gir * tb; b.z += nz * gir * tb;
                    float durtu = Mathf.Min(0.9f, gir * 9f);
                    a.egimHiz -= new Vector2(nx, nz) * durtu * ta; b.egimHiz += new Vector2(nx, nz) * durtu * tb;
                }
            }
        }
        static bool Carpisir(Yolcu p) => p.durum != YolcuDurum.Icerde && p.durum != YolcuDurum.Giris && p.durum != YolcuDurum.Sikisti && p.durum != YolcuDurum.Binis;
        static float Kutle(Yolcu p) => p.kosucu ? 3f : p.durum == YolcuDurum.Iniyor ? 2f : p.agirlik;

        /* ------------------------------------------------------------ doğma ve genel */
        void DogmaAdim(float dt)
        {
            var c = Sv; var st = tren.durum;
            bool sonGidiyor = G.trenSayaci >= Vd.trenSayisi - 1 && (st == TrenDurum.Kapaniyor || st == TrenDurum.Kalkiyor || st == TrenDurum.Bitti);
            float oran = c.dogma * (G.vardiya == 1 ? A.ikinciVardiyaDogma : 1f);
            if (!sonGidiyor)
            {
                G.dogmaBirikim += dt * oran;
                while (G.dogmaBirikim >= 1f)
                {
                    G.dogmaBirikim -= 1f; float sx = Sec(A.merdivenX);
                    var p = YolcuYarat(TipSec(false), sx + Ar(-1.1f, 1.1f), 8.8f, YolcuDurum.Inis); p.tx = sx + Ar(-1.2f, 1.2f); p.tz = 4.2f; p.yon = Mathf.PI;
                }
            }
            if (c.kosucuOrani > 0 && ((st == TrenDurum.Bindirme && tren.kalkisSayaci < 10f) || (st == TrenDurum.Kapaniyor && tren.kalkisSayaci > -2f)))
            {
                G.kosucuBirikim += dt * c.kosucuOrani;
                while (G.kosucuBirikim >= 1f) { G.kosucuBirikim -= 1f; KosucuYarat(); }
            }
        }

        void KosucuYarat()
        {
            var aday = new List<Kapi>(); foreach (var d in kapilar) if (d.dolu < d.azami) aday.Add(d); if (aday.Count == 0) return;
            float sx = Sec(A.merdivenX); int[] tipler = { 0, 2, 1 };
            var p = YolcuYarat(Sec(tipler), sx + Ar(-1f, 1f), 8.8f, YolcuDurum.Kosucu, false);
            p.kosucu = true; p.ozellik = R() < A.kosucuKulaklikOrani ? Ozellik.Kulaklik : Ozellik.Yok; p.hiz = Ar(A.kosucuHiz.x, A.kosucuHiz.y); p.v = 2.2f; p.kapi = aday[rng.Next(aday.Count)]; p.yon = Mathf.PI;
            Olay(new SimOlay { tur = OlayTuru.Durum, metin = "kosucu", yolcu = p.id });
        }

        public int PerondakiSayi() { int n = 0; foreach (var p in yolcular) if (!p.olu && p.durum != YolcuDurum.Icerde && p.durum != YolcuDurum.Giris && p.durum != YolcuDurum.Iniyor && p.durum != YolcuDurum.Cikis) n++; return n; }

        void GenelAdim(float dt)
        {
            var st = tren.durum; float kalabalik = (float)PerondakiSayi() / PeronKapasite;
            if (kalabalik >= 1f)
            {
                G.memnuniyet -= A.kalabalikMemnuniyet * dt; G.guvenlik -= A.kalabalikGuvenlik * dt; G.kalabalikT += dt;
                if (G.kalabalikT > A.kalabalikBasarisizlik) { SeviyeBitir(true, "Peron aşırı doldu."); return; }
            }
            else G.kalabalikT = Mathf.Max(0, G.kalabalikT - dt);
            int tasan = 0; foreach (var d in kapilar) tasan += d.Tasan;
            if (st == TrenDurum.Bindirme || st == TrenDurum.Kapaniyor) G.guvenlik -= Mathf.Min(A.tasmaGuvenlikAzami, tasan * A.tasmaGuvenlikHiz) * dt;
            if (tasan <= 2) G.guvenlik = Mathf.Min(100, G.guvenlik + A.sakinGuvenlik * dt);
            if (kalabalik < 0.6f && !(st == TrenDurum.Kapaniyor && tren.kalkisSayaci < 0)) G.memnuniyet = Mathf.Min(100, G.memnuniyet + A.sakinMemnuniyet * dt);
            if (G.memnuniyet <= 0) { G.memnuniyet = 0; SeviyeBitir(true, "Yolcu memnuniyeti sıfırlandı."); }
            else if (G.guvenlik <= 0) { G.guvenlik = 0; SeviyeBitir(true, "Güvenlik sıfırlandı."); }
        }
    }
}

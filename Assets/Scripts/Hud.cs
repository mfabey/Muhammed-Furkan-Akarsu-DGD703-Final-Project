using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Geçici düz yazı arayüzü (IMGUI). Tasarım sonraki turda; burada yalnızca bilgi ve geri bildirim var.</summary>
    public class Hud
    {
        class Pop { public string metin; public Vector3 konum; public float t, sure; public Color renk; public int boyut; }
        class Bal { public int yolcu; public string metin; public float t; }
        readonly List<Pop> poplar = new List<Pop>(); readonly List<Bal> balonlar = new List<Bal>();
        string pJp = "", pTr = "", pSinif = ""; float pT = 9f; int kombo; float komboT = 9f, vurusT = 9f; bool vurusDolu;
        public bool gizle, duraklat; public int popSayisi, pankartSayisi, komboAzami; public string sonJp = "";
        GUIStyle stil; float s = 1f; readonly DengeAyarlari A;
        static readonly Color Sari = new Color(1f, 0.88f, 0.29f), Kirmizi = new Color(1f, 0.38f, 0.3f), Yesil = new Color(0.49f, 1f, 0.54f), Altin = new Color(1f, 0.82f, 0.25f), Koyu = new Color(0.04f, 0.05f, 0.08f, 0.62f);

        public Hud(DengeAyarlari a) { A = a; }

        public void Olay(SimOlay o)
        {
            switch (o.tur)
            {
                case OlayTuru.Popup:
                    var p = new Pop { metin = o.metin, konum = o.konum, sure = 1.15f, renk = Color.white, boyut = 26 };
                    if (o.sinif == "jp") { p.renk = Sari; p.boyut = 40; sonJp = o.metin; } else if (o.sinif == "kotu") p.renk = Kirmizi; else if (o.sinif == "para") { p.renk = Yesil; p.boyut = 28; } else if (o.sinif == "kusursuz") { p.renk = Altin; p.boyut = 46; p.sure = 1.5f; }
                    poplar.Add(p); popSayisi++; if (poplar.Count > 24) poplar.RemoveAt(0); break;
                case OlayTuru.Pankart: pJp = o.metin; pTr = o.metin2 ?? ""; pSinif = o.sinif ?? ""; pT = 0f; pankartSayisi++; break;
                case OlayTuru.Balon: balonlar.Add(new Bal { yolcu = o.yolcu, metin = o.metin }); if (balonlar.Count > 10) balonlar.RemoveAt(0); break;
                case OlayTuru.IceriGirdi: if (o.sayi >= 2) { kombo = o.sayi; komboT = 0f; komboAzami = Mathf.Max(komboAzami, kombo); } break;
                case OlayTuru.Tekme: if (o.sayi >= 2) { kombo = o.sayi; komboT = 0f; komboAzami = Mathf.Max(komboAzami, kombo); } vurusT = 0f; vurusDolu = true; break;
                case OlayTuru.Itis: vurusT = 0f; vurusDolu = true; break;
                case OlayTuru.BosItis: vurusT = 0f; vurusDolu = false; break;
            }
        }

        /// <summary>Gerçek zamanla ilerler; vuruş donmasında yazılar akmaya devam eder.</summary>
        public void Guncelle(float dt)
        {
            for (int i = poplar.Count - 1; i >= 0; i--) { poplar[i].t += dt; if (poplar[i].t > poplar[i].sure) poplar.RemoveAt(i); }
            for (int i = balonlar.Count - 1; i >= 0; i--) { balonlar[i].t += dt; if (balonlar[i].t > 1.9f) balonlar.RemoveAt(i); }
            pT += dt; komboT += dt; vurusT += dt;
        }

        Rect D(float x, float y, float w, float h) => new Rect(x * s, y * s, w * s, h * s);
        void Kutu(float x, float y, float w, float h, Color c) { var e = GUI.color; GUI.color = c; GUI.DrawTexture(D(x, y, w, h), Texture2D.whiteTexture); GUI.color = e; }
        void Yaz(float x, float y, float w, float h, string m, int boyut, Color c, TextAnchor capa = TextAnchor.UpperLeft, bool kalin = false)
        {
            stil.fontSize = Mathf.Max(8, Mathf.RoundToInt(boyut * s)); stil.alignment = capa; stil.fontStyle = kalin ? FontStyle.Bold : FontStyle.Normal;
            float g = Mathf.Max(1f, boyut * s * 0.055f); var r = D(x, y, w, h);
            stil.normal.textColor = new Color(0, 0, 0, c.a * 0.85f);
            GUI.Label(new Rect(r.x + g, r.y + g, r.width, r.height), m, stil); GUI.Label(new Rect(r.x - g, r.y + g, r.width, r.height), m, stil);
            stil.normal.textColor = c; GUI.Label(r, m, stil);
        }
        void Cubuk(float x, float y, float w, float h, float oran, Color c) { Kutu(x - 1, y - 1, w + 2, h + 2, new Color(0, 0, 0, 0.6f)); Kutu(x, y, w * Mathf.Clamp01(oran), h, c); }
        bool Ekran(Camera kam, Vector3 d, out float x, out float y) { var e = kam.WorldToScreenPoint(d); x = e.x / s; y = (Screen.height - e.y) / s; return e.z > 0.1f; }

        public static string HedefMetni(Hedef h)
        {
            switch (h.tur)
            {
                case HedefTuru.Binen: return h.deger.ToString("0") + " yolcu bindir";
                case HedefTuru.Itilen: return h.deger.ToString("0") + " yolcu iterek sıkıştır";
                case HedefTuru.AzamiGecikme: return "Gecikme en fazla " + h.deger.ToString("0") + " sn";
                case HedefTuru.DurdurulanKosucu: return h.deger.ToString("0") + " koşucu durdur";
                default: return h.deger.ToString("0") + " kusursuz itiş (kombo)";
            }
        }

        public void Ciz(Simulasyon sim, Camera kam, YolcuGorunumleri gor, int yerel)
        {
            if (Event.current.type != EventType.Repaint || gizle) return;
            if (stil == null) stil = new GUIStyle { font = Yazilar.font, wordWrap = false, richText = false, clipping = TextClipping.Overflow };
            s = Screen.height / 720f; float W = Screen.width / s; var G = sim.G; var T = sim.tren;
            if (G.mod == OyunModu.Menu) { Menu(W); return; }
            var o = sim.oyuncular[Mathf.Clamp(yerel, 0, sim.oyuncular.Count - 1)];

            // dünya yazıları
            foreach (var p in poplar)
            {
                if (!Ekran(kam, p.konum + Vector3.up * (p.t * 0.9f), out float x, out float y)) continue;
                float k = p.t / p.sure, a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f, b = 1f + 0.45f * Mathf.Exp(-p.t * 14f);
                var c = p.renk; c.a = a; Yaz(x - 300, y - 40, 600, 80, p.metin, Mathf.RoundToInt(p.boyut * b), c, TextAnchor.MiddleCenter, true);
            }
            foreach (var b in balonlar)
            {
                var g = gor.Bul(b.yolcu); if (g == null) continue;
                if (!Ekran(kam, g.KafaDunya + Vector3.up * 0.28f, out float x, out float y)) continue;
                float a = b.t < 1.5f ? 1f : 1f - (b.t - 1.5f) / 0.4f; float gen = 16f + b.metin.Length * 11f;
                Kutu(x - gen / 2, y - 15, gen, 28, new Color(1, 1, 1, 0.92f * a)); Kutu(x - 4, y + 13, 8, 5, new Color(1, 1, 1, 0.92f * a));
                stil.fontSize = Mathf.RoundToInt(17 * s); stil.alignment = TextAnchor.MiddleCenter; stil.fontStyle = FontStyle.Bold; stil.normal.textColor = new Color(0.1f, 0.1f, 0.12f, a);
                GUI.Label(D(x - gen / 2, y - 15, gen, 28), b.metin, stil);
            }
            foreach (var p in sim.yolcular)
            {
                if (p.olu || !p.kosucu || p.durum != YolcuDurum.Kosucu) continue; var g = gor.Bul(p.id); if (g == null) continue;
                if (!Ekran(kam, g.KafaDunya + Vector3.up * 0.45f, out float x, out float y)) { Yaz(W / 2 - 300, 560, 600, 30, "Koşan yolcu var! Arkana bak", 20, Kirmizi, TextAnchor.MiddleCenter, true); continue; }
                float nb = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f);
                Yaz(x - 200, y - 34, 400, 30, p.ozellik == Ozellik.Kulaklik ? "KOŞUCU (kulaklıklı): önüne geç, E" : "KOŞUCU: F düdük ya da önüne geç", 18, Color.Lerp(Kirmizi, Sari, nb), TextAnchor.MiddleCenter, true);
            }

            // sol üst: seviye, saat, para
            Kutu(14, 12, 300, 98, Koyu);
            int sn = Mathf.FloorToInt(G.saat), sa = (sn / 3600) % 24, dk = (sn / 60) % 60;
            Yaz(26, 16, 290, 26, sim.Sv.ad + " · " + sim.Vd.ad, 19, Color.white, TextAnchor.UpperLeft, true);
            Yaz(26, 42, 290, 34, sa.ToString("00") + ":" + dk.ToString("00"), 28, Sari, TextAnchor.UpperLeft, true);
            Yaz(120, 48, 190, 26, "Tren " + Mathf.Min(G.trenSayaci + 1, sim.Vd.trenSayisi) + "/" + sim.Vd.trenSayisi, 18, Color.white);
            Yaz(26, 78, 290, 26, "¥" + G.para.ToString("N0"), 21, Yesil, TextAnchor.UpperLeft, true);

            // sağ üst: memnuniyet, güvenlik, hedefler
            float sx = W - 314; int hs = sim.Sv.hedefler.Length; Kutu(sx, 12, 300, 76 + hs * 22, Koyu);
            Yaz(sx + 12, 16, 120, 22, "Memnuniyet", 16, Color.white); Cubuk(sx + 120, 21, 168, 12, G.memnuniyet / 100f, G.memnuniyet > 40 ? Yesil : Kirmizi);
            Yaz(sx + 12, 40, 120, 22, "Güvenlik", 16, Color.white); Cubuk(sx + 120, 45, 168, 12, G.guvenlik / 100f, G.guvenlik > 40 ? new Color(0.4f, 0.75f, 1f) : Kirmizi);
            for (int i = 0; i < hs; i++)
            {
                var h = sim.Sv.hedefler[i]; bool tamam = sim.HedefTamam(h); float il = sim.HedefIlerleme(h);
                string ek = h.tur == HedefTuru.AzamiGecikme ? " (en kötü " + il.ToString("0.0") + ")" : " (" + il.ToString("0") + ")";
                Yaz(sx + 12, 68 + i * 22, 290, 22, (tamam ? "✓ " : "· ") + HedefMetni(h) + ek, 15, tamam ? Yesil : Color.white);
            }

            // üst orta: tren durumu
            string durum; Color dr = Color.white;
            switch (T.durum)
            {
                case TrenDurum.Uzakta: durum = "Sonraki tren " + Mathf.CeilToInt(Mathf.Max(0, T.t)) + " sn sonra"; break;
                case TrenDurum.Geliyor: durum = "Tren geliyor! Sarı çizginin gerisinde dur"; dr = Sari; break;
                case TrenDurum.Indirme: durum = "Yolcular iniyor"; break;
                case TrenDurum.Bindirme: durum = "Kalkışa " + Mathf.Max(0, T.kalkisSayaci).ToString("0.0") + " sn"; dr = T.kalkisSayaci < 7 ? Sari : Color.white; break;
                case TrenDurum.Kapaniyor: durum = T.gecikme > 0.05f ? "Kapılar kapanamıyor! Gecikme +" + T.gecikme.ToString("0.0") + " sn" : "Kapılar kapanıyor"; dr = T.gecikme > 0.05f ? Kirmizi : Sari; break;
                case TrenDurum.Kalkiyor: durum = "Tren kalkıyor"; break;
                default: durum = ""; break;
            }
            if (durum.Length > 0) { Kutu(W / 2 - 230, 12, 460, 40, Koyu); Yaz(W / 2 - 230, 12, 460, 40, durum, 22, dr, TextAnchor.MiddleCenter, true); }
            if (G.kalabalikT > 0.5f) Yaz(W / 2 - 300, 56, 600, 26, "Peron çok kalabalık! " + G.kalabalikT.ToString("0") + " sn", 18, Kirmizi, TextAnchor.MiddleCenter, true);

            // pankart
            if (pT < 2.6f)
            {
                float a = pT < 2.1f ? 1f : 1f - (pT - 2.1f) / 0.5f, b = 1f + 0.35f * Mathf.Exp(-pT * 10f);
                Color c = pSinif == "iyi" ? Yesil : pSinif == "uyari" ? Kirmizi : pSinif == "kusursuz" ? Altin : Color.white; c.a = a;
                Yaz(W / 2 - 500, 120, 1000, 70, pJp, Mathf.RoundToInt(54 * b), c, TextAnchor.MiddleCenter, true);
                Yaz(W / 2 - 500, 188, 1000, 34, pTr, 23, new Color(1, 1, 1, a), TextAnchor.MiddleCenter, true);
            }

            // nişan, vuruş işareti ve bağlam ipucu
            float cx = W / 2, cy = 360; Kutu(cx - 2, cy - 2, 4, 4, new Color(1, 1, 1, 0.85f));
            if (vurusT < 0.16f)
            {
                float u = 8 + vurusT * 90f; var c = vurusDolu ? new Color(1f, 0.9f, 0.3f, 1f - vurusT / 0.16f) : new Color(1, 1, 1, 0.5f * (1f - vurusT / 0.16f));
                Kutu(cx - u - 8, cy - 1.5f, 8, 3, c); Kutu(cx + u, cy - 1.5f, 8, 3, c); Kutu(cx - 1.5f, cy - u - 8, 3, 8, c); Kutu(cx - 1.5f, cy + u, 3, 8, c);
            }
            var d = sim.EnYakinKapi(o);
            if (d != null)
            {
                string ip = null; Color ic = Color.white;
                if (d.esya) { ip = "[E] Sıkışan eşyayı kurtar"; ic = Sari; }
                else if (d.sikisan != null) { ip = "[BOŞLUK] İT!"; ic = Sari; Cubuk(cx - 70, cy + 64, 140, 9, d.sikisan.itilme, Sari); }
                else if (d.kuyruk.Count > 0 && o.tekmeBekleme <= 0 && T.durum != TrenDurum.Indirme) ip = "[C] Tekmeyle sıkıştır";
                if (ip != null) Yaz(cx - 250, cy + 30, 500, 30, ip, 21, ic, TextAnchor.MiddleCenter, true);
                Yaz(cx - 250, cy + 78, 500, 24, "Kapı " + (d.i + 1) + " · içeride " + d.dolu + "/" + d.kapasite + (d.Tasan > 0 ? " (taştı +" + d.Tasan + ")" : ""), 16, d.Tasan > 0 ? Kirmizi : Color.white, TextAnchor.MiddleCenter);
            }
            if (komboT < 1.6f && kombo >= 2)
            {
                float b = 1f + 0.6f * Mathf.Exp(-komboT * 12f), a = komboT < 1.2f ? 1f : 1f - (komboT - 1.2f) / 0.4f; var c = Altin; c.a = a;
                Yaz(cx + 60, cy - 90, 400, 60, "x" + kombo + " KOMBO", Mathf.RoundToInt(36 * b), c, TextAnchor.MiddleLeft, true);
            }

            // alt: enerji ve bekleme süreleri
            Kutu(W / 2 - 250, 646, 500, 62, Koyu);
            Yaz(W / 2 - 238, 650, 80, 22, "Enerji", 16, Color.white); Cubuk(W / 2 - 170, 655, 300, 12, o.dayaniklilik / A.dayaniklilik, o.dayaniklilik >= A.dayaniklilik * A.tekmeDayaniklilikOran ? Sari : new Color(1f, 0.6f, 0.2f));
            Kutu(W / 2 - 170 + 300 * A.tekmeDayaniklilikOran, 653, 2, 16, new Color(1, 1, 1, 0.8f));
            Yaz(W / 2 - 238, 678, 240, 22, o.tekmeBekleme > 0 ? "Tekme " + o.tekmeBekleme.ToString("0") + " sn" : "Tekme hazır [C]", 16, o.tekmeBekleme > 0 ? new Color(1, 1, 1, 0.55f) : Yesil);
            Yaz(W / 2 - 20, 678, 240, 22, o.dudukBekleme > 0 ? "Düdük " + o.dudukBekleme.ToString("0") + " sn" : "Düdük hazır [F]", 16, o.dudukBekleme > 0 ? new Color(1, 1, 1, 0.55f) : Yesil);
            Yaz(14, 690, 700, 22, "WASD yürü · Shift koş · Boşluk/sol tık it · C tekme · F düdük · E etkileşim · Q erken kalkış · Esc duraklat", 13, new Color(1, 1, 1, 0.7f));

            if (duraklat) { Kutu(0, 0, W, 720, new Color(0, 0, 0, 0.55f)); Yaz(0, 300, W, 60, "DURAKLATILDI", 44, Color.white, TextAnchor.MiddleCenter, true); Yaz(0, 366, W, 30, "Devam etmek için tıkla ya da Esc  ·  M: ana menü", 20, Color.white, TextAnchor.MiddleCenter); }
            else if (G.mod == OyunModu.Ara) Ozet(sim, W, "VARDİYA BİTTİ", "ENTER: sonraki vardiya", false);
            else if (G.mod == OyunModu.Sonuc) Ozet(sim, W, G.basarisiz ? "SEVİYE BAŞARISIZ" : "SEVİYE TAMAM", G.basarisiz ? "ENTER: yeniden dene  ·  M: ana menü" : sim.G.seviye + 1 < A.seviyeler.Length ? "ENTER: sonraki seviye  ·  M: ana menü" : "ENTER: yeniden oyna  ·  M: ana menü", true);
        }

        void Menu(float W)
        {
            Kutu(0, 0, W, 720, new Color(0.02f, 0.03f, 0.05f, 0.72f));
            Yaz(0, 120, W, 80, "押し屋", 64, Sari, TextAnchor.MiddleCenter, true);
            Yaz(0, 206, W, 60, "METRO KAPISI İTTİRİCİLERİ", 46, Color.white, TextAnchor.MiddleCenter, true);
            Yaz(0, 270, W, 30, "Shinjuku · sabah yoğunluğu", 22, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter);
            string[] satir = { "Tren gelir, kapılar açılır. Kapıda sıkışan yolcuyu İT (Boşluk ya da sol tık).", "Kuyruk uzadıysa TEKME (C): hepsi birden içeri dolar. Enerjinin yarısı gerekir.", "Koşan yolcuyu DÜDÜKLE (F) ya da önüne geç. Sıkışan çantayı E ile kurtar.", "Tren geç kalmasın: kapılar kapanamazsa gecikme yazar. Q ile erken kalkış verebilirsin." };
            for (int i = 0; i < satir.Length; i++) Yaz(0, 340 + i * 32, W, 30, satir[i], 19, Color.white, TextAnchor.MiddleCenter);
            float nb = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
            Yaz(0, 520, W, 40, "Başlamak için ENTER ya da tıkla", 28, new Color(1f, 0.88f, 0.29f, nb), TextAnchor.MiddleCenter, true);
            Yaz(0, 580, W, 26, "Geçici arayüz · arayüz tasarımı sonraki turda", 14, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter);
        }

        void Ozet(Simulasyon sim, float W, string baslik, string devam, bool hedefler)
        {
            var G = sim.G; var ist = G.ist;
            Kutu(W / 2 - 330, 110, 660, 480, new Color(0.03f, 0.04f, 0.07f, 0.92f));
            Yaz(W / 2 - 330, 124, 660, 54, baslik, 40, G.basarisiz && hedefler ? Kirmizi : Sari, TextAnchor.MiddleCenter, true);
            if (hedefler && G.sonucMetni.Length > 0) Yaz(W / 2 - 330, 178, 660, 28, G.sonucMetni, 19, Color.white, TextAnchor.MiddleCenter);
            string[] ad = { "Binen yolcu", "İtilerek sıkıştırılan", "Kusursuz itiş", "En yüksek kombo", "Tekme", "Durdurulan koşucu", "Kurtarılan eşya", "En kötü gecikme", "Kazanç" };
            string[] deg = { ist.binen.ToString(), ist.itilen.ToString(), ist.kusursuzItis.ToString(), "x" + ist.azamiKombo, ist.tekme.ToString(), ist.durdurulanKosucu.ToString(), ist.kurtarilanEsya.ToString(), ist.azamiGecikme.ToString("0.0") + " sn", "¥" + G.para.ToString("N0") };
            for (int i = 0; i < ad.Length; i++) { Yaz(W / 2 - 250, 220 + i * 26, 300, 24, ad[i], 18, Color.white); Yaz(W / 2 + 50, 220 + i * 26, 200, 24, deg[i], 18, Yesil, TextAnchor.UpperRight, true); }
            if (hedefler) for (int i = 0; i < sim.Sv.hedefler.Length; i++) { bool t = i < G.hedefTamam.Length && G.hedefTamam[i]; Yaz(W / 2 - 250, 462 + i * 24, 500, 24, (t ? "✓ " : "✗ ") + HedefMetni(sim.Sv.hedefler[i]), 17, t ? Yesil : Kirmizi); }
            Yaz(W / 2 - 330, 546, 660, 34, devam, 24, Sari, TextAnchor.MiddleCenter, true);
        }
    }
}

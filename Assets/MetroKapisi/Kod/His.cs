using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>
    /// Vuruş hissi: kısa zaman durması (hit-stop), kamera sarsıntısı, yumruk tepmesi, ağır çekim.
    /// Durma süresi gerçek saatle ölçülür ve kayda geçer.
    /// </summary>
    public class His
    {
        public const float ItisDonma = 0.062f, TekmeDonma = 0.12f;
        public float sarsinti, fovEk, egimYumruk, egimHiz, yanYumruk, yanHiz, ileri, ileriHiz;
        public bool Donuk => donuk;
        public readonly List<float> itisDonmaOlcum = new List<float>(), tekmeDonmaOlcum = new List<float>();
        public int sonTepkiKare = -1; public float sonTepkiZaman;
        readonly DengeAyarlari A; bool donuk, olcum, olcumTekme; float donmaBitis, yavasBitis, birikim; float fovHiz;

        public His(DengeAyarlari a) { A = a; }

        public void Itis(bool dolu)
        {
            sarsinti = Mathf.Max(sarsinti, dolu ? A.itisSarsinti : A.itisSarsinti * 0.3f);
            egimHiz -= dolu ? 34f : 12f; ileriHiz += dolu ? 1.5f : 0.6f;
            if (dolu) Dondur(ItisDonma, false);
            Tepki();
        }
        public void Tekme(int sayi)
        {
            sarsinti = Mathf.Max(sarsinti, A.tekmeSarsinti); egimHiz += 70f; yanHiz += 45f; ileriHiz -= 2.2f; fovHiz += 60f;
            Dondur(TekmeDonma, true); yavasBitis = Mathf.Max(yavasBitis, Time.realtimeSinceStartup + TekmeDonma + 0.32f);
            Tepki();
        }
        public void AgirCekim(float sure) { yavasBitis = Mathf.Max(yavasBitis, Time.realtimeSinceStartup + sure); }
        public void Sars(float guc) { sarsinti = Mathf.Max(sarsinti, guc); }
        void Tepki() { sonTepkiKare = Time.frameCount; sonTepkiZaman = Time.realtimeSinceStartup; }

        void Dondur(float sure, bool tekme)
        {
            float bitis = Time.realtimeSinceStartup + sure;
            if (!donuk) { donuk = true; olcum = true; olcumTekme = tekme; birikim = 0f; donmaBitis = bitis; }
            else { donmaBitis = Mathf.Max(donmaBitis, bitis); olcumTekme |= tekme; }
            Time.timeScale = 0f;
        }

        /// <summary>Her karenin başında çağrılır. duraklatildi doğruysa zaman ölçeğine dokunmaz.</summary>
        public void KareBasi(bool duraklatildi)
        {
            // ölçüm: simülasyonun durduğu gerçek süre (deltaTime'ın sıfır geldiği karelerin toplamı)
            if (olcum)
            {
                if (Time.deltaTime <= 0f) birikim += Time.unscaledDeltaTime;
                else if (birikim > 0f) { (olcumTekme ? tekmeDonmaOlcum : itisDonmaOlcum).Add(birikim * 1000f); olcum = false; birikim = 0f; }
            }
            float simdi = Time.realtimeSinceStartup;
            if (donuk && simdi >= donmaBitis) donuk = false;
            if (!duraklatildi) Time.timeScale = donuk ? 0f : simdi < yavasBitis ? A.agirCekimOlcek : 1f;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (donuk) return; // vuruş anında kamera da bir an kilitlenir; sarsıntı çözülünce boşalır
            sarsinti *= Mathf.Exp(-7.5f * dt); if (sarsinti < 0.002f) sarsinti = 0f;
            Yay(ref egimYumruk, ref egimHiz, 190f, 17f, dt); Yay(ref yanYumruk, ref yanHiz, 150f, 13f, dt); Yay(ref ileri, ref ileriHiz, 260f, 22f, dt); Yay(ref fovEk, ref fovHiz, 120f, 13f, dt);
        }
        static void Yay(ref float x, ref float v, float k, float c, float dt) { v += (-k * x - c * v) * dt; x += v * dt; }

        public void SifirlaZaman() { donuk = false; yavasBitis = 0f; Time.timeScale = 1f; }

        /// <summary>Kameraya eklenecek sarsıntı (konum ve açı).</summary>
        public void Uygula(Transform kamera, float gercekZaman)
        {
            float s = sarsinti, t = gercekZaman * 31f;
            Vector3 n = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, Mathf.PerlinNoise(t, t * 0.6f) - 0.5f) * 2f;
            kamera.localPosition += kamera.localRotation * new Vector3(n.x * s * 0.11f, n.y * s * 0.09f, ileri * 0.05f);
            kamera.localRotation *= Quaternion.Euler(egimYumruk * 0.1f + n.y * s * 5.5f, n.x * s * 5.5f, yanYumruk * 0.1f + n.z * s * 7f);
        }
    }

    /// <summary>Birinci şahıs eldivenli kollar ve tekme bacağı. Kameranın çocuğudur; girdi geldiği karede uzanır.</summary>
    public class Kollar
    {
        readonly Transform kok, sol, sag, bacak; float itT = 9f, tekmeT = 9f, itGuc = 1f, yuruyus; bool solOnce;
        const float ItSure = 0.26f, TekmeSure = 0.5f;

        public Kollar(Transform kamera)
        {
            kok = new GameObject("Kollar").transform; kok.SetParent(kamera, false);
            sol = KolKur(-1); sag = KolKur(1); bacak = BacakKur();
            Guncelle(0f, false, 0f);
        }

        Transform KolKur(int yan)
        {
            var y = new Yapici(); var kumas = Malzeme.Al(KarakterKatalogu.H(0x1d2740), 0.15f); var eldiven = Malzeme.Al(KarakterKatalogu.H(0xf7f7f2), 0.2f); var dugme = Malzeme.Al(KarakterKatalogu.H(0xd6b65a), 0.6f, 0.4f);
            y.Kutu(kumas, new Vector3(0, 0, -0.26f), new Vector3(0.105f, 0.105f, 0.5f)); y.Kutu(kumas, new Vector3(0, 0, -0.03f), new Vector3(0.118f, 0.118f, 0.05f));
            y.Kutu(dugme, new Vector3(yan * 0.06f, 0.02f, -0.05f), new Vector3(0.008f, 0.02f, 0.02f));
            // avuç ileri bakar: el, bilekten yukarı kıvrık
            y.Kutu(eldiven, new Vector3(0, 0.015f, 0.03f), new Vector3(0.1f, 0.1f, 0.07f));
            y.Kutu(eldiven, new Vector3(0, 0.075f, 0.075f), new Vector3(0.115f, 0.14f, 0.04f), Quaternion.Euler(-12, 0, 0));
            for (int i = 0; i < 4; i++) y.Kutu(eldiven, new Vector3(-0.042f + i * 0.028f, 0.17f, 0.085f), new Vector3(0.024f, 0.085f, 0.03f), Quaternion.Euler(-18, 0, 0));
            y.Kutu(eldiven, new Vector3(-yan * 0.07f, 0.07f, 0.06f), new Vector3(0.03f, 0.07f, 0.03f), Quaternion.Euler(-10, 0, yan * 35));
            var go = y.Bitir(yan < 0 ? "SolKol" : "SagKol", kok, false); go.GetComponent<MeshRenderer>().receiveShadows = false; return go.transform;
        }

        Transform BacakKur()
        {
            var y = new Yapici(); var kumas = Malzeme.Al(KarakterKatalogu.H(0x1d2740), 0.15f); var ayakkabi = Malzeme.Al(KarakterKatalogu.H(0x121214), 0.55f); var taban = Malzeme.Al(KarakterKatalogu.H(0x3a3a3e), 0.1f);
            y.Kutu(kumas, new Vector3(0, 0, -0.38f), new Vector3(0.15f, 0.15f, 0.72f));
            y.Kutu(ayakkabi, new Vector3(0, 0.06f, 0.03f), new Vector3(0.125f, 0.3f, 0.11f)); y.Kutu(taban, new Vector3(0, 0.06f, 0.09f), new Vector3(0.13f, 0.31f, 0.02f));
            var go = y.Bitir("TekmeBacagi", kok, false); go.GetComponent<MeshRenderer>().receiveShadows = false; return go.transform;
        }

        public void It(bool dolu) { itT = 0f; itGuc = dolu ? 1f : 0.62f; solOnce = !solOnce; }
        public void Tekmele() { tekmeT = 0f; }
        public void Goster(bool g) { kok.gameObject.SetActive(g); }
        public float sonUzanma;   // 0..1, son karede kolların uzanma oranı (ölçüm için)

        static float Egri(float t, float sure, float uzanma)
        {
            if (t >= sure) return 0f;
            if (t < uzanma) return Mathf.Lerp(0.7f, 1f, t / uzanma);     // ilk karede zaten %70 uzanmış
            float k = (t - uzanma) / (sure - uzanma); return k < 0.3f ? 1f : 1f - Mathf.SmoothStep(0, 1, (k - 0.3f) / 0.7f);
        }

        /// <summary>dt gerçek zamandır; donuk iken kollar vuruş pozunda kilitli kalır.</summary>
        public void Guncelle(float dt, bool donuk, float yurumeHizi)
        {
            if (!donuk) { itT += dt; tekmeT += dt; }
            yuruyus += dt * (4f + yurumeHizi * 1.6f);
            float k = Egri(itT, ItSure, 0.045f) * itGuc; sonUzanma = k; float bob = Mathf.Sin(yuruyus) * 0.008f * Mathf.Min(1f, yurumeHizi * 0.3f);
            for (int i = 0; i < 2; i++)
            {
                int yan = i == 0 ? -1 : 1; var t = i == 0 ? sol : sag; float gec = (i == 0) == solOnce ? 1f : 0.86f, kk = k * gec;
                Vector3 dinlenme = new Vector3(yan * 0.3f, -0.47f + bob * yan, 0.34f), vurus = new Vector3(yan * 0.135f, -0.2f, 0.66f);
                t.localPosition = Vector3.LerpUnclamped(dinlenme, vurus, kk);
                t.localRotation = Quaternion.SlerpUnclamped(Quaternion.Euler(-28f, -yan * 16f, yan * 12f), Quaternion.Euler(-4f, -yan * 5f, yan * 4f), kk);
            }
            float tk = Egri(tekmeT, TekmeSure, 0.06f);
            bacak.gameObject.SetActive(tk > 0.001f);
            bacak.localPosition = Vector3.LerpUnclamped(new Vector3(0.1f, -1.15f, 0.25f), new Vector3(0.07f, -0.42f, 0.86f), tk);
            bacak.localRotation = Quaternion.SlerpUnclamped(Quaternion.Euler(55f, 0, 0), Quaternion.Euler(-6f, -3f, 0), tk);
        }
    }
}

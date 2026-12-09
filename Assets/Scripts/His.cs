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
}

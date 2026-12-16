using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Kısa ses efektleri. Dosyalar eşit yüksekliğe getirilmiş olarak gelir; burada yalnızca uzaklık ve sağ-sol dengesi eklenir.</summary>
    public class Sesler
    {
        readonly Dictionary<string, AudioClip> klipler = new Dictionary<string, AudioClip>();
        readonly AudioSource[] kaynak; readonly AudioSource ortam; int sira; public float genel = 0.85f;
        public int calinan;

        public Sesler(Transform ebeveyn)
        {
            var kut = Resources.Load<AudioLibrary>("AudioLibrary");
            if (kut != null) for (int i = 0; i < kut.ids.Length && i < kut.clips.Length; i++) if (kut.clips[i] != null) klipler[kut.ids[i]] = kut.clips[i];
            var go = new GameObject("Sesler"); go.transform.SetParent(ebeveyn, false);
            kaynak = new AudioSource[14];
            for (int i = 0; i < kaynak.Length; i++) { kaynak[i] = go.AddComponent<AudioSource>(); kaynak[i].playOnAwake = false; kaynak[i].spatialBlend = 0f; }
            ortam = go.AddComponent<AudioSource>(); ortam.loop = true; ortam.spatialBlend = 0f; ortam.volume = 0.22f;
            if (klipler.TryGetValue("ortam", out var o)) { ortam.clip = o; ortam.Play(); }
        }

        public bool Var(string ad) => klipler.ContainsKey(ad);
        public int KlipSayisi => klipler.Count;

        public void Cal(string ad, float siddet = 1f, float denge = 0f, float perdeSapma = 0.05f)
        {
            if (!klipler.TryGetValue(ad, out var klip)) return;
            var k = kaynak[sira]; sira = (sira + 1) % kaynak.Length;
            k.Stop(); k.clip = klip; k.volume = Mathf.Clamp01(siddet * genel); k.panStereo = Mathf.Clamp(denge, -0.85f, 0.85f);
            k.pitch = 1f + Random.Range(-perdeSapma, perdeSapma); k.Play(); calinan++;
        }

        /// <summary>Konumlu ses: dinleyiciye göre uzaklık azalması ve sağ-sol dengesi.</summary>
        public void CalKonum(string ad, float x, float z, OyuncuDurumu o, float siddet = 1f, float perdeSapma = 0.04f)
        {
            if (float.IsNaN(x)) { Cal(ad, siddet, 0f, perdeSapma); return; }
            float dx = x - o.x, dz = z - o.z, uzak = Mathf.Sqrt(dx * dx + dz * dz);
            float sag = dx * Mathf.Cos(o.yaw) - dz * Mathf.Sin(o.yaw);
            Cal(ad, siddet / (1f + uzak / 16f), Mathf.Clamp(sag / 9f, -0.8f, 0.8f), perdeSapma);
        }

        public void OrtamSiddeti(float s) { ortam.volume = s; }

        /// <summary>Ayarlardaki "Ortam sesi" anahtarı: istasyon uğultusu.</summary>
        public void OrtamAcik(bool acik) { ortam.mute = !acik; }
    }
}

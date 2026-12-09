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
}

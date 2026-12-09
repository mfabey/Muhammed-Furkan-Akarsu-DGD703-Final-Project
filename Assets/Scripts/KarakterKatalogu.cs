using System;
using UnityEngine;

namespace MetroKapisi
{
    public enum RenkRolu { Sabit, Ust, Ust2, Alt, Ten, Sac, Kas, Aksesuar }

    [Serializable] public class MalzemeYuvasi { public int renderer, yuva; public string ad; public RenkRolu rol; public Color renk; }

    /// <summary>İçe aktarılan bir karakter modeli ve kurulumda ölçülen değerleri.</summary>
    [Serializable]
    public class KarakterModeli
    {
        public string ad;
        public GameObject prefab;
        public float boy = 1.7f;             // metre, ölçek 1 iken
        public float yuruyusHizi = 1.5f;     // yürüme klibinin ayak kaydırmayan doğal hızı (m/sn)
        public float kosuHizi = 4f;
        public float yuruyusSapma, kosuSapma; // duruş fazında ayak hızının oransal sapması
        public float modelYaw;               // modelin +Z'ye bakması için gereken dönüş
        public Vector3 kafaMerkez;           // kök uzayında, boşta duruşta
        public float kafaYaricap = 0.12f;
        public MalzemeYuvasi[] yuvalar;
        public string klipBos, klipYuru, klipKos;
    }

    [Serializable]
    public class TipGorunumu
    {
        public string ad;
        public string[] modeller;
        public float boyCarpani = 1f;
        public float egiklik;                // derece; yaşlılar için öne eğik duruş
        public Color[] ust, alt, sac;
    }

    /// <summary>Karakter modelleri ve tip başına görünüm kuralları. Denge sayıları burada değil, DengeAyarlari'ndadır.</summary>
    public class KarakterKatalogu : ScriptableObject
    {
        public KarakterModeli[] modeller;
        public TipGorunumu[] tipler;
        public Color[] tenler;
        public Material temelMat, camMat, isiksizMat, yaziMat;

        public KarakterModeli Model(string ad) { foreach (var m in modeller) if (m.ad == ad) return m; return modeller[0]; }

        public static Color H(uint hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public void VarsayilanTipler()
        {
            tenler = new[] { H(0xf1c9a5), H(0xe8b98f), H(0xf5d3b3), H(0xd9a77c), H(0xc68e62) };
            Color[] koyuSac = { H(0x17130f), H(0x241a12), H(0x2f2219), H(0x1b1b1f) };
            tipler = new[] {
                new TipGorunumu { ad = "Salaryman", modeller = new[] { "IsAdami" }, boyCarpani = 1f,
                    ust = new[] { H(0x1f2a44), H(0x2b2f38), H(0x16181d), H(0x39414f), H(0x2a3350), H(0x4a4f57) }, alt = new[] { H(0x1f2a44) }, sac = koyuSac },
                new TipGorunumu { ad = "Ofis çalışanı", modeller = new[] { "GundelikKadin", "ElbiseliKadin", "GundelikErkek" }, boyCarpani = 0.97f,
                    ust = new[] { H(0xf2efe6), H(0xcfdcec), H(0xe9cfd3), H(0xb9c7b0), H(0x8fa3bf), H(0xd8c7a3) }, alt = new[] { H(0x2b3140), H(0x3d3a36), H(0x54596b), H(0x6b5a4c), H(0x1e2230) }, sac = koyuSac },
                new TipGorunumu { ad = "Öğrenci", modeller = new[] { "Kapusonlu", "ElbiseliKadin", "GundelikErkek" }, boyCarpani = 0.88f,
                    ust = new[] { H(0x1c2340), H(0x20242c), H(0xf3f3ee), H(0x2f3e63), H(0x7a1f2b) }, alt = new[] { H(0x1c2340), H(0x2a2d36), H(0x4b4f5a) }, sac = koyuSac },
                new TipGorunumu { ad = "Yaşlı", modeller = new[] { "SapkaliAmca", "ElbiseliKadin" }, boyCarpani = 0.92f, egiklik = 22f,
                    ust = new[] { H(0x8a7a63), H(0x6f6a5c), H(0x7d5c6e), H(0x55644f), H(0x9a8f7f) }, alt = new[] { H(0x5a5852), H(0x4a4f57), H(0x6e6557) }, sac = new[] { H(0xc9c9c9), H(0xe4e2dc), H(0x9c9a96) } },
                new TipGorunumu { ad = "Turist", modeller = new[] { "Tatilci", "SirtCantali", "GezginKadin" }, boyCarpani = 1.04f,
                    ust = new[] { H(0xe4572e), H(0x17bebb), H(0xffc914), H(0x76b041), H(0xe84a8a), H(0x3f88c5) }, alt = new[] { H(0xd8c8a0), H(0x4f6d7a), H(0x8a5a44), H(0x2e4057) }, sac = new[] { H(0xd9b36c), H(0x8a5a2b), H(0x2a1d14), H(0xb5562c), H(0x5a3a22) } } };
        }
    }
}

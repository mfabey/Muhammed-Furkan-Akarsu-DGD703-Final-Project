using System;
using UnityEngine;

namespace MetroKapisi
{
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
}

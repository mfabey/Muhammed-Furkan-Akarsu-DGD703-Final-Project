using System;
using UnityEngine;

namespace MetroKapisi
{
    [Serializable]
    public class TipDengesi
    {
        public string ad;
        public Vector2 hiz;      // m/sn aralığı
        public float agirlik;    // itişe direnç
        public float karisim;    // istasyon karışımındaki pay
    }
}

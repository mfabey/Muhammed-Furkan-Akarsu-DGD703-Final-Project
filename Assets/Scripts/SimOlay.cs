using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Simülasyonun dışarıya bildirdiği olay. Görüntü, ses ve his katmanı bunları tüketir; ağda sunucu bunları yayınlar.</summary>
    public struct SimOlay
    {
        public OlayTuru tur;
        public Vector3 konum;
        public int kapi, yolcu, oyuncu, sayi, kare;
        public float deger;
        public string metin, metin2, sinif;
    }
}

using System;
using UnityEngine;

namespace MetroKapisi
{
    [Serializable]
    public class Seviye
    {
        public string ad, gun;
        public Vardiya[] vardiyalar;
        public float dogma;            // saniyede merdivenden inen yolcu
        public float bekleme;          // trenin kapıları açık kaldığı süre (dwell)
        public int tasma;              // kapı başına kapasite üstü sıkıştırılabilen yolcu
        public Vector2Int ilkDoluluk;  // tren geldiğinde kapı başına içerideki yolcu
        public Vector2Int inen;        // kapı başına inen yolcu
        public int onYolcu;            // vardiya başında perondaki yolcu
        public float kosucuOrani;      // saniyede koşucu (kalkışa az kala)
        public float esyaSansi;        // kapıya eşya sıkışma şansı
        public Hedef[] hedefler;
    }
}

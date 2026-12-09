using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    public class Yolcu
    {
        public int id, tip, tohum;
        public Ozellik ozellik;
        public YolcuDurum durum;
        public float x, z, yon;           // dünya konumu; içerideyken trene göre yerel
        public float hiz, v, anlikHiz, carpan = 1f;
        public float agirlik = 1f; public int boyut = 1;
        public Kapi kapi; public int slot;
        public float tx, tz, t, t2, t3;
        public float itilme, ezilme;       // itilme 1 olunca içeri girer
        public Vector2 egim, egimHiz;      // dünya eksenlerinde yaylı eğilme
        public float dalgaT, dalgaGuc;     // kuyruk dalgası gecikmesi
        public float gecikme;              // tekmede sırayla içeri akma
        public float icTekme, cam;         // içerideki sıkışma tepkisi, cama yaslanma
        public bool kosucu, yuruyor, olu, tutunuyor;
        public float oncekiX, oncekiZ;
        public int sira;                   // kuyruktaki sıra
    }
}

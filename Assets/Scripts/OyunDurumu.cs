using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    public class OyunDurumu
    {
        public OyunModu mod = OyunModu.Menu;
        public int seviye, vardiya, trenSayaci, para;
        public float memnuniyet = 100f, guvenlik = 100f, saat, zaman, kalabalikT, dogmaBirikim, kosucuBirikim;
        public Istatistik ist = new Istatistik();
        public bool basarisiz; public string sonucMetni = "";
        public bool[] hedefTamam = new bool[0];
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    public class Tren
    {
        public TrenDurum durum = TrenDurum.Bitti;
        public float t, x = 200f, kalkisSayaci, gecikme, sonTik;
        public bool melodi, sariCizgiCezasi;
        public int sikisma, sira;
    }
}

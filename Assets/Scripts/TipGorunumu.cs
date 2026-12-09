using System;
using UnityEngine;

namespace MetroKapisi
{
    [Serializable]
    public class TipGorunumu
    {
        public string ad;
        public string[] modeller;
        public float boyCarpani = 1f;
        public float egiklik;                // derece; yaşlılar için öne eğik duruş
        public Color[] ust, alt, sac;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Bir oyuncunun tek adımlık girdisi. Simülasyon yalnızca bunu görür; klavye, betik ya da ağ fark etmez.</summary>
    public struct OyuncuKomutu
    {
        public int oyuncu;        // oyuncu sırası
        public Vector2 hareket;   // x: sağ, y: ileri (-1..1)
        public float yaw, pitch;  // radyan; bakış yönü komutla gelir
        public Tus basilan;       // bu adımda yeni basılanlar
        public Tus tutulan;       // basılı tutulanlar
        public int kare;          // girdinin okunduğu kare (gecikme ölçümü ve ileride ağ sırası için)
    }
}

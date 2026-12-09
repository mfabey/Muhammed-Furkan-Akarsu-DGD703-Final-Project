using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Komut üreten her şey: yerel klavye/fare, otomatik test betiği, ileride ağdan gelen oyuncu.</summary>
    public interface IKomutKaynagi { OyuncuKomutu Uret(OyuncuDurumu durum); }
}

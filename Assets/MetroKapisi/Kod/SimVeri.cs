using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    [Flags] public enum Tus { Yok = 0, It = 1, Tekme = 2, Duduk = 4, Etkilesim = 8, Kalkis = 16, Kosu = 32 }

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

    /// <summary>Komut üreten her şey: yerel klavye/fare, otomatik test betiği, ileride ağdan gelen oyuncu.</summary>
    public interface IKomutKaynagi { OyuncuKomutu Uret(OyuncuDurumu durum); }

    public enum YolcuDurum { Inis, Kuyruk, Dolanma, Engellendi, Binis, Sikisti, Giris, Icerde, Iniyor, Cikis, Kosucu }
    public enum TrenDurum { Uzakta, Geliyor, Indirme, Bindirme, Kapaniyor, Kalkiyor, Bitti }
    public enum Ozellik { Yok, Valiz, Kulaklik }
    public enum OyunModu { Menu, Oynaniyor, Ara, Sonuc }

    public enum OlayTuru { Itis, BosItis, IceriGirdi, Tekme, Duduk, Popup, Pankart, Balon, Ses, AgirCekim, Durum }

    /// <summary>Simülasyonun dışarıya bildirdiği olay. Görüntü, ses ve his katmanı bunları tüketir; ağda sunucu bunları yayınlar.</summary>
    public struct SimOlay
    {
        public OlayTuru tur;
        public Vector3 konum;
        public int kapi, yolcu, oyuncu, sayi, kare;
        public float deger;
        public string metin, metin2, sinif;
    }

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

    public class Kapi
    {
        public int i; public float x;
        public List<Yolcu> kuyruk = new List<Yolcu>();
        public List<Yolcu> icerdekiler = new List<Yolcu>();
        public int dolu, kapasite, azami, sonrakiSlot, inecek;
        public float acik, binisT, inisT, sikismaT, esyaT, salinim;
        public bool kapandi, tamDolu, esya, esyaBakildi;
        public Yolcu sikisan, binen;
        public int Tasan => Mathf.Max(0, dolu - kapasite);
    }

    public class Tren
    {
        public TrenDurum durum = TrenDurum.Bitti;
        public float t, x = 200f, kalkisSayaci, gecikme, sonTik;
        public bool melodi, sariCizgiCezasi;
        public int sikisma, sira;
    }

    public class OyuncuDurumu
    {
        public int no;
        public float x, z = 1.5f, yaw = Mathf.PI, pitch;
        public Vector2 hizVektor;
        public float dayaniklilik, dinlenmeT, itT, itK, tekmeBekleme, dudukBekleme;
        public int kombo; public float komboT;
        public int sonItisKare;
    }

    public class Istatistik
    {
        public int binen, itilen, kusursuzItis, tren, dakik, kusursuzKalkis, durdurulanKosucu, sikisma, kurtarilanEsya, azamiKombo, tekme;
        public float toplamGecikme, azamiGecikme;
    }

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

using System;
using UnityEngine;

namespace MetroKapisi
{
    public enum HedefTuru { Binen, Itilen, AzamiGecikme, DurdurulanKosucu, KusursuzItis }

    [Serializable] public class Hedef { public HedefTuru tur; public float deger; }
    [Serializable] public class Vardiya { public string ad; public int saat, dakika, trenSayisi; }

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

    [Serializable]
    public class TipDengesi
    {
        public string ad;
        public Vector2 hiz;      // m/sn aralığı
        public float agirlik;    // itişe direnç
        public float karisim;    // istasyon karışımındaki pay
    }

    /// <summary>Oyunun tüm denge sayıları tek yerde. Değerler HTML prototipindekiyle aynıdır.</summary>
    [CreateAssetMenu(menuName = "Metro Kapısı/Denge Ayarları", fileName = "Denge")]
    public class DengeAyarlari : ScriptableObject
    {
        [Header("Yerleşim (metre)")]
        public float rayZ = -3.7f;
        public float vagonGenislik = 2.9f, vagonBoy = 11f, vagonAralik = 0.6f, zeminY = 0.12f, vagonUst = 3.05f;
        public float kapiGenislik = 1.3f, kapiYukseklik = 2.2f, kapiYerelX = 2.75f;
        public int vagonSayisi = 4, vagonBasinaKapi = 2;
        public float[] merdivenX = { -15f, 0f, 15f };
        public float merdivenZ0 = 4.6f, merdivenZ1 = 8.1f, merdivenYukseklik = 3f;
        public Color hatRengi = new Color32(0x80, 0xc2, 0x41, 255);
        public float sariCizgiZ = -1.35f, oyuncuZMin = -1.72f, oyuncuZMax = 4.15f;

        [Header("Kapı")]
        public int kapiKapasite = 8;
        public int azamiKuyruk = 14;
        public float kapiAcmaHizi = 2.2f, kapiKapamaHizi = 1.4f, kanatKayma = 0.62f;
        public float inisAraligi = 0.42f;
        public Vector2 ilkInisGecikme = new Vector2(0.2f, 0.6f);
        public float binisTaban = 0.5f, binisDolulukEk = 0.7f;
        public float binisHizCarpani = 1.15f, giristeHiz = 4.5f;
        public float sikismaAciklik = 0.48f, sikismaTitreme = 0.06f, sikismaFrekans = 14f, sikisanVazgecme = 4.5f;
        public float esyaAciklik = 0.12f, esyaTitreme = 0.02f, esyaFrekans = 16f, esyaOtoKurtarma = 9f;
        public float ezilmeX = 0.07f, ezilmeZ = 0.04f;
        public float icTekmeSonum = 2.5f, icTekmeMesafe = 0.12f;
        public Vector2[] icYerler = {
            new Vector2(-0.62f,-3.95f), new Vector2(0.02f,-4.0f), new Vector2(0.64f,-3.93f), new Vector2(-0.6f,-3.45f),
            new Vector2(0.03f,-3.48f), new Vector2(0.62f,-3.42f), new Vector2(-0.36f,-2.98f), new Vector2(0.38f,-2.95f),
            new Vector2(-0.05f,-2.7f), new Vector2(0.45f,-2.6f), new Vector2(-0.48f,-2.58f), new Vector2(0.12f,-2.48f),
            new Vector2(-0.25f,-2.44f), new Vector2(0.5f,-2.42f), new Vector2(-0.55f,-2.4f), new Vector2(0.25f,-2.38f) };

        [Header("Tren akışı (saniye)")]
        public float ilkTrenBekleme = 3.5f;
        public float trenArasi = 3f, gelisSuresi = 3.6f, gelisMesafe = 75f, gelisUs = 2.2f;
        public float inisAzami = 9f, kalkisSuresi = 5f, kalkisMesafe = 95f;
        public float melodiEsigi = 7f, tikEsigi = 10f, erkenKalkisEnAz = 5f;
        public float gecikmeMemnuniyetCeza = 0.7f, sariCizgiCeza = 4f;
        public float dakikGecikme = 1.5f, kusursuzGecikme = 0.8f, kusursuzGuvenlik = 50f;
        public int dakikOdul = 300, kusursuzOdul = 500;
        public float dakikMemnuniyet = 3f, tasmaGuvenlikCeza = 0.8f, kilitGuvenlik = 25f;
        public float saatHizi = 6f;

        [Header("İtiş")]
        public float itisSuresi = 0.26f;
        public float itisDayaniklilik = 6f, itisDinlenme = 0.5f, itisGucu = 0.4f, itisEnAzAgirlik = 0.6f;
        public float itisEzilme = 0.22f, itisYatisDurtusu = 4.5f, yatisYay = 28f, yatisSonum = 5.5f;
        public float itisSikismaAzalt = 0.7f, itisSarsinti = 0.16f, itisMenzil = 2.6f, itisAci = 0.45f;
        public float itisMemnuniyet = 0.5f, komboSuresi = 8f, komboCarpanArtis = 0.25f, komboAzamiCarpan = 3.5f;
        public int itisOdul = 40, binisOdul = 10, sonSaniyeOdul = 200;
        public float sonSaniyeEsik = 1.5f, sonSaniyeAgirCekim = 0.55f, kusursuzAgirCekim = 0.7f, agirCekimOlcek = 0.35f;

        [Header("Tekme")]
        public float tekmeBekleme = 16f;
        public float tekmeDayaniklilikOran = 0.5f, tekmeSonraDayaniklilikOran = 0.06f, tekmeDinlenme = 1.2f;
        public int tekmeEkYer = 4;
        public float tekmeSarsinti = 0.7f, tekmeSalinim = 1.6f, tekmeAciklik = 0.6f, tekmeIcTekme = 1.5f;
        public float tekmeItisSuresi = 0.34f, tekmeYatis = 6f, tekmeEzilme = 0.3f;
        public float tekmeGuvenlikBirim = 1.5f, tekmeGuvenlikAzami = 10f;
        public int tekmeOdulBirim = 25;

        [Header("Düdük ve koşucu")]
        public float dudukBekleme = 4f;
        public float dudukMenzil = 11f, kosucuDurdurmaMesafe = 1.05f, kosucuKulaklikOrani = 0.25f;
        public Vector2 kosucuHiz = new Vector2(5.6f, 6.4f);
        public int kosucuOdul = 80, esyaOdul = 100;
        public float kosucuSikismaCeza = 3f, vazgecmeCeza = 4f, esyaCeza = 6f;

        [Header("Oyuncu")]
        public float oyuncuHiz = 5.2f;
        public float kosuCarpani = 1.55f, kosuDayaniklilik = 16f, dayaniklilik = 100f;
        public float yenilenmeTaban = 12f, yenilenmeOran = 0.06f;
        public float goz = 1.62f, basSallanma = 0.045f, gorusAcisi = 74f, fareHassasiyet = 0.0022f;
        public Vector2 bakisSinir = new Vector2(-1.2f, 1.0f);
        public float yolcudanItilme = 0.48f;

        [Header("Genel göstergeler")]
        public int peronKapasiteTaban = 84;
        public int peronKapasiteKapiBasi = 12;
        public float kalabalikMemnuniyet = 2f, kalabalikGuvenlik = 1.5f, kalabalikBasarisizlik = 12f;
        public float tasmaGuvenlikHiz = 0.12f, tasmaGuvenlikAzami = 2.5f;
        public float sakinMemnuniyet = 0.35f, sakinGuvenlik = 0.6f;
        public float ikinciVardiyaDogma = 1.08f;

        [Header("Yolcu tipleri: sıra salaryman, ofis, öğrenci, yaşlı, turist")]
        public TipDengesi[] tipler = {
            new TipDengesi { ad = "Salaryman", hiz = new Vector2(2.3f, 2.8f), agirlik = 1f, karisim = 6 },
            new TipDengesi { ad = "Ofis çalışanı", hiz = new Vector2(2.2f, 2.7f), agirlik = 0.9f, karisim = 3 },
            new TipDengesi { ad = "Öğrenci", hiz = new Vector2(2.5f, 3.0f), agirlik = 0.9f, karisim = 1 },
            new TipDengesi { ad = "Yaşlı", hiz = new Vector2(1.3f, 1.7f), agirlik = 0.85f, karisim = 1 },
            new TipDengesi { ad = "Turist", hiz = new Vector2(1.8f, 2.3f), agirlik = 1.1f, karisim = 1 } };
        public float valizAgirlik = 1.8f;
        public int valizBoyut = 2;
        public float turistValizOrani = 0.5f;

        [Header("Yerel çarpışma (prototipte yok, his için eklendi)")]
        public float yolcuYaricap = 0.23f;
        public float carpismaSertlik = 0.6f, yuruyusIvme = 7f, kosucuIvme = 5f, itisDalgaGecikme = 0.045f;

        [Header("Seviyeler")]
        public Seviye[] seviyeler = {
            new Seviye { ad = "İlk Mesai", gun = "Pazartesi",
                vardiyalar = new[] { new Vardiya { ad = "Sabah Yoğunluğu", saat = 7, dakika = 30, trenSayisi = 2 }, new Vardiya { ad = "Akşam Yoğunluğu", saat = 17, dakika = 40, trenSayisi = 2 } },
                dogma = 0.85f, bekleme = 22f, tasma = 2, ilkDoluluk = new Vector2Int(4, 6), inen = new Vector2Int(1, 2), onYolcu = 12,
                hedefler = new[] { new Hedef { tur = HedefTuru.Binen, deger = 35 }, new Hedef { tur = HedefTuru.Itilen, deger = 5 }, new Hedef { tur = HedefTuru.AzamiGecikme, deger = 12 } } },
            new Seviye { ad = "Son Saniye Koşucuları", gun = "Salı",
                vardiyalar = new[] { new Vardiya { ad = "Sabah Yoğunluğu", saat = 7, dakika = 45, trenSayisi = 2 }, new Vardiya { ad = "Akşam Yoğunluğu", saat = 18, dakika = 0, trenSayisi = 2 } },
                dogma = 1.0f, bekleme = 20f, tasma = 3, ilkDoluluk = new Vector2Int(4, 6), inen = new Vector2Int(1, 3), onYolcu = 14,
                kosucuOrani = 0.25f, esyaSansi = 0.15f,
                hedefler = new[] { new Hedef { tur = HedefTuru.Binen, deger = 50 }, new Hedef { tur = HedefTuru.DurdurulanKosucu, deger = 3 }, new Hedef { tur = HedefTuru.KusursuzItis, deger = 3 } } } };

        public float YanZ => rayZ + vagonGenislik / 2f;
        public int KapiSayisi => vagonSayisi * vagonBasinaKapi;
        public float TrenBoyu => vagonSayisi * vagonBoy + (vagonSayisi - 1) * vagonAralik;
        public float YariBoy => TrenBoyu / 2f + 5.5f;
        public float VagonMerkezX(int v) => -TrenBoyu / 2f + vagonBoy / 2f + v * (vagonBoy + vagonAralik);
        public float KapiX(int i) => VagonMerkezX(i / vagonBasinaKapi) + (i % vagonBasinaKapi == 0 ? -kapiYerelX : kapiYerelX);
        public float MerdivenY(float z) => Mathf.Clamp01((z - merdivenZ0) / (merdivenZ1 - merdivenZ0)) * merdivenYukseklik;
    }
}

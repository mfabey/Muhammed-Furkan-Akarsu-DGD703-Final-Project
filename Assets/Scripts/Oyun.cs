using System.Collections.Generic;
using UnityEngine;
using MetroKapisi.UI;
using UnityEngine.InputSystem;

namespace MetroKapisi
{
    /// <summary>
    /// Sahnedeki tek bileşen. Sırası: girdi → komut → simülasyon → olaylar → görüntü, his, ses.
    /// Ağ eklendiğinde simülasyon yalnızca sunucuda adım atar; istemciler komut yollar, olayları ve durumu alır.
    /// </summary>
    public class Oyun : MonoBehaviour
    {
        public static Oyun I;
        public DengeAyarlari A; public KarakterKatalogu kat;
        public Simulasyon sim; public Cevre cevre; public YolcuGorunumleri gorunumler; public His his; public Kollar kollar; public Sesler ses;
        public GameHud hud;                     // sahnedeki HudCanvas; Kurulum bağlar
        public Camera kam; public YerelGirdi girdi; public IKomutKaynagi kaynak; public OtoTest test;
        public int yerel;                       // bu ekranın izlediği oyuncu; oyuncu sayısı sabit değil
        public bool duraklat, serbestKamera; public Vector3 serbestKonum; public Quaternion serbestRot = Quaternion.identity; public float serbestFov = 60f;
        // ölçüm
        public int itisOlay, doluItisOlay, tekmeOlay, tamponlanan; public readonly List<int> tepkiKare = new List<int>(); public readonly List<float> tepkiMs = new List<float>();
        public float sonEzAyniKare = -1f, enAzEzAyniKare = 99f, enAzKolAyniKare = 99f; int vurulanId = -1, vurusKare = -1;

        readonly List<OyuncuKomutu> komutlar = new List<OyuncuKomutu>();
        Tus bekleyen; int bekleyenKare; float basFaz; Light isik;

        void Awake()
        {
            I = this;
            A = Instantiate(Resources.Load<DengeAyarlari>("Denge"));          // kopya: çalışma anında değişen sayı dosyaya yazılmaz
            kat = Resources.Load<KarakterKatalogu>("KarakterKatalogu");
            Application.runInBackground = true; QualitySettings.vSyncCount = 1; Application.targetFrameRate = 120;
            GameSettings.Apply();   // ses, kalite, tam ekran: oyun sahnesi doğrudan açılsa da geçerli
            Malzeme.kat = kat; Malzeme.Temizle(); Yazilar.Hazirla(kat);

            sim = new Simulasyon(A, System.Environment.TickCount); sim.OyuncuEkle();
            cevre = new Cevre(transform, A); gorunumler = new YolcuGorunumleri(transform, kat, A);

            var kg = new GameObject("Kamera"); kg.transform.SetParent(transform, false); kg.tag = "MainCamera";
            kam = kg.AddComponent<Camera>(); kam.nearClipPlane = 0.05f; kam.farClipPlane = 160f; kam.fieldOfView = A.gorusAcisi;
            kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0.035f, 0.04f, 0.055f); kam.allowHDR = true;
            kg.AddComponent<AudioListener>();

            var ig = new GameObject("Isik"); ig.transform.SetParent(transform, false); ig.transform.rotation = Quaternion.Euler(62f, 160f, 0f);
            isik = ig.AddComponent<Light>(); isik.type = LightType.Directional; isik.color = new Color(1f, 0.97f, 0.92f); isik.intensity = 1.15f; isik.shadows = LightShadows.Soft; isik.shadowStrength = 0.55f;
            // dolgu ışığı: ana ışığa ters yönden, gölgesiz; yüzler karanlıkta kalmasın
            var dg = new GameObject("DolguIsik"); dg.transform.SetParent(transform, false); dg.transform.rotation = Quaternion.Euler(28f, -25f, 0f);
            var dolgu = dg.AddComponent<Light>(); dolgu.type = LightType.Directional; dolgu.color = new Color(0.86f, 0.90f, 1f); dolgu.intensity = 0.42f; dolgu.shadows = LightShadows.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.62f, 0.66f); RenderSettings.ambientEquatorColor = new Color(0.50f, 0.50f, 0.53f); RenderSettings.ambientGroundColor = new Color(0.34f, 0.32f, 0.31f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f); RenderSettings.fogStartDistance = 34f; RenderSettings.fogEndDistance = 120f;

            his = new His(A); kollar = new Kollar(kam.transform); ses = new Sesler(transform);
            girdi = new YerelGirdi(A); kaynak = girdi;
            string[] arg = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < arg.Length; i++) if (arg[i] == "-otomatikTest") { test = new OtoTest(this, i + 1 < arg.Length ? arg[i + 1] : "/tmp/metro-kapisi-test"); kaynak = test; }
            KameraYerlestir(0f);

            // arayüzdeki düğmeler: karar burada verilir, HUD yalnızca isteği iletir
            hud.PauseRequested += Duraklat; hud.ResumeRequested += DevamEt;
            hud.RetryRequested += () => { sim.SeviyeBaslat(sim.G.seviye); his.SifirlaZaman(); Kilit(true); };
            hud.NextRequested += () => { sim.Devam(); his.SifirlaZaman(); Kilit(true); };
            hud.MainMenuRequested += () => { Time.timeScale = 1f; Kilit(false); UnityEngine.SceneManagement.SceneManager.LoadScene(SceneFlow.MainMenu); };
        }

        void Duraklat() { if (duraklat || sim.G.mod != OyunModu.Oynaniyor) return; duraklat = true; Time.timeScale = 0f; Kilit(false); }
        void DevamEt() { if (!duraklat) return; duraklat = false; his.SifirlaZaman(); Kilit(true); }

        void OnDestroy() { Time.timeScale = 1f; }

        void Update()
        {
            his.KareBasi(duraklat);
            hud.Tick(Time.unscaledDeltaTime);
            var G = sim.G; var kb = Keyboard.current; var fare = Mouse.current;
            bool baslat = false, cik = false, tik = false;
            if (test != null) { baslat = test.KareBasi(); }
            else
            {
                tik = fare != null && fare.leftButton.wasPressedThisFrame;
                cik = kb != null && kb.escapeKey.wasPressedThisFrame;
            }
            bool yutuldu = false;
            // ana menüden gelindi: vardiya hemen başlar. Otomatik test başlangıcı kendi verir.
            if (G.mod == OyunModu.Menu) { if (baslat || test == null) { sim.SeviyeBaslat(0); Kilit(true); yutuldu = true; } }
            // ara ve sonuç: tabeladaki düğmeler karar verir, fare serbest kalır
            else if (G.mod == OyunModu.Ara || G.mod == OyunModu.Sonuc) { if (baslat) { sim.Devam(); his.SifirlaZaman(); Kilit(true); yutuldu = true; } else if (Cursor.lockState != CursorLockMode.None) Kilit(false); }
            else if (cik) { if (!hud.Back()) { hud.PunchPauseRow(); if (duraklat) DevamEt(); else Duraklat(); } yutuldu = true; }
            else if (!duraklat && tik && Cursor.lockState != CursorLockMode.Locked && test == null) { Kilit(true); yutuldu = true; }

            // komutlar: her oyuncu için bir tane. Şimdilik yalnızca yerel kaynak var.
            komutlar.Clear();
            girdi.etkin = !duraklat && G.mod == OyunModu.Oynaniyor;
            var komut = kaynak.Uret(sim.oyuncular[yerel]); komut.oyuncu = yerel;
            if (yutuldu || duraklat || G.mod != OyunModu.Oynaniyor) { komut.basilan = Tus.Yok; bekleyen = Tus.Yok; }
            else if (Time.deltaTime <= 0f) { if (komut.basilan != Tus.Yok) { if (bekleyen == Tus.Yok) bekleyenKare = komut.kare; bekleyen |= komut.basilan; komut.basilan = Tus.Yok; } }
            else if (bekleyen != Tus.Yok) { komut.basilan |= bekleyen; komut.kare = bekleyenKare; bekleyen = Tus.Yok; tamponlanan++; }
            komutlar.Add(komut);

            sim.Adim(Time.deltaTime, komutlar);
            OlaylariIsle();
        }

        void Kilit(bool kilitli)
        {
            if (test != null) return;   // test kullanıcının faresini ele geçirmez
            Cursor.lockState = kilitli ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !kilitli;
        }

        void OlaylariIsle()
        {
            var ol = sim.olaylar; var o = sim.oyuncular[yerel];
            for (int i = 0; i < ol.Count; i++)
            {
                var e = ol[i]; bool benim = e.oyuncu == yerel;
                switch (e.tur)
                {
                    case OlayTuru.Itis:
                        if (benim) { his.Itis(true); kollar.It(true); Tepki(e.kare); doluItisOlay++; itisOlay++; }
                        gorunumler.Vur(e.yolcu, 1f); vurulanId = e.yolcu; vurusKare = Time.frameCount;
                        ses.CalKonum("it", e.konum.x, e.konum.z, o, 1f, 0.07f); break;
                    case OlayTuru.BosItis:
                        if (benim) { his.Itis(false); kollar.It(false); Tepki(e.kare); itisOlay++; }
                        ses.CalKonum("it_bos", o.x, o.z, o, 0.8f, 0.08f); break;
                    case OlayTuru.IceriGirdi: ses.CalKonum(e.sayi >= 2 ? "kusursuz" : "giris", e.konum.x, e.konum.z, o, 0.9f, 0.03f); break;
                    case OlayTuru.Tekme:
                        if (benim) { his.Tekme(e.sayi); kollar.Tekmele(); Tepki(e.kare); tekmeOlay++; }
                        ses.CalKonum("tekme", e.konum.x, e.konum.z, o, 1f, 0.03f); break;
                    case OlayTuru.Duduk: ses.CalKonum("duduk", e.konum.x, e.konum.z, o, 0.9f, 0.01f); if (benim) his.Sars(0.07f); break;
                    case OlayTuru.Ses: ses.CalKonum(e.metin, e.konum.x, e.konum.z, o, e.deger <= 0f ? 1f : e.deger, 0.02f); break;
                    case OlayTuru.AgirCekim: his.AgirCekim(e.deger); break;
                }
                hud.OnEvent(e);
                if (test != null) test.Olay(e);
            }
            ol.Clear();
        }

        void Tepki(int girdiKare) { tepkiKare.Add(Time.frameCount - girdiKare); tepkiMs.Add((Time.realtimeSinceStartup - girdi.sonBasisZaman) * 1000f); }

        void KameraYerlestir(float dt)
        {
            var o = sim.oyuncular[yerel]; float hiz = o.hizVektor.magnitude;
            basFaz += hiz * dt * 2.1f;
            float sal = Mathf.Sin(basFaz * 2f) * A.basSallanma * Mathf.Clamp01(hiz / 3f);
            kam.transform.localPosition = new Vector3(o.x, A.goz + sal, o.z);
            kam.transform.localRotation = Quaternion.Euler(-o.pitch * Mathf.Rad2Deg, o.yaw * Mathf.Rad2Deg, 0f);
            kam.fieldOfView = A.gorusAcisi + his.fovEk;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; var o = sim.oyuncular[yerel];
            ses.OrtamAcik(GameSettings.Ambience);   // duraklatma menüsünden değişebilir
            gorunumler.Guncelle(sim, dt);
            cevre.Guncelle(sim, Time.unscaledTime);
            if (sim.tren.durum == TrenDurum.Geliyor || sim.tren.durum == TrenDurum.Kalkiyor) { float yak = Mathf.Clamp01(1f - Mathf.Abs(sim.tren.x) / 60f); his.Sars(0.035f * yak); }
            KameraYerlestir(dt);
            his.Uygula(kam.transform, Time.unscaledTime);
            kollar.Guncelle(Time.unscaledDeltaTime, his.Donuk, o.hizVektor.magnitude);
            if (vurusKare == Time.frameCount)
            {
                var g = gorunumler.Bul(vurulanId); if (g != null) { sonEzAyniKare = g.ez; enAzEzAyniKare = Mathf.Min(enAzEzAyniKare, g.ez); }
                enAzKolAyniKare = Mathf.Min(enAzKolAyniKare, kollar.sonUzanma);
            }
            bool sb = serbestKamera; kollar.Goster(!sb && sim.G.mod != OyunModu.Menu); hud.Hidden = sb;
            if (sb) { kam.transform.localPosition = serbestKonum; kam.transform.localRotation = serbestRot; kam.fieldOfView = serbestFov; }
            else if (sim.G.mod == OyunModu.Menu) { float t = Time.unscaledTime * 0.12f; kam.transform.localPosition = new Vector3(Mathf.Sin(t) * 6f, 2.3f, 3.2f); kam.transform.localRotation = Quaternion.Euler(8f, 180f + Mathf.Sin(t) * 14f, 0f); }
            gorunumler.KemikDuzelt(sim);
            hud.Refresh(sim, kam, gorunumler, yerel, duraklat);   // kamera yerine oturduktan sonra: dünya etiketleri doğru yere düşer
            if (test != null) test.KareSonu(dt);
        }
    }
}

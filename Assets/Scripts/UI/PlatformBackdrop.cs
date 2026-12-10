using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Live background of the Splash and MainMenu scenes: the real platform with a train at the doors,
    /// seen by a slowly drifting camera. It is built once in Splash, travels to MainMenu, and leaves when the game starts.
    /// </summary>
    public class PlatformBackdrop : MonoBehaviour
    {
        static PlatformBackdrop instance;

        [SerializeField] Camera viewCamera;
        [Tooltip("Camera start, in metres. X runs along the platform, Z is the distance from the platform edge.")]
        [SerializeField] Vector3 eye = new Vector3(-9f, 1.6f, 1f);
        [Tooltip("Where the camera looks 20 m ahead: x = metres towards the back wall (the train is on the minus side), y = metres up.")]
        [SerializeField] Vector2 look = new Vector2(-3f, -1.5f);
        [SerializeField] float drift = 1.5f;
        [SerializeField] float driftSeconds = 20f;
        [Tooltip("Simulated seconds after the doors open; the picture freezes there.")]
        [SerializeField] float boardingSeconds = 0.6f;

        Simulasyon sim;
        Cevre world;
        YolcuGorunumleri passengers;

        void Awake()
        {
            if (instance != null)
            {
                // The Splash scene already brought a backdrop along; this copy is not needed.
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            BuildWorld();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneFlow.Splash || scene.name == SceneFlow.MainMenu) return;
            gameObject.SetActive(false);   // at once: the Game scene has its own camera and listener
            Destroy(gameObject);
        }

        void BuildWorld()
        {
            var balance = Instantiate(Resources.Load<DengeAyarlari>("Denge"));
            var catalog = Resources.Load<KarakterKatalogu>("KarakterKatalogu");
            Malzeme.kat = catalog; Malzeme.Temizle(); Yazilar.Hazirla(catalog);

            sim = new Simulasyon(balance, 1707);
            var player = sim.OyuncuEkle();
            sim.SeviyeBaslat(0);
            player.x = 40f; player.z = 3.5f;   // out of the picture
            world = new Cevre(transform, balance);
            passengers = new YolcuGorunumleri(transform, catalog, balance);

            // Run the simulation forward until the train stands at the platform with open doors, then stop it.
            var commands = new List<OyuncuKomutu> { new OyuncuKomutu() };
            float afterDoors = 0f;
            for (int i = 0; i < 1200 && afterDoors < boardingSeconds; i++)
            {
                sim.Adim(0.05f, commands);
                player.x = 40f; player.z = 3.5f;
                if (sim.tren.durum == TrenDurum.Bindirme) afterDoors += 0.05f;
            }
            sim.olaylar.Clear();
            foreach (var p in sim.yolcular) p.anlikHiz = 0f;

            AddLight("KeyLight", Quaternion.Euler(62f, 160f, 0f), new Color(1f, 0.97f, 0.92f), 1.15f, true);
            AddLight("FillLight", Quaternion.Euler(28f, -25f, 0f), new Color(0.86f, 0.90f, 1f), 0.42f, false);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.62f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.50f, 0.53f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.32f, 0.31f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f);
            RenderSettings.fogStartDistance = 34f; RenderSettings.fogEndDistance = 120f;

            var view = viewCamera.transform;
            view.position = eye;
            view.rotation = Quaternion.LookRotation(new Vector3(eye.x + 20f, eye.y + look.y, eye.z + look.x) - eye, Vector3.up);
            // Juice: slow camera drift along the platform (the platform runs along X in this game).
            view.DOMoveX(eye.x + drift, driftSeconds).From(eye.x - drift).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        }

        void AddLight(string objectName, Quaternion rotation, Color color, float intensity, bool shadows)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.rotation = rotation;
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Directional; lamp.color = color; lamp.intensity = intensity;
            lamp.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            lamp.shadowStrength = 0.55f;
        }

        void LateUpdate()
        {
            if (sim == null) return;
            // The simulation is frozen; only its clock moves so that standing passengers keep swaying.
            sim.G.zaman += Time.unscaledDeltaTime;
            passengers.Guncelle(sim, Time.unscaledDeltaTime);
            world.Guncelle(sim, Time.unscaledTime);
            passengers.KemikDuzelt(sim);
        }
    }
}

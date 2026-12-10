using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Feedback that lives in the 3D world but is drawn on the HUD canvas: pop-ups over doors, speech balloons over heads
    /// and the mark over a running passenger. Every label is the same flat sign plate in the palette colours.
    /// </summary>
    public class WorldLabels : MonoBehaviour
    {
        class Popup { public Vector3 position; public float age, life, size; public WorldLabel label; }
        class Balloon { public int passenger; public float age; public WorldLabel label; }

        [SerializeField] WorldLabel labelPrefab;
        [SerializeField] RectTransform layer;
        [SerializeField] int maxPopups = 24;
        [SerializeField] int maxBalloons = 10;
        [Tooltip("Height of the 'runner behind you' plate above the bottom of the screen, in canvas units.")]
        [SerializeField] float behindY = 270f;

        const float BalloonLife = 1.9f;
        const string RunnerText = "Koşucu: F düdük ya da önüne geç";
        const string HeadphoneRunnerText = "Koşucu (kulaklıklı): önüne geç, E";
        const string BehindText = "Koşan yolcu var, arkana bak";

        readonly List<Popup> popups = new List<Popup>();
        readonly List<Balloon> balloons = new List<Balloon>();
        readonly List<WorldLabel> runnerLabels = new List<WorldLabel>();
        readonly Stack<WorldLabel> pool = new Stack<WorldLabel>();
        WorldLabel behindLabel;

        WorldLabel Take()
        {
            WorldLabel label = pool.Count > 0 ? pool.Pop() : Instantiate(labelPrefab, layer);
            label.SetVisible(true);
            return label;
        }

        void Return(WorldLabel label)
        {
            label.SetVisible(false);
            pool.Push(label);
        }

        /// <summary>kind is the class of the game event: jp, kotu, para, kusursuz or empty.</summary>
        public void AddPopup(string content, Vector3 position, string kind)
        {
            var popup = new Popup { position = position, life = 1.15f, size = 24f, label = Take() };
            Color plate = UiPalette.Black, ink = UiPalette.White;
            if (kind == "jp") popup.size = 34f;
            else if (kind == "kotu") plate = UiPalette.Red;
            else if (kind == "para") { plate = UiPalette.Green; ink = UiPalette.Black; popup.size = 26f; }
            else if (kind == "kusursuz") { plate = UiPalette.White; ink = UiPalette.Black; popup.size = 34f; popup.life = 1.5f; }
            popup.label.Set(content, plate, ink, popup.size);
            popup.label.Place(Vector2.zero, 0f, 1f);
            popups.Add(popup);
            if (popups.Count > maxPopups) { Return(popups[0].label); popups.RemoveAt(0); }
        }

        public void AddBalloon(int passenger, string content)
        {
            var balloon = new Balloon { passenger = passenger, label = Take() };
            balloon.label.Set(content, UiPalette.White, UiPalette.Black, 22f);
            balloon.label.Place(Vector2.zero, 0f, 1f);
            balloons.Add(balloon);
            if (balloons.Count > maxBalloons) { Return(balloons[0].label); balloons.RemoveAt(0); }
        }

        /// <summary>Runs on real time, so texts keep moving during a hit-stop.</summary>
        public void Tick(float deltaTime)
        {
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].age += deltaTime;
                if (popups[i].age > popups[i].life) { Return(popups[i].label); popups.RemoveAt(i); }
            }
            for (int i = balloons.Count - 1; i >= 0; i--)
            {
                balloons[i].age += deltaTime;
                if (balloons[i].age > BalloonLife) { Return(balloons[i].label); balloons.RemoveAt(i); }
            }
        }

        public void Clear()
        {
            foreach (Popup popup in popups) Return(popup.label);
            foreach (Balloon balloon in balloons) Return(balloon.label);
            popups.Clear();
            balloons.Clear();
            HideRunners(0);
            if (behindLabel != null) behindLabel.SetVisible(false);
        }

        void HideRunners(int from)
        {
            for (int i = from; i < runnerLabels.Count; i++) runnerLabels[i].SetVisible(false);
        }

        /// <summary>Places every label for this frame. Call after the camera has moved.</summary>
        public void Refresh(Simulasyon sim, Camera view, YolcuGorunumleri passengers, float canvasScale)
        {
            foreach (Popup popup in popups)
            {
                bool visible = ToCanvas(view, popup.position + Vector3.up * (popup.age * 0.9f), canvasScale, out Vector2 point);
                float k = popup.age / popup.life;
                float alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                float scale = 1f + 0.45f * Mathf.Exp(-popup.age * 14f);
                popup.label.Place(point, visible ? alpha : 0f, scale);
            }
            foreach (Balloon balloon in balloons)
            {
                YolcuGorunum body = passengers.Bul(balloon.passenger);
                Vector2 point = Vector2.zero;
                bool visible = body != null && ToCanvas(view, body.KafaDunya + Vector3.up * 0.28f, canvasScale, out point);
                float alpha = balloon.age < 1.5f ? 1f : 1f - (balloon.age - 1.5f) / 0.4f;
                balloon.label.Place(point, visible ? alpha : 0f, 1f);
            }

            int used = 0;
            bool behind = false;
            foreach (Yolcu p in sim.yolcular)
            {
                if (p.olu || !p.kosucu || p.durum != YolcuDurum.Kosucu) continue;
                YolcuGorunum body = passengers.Bul(p.id);
                if (body == null) continue;
                if (!ToCanvas(view, body.KafaDunya + Vector3.up * 0.45f, canvasScale, out Vector2 point)) { behind = true; continue; }
                if (used == runnerLabels.Count) runnerLabels.Add(Instantiate(labelPrefab, layer));
                WorldLabel label = runnerLabels[used++];
                label.SetVisible(true);
                label.Set(p.ozellik == Ozellik.Kulaklik ? HeadphoneRunnerText : RunnerText, UiPalette.Red, UiPalette.White, 22f);
                label.Place(point, 1f, 1f);
            }
            HideRunners(used);

            if (behind && behindLabel == null)
            {
                behindLabel = Instantiate(labelPrefab, layer);
                behindLabel.Set(BehindText, UiPalette.Red, UiPalette.White, 24f);
            }
            if (behindLabel != null)
            {
                behindLabel.SetVisible(behind);
                if (behind) behindLabel.Place(new Vector2(layer.rect.width * 0.5f, behindY), 1f, 1f);
            }
        }

        /// <summary>False when the point is behind the camera.</summary>
        static bool ToCanvas(Camera view, Vector3 world, float canvasScale, out Vector2 point)
        {
            Vector3 screen = view.WorldToScreenPoint(world);
            point = new Vector2(screen.x / canvasScale, screen.y / canvasScale);
            return screen.z > 0.1f;
        }
    }
}

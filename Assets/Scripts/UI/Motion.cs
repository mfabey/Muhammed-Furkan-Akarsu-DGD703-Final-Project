using DG.Tweening;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The shared LCD movements, defined once and called by name (design table "hareket").
    /// Every tween runs on unscaled time so that it also plays on the pause board.
    /// </summary>
    public static class Motion
    {
        public const float PowerOnTime = 0.24f, PowerOffTime = 0.12f;
        public const int Bands = 6;

        /// <summary>Selection change: the green block fills a button in 4 hard steps over 100 ms.</summary>
        public const float SwitchTime = 0.1f;
        public const int SwitchSteps = 4;
        /// <summary>Confirming a button: the label shows reversed colours once for 60 ms, then the doors may close.</summary>
        public const float FlashTime = 0.06f;
        /// <summary>Main menu entrance: logo written in 6 hard steps, line stops lit 60 ms apart, train braking in 450 ms.</summary>
        public const float LogoWriteTime = 0.3f, StopStepTime = 0.06f, TrainEnterTime = 0.45f;
        public const int LogoSteps = 6;
        /// <summary>Settings rows start this long after the box is called (the box itself waits 60 ms).</summary>
        public const float SettingsRowsAfter = 0.2f;
        /// <summary>Last seconds of the departure timer: each whole second the digits tick once (scale 1.08, 80 ms, OutQuint).</summary>
        public const float TickScale = 1.08f, TickTime = 0.08f;
        /// <summary>A goal square flashes white once for 120 ms when it lights.</summary>
        public const float GoalFlashTime = 0.12f;
        /// <summary>Banner line: runs in from the right, rests, runs out to the left in 400 ms (InQuad), then the strip closes.</summary>
        public const float BannerExitTime = 0.4f;

        /// <summary>
        /// Calmer motion: a black fade instead of the door leaves, boards at once, a standing line, a steady lamp and
        /// a still combo. "reducedMotion" in the style guide; there is no control for it in the settings.
        /// </summary>
        public static bool Reduced;

        /// <summary>0..1 in six hard steps: an LCD lights its rows band by band, without in-between shades.</summary>
        public static float Stepped(float t) { return Steps(t, Bands); }

        /// <summary>0..1 in the given number of hard steps; the first step shows at once.</summary>
        public static float Steps(float t, int count) { return Mathf.Clamp01(Mathf.Ceil(t * count - 0.0001f) / count); }

        /// <summary>Runs a callback with 0..1 over the given time; the curve is applied by the caller.</summary>
        public static Tween Progress(float seconds, System.Action<float> write)
        {
            float t = 0f;
            write(0f);
            return DOTween.To(() => t, v => { t = v; write(v); }, 1f, seconds).SetEase(Ease.Linear).SetUpdate(true);
        }
    }
}

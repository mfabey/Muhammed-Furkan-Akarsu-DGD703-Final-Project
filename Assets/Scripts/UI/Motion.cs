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

        /// <summary>
        /// Calmer motion: a black fade instead of the door leaves, boards at once, a standing line, a steady lamp and
        /// a still combo. "reducedMotion" in the style guide; there is no control for it in the settings.
        /// </summary>
        public static bool Reduced;

        /// <summary>0..1 in six hard steps: an LCD lights its rows band by band, without in-between shades.</summary>
        public static float Stepped(float t) { return Mathf.Clamp01(Mathf.Ceil(t * Bands - 0.0001f) / Bands); }

        /// <summary>Runs a callback with 0..1 over the given time; the curve is applied by the caller.</summary>
        public static Tween Progress(float seconds, System.Action<float> write)
        {
            float t = 0f;
            write(0f);
            return DOTween.To(() => t, v => { t = v; write(v); }, 1f, seconds).SetEase(Ease.Linear).SetUpdate(true);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>The aiming dot in the middle of the screen and the four marks that fly out when a push lands.</summary>
    public class Crosshair : MonoBehaviour
    {
        [Tooltip("Order: left, right, up, down.")]
        [SerializeField] Image[] marks;
        [SerializeField] float life = 0.16f;

        static readonly Vector2[] Directions = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };
        float age = 9f;
        bool solid;

        /// <summary>solid: the push hit a passenger; otherwise it hit the air.</summary>
        public void Hit(bool hitPassenger)
        {
            age = 0f;
            solid = hitPassenger;
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            bool visible = age < life;
            float distance = 12f + age * 90f;
            Color color = solid ? UiPalette.Green : UiPalette.White;
            color.a = visible ? (solid ? 1f : 0.5f) * (1f - age / life) : 0f;
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i].enabled = visible;
                marks[i].color = color;
                marks[i].rectTransform.anchoredPosition = Directions[i] * distance;
            }
        }
    }
}

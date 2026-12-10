using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The standing board at the bottom of the HUD: energy, what the nearest door asks for, kick and whistle.
    /// A skill that is not ready is dimmed and shows the seconds left; a ready one has a green band under it.
    /// </summary>
    public class AbilityStandView : MonoBehaviour
    {
        [Header("Energy")]
        [SerializeField] Image energyFill;
        [SerializeField] RectTransform energyThreshold;
        [SerializeField] TMP_Text energyValue;
        [SerializeField] float energyBarWidth = 410f;

        [Header("Door prompt")]
        [SerializeField] TMP_Text action;
        [SerializeField] Image actionKeyPlate;
        [SerializeField] TMP_Text actionKey;
        [SerializeField] TMP_Text doorLabel;
        [SerializeField] TMP_Text doorValue;
        [SerializeField] RectTransform pushProgress;
        [SerializeField] float pushWidth = 300f;

        [Header("Kick")]
        [SerializeField] TMP_Text kickLabel;
        [SerializeField] Image kickKeyPlate;
        [SerializeField] TMP_Text kickCooldown;
        [SerializeField] GameObject kickReadyBand;

        [Header("Whistle")]
        [SerializeField] TMP_Text whistleLabel;
        [SerializeField] Image whistleKeyPlate;
        [SerializeField] TMP_Text whistleCooldown;
        [SerializeField] GameObject whistleReadyBand;

        [SerializeField] float dimAlpha = 0.3f;

        float actionGap, keyPadding, doorGap;
        string shownAction, shownKey, shownDoor;

        void Awake()
        {
            // Spacing of the prompt row, measured on the layout as it was built ("İt" + "Boşluk").
            actionGap = actionKeyPlate.rectTransform.anchoredPosition.x - action.rectTransform.anchoredPosition.x - action.GetPreferredValues(action.text).x;
            keyPadding = actionKeyPlate.rectTransform.sizeDelta.x - actionKey.GetPreferredValues(actionKey.text).x;
            doorGap = doorValue.rectTransform.anchoredPosition.x - doorLabel.rectTransform.anchoredPosition.x - doorLabel.GetPreferredValues(doorLabel.text).x;
        }

        public void Refresh(Simulasyon sim, int localPlayer)
        {
            OyuncuDurumu player = sim.oyuncular[localPlayer];
            DengeAyarlari balance = sim.A;

            float energy = Mathf.Clamp01(player.dayaniklilik / balance.dayaniklilik);
            bool canPush = player.dayaniklilik >= balance.itisDayaniklilik;
            bool canKick = energy >= balance.tekmeDayaniklilikOran;
            energyFill.rectTransform.sizeDelta = new Vector2(energyBarWidth * energy, energyFill.rectTransform.sizeDelta.y);
            energyFill.color = canPush ? UiPalette.Green : UiPalette.Red;
            energyThreshold.anchoredPosition = new Vector2(energyBarWidth * balance.tekmeDayaniklilikOran - energyThreshold.sizeDelta.x * 0.5f, energyThreshold.anchoredPosition.y);
            energyValue.text = UiFormat.Percent(energy);

            RefreshPrompt(sim, player);
            SetSkill(kickLabel, kickKeyPlate, kickCooldown, kickReadyBand, player.tekmeBekleme, canKick);
            SetSkill(whistleLabel, whistleKeyPlate, whistleCooldown, whistleReadyBand, player.dudukBekleme, true);
        }

        void RefreshPrompt(Simulasyon sim, OyuncuDurumu player)
        {
            Kapi door = sim.EnYakinKapi(player);
            string word = "İt", key = "Boşluk";
            bool live = false;
            float push = 0f;
            if (door != null)
            {
                if (door.esya) { word = "Kurtar"; key = "E"; live = true; }
                else if (door.sikisan != null) { live = true; push = door.sikisan.itilme; }
                else if (door.kuyruk.Count > 0 && player.tekmeBekleme <= 0f && sim.tren.durum != TrenDurum.Indirme) { word = "Tekmele"; key = "C"; live = true; }
            }

            if (word != shownAction || key != shownKey)
            {
                shownAction = word; shownKey = key;
                action.text = word;
                actionKey.text = key;
                var plate = actionKeyPlate.rectTransform;
                plate.anchoredPosition = new Vector2(action.rectTransform.anchoredPosition.x + action.GetPreferredValues(word).x + actionGap, plate.anchoredPosition.y);
                plate.sizeDelta = new Vector2(actionKey.GetPreferredValues(key).x + keyPadding, plate.sizeDelta.y);
            }
            SetAlpha(action, live ? 1f : dimAlpha);
            SetAlpha(actionKeyPlate, live ? 1f : dimAlpha);

            bool hasDoor = door != null;
            if (doorLabel.gameObject.activeSelf != hasDoor)
            {
                doorLabel.gameObject.SetActive(hasDoor);
                doorValue.gameObject.SetActive(hasDoor);
            }
            if (hasDoor)
            {
                string label = "Kapı " + (door.i + 1);
                if (label != shownDoor)
                {
                    shownDoor = label;
                    doorLabel.text = label;
                    doorValue.rectTransform.anchoredPosition = new Vector2(doorLabel.rectTransform.anchoredPosition.x + doorLabel.GetPreferredValues(label).x + doorGap, doorValue.rectTransform.anchoredPosition.y);
                }
                doorValue.text = door.dolu + "/" + door.kapasite;
                doorValue.color = door.Tasan > 0 ? UiPalette.Red : UiPalette.White;
            }
            pushProgress.sizeDelta = new Vector2(pushWidth * Mathf.Clamp01(push), pushProgress.sizeDelta.y);
        }

        void SetSkill(TMP_Text label, Image keyPlate, TMP_Text cooldown, GameObject readyBand, float wait, bool enoughEnergy)
        {
            bool cooling = wait > 0f;
            bool ready = !cooling && enoughEnergy;
            SetAlpha(label, ready ? 1f : dimAlpha);
            SetAlpha(keyPlate, ready ? 1f : dimAlpha);
            if (cooldown.gameObject.activeSelf != cooling) cooldown.gameObject.SetActive(cooling);
            if (cooling) cooldown.text = Mathf.CeilToInt(wait).ToString();
            if (readyBand.activeSelf != ready) readyBand.SetActive(ready);
        }

        static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            if (Mathf.Approximately(color.a, alpha)) return;
            color.a = alpha;
            graphic.color = color;
        }
    }
}

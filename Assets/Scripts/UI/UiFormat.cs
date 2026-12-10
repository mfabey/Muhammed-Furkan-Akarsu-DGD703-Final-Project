using System.Globalization;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>Number formats of the style guide: decimal comma (7,6), percent sign in front (%64), yen without a space (¥940).</summary>
    public static class UiFormat
    {
        static readonly NumberFormatInfo Turkish = FindTurkish();

        static NumberFormatInfo FindTurkish()
        {
            try { return CultureInfo.GetCultureInfo("tr-TR").NumberFormat; }
            catch (CultureNotFoundException) { return new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." }; }
        }

        /// <summary>One decimal with a comma: 7,6</summary>
        public static string Decimal(float value) { return value.ToString("0.0", Turkish); }

        /// <summary>Seconds with the unit: 4,2 sn</summary>
        public static string Seconds(float value) { return Decimal(value) + " sn"; }

        /// <summary>Ratio 0..1 as %64</summary>
        public static string Percent(float ratio) { return "%" + Mathf.RoundToInt(Mathf.Clamp01(ratio) * 100f); }

        public static string Money(int value) { return "¥" + value; }

        public static string Combo(int value) { return "×" + value; }

        public static string Clock(float secondsOfDay)
        {
            int seconds = Mathf.FloorToInt(secondsOfDay);
            return ((seconds / 3600) % 24).ToString("00") + ":" + ((seconds / 60) % 60).ToString("00");
        }
    }
}

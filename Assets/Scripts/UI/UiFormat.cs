using System.Globalization;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>Number formats by language: Turkish 7,6 sn and %64, English 7.6 s and 64%. Yen without a space (¥940).</summary>
    public static class UiFormat
    {
        static readonly NumberFormatInfo Turkish = FindTurkish();

        static NumberFormatInfo FindTurkish()
        {
            try { return CultureInfo.GetCultureInfo("tr-TR").NumberFormat; }
            catch (CultureNotFoundException) { return new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." }; }
        }

        /// <summary>One decimal: 7,6 or 7.6</summary>
        public static string Decimal(float value) { return value.ToString("0.0", Loc.Turkish ? Turkish : NumberFormatInfo.InvariantInfo); }

        /// <summary>Seconds with the unit: 4,2 sn or 4.2 s</summary>
        public static string Seconds(float value) { return Decimal(value) + " " + Loc.T("unit.seconds"); }

        /// <summary>Ratio 0..1 as %64 or 64%</summary>
        public static string Percent(float ratio) { return PercentOf(Mathf.RoundToInt(Mathf.Clamp01(ratio) * 100f)); }

        public static string PercentOf(int percent) { return Loc.Turkish ? "%" + percent : percent + "%"; }

        public static string Money(int value) { return "¥" + value.ToString("N0", Loc.Turkish ? Turkish : NumberFormatInfo.InvariantInfo); }

        public static string Combo(int value) { return "×" + value; }

        public static string Clock(float secondsOfDay)
        {
            int seconds = Mathf.FloorToInt(secondsOfDay);
            return ((seconds / 3600) % 24).ToString("00") + ":" + ((seconds / 60) % 60).ToString("00");
        }
    }
}

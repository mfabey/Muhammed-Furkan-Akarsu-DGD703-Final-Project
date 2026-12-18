using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>The colour tokens of the style guide (Docs/UiStyle.json, colors).</summary>
    public static class UiPalette
    {
        public static readonly Color Green = new Color32(0x9A, 0xCD, 0x32, 0xFF);    // yamanote
        public static readonly Color Black = new Color32(0x15, 0x14, 0x17, 0xFF);    // lcdBlack
        public static readonly Color White = new Color32(0xE8, 0xE8, 0xEE, 0xFF);    // lcdWhite
        public static readonly Color Muted = new Color32(0xB9, 0xBC, 0xC2, 0xFF);    // lcdMuted
        public static readonly Color Unlit = new Color32(0x3A, 0x3C, 0x40, 0xFF);    // lcdUnlit
        public static readonly Color SteelHigh = new Color32(0xC3, 0xC6, 0xCA, 0xFF); // steelHi
        public static readonly Color SteelLow = new Color32(0x8E, 0x92, 0x97, 0xFF);  // steelLo
        public static readonly Color Yellow = new Color32(0xF2, 0xD0, 0x1F, 0xFF);   // exitYellow
        public static readonly Color Red = new Color32(0xF6, 0x2E, 0x36, 0xFF);      // alertRed
    }
}

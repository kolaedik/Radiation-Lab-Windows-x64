using UnityEngine;

namespace RadiationLab.Runtime
{
    public static class LabPalette
    {
        public static readonly Color Background = Hex("14212A");
        public static readonly Color Floor = Hex("263640");
        public static readonly Color Grid = Hex("3C525D");
        public static readonly Color Steel = Hex("737D8B");
        public static readonly Color Concrete = Hex("AEB4C2");
        public static readonly Color Cyan = Hex("85C8C5");
        public static readonly Color Amber = Hex("DDB878");
        public static readonly Color Red = Hex("D77C78");
        public static readonly Color Violet = Hex("A49ABB");
        public static readonly Color Graphite = Hex("3F505E");
        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
        public static Color Dose(float t) => t < 0.5f ? Color.Lerp(Cyan, Amber, t * 2) : Color.Lerp(Amber, Red, (t - 0.5f) * 2);
    }
}

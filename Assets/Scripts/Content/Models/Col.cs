using UnityEngine;

namespace SkyAges.Content
{
    public static class Col
    {
        /// <summary>0xRRGGBB to Color.</summary>
        public static Color C(int hex) { return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f); }
        public static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, t); }
    }
}
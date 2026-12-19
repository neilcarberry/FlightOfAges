using UnityEngine;

namespace SkyAges.UI
{
    /// <summary>Small drawing helpers shared by every screen (IMGUI keeps the project free of UI assets).</summary>
    public static class UiKit
    {
        public static GUIStyle Big, Mid, Small, Tiny, Btn;
        public static Texture2D White;

        public static void Init()
        {
            if (Big != null) return;
            White = Texture2D.whiteTexture;
            Big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Mid = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            Small = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            Tiny = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            Btn = new GUIStyle(GUI.skin.button) { fontSize = 20 };
        }

        public static GUIStyle With(GUIStyle s, TextAnchor a, FontStyle f = FontStyle.Normal) { return new GUIStyle(s) { alignment = a, fontStyle = f }; }

        public static void Shadowed(Rect r, string s, GUIStyle st, Color c)
        {
            var old = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, 0.7f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            st.normal.textColor = c; GUI.Label(r, s, st); st.normal.textColor = old;
        }

        public static void Fill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, White); GUI.color = Color.white; }

        public static void Bar(Rect r, float f, Color c)
        {
            Fill(r, new Color(0, 0, 0, 0.6f));
            GUI.color = c; GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(f), r.height - 4), White); GUI.color = Color.white;
        }

        public static void Panel(float W, float H, string title, string body)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            Shadowed(new Rect(0, 180, W, 80), title, Big, Color.white);
            Shadowed(new Rect(0, 270, W, 260), body, Mid, new Color(1, 0.92f, 0.7f));
        }
    }
}
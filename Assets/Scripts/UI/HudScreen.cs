using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.UI.UiKit;

namespace SkyAges.UI
{
    /// <summary>In-level heads-up display. Abilities list themselves by implementing IHudItem - no code here per ability.</summary>
    public class HudScreen : IScreen
    {
        readonly System.Collections.Generic.List<IHudItem> hudItems = new System.Collections.Generic.List<IHudItem>();   // reused: Draw runs several times a frame
        public bool Visible(GameFlow f) { return f.State != GameState.Menu && f.State != GameState.Hub && Run.Era != null; }

        public void Draw(GameFlow f, float W, float H)
        {
            var era = Run.Era;
            Shadowed(new Rect(20, 10, 600, 30), era.Name + "  -  Level " + (Run.LevelIndex + 1) + "/" + era.Levels, Small, Color.white);
            Shadowed(new Rect(W - 320, 10, 300, 30), "SCORE " + Run.Score, With(Small, TextAnchor.MiddleRight), Color.white);
            Shadowed(new Rect(W - 320, 36, 300, 30), "SHARDS " + Progress.Shards + "  (+" + Run.LevelShards + ")", With(Small, TextAnchor.MiddleRight), new Color(1f, 0.85f, 0.3f));

            var p = Run.Player;
            if (p != null && p.Alive)
            {
                var hp = p.Get<Health>();
                for (int i = 0; i < hp.Max; i++) Fill(new Rect(20 + i * 34, 44, 28, 20), i < hp.Hp ? new Color(0.95f, 0.3f, 0.3f) : new Color(0, 0, 0, 0.5f));
                float ay = 72;
                p.GetAll(hudItems);
                foreach (var item in hudItems)
                {
                    Shadowed(new Rect(20, ay, 400, 22), item.HudLabel, Tiny, item.HudReady ? item.HudColor : Color.gray);
                    if (item.HudFill >= 0) Bar(new Rect(160, ay + 3, 100, 14), item.HudFill, item.HudColor);
                    ay += 22;
                }
            }
            if (Run.Boss != null && Run.Boss.Alive)
            {
                var bh = Run.Boss.Get<Health>();
                if (bh != null && bh.Targetable)
                {
                    Shadowed(new Rect(W / 2 - 300, H - 70, 600, 26), era.BossName, With(Small, TextAnchor.MiddleCenter), Color.white);
                    Bar(new Rect(W / 2 - 300, H - 42, 600, 20), bh.Fraction, new Color(0.9f, 0.2f, 0.2f));
                }
            }
            if (f.BannerT > 0 && f.State == GameState.Playing)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(f.BannerT));
                Shadowed(new Rect(0, 150, W, 70), f.BannerTitle, Big, Color.white);
                Shadowed(new Rect(0, 220, W, 40), f.BannerSub, Mid, new Color(1, 0.9f, 0.6f));
                GUI.color = Color.white;
            }
            if (f.LevelTime < 8f && f.State == GameState.Playing)
                Shadowed(new Rect(0, H - 60, W, 30), Hint(era), With(Small, TextAnchor.MiddleCenter), Color.white);
        }

        static string Hint(EraDef era)
        {
            switch (era.Flight)
            {
                case FlightMode.Flap: return "Tap SPACE / W to flap   -   A / D move   -   J / Ctrl / click to throw";
                case FlightMode.Glide: return "Hold SPACE / W to lift, S to dive   -   A / D move   -   J / Ctrl / click to shoot";
                default: return "WASD / arrows to fly   -   SPACE / J / Ctrl / click to shoot";
            }
        }
    }
}
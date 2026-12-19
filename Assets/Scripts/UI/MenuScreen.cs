using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.UI.UiKit;

namespace SkyAges.UI
{
    public class MenuScreen : IScreen
    {
        public bool Visible(GameFlow f) { return f.State == GameState.Menu; }

        public void Draw(GameFlow f, float W, float H)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.35f));
            Shadowed(new Rect(0, 20, W, 80), "SKY AGES", Big, Color.white);
            Shadowed(new Rect(0, 90, W, 30), "A history of flight, from feathers to starships", Mid, new Color(1, 0.9f, 0.6f));
            int unlocked = Progress.Unlocked; var eras = ContentDb.Eras;
            for (int i = 0; i < eras.Count; i++)
            {
                GUI.enabled = ContentDb.GlobalIndex(i, 0) <= unlocked;
                if (GUI.Toggle(new Rect(60, 150 + i * 56, 360, 48), f.MenuEra == i, (i + 1) + ". " + eras[i].Name, Btn) && f.MenuEra != i) f.SetMenuEra(i);
                GUI.enabled = true;
            }
            var e = eras[f.MenuEra];
            Fill(new Rect(450, 150, W - 510, 390), new Color(0, 0, 0, 0.55f));
            Shadowed(new Rect(470, 160, W - 550, 40), e.Name + " - " + e.Subtitle, With(Mid, TextAnchor.MiddleLeft, FontStyle.Bold), Color.white);
            Shadowed(new Rect(470, 205, W - 550, 120), "Craft:  " + e.Vehicle + "\nWeapon:  " + e.Weapon + "\nFinal boss:  " + e.BossName, Small, Color.white);
            for (int l = 0; l < e.Levels; l++)
            {
                GUI.enabled = ContentDb.GlobalIndex(f.MenuEra, l) <= unlocked;
                if (GUI.Button(new Rect(470 + (l % 3) * 150, 340 + (l / 3) * 90, 140, 80), l == e.Levels - 1 ? "BOSS" : "Level " + (l + 1), Btn)) f.StartLevel(f.MenuEra, l);
                GUI.enabled = true;
            }
            Shadowed(new Rect(W - 330, 560, 280, 30), "Sky Shards: " + Progress.Shards, With(Small, TextAnchor.MiddleRight), new Color(1f, 0.85f, 0.3f));
            if (GUI.Button(new Rect(W - 290, 595, 240, 44), "Upgrade Hub", Btn)) f.EnterHub(-1, 0);
            if (GUI.Button(new Rect(60, H - 60, 200, 40), "Unlock all (testing)")) Progress.UnlockAll();
            if (GUI.Button(new Rect(270, H - 60, 160, 40), "Reset progress")) { Progress.ResetAll(); f.SetMenuEra(0); }
        }
    }
}
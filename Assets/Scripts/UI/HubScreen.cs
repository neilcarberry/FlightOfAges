using SkyAges.Gameplay;
using UnityEngine;
using static SkyAges.UI.UiKit;

namespace SkyAges.UI
{
    /// <summary>The upgrade hub: general upgrades on the left, the viewed era's own upgrades on the right.</summary>
    public class HubScreen : IScreen
    {
        public bool Visible(GameFlow f) { return f.State == GameState.Hub; }

        static void Card(UpgradeDef d, float x, float y, float cw)
        {
            Fill(new Rect(x, y, cw, 72), new Color(1, 1, 1, 0.12f));
            int lv = Progress.Level(d);
            bool locked = lv == 0 && !d.Passive;
            Shadowed(new Rect(x + 10, y + 2, cw - 170, 28), d.Name, With(Small, TextAnchor.UpperLeft, FontStyle.Bold), locked ? Color.gray : Color.white);
            GUI.Label(new Rect(x + 10, y + 26, cw - 170, 38), d.Desc, Tiny);
            for (int p = 0; p < d.Max; p++)
                Fill(new Rect(x + 10 + p * Mathf.Min(16f, (cw - 190) / d.Max), y + 65, 12, 4), p < lv ? new Color(1f, 0.85f, 0.3f) : new Color(1, 1, 1, 0.2f));
            bool maxed = Progress.Maxed(d);
            GUI.enabled = !maxed && Progress.Shards >= Progress.Cost(d);
            string label = maxed ? "MAX" : (locked ? "Unlock\n" : "Upgrade\n") + Progress.Cost(d);
            if (GUI.Button(new Rect(x + cw - 150, y + 6, 140, 60), label, Btn)) Progress.TryBuy(d);
            GUI.enabled = true;
        }

        public void Draw(GameFlow f, float W, float H)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.62f));
            Shadowed(new Rect(0, 14, W, 70), "UPGRADE HUB", Big, Color.white);
            Shadowed(new Rect(0, 84, W, 34), "Sky Shards:  " + Progress.Shards, Mid, new Color(1f, 0.85f, 0.3f));

            float cw = W / 2 - 50;
            Shadowed(new Rect(40, 120, cw, 24), "GENERAL  (work in every era)", Small, new Color(0.8f, 0.9f, 1f));
            var gen = ContentDb.GeneralUpgrades();
            for (int i = 0; i < gen.Count; i++) Card(gen[i], 40, 148 + i * 80, cw);
            Fill(new Rect(40, 148 + gen.Count * 80, cw, 152), new Color(1, 1, 1, 0.07f));
            GUI.Label(new Rect(52, 154 + gen.Count * 80, cw - 24, 140),
                "Era upgrades only work in their own era, so spend them on the age you are about to fly.\n\n" +
                "Dash:  Shift or K        Thunder-type bombs:  E or right-click\nBank (trench run, roll aside):  C or Ctrl        Pause:  Esc", Tiny);

            int unlocked = Progress.Unlocked; var eras = ContentDb.Eras; var era = eras[f.HubView];
            float rx = W / 2 + 10;
            GUI.enabled = f.HubView > 0;
            if (GUI.Button(new Rect(rx, 116, 40, 28), "<")) f.HubView--;
            GUI.enabled = f.HubView < eras.Count - 1 && ContentDb.GlobalIndex(f.HubView + 1, 0) <= unlocked;
            if (GUI.Button(new Rect(rx + cw - 40, 116, 40, 28), ">")) f.HubView++;
            GUI.enabled = true;
            string tag = f.HubEra == f.HubView ? "   (next up)" : "";
            Shadowed(new Rect(rx + 44, 118, cw - 88, 26), era.Name.ToUpper() + " - " + era.Vehicle + tag, With(Small, TextAnchor.MiddleCenter), new Color(1f, 0.9f, 0.6f));
            var mine = ContentDb.UpgradesFor(f.HubView);
            for (int i = 0; i < mine.Count; i++) Card(mine[i], rx, 148 + i * 80, cw);

            string next = f.HubEra >= 0 ? "Continue  >  " + eras[f.HubEra].Name + " " + (f.HubLevel + 1) + "/" + eras[f.HubEra].Levels : "Back to menu";
            if (GUI.Button(new Rect(W / 2 - 220, H - 66, 440, 50), next + "   [Enter]", Btn)) f.HubContinue();
            if (GUI.Button(new Rect(40, H - 56, 200, 36), "+1000 shards (testing)")) { Progress.Shards += 1000; Progress.Save(); }
        }
    }
}
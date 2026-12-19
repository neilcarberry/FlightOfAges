using SkyAges.Gameplay;
using static SkyAges.UI.UiKit;

namespace SkyAges.UI
{
    /// <summary>Full-screen overlays: pause, level complete, era complete, game over, victory.</summary>
    public class PanelScreen : IScreen
    {
        public bool Visible(GameFlow f)
        {
            switch (f.State) { case GameState.Paused: case GameState.LevelComplete: case GameState.EraComplete: case GameState.Dead: case GameState.Victory: return Run.Era != null; }
            return false;
        }

        public void Draw(GameFlow f, float W, float H)
        {
            var era = Run.Era;
            string earned = "Shards earned: " + Run.LevelShards + "  +  " + Run.LevelBonus + " bonus";
            switch (f.State)
            {
                case GameState.Paused: Panel(W, H, "PAUSED", "Esc - resume     Q - quit to menu"); break;
                case GameState.LevelComplete: Panel(W, H, "LEVEL COMPLETE", "Score " + Run.Score + "\n" + earned + "\n\nEnter - upgrade hub     Esc - menu"); break;
                case GameState.EraComplete:
                    var nx = ContentDb.Era(era.Index + 1);
                    Panel(W, H, era.BossName + " DEFEATED!", "The " + era.Subtitle + " is behind you.\n" + earned + "\nNext: " + nx.Name + " - " + nx.Vehicle + "\n\nEnter - upgrade hub"); break;
                case GameState.Dead: Panel(W, H, "SHOT DOWN", "Shards kept: " + Run.LevelShards + "\n\nR / Enter - retry     U - upgrade hub     Esc - menu"); break;
                case GameState.Victory: Panel(W, H, "YOU CONQUERED THE SKY", "From feathers to starships.\nFinal score " + Run.Score + "\n\nEnter - upgrade hub     Esc - menu"); break;
            }
        }
    }
}
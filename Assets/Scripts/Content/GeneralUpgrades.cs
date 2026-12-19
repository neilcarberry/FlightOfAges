using SkyAges.Gameplay;

namespace SkyAges.Content
{
    /// <summary>The four upgrades that work in every era.</summary>
    public class GeneralUpgrades : IContentModule
    {
        public int Order { get { return 5; } }
        public void Register()
        {
            Mechanics.Add(-1, Mechanics.Power, "Attack Power", "");
            Mechanics.Add(-1, Mechanics.FireRate, "Fire Rate", "");
            Mechanics.Add(-1, Mechanics.Hull, "Reinforced Hull", "");
            Mechanics.Add(-1, Mechanics.Agility, "Agility", "");
        }
    }
}
namespace SkyAges.Gameplay
{
    public static class Difficulty
    {
        /// <summary>Hit points of a basic enemy; grows with era and level. Special types multiply this.</summary>
        public static float EnemyHp() { return 2f + (Run.Era != null ? Run.Era.Index : 0) * 1f + Run.LevelIndex * 0.5f; }
    }
}
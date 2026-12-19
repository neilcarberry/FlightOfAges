namespace SkyAges.Core
{
    /// <summary>A global rule that runs once per frame (level director, scenery...) rather than per entity.</summary>
    public interface ISystem
    {
        bool RunsWhilePaused { get; }
        void Tick(float dt);
    }
}
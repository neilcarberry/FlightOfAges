using SkyAges.Core;

namespace SkyAges.Gameplay
{
    // ---- gameplay events published on the EventBus ----
    public struct EntityKilled { public Entity Victim, Killer; }
    public struct PlayerDied { }
    public struct BossDefeated { }
    public struct LevelCleared { }
    public struct Announce { public string Title, Sub; }
    public struct ShakeRequest { public float Amount; }
}
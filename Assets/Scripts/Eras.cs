using UnityEngine;

namespace SkyAges
{
    public enum FlightMode { Flap, Glide, Thrust }
    public enum Theme { Prehistoric, Medieval, Pioneer, Warbird, Jet, Orbit, Deep }
    public enum BossKind { Thunderbird, Dragon, Zeppelin, Bomber, Stealth, Station, Dreadnought }

    /// <summary>Everything that makes one era different. Add a new era by adding an entry to Eras.All.</summary>
    public class EraDef
    {
        public string name, subtitle, vehicle, weapon, bossName;
        public Theme theme;
        public BossKind boss;
        public FlightMode flight;
        public Color skyTop, skyBottom, ground, accent, enemyColor;
        public int levels = 6;             // last level of every era is the boss fight
        public float scrollSpeed = 5f;
        public float gravity, flapImpulse, liftAccel, moveSpeed, fireInterval;
        public bool hasGround = true;
        public string[] enemyNames;
    }

    public static class Eras
    {
        public const int MaxLevels = 10;
        static Color C(int hex) { return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f); }

        public static readonly EraDef[] All =
        {
            new EraDef {
                name = "Dawn of Flight", subtitle = "The Stone Age", vehicle = "Feathered Caveman", weapon = "Thrown stones",
                theme = Theme.Prehistoric, boss = BossKind.Thunderbird, bossName = "THUNDERBIRD",
                flight = FlightMode.Flap, gravity = 16f, flapImpulse = 9f, moveSpeed = 7f, fireInterval = 0.4f, scrollSpeed = 4.5f,
                skyTop = C(0xE98B4A), skyBottom = C(0xF7D9A0), ground = C(0x6B4A2B), accent = C(0xC8A06A), enemyColor = C(0x7A5C8A),
                enemyNames = new[]{ "Pterodactyl", "Giant Dragonfly", "Rock Hawk" } },
            new EraDef {
                name = "Age of Wings", subtitle = "Wooden Gliders", vehicle = "Da Vinci Glider", weapon = "Crossbow bolts",
                theme = Theme.Medieval, boss = BossKind.Dragon, bossName = "WYVERN KING",
                flight = FlightMode.Glide, gravity = 5f, liftAccel = 13f, moveSpeed = 7f, fireInterval = 0.32f, scrollSpeed = 5f,
                skyTop = C(0x5E8FC9), skyBottom = C(0xDDEBF5), ground = C(0x3E6B3A), accent = C(0xA8743C), enemyColor = C(0x8B2E2E),
                enemyNames = new[]{ "Crow", "Gargoyle", "Fire Imp" } },
            new EraDef {
                name = "Pioneers", subtitle = "The First Airplanes", vehicle = "Biplane", weapon = "Machine gun",
                theme = Theme.Pioneer, boss = BossKind.Zeppelin, bossName = "IRON LEVIATHAN",
                flight = FlightMode.Thrust, moveSpeed = 8f, fireInterval = 0.22f, scrollSpeed = 6f,
                skyTop = C(0x3A7BD5), skyBottom = C(0xBFE0F5), ground = C(0x7BA05B), accent = C(0xC73E3E), enemyColor = C(0x596A7A),
                enemyNames = new[]{ "Balloon", "Scout Plane", "Sky Pirate" } },
            new EraDef {
                name = "Warbirds", subtitle = "Propeller Fighters", vehicle = "Prop Fighter", weapon = "Twin cannons",
                theme = Theme.Warbird, boss = BossKind.Bomber, bossName = "SKY FORTRESS",
                flight = FlightMode.Thrust, moveSpeed = 9f, fireInterval = 0.18f, scrollSpeed = 7f,
                skyTop = C(0x4B5F7A), skyBottom = C(0xC9C2B0), ground = C(0x4A5A3A), accent = C(0xA9B0B8), enemyColor = C(0x4F5B3A),
                enemyNames = new[]{ "Interceptor", "Dive Bomber", "Gunship" } },
            new EraDef {
                name = "Jet Age", subtitle = "Breaking the Sound Barrier", vehicle = "Jet Fighter", weapon = "Missiles",
                theme = Theme.Jet, boss = BossKind.Stealth, bossName = "PHANTOM WING",
                flight = FlightMode.Thrust, moveSpeed = 11f, fireInterval = 0.16f, scrollSpeed = 9f,
                skyTop = C(0x14305E), skyBottom = C(0x6FA8E0), ground = C(0x555E66), accent = C(0xE8EEF5), enemyColor = C(0x2B2F36),
                enemyNames = new[]{ "Drone", "Interceptor Jet", "Missile Pod" } },
            new EraDef {
                name = "Space Race", subtitle = "Beyond the Sky", vehicle = "Rocket", weapon = "Plasma bolts",
                theme = Theme.Orbit, boss = BossKind.Station, bossName = "ORBITAL BASTION", hasGround = false,
                flight = FlightMode.Thrust, moveSpeed = 12f, fireInterval = 0.14f, scrollSpeed = 10f,
                skyTop = C(0x02030A), skyBottom = C(0x0B1B3D), ground = C(0x222222), accent = C(0xFF7A3D), enemyColor = C(0x8A8FA0),
                enemyNames = new[]{ "Satellite", "Space Debris", "Probe" } },
            new EraDef {
                name = "Star Voyagers", subtitle = "Among the Stars", vehicle = "Starship", weapon = "Pulse lasers",
                theme = Theme.Deep, boss = BossKind.Dreadnought, bossName = "HIVE DREADNOUGHT", hasGround = false,
                flight = FlightMode.Thrust, moveSpeed = 14f, fireInterval = 0.12f, scrollSpeed = 12f,
                skyTop = C(0x0A0020), skyBottom = C(0x3A0F5C), ground = C(0x222222), accent = C(0x4DF0FF), enemyColor = C(0x6BE04A),
                enemyNames = new[]{ "Alien Drone", "Hive Fighter", "Spore Mine" } },
        };

        public static int TotalLevels { get { int n = 0; foreach (var e in All) n += e.levels; return n; } }
        public static int GlobalIndex(int era, int level) { int n = 0; for (int i = 0; i < era; i++) n += All[i].levels; return n + level; }
    }
}

# Sky Ages - code architecture

Five assemblies, each only able to see the ones above it:

    Core      -> Entity, EntityComponent, EntityView, World, EventBus, Services, GameTime, Registry   (no game knowledge)
    Gameplay  -> components, factories, systems, definitions, GameFlow                    (uses Core)
    Content   -> eras, enemies, bosses, upgrades, models as IContentModule classes        (uses Core, Gameplay)
    UI        -> IScreen classes drawn by UiRoot (IMGUI)                                  (uses Core, Gameplay)
    Game      -> Bootstrap (wiring), DebugArgs, SmokeTest                                 (uses all)

## How things work
- An **Entity** is a handle (Pos, Vel, Radius, Team, Visual). All behaviour is **EntityComponents** ticked by the **World**
  in a fixed order. Pausing is central (GameTime).
- Entity, EntityComponent and World are **plain C# classes, not MonoBehaviours**. Each entity's Unity side is its
  **EntityView**: a root GameObject that follows `Pos`, with the model (`Visual`) as a child. It also hosts coroutines
  (`StartCoroutine` on a component, used by bosses). A small `WorldDriver` MonoBehaviour calls `World.Step` each frame.
  Make components with `e.Add<T>()` (or `new T()` in a unit test), switch them off with `Enabled = false`, and tear
  the world down with `World.Shutdown()`.
- **Pooling** (all under `World.Anchor`, so it goes with the world):
  - Entity roots are reused: on despawn the model goes back to `ModelPool` if it came from there, anything else hung on
    the root (a shield ring...) is destroyed, and the empty root waits for the next entity. A despawned entity's
    `View.Root` is null, so stale references cannot move or hide the root's next owner.
  - `ModelPool.Get(key, build)` reuses models: enemies (keyed by era, type, tint and texture era), plain shot pellets,
    pickups and HP bars. A pooled model is reset to its as-built pose (every part's transform, active state, material),
    is only reused if it still has the same parts, and is only pooled if it holds nothing but meshes and `IPoolSafe`
    scripts (`FlapStyle`): a trail, line, light or particle system keeps it out. A despawned entity's `Visual` is null.
    **If you give a model a script with state, or build it from anything not in its key, it must not share a key.**
  - `Fx.Burst` debris is not made of entities: one `DebrisField` system moves pooled cubes; it empties on `World.Clear`.
  - `Targets.Of(team)` lists only the entities with `Health`, so shots never scan the bullets.
  Measure changes like these with `.\RunTests.ps1 -Mode PlayMode -Filter PerfBench` (prints a PERF line to the log).
- Components talk through the **EventBus** (EntityKilled, PlayerDied, LevelCleared...) and **Services** (IInputSource, ISaveStore).
- Content is **data + recipes**, auto-discovered: any class implementing `IContentModule` is registered at startup.

## Adding things
- **New era**: copy `Content/Eras/Era6_StarVoyagers.cs`, change the data/model/boss/scenery/upgrades, give it the next `Order`.
- **New enemy**: add a `reg.Add(new EnemyDef{...})` in `Content/Enemies/EnemyCatalogue.cs` (compose existing components).
- **New enemy behaviour**: write an `EntityComponent` (see `Gameplay/Components/Movement.cs`) and use it in a recipe.
- **New boss attack**: implement `IBossPattern` (`Gameplay/Boss/Patterns.cs`) and list it in a BossDef.
- **New ability / upgrade**: write the component (`Abilities.cs`, implement `IHudItem` to appear on the HUD), add a `Mechanic`
  in `Mechanics.cs`, then `Mechanics.Add(eraIndex, mechanic, "Name", "flavour")` in an era module.
- **New screen**: implement `IScreen`, `uiRoot.Add(...)`.
- **New input (gamepad/touch)**: implement `IInputSource`, register it in Bootstrap.

## Test flags (Builds/SkyAges.exe)
`-era N -level M`, `-hub`, `-shot file.png -shotdelay S`, `-shards N`, `-maxups`, `-smoke` (bot plays every era, writes smoke.txt),
`-resetsave` (the only flag that touches the real save; all others use a throwaway one).
## Testing

Run everything (works while the editor is open, because it tests a side copy):

    .\RunTests.ps1                    # EditMode + PlayMode, ~2 min
    .\RunTests.ps1 -Mode EditMode     # pure logic / data / architecture rules, seconds
    .\RunTests.ps1 -Filter "Boss"     # only matching tests
    .\RunTests.ps1 -InPlace           # on the real project (editor must be closed)

Results land in `TestResults/` (NUnit XML + Unity log). Exit code 0 = all passed. You can also use Window > General > Test Runner in the editor.

| Suite | Where | What it covers |
|---|---|---|
| EditMode | `Assets/Tests/EditMode` | Core utilities, overlap maths, progress/save (incl. legacy save keys), mechanics, **content integrity** (every era/boss/enemy/upgrade is well formed), and **architecture rules** (assembly dependencies, no `Update` in components, every screen registered). |
| PlayMode | `Assets/Tests/PlayMode` | Health, projectiles, contact damage, rewards, every enemy behaviour, every ability, player flight and weapons, the level runner, bosses (spawn, each attack pattern, death), models/UVs/scenery, the `GameFlow` state machine, and a bot that plays every era end to end. |

How the PlayMode tests stay deterministic: `Sim.Setup()` builds a real `World` in manual mode and tests advance it with `Sim.Step(seconds)` at a fixed 1/60 s, with a seeded RNG, a `MemoryStore` save and a `ScriptedInput`. Tests never touch your real save. `Sim.Player/Enemy/Dummy/Own` build the usual fixtures.

Adding content needs no new test code for the basics: a new era, enemy or upgrade is picked up automatically by the integrity tests and by the all-eras x all-enemies and bot-playthrough tests. A new boss attack is run by `EveryBossPattern_RunsToCompletion_AndAttacks`.
## Boss fight styles (stages)

A boss's fight is owned by an `IBossStage` (`Gameplay/Boss/Stages.cs`), chosen with `BossDef.Stage` (left out = the classic side duel, `SideStage`). `BossBrain` keeps what every boss shares (health phases, `Attack`/`Wait` helpers, hit flash, death explosion) and delegates the rest:

| Stage | Used by | What it does |
|---|---|---|
| `SideStage` | eras 1-5 and 7 | Boss flies in from the right, hovers, cycles its attack patterns. |
| `OrbitStage` | Space Race (Orbital Bastion) | The game turns top-down: boss is a station at the centre, you fly a ring round it (`Arena.Orbit*`), your ship faces it and your guns always fire at it. |
| `ChaseStage` | Jet Age (Phantom Wing) | A trench run seen from behind (`Arena.Forward`, `Arena.Trench*`). The boss flees down the trench and fires back; now and then it swings BEHIND you (you cannot hit it, rings warn where shots will land) until your `BankAbility` bar fills and you barrel-roll aside so it overshoots. |

A stage implements `Fight` (the whole fight as a coroutine), `Tick` (idle behaviour) and `Exit` (restore the arena, destroy decor; must be safe to call twice). Arena modes live in `Arena` and are cleared by `Run.BeginLevel`, so a restart can never leave a fight mode behind. `BossDef.LeadTime` is how long ordinary waves run before the boss appears.

**Depth.** Only the trench uses it: `Entity.Depth` is distance down the view axis (0 = your plane). Collisions require matching depth (`Overlap.Test`); fast shots use a swept test so they never tunnel (`Overlap.DepthHit`). Everything else has depth 0, so nothing else is affected. `Projectile.Spawn3` makes a shot that flies along the depth axis.

New attack patterns for these fights live in `Boss/StagePatterns.cs` (`IPursuitPattern` marks attacks used while the boss is behind you). Debug flags `-bot`, `-god`, `-timescale N` let you watch any boss fight hands-off, e.g. `SkyAges.exe -era 4 -level 3 -bot -god -timescale 3 -shot trench.png -shotdelay 25`.
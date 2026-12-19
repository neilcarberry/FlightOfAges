# Sky Ages - code architecture

Five assemblies, each only able to see the ones above it:

    Core      -> Entity, EntityComponent, World, EventBus, Services, GameTime, Registry   (no game knowledge)
    Gameplay  -> components, factories, systems, definitions, GameFlow                    (uses Core)
    Content   -> eras, enemies, bosses, upgrades, models as IContentModule classes        (uses Core, Gameplay)
    UI        -> IScreen classes drawn by UiRoot (IMGUI)                                  (uses Core, Gameplay)
    Game      -> Bootstrap (wiring), DebugArgs, SmokeTest                                 (uses all)

## How things work
- An **Entity** is a handle (Pos, Vel, Radius, Team, Visual). All behaviour is **EntityComponents** ticked by the **World**
  in a fixed order. Components never use Update(); pausing is central (GameTime).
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
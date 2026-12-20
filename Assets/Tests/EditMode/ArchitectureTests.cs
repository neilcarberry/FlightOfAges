using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;

namespace SkyAges.Tests
{
    /// <summary>Guards the module boundaries so the codebase stays modular as it grows.</summary>
    public class ArchitectureTests
    {
        static readonly Assembly Core = typeof(Entity).Assembly, Gameplay = typeof(Run).Assembly,
            Content = typeof(SkyAges.Content.EnemyCatalogue).Assembly, UI = typeof(SkyAges.UI.UiRoot).Assembly, Game = typeof(SkyAges.Game.Bootstrap).Assembly;

        static string[] Refs(Assembly a) { return a.GetReferencedAssemblies().Select(n => n.Name).Where(n => n.StartsWith("SkyAges")).ToArray(); }

        [Test] public void Core_DependsOnNothing() { CollectionAssert.IsEmpty(Refs(Core)); }
        [Test] public void Gameplay_OnlyUsesCore() { CollectionAssert.AreEquivalent(new[] { "SkyAges.Core" }, Refs(Gameplay)); }
        [Test] public void Content_OnlyUsesCoreAndGameplay() { CollectionAssert.IsSubsetOf(Refs(Content), new[] { "SkyAges.Core", "SkyAges.Gameplay" }); }
        [Test] public void UI_OnlyUsesCoreAndGameplay() { CollectionAssert.IsSubsetOf(Refs(UI), new[] { "SkyAges.Core", "SkyAges.Gameplay" }); }
        [Test] public void Game_IsTheOnlyAssemblyThatSeesEverything() { CollectionAssert.IsSubsetOf(Refs(Game), new[] { "SkyAges.Core", "SkyAges.Gameplay", "SkyAges.Content", "SkyAges.UI" }); }

        [Test] public void Components_NeverUseUnitysUpdate_TheWorldTicksThem()
        {
            foreach (var asm in new[] { Core, Gameplay, Content })
                foreach (var t in asm.GetTypes().Where(t => typeof(EntityComponent).IsAssignableFrom(t) && !t.IsAbstract))
                    foreach (var name in new[] { "Update", "FixedUpdate", "LateUpdate" })
                        Assert.IsNull(t.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly), t.Name + "." + name + " bypasses the World tick");
        }

        [Test] public void Entities_AndComponents_ArePlainCSharp_NotUnityObjects()
        {
            Assert.IsFalse(typeof(UnityEngine.Object).IsAssignableFrom(typeof(Entity)), "Entity");
            Assert.IsFalse(typeof(UnityEngine.Object).IsAssignableFrom(typeof(World)), "World");
            Assert.IsFalse(typeof(UnityEngine.Object).IsAssignableFrom(typeof(EntityComponent)), "EntityComponent");
        }

        [Test] public void Components_AreAllInTheGameplayOrCoreAssemblies()
        {
            foreach (var asm in new[] { UI, Content, Game })
                Assert.IsFalse(asm.GetTypes().Any(t => typeof(EntityComponent).IsAssignableFrom(t)), asm.GetName().Name + " should not define components");
        }

        [Test] public void EveryIScreen_IsRegisteredByUiRoot()
        {
            var screens = UI.GetTypes().Where(t => typeof(SkyAges.UI.IScreen).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface).Select(t => t.Name).ToList();
            CollectionAssert.AreEquivalent(new[] { "MenuScreen", "HubScreen", "HudScreen", "PanelScreen" }, screens);
        }
    }
}
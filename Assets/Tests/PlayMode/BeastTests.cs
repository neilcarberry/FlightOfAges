using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    /// <summary>The Stone Age's sculpted enemies: a species per enemy type, all still animated and tinted by type.</summary>
    public class BeastTests
    {
        [SetUp] public void SetUp() { Sim.TearDown(); Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static Transform Model(string kind) { var era = Sim.Era(0); return era.EnemyModelFor(kind, era.EnemyColor); }

        [Test] public void EachKindGetsItsSpecies()
        {
            Assert.AreEqual("Pteranodon", Model("straight").name); Assert.AreEqual("Pteranodon", Model("wave").name);
            Assert.AreEqual("Eagle", Model("dive").name); Assert.AreEqual("Eagle", Model("charger").name);
            Assert.AreEqual("Quetzalcoatlus", Model("bomber").name); Assert.AreEqual("Quetzalcoatlus", Model("tank").name);
            Assert.AreEqual("Mosquito", Model("swarm").name);
        }

        [Test] public void EverySpecies_HasTheRigPivots_AndIsSculpted()
        {
            foreach (var kind in new[] { "straight", "dive", "bomber", "swarm" })
            {
                var m = Model(kind);
                foreach (var n in new[] { "model", "wingL", "wingR" }) Assert.IsNotNull(Prim.Find(m, n), kind + " " + n);
                Assert.Greater(m.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.vertexCount), 3000, kind);
                Assert.IsFalse(m.GetComponentsInChildren<MeshFilter>().Any(f => f.sharedMesh.name.StartsWith("Cube")), kind + " has no boxes");
            }
        }

        [Test] public void TheSpawnedEnemy_UsesItsTypesSpecies()
        {
            var e = Sim.Enemy("dive", Vector2.zero); Assert.IsNotNull(e.Visual.GetComponent<FlapStyle>()); StringAssert.StartsWith("Eagle", e.Visual.name);
            var b = Sim.Enemy("bomber", new Vector2(3, 0)); StringAssert.StartsWith("Quetzalcoatlus", b.Visual.name);
        }

        [Test] public void BigBeasts_BeatTheirWingsSlowerThanEagles()
        {
            var q = Sim.Enemy("bomber", Vector2.zero); var eg = Sim.Enemy("dive", new Vector2(3, 0)); Sim.Step(0.1f);
            Assert.Less(q.Get<ModelRig>().FlapRate, eg.Get<ModelRig>().FlapRate);
        }

        [Test] public void TypesStayTellableApart_ByTint()
        {
            var era = Sim.Era(0);
            Color Wing(Transform m) => Prim.Find(m, "membrane").GetComponent<Renderer>().sharedMaterial.color;
            Assert.AreNotEqual(Wing(era.EnemyModelFor("straight", Color.red)), Wing(era.EnemyModelFor("straight", Color.blue)));
        }

        [Test] public void Mosquitoes_HaveGlassyWings_AndBuzz()
        {
            var m = Model("swarm"); var wing = Prim.Find(m, "wingL").GetComponentInChildren<Renderer>().sharedMaterial;
            Assert.Less(wing.color.a, 0.6f, "see-through");
            var e = Sim.Enemy("swarm", Vector2.zero); var eagle = Sim.Enemy("dive", new Vector2(3, 0)); Sim.Step(0.1f);
            Assert.Greater(e.Get<ModelRig>().FlapRate, eagle.Get<ModelRig>().FlapRate * 3f, "a buzz, not a flap");
        }

        [Test] public void Wings_Flap()
        {
            var e = Sim.Enemy("straight", Vector2.zero); var w = Prim.Find(e.Visual, "wingL"); var a = w.localRotation; Sim.Step(0.15f);
            Assert.Greater(Quaternion.Angle(a, w.localRotation), 3f);
        }
    }
}
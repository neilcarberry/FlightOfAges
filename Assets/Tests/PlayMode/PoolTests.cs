using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    /// <summary>Reused models and entity roots must behave exactly like fresh ones.</summary>
    public class PoolTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void SpentEnemyModel_IsReused_AndComesBackAsBuilt()
        {
            var a = Sim.Enemy("straight", Vector2.zero); var model = a.Visual;
            var wing = Prim.Find(model, "wingL"); var built = wing.localRotation;
            Sim.Step(0.3f);                                           // the rig flaps the wings
            Assert.AreNotEqual(built, wing.localRotation, "it was animated");
            a.Despawn();
            var b = Sim.Enemy("straight", new Vector2(3, 0));
            Assert.AreSame(model, b.Visual, "the same model, reused");
            Assert.AreEqual(built, Prim.Find(b.Visual, "wingL").localRotation, "wings back as built");
            Assert.AreEqual(b.View.Root, b.Visual.parent);
        }

        [Test] public void DifferentEnemyTypes_NeverShareModels()
        {
            var a = Sim.Enemy("straight", Vector2.zero); var model = a.Visual; a.Despawn();
            var b = Sim.Enemy("dive", Vector2.zero);
            Assert.AreNotSame(model, b.Visual);
        }

        [Test] public void ReusedRoot_DropsWhateverWasHungOnIt()
        {
            var a = Entity.Create("a", Team.Neutral, Vector2.zero); var root = a.View.Root;
            new GameObject("extra").transform.SetParent(root, false);
            a.Despawn();
            var b = Entity.Create("b", Team.Neutral, Vector2.one);
            Assert.AreSame(root, b.View.Root, "the root is reused");
            Assert.AreEqual(0, b.View.Root.childCount, "but not what was on it");
            Assert.AreEqual("b", b.View.Root.name);
        }

        [Test] public void DespawnedEntity_CanNoLongerTouchItsOldRoot()
        {
            var a = Entity.Create("a", Team.Neutral, Vector2.zero); a.Despawn();
            var b = Entity.Create("b", Team.Neutral, Vector2.zero);
            a.Enabled = false;
            Assert.IsTrue(b.Enabled); Assert.IsTrue(b.View.Root.gameObject.activeSelf);
            Assert.IsNull(a.View.Root);
        }

        [Test] public void PlainShots_ReuseTheirPellets_CustomModelsDoNot()
        {
            var p = Projectile.Spawn(Team.Enemy, Vector2.zero, Vector2.left, Color.red); var pellet = p.E.Visual; p.E.Despawn();
            Assert.AreSame(pellet, Projectile.Spawn(Team.Enemy, Vector2.zero, Vector2.left, Color.red).E.Visual);
            Assert.AreNotSame(pellet, Projectile.Spawn(Team.Enemy, Vector2.zero, Vector2.left, Color.blue).E.Visual, "another colour, another pellet");
            var custom = new GameObject("Custom").transform;
            var c = Projectile.Spawn(Team.Enemy, Vector2.zero, Vector2.left, Color.red, visual: custom); c.E.Despawn();
            Assert.IsFalse(custom.gameObject.activeSelf, "a custom model goes away with its shot");
            Assert.AreNotSame(custom, Projectile.Spawn(Team.Enemy, Vector2.zero, Vector2.left, Color.red).E.Visual);
        }

        [Test] public void HittableTargets_SkipBullets()
        {
            var enemy = Sim.Enemy("straight", new Vector2(5, 0));
            Projectile.Spawn(Team.Enemy, Vector2.zero, Vector2.left, Color.red);
            CollectionAssert.AreEqual(new[] { enemy }, Targets.Of(Team.Enemy));
            enemy.Despawn(); Sim.Frame();
            CollectionAssert.IsEmpty(Targets.Of(Team.Enemy));
        }

        [Test] public void DespawnedEntity_LetsGoOfItsModel()
        {
            var a = Sim.Enemy("straight", Vector2.zero); var model = a.Visual; a.Despawn();
            Assert.IsNull(a.Visual, "a stale reference can no longer animate the model's next owner");
            Assert.AreSame(model, Sim.Enemy("straight", Vector2.zero).Visual);
        }

        [Test] public void DespawnedComponent_CannotStartACoroutineOnTheNextOwner()
        {
            var a = Entity.Create("a", Team.Neutral, Vector2.zero); var c = a.Add<Counter>(); a.Despawn();
            var b = Entity.Create("b", Team.Neutral, Vector2.zero);
            Assert.IsNull(c.StartCoroutine(Forever()));
            Assert.IsNull(b.View.Root.GetComponent<EntityHost>(), "nothing was started on b's root");
        }
        static System.Collections.IEnumerator Forever() { while (true) yield return null; }

        [Test] public void ReleasingAModelTwice_NeverSharesIt()
        {
            System.Func<Transform> build = () => new GameObject("m").transform;
            var m = ModelPool.Get("test|twice", build);
            Assert.IsTrue(ModelPool.Release(m)); Assert.IsTrue(ModelPool.Release(m));
            Assert.AreNotSame(ModelPool.Get("test|twice", build), ModelPool.Get("test|twice", build));
        }

        [Test] public void ModelsWithStatefulParts_AreNotPooled()
        {
            var m = ModelPool.Get("test|trail", () => { var t = new GameObject("m").transform; t.gameObject.AddComponent<TrailRenderer>(); return t; });
            Assert.IsFalse(ModelPool.Release(m), "a trail keeps its old points, so the model is destroyed instead");
            Object.Destroy(m.gameObject);
        }

        [Test] public void RemovingAComponentMidTick_DoesNotSkipTheNextOne()
        {
            var e = Entity.Create("e", Team.Neutral, Vector2.zero);
            e.Add<RemovesItself>(); var after = e.Add<Counter>();
            Sim.Frame();
            Assert.AreEqual(1, after.Ticks);
            Assert.IsNull(e.Get<RemovesItself>());
        }

        [Test] public void ClearingTheWorldMidStep_IsSafe()
        {
            Entity.Create("a", Team.Neutral, Vector2.zero).Add<ClearsTheWorld>();
            var b = Entity.Create("b", Team.Neutral, Vector2.zero); var counter = b.Add<Counter>();
            Assert.DoesNotThrow(Sim.Frame);
            Assert.AreEqual(0, World.Instance.EntityCount); Assert.AreEqual(0, counter.Ticks, "b was cleared before its turn");
        }

        class Counter : EntityComponent { public int Ticks; public override void Tick(float dt) { Ticks++; } }
        class RemovesItself : EntityComponent { public override void Tick(float dt) { E.Remove(this); } }
        class ClearsTheWorld : EntityComponent { public override void Tick(float dt) { World.Instance.Clear(); } }

        [Test] public void Debris_EmptiesWithTheWorld()
        {
            Fx.Burst(Vector2.zero, Color.white, 10);
            Assert.AreEqual(10, DebrisField.Current.Count);
            World.Instance.Clear();
            Assert.AreEqual(0, DebrisField.Current.Count);
        }
    }
}

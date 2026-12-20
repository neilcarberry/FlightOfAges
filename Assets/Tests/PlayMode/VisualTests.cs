using System.Collections;
using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkyAges.Tests
{
    public class ModelTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        static Transform Find(Transform t, string n) { return Prim.Find(t, n); }

        [Test] public void EveryEra_BuildsAPlayerModelWithGeometry()
        {
            foreach (var era in ContentDb.Eras)
            {
                var m = era.PlayerModel(); var rs = m.GetComponentsInChildren<Renderer>();
                Assert.GreaterOrEqual(rs.Length, 5, era.Id); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                Assert.Greater(b.size.x, 0.5f, era.Id); Assert.Less(b.size.x, 15f, era.Id + " (before ModelScale)");
                Object.Destroy(m.gameObject);
            }
        }

        [Test] public void EveryEra_BuildsEnemyModelsInAnyTint()
        {
            foreach (var era in ContentDb.Eras)
                foreach (var tint in new[] { Color.red, era.EnemyColor, Color.black })
                {
                    var m = era.EnemyModel(tint); Assert.Greater(m.GetComponentsInChildren<Renderer>().Length, 3, era.Id); Assert.IsNotNull(Find(m, "model"), era.Id + " needs a model pivot");
                    Object.Destroy(m.gameObject);
                }
        }

        [Test] public void EveryBoss_BuildsWithAModelPivotAndAGlowingCore()
        {
            foreach (var def in ContentDb.Bosses.All)
            {
                var m = def.Model(); Assert.IsNotNull(Find(m, "model"), def.Id); Assert.IsNotNull(Find(m, "core"), def.Id + " weak point");
                var b = m.GetComponentsInChildren<Renderer>()[0].bounds; foreach (var r in m.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                Assert.Greater(b.size.x, def.Half.x, def.Id + ": model should be wider than half its hitbox");
                Object.Destroy(m.gameObject);
            }
        }

        [Test] public void AnimationPivots_ExistWhereTheRigExpectsThem()
        {
            var cave = Sim.Era(0).PlayerModel(); Assert.IsNotNull(Find(cave, "wingL")); Assert.IsNotNull(Find(cave, "wingR")); Assert.IsNotNull(Find(cave, "head"));
            Assert.IsNotNull(Find(Sim.Era(1).PlayerModel(), "wing"));
            Assert.IsNotNull(Find(Sim.Era(2).PlayerModel(), "prop")); Assert.IsNotNull(Find(Sim.Era(3).PlayerModel(), "prop"));
            foreach (int era in new[] { 0, 1 }) { var e = Sim.Era(era).EnemyModel(Color.red); Assert.IsNotNull(Find(e, "wingL"), "creature wings " + era); Assert.IsNotNull(Find(e, "wingR")); }
            Assert.IsNotNull(Find(ContentDb.Bosses.Get("thunderbird").Model(), "wingL"));
        }

        [Test] public void CavemanHead_FacesForward_DespiteTheProneBody()
        {
            var cave = Sim.Era(0).PlayerModel(); var pose = Find(cave, "pose"); var head = Find(cave, "head");
            Assert.AreEqual(-84f, Mathf.DeltaAngle(0, pose.localEulerAngles.z), 0.5f); Assert.AreEqual(84f, Mathf.DeltaAngle(0, head.localEulerAngles.z), 0.5f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0, head.eulerAngles.z), 0.5f, "net head rotation is level");
        }

        [Test] public void EnemyCrafts_AreMirroredToFaceLeft()
        {
            var e = Sim.Era(3).EnemyModel(Color.red); Assert.Less(Find(e, "craft").localScale.x, 0f);
        }

        [Test] public void SameColour_SharesOneMaterial()
        {
            var root = new GameObject("t").transform;
            var a = Prim.Part(root, Prim.Cube, Vector3.zero, Vector3.one, Color.magenta); var b = Prim.Part(root, Prim.Sph, Vector3.zero, Vector3.one, Color.magenta);
            var c = Prim.Part(root, Prim.Cube, Vector3.zero, Vector3.one, Color.cyan);
            Assert.AreSame(a.GetComponent<Renderer>().sharedMaterial, b.GetComponent<Renderer>().sharedMaterial);
            Assert.AreNotSame(a.GetComponent<Renderer>().sharedMaterial, c.GetComponent<Renderer>().sharedMaterial);
        }

        [Test] public void EmissiveParts_UseTheGlowMaterial()
        {
            var root = new GameObject("t").transform;
            var lit = Prim.Part(root, Prim.Cube, Vector3.zero, Vector3.one, Color.white); var glow = Prim.Part(root, Prim.Cube, Vector3.zero, Vector3.one, Color.white, default(Vector3), true);
            Assert.AreNotSame(lit.GetComponent<Renderer>().sharedMaterial, glow.GetComponent<Renderer>().sharedMaterial);
        }

        [Test] public void TexturedParts_FallBackToFlatColourWhenAnEraHasNoTexture()
        {
            Prim.Era = 3; var root = new GameObject("t").transform;
            var part = Prim.PartT(root, Prim.Cube, Vector3.zero, Vector3.one, "feather", Color.green);
            Assert.IsNull(part.GetComponent<Renderer>().sharedMaterial.mainTexture); Assert.AreEqual(Color.green, part.GetComponent<Renderer>().sharedMaterial.color);
        }

        [Test] public void CavemanEra_UsesItsGeneratedTextures()
        {
            Prim.Era = 0; var root = new GameObject("t").transform; var part = Prim.PartT(root, Prim.Cube, Vector3.zero, Vector3.one, "feather", Color.green);
            Assert.IsNotNull(part.GetComponent<Renderer>().sharedMaterial.mainTexture);
        }

        [Test] public void EraZeroTextures_AllExistAndTile()
        {
            foreach (var slot in new[] { "feather", "plumage", "skin", "hide", "scales", "membrane", "bone" })
            {
                var t = Resources.Load<Texture2D>("Art/e0_" + slot); Assert.IsNotNull(t, slot); Assert.AreEqual(TextureWrapMode.Repeat, t.wrapMode, slot);
                Assert.GreaterOrEqual(t.width, 256, slot);
            }
        }

        [Test] public void RequiredMaterials_AreInResources()
        {
            foreach (var n in new[] { "Flat", "Glow", "Sky", "FlatGhost", "GlowGhost" }) Assert.IsNotNull(Resources.Load<Material>(n), n);
        }

        static int Textured(Transform t) { return t.GetComponentsInChildren<Renderer>().Count(r => r.sharedMaterial != null && r.sharedMaterial.mainTexture != null); }

        [Test] public void EveryEra_HasTexturedModels_ForThePlayerAndTheBoss()
        {
            for (int e = 0; e < 7; e++)
            {
                var era = Sim.Era(e);
                var player = era.PlayerModel(); Assert.Greater(Textured(player), 1, "era " + e + " player"); Object.DestroyImmediate(player.gameObject);
                var boss = ContentDb.Bosses.Get(era.BossId).Model(); Assert.Greater(Textured(boss), 2, "era " + e + " boss"); Object.DestroyImmediate(boss.gameObject);
            }
        }

        [Test] public void AircraftEnemies_AreTexturedButKeepTheirTint()
        {
            for (int e = 2; e < 7; e++)
            {
                var tint = new Color(0.9f, 0.3f, 0.2f); var enemy = Sim.Era(e).EnemyModel(tint);
                var textured = enemy.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial.mainTexture != null).ToList();
                Assert.Greater(textured.Count, 2, "era " + e); foreach (var r in textured) Assert.Less(r.sharedMaterial.color.b, 0.8f, "tint survives on era " + e);
                Object.DestroyImmediate(enemy.gameObject);
            }
        }

        [Test] public void Ghost_MakesAModelTranslucent_AndLeavesTheSharedMaterialsAlone()
        {
            var root = new GameObject("t").transform;
            var lit = Prim.Part(root, Prim.Cube, Vector3.zero, Vector3.one, Color.red); var glow = Prim.Part(root, Prim.Cube, Vector3.zero, Vector3.one, Color.cyan, default(Vector3), true);
            var other = Prim.Part(null, Prim.Cube, Vector3.zero, Vector3.one, Color.red);
            var before = other.GetComponent<Renderer>().sharedMaterial;
            Prim.Ghost(root, 0.5f, 0.8f);
            var l = lit.GetComponent<Renderer>().sharedMaterial; var g = glow.GetComponent<Renderer>().sharedMaterial;
            Assert.AreEqual(0.5f, l.color.a, 0.01f); Assert.AreEqual(0.8f, g.color.a, 0.01f);
            Assert.AreEqual(Color.red.r, l.color.r, 0.01f, "keeps its colour"); Assert.AreEqual(3000, l.renderQueue, "drawn with the transparent objects");
            Assert.AreSame(before, other.GetComponent<Renderer>().sharedMaterial, "other models are unaffected"); Assert.AreEqual(1f, before.color.a);
        }

        [Test] public void ShotsAndPickups_AreBuildable()
        {
            Assert.IsNotNull(Prim.Shot(Color.red, 0.3f, true)); Assert.IsNotNull(Prim.PickupModel());
        }

        [UnityTest] public IEnumerator Models_NeverKeepPhysicsColliders()
        {
            var m = Sim.Era(0).PlayerModel(); var boss = ContentDb.Bosses.Get("thunderbird").Model();
            yield return null;
            Assert.AreEqual(0, m.GetComponentsInChildren<Collider>().Length); Assert.AreEqual(0, boss.GetComponentsInChildren<Collider>().Length);
        }
    }

    public class UvMapperTests
    {
        [Test] public void Mesh_HasOneUvPerVertex()
        {
            foreach (var t in new[] { PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Capsule, PrimitiveType.Cylinder })
            { var m = UvMapper.Get(t, new Vector3(2, 1, 3), 2f); Assert.AreEqual(m.vertexCount, m.uv.Length, t.ToString()); }
        }

        [Test] public void SameInputs_ReuseTheCachedMesh()
        {
            Assert.AreSame(UvMapper.Get(PrimitiveType.Cube, new Vector3(1, 2, 3), 2f), UvMapper.Get(PrimitiveType.Cube, new Vector3(1, 2, 3), 2f));
            Assert.AreNotSame(UvMapper.Get(PrimitiveType.Cube, new Vector3(1, 2, 3), 2f), UvMapper.Get(PrimitiveType.Cube, new Vector3(1, 2, 4), 2f));
        }

        [Test] public void BiggerParts_RepeatTheTextureMoreOften()
        {
            float Max(Mesh m) { return m.uv.Max(u => Mathf.Max(u.x, u.y)); }
            Assert.Greater(Max(UvMapper.Get(PrimitiveType.Cube, new Vector3(8, 8, 8), 2f)), Max(UvMapper.Get(PrimitiveType.Cube, new Vector3(2, 2, 2), 2f)));
        }

        [Test] public void LargerTile_MeansFewerRepeats()
        {
            float Max(Mesh m) { return m.uv.Max(u => Mathf.Max(u.x, u.y)); }
            Assert.Less(Max(UvMapper.Get(PrimitiveType.Cube, new Vector3(6, 6, 6), 3f)), Max(UvMapper.Get(PrimitiveType.Cube, new Vector3(6, 6, 6), 1f)));
        }
    }

    public class SceneryTests
    {
        GameObject camGo, sunGo;
        [SetUp] public void SetUp()
        {
            Sim.Setup(); camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 40; sunGo = new GameObject("sun");
            Services.Register(new GameView { Cam = cam, Sun = sunGo.AddComponent<Light>() });
        }
        [TearDown] public void TearDown()
        {
            foreach (var s in Object.FindObjectsByType<SceneryRenderer>(FindObjectsSortMode.None)) Object.DestroyImmediate(s.gameObject);
            foreach (var q in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (q != null && q.name == "Quad") Object.DestroyImmediate(q.gameObject);
            Object.DestroyImmediate(camGo); Object.DestroyImmediate(sunGo); Sim.TearDown();
        }

        [Test] public void EveryEra_BuildsAPrefilledBackdrop()
        {
            foreach (var era in ContentDb.Eras)
            {
                var s = SceneryRenderer.Build(era);
                Assert.Greater(s.GetComponentsInChildren<Renderer>().Length, 10, era.Id);
                Assert.IsNotNull(GameObject.Find(era.Look != null ? "PaintedSky" : "Quad"), "sky " + era.Id);
                Object.DestroyImmediate(s.gameObject);
                foreach (var q in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (q != null && (q.name == "Quad" || q.name == "PaintedSky" || q.name == "Sun" || q.name == "SunRays")) Object.DestroyImmediate(q.gameObject);
            }
        }

        [Test] public void GroundedEras_GetAFloor_SpaceDoesNot()
        {
            var ground = SceneryRenderer.Build(Sim.Era(0));       // the painted Stone Age lays seamless ground tiles instead of one long floor block
            var tiles = ground.GetComponentsInChildren<Transform>().Count(t => t.name == "Ground");
            var space = SceneryRenderer.Build(Sim.Era(5)); var none = space.GetComponentsInChildren<Renderer>().Count(r => r.transform.localScale.x >= 99f);
            Assert.Greater(tiles, 2, "ground tiles cover the floor"); Assert.AreEqual(0, none);
            var tops = ground.GetComponentsInChildren<Transform>().Where(t => t.name == "Ground").Select(t => t.position.y).Distinct().Count();
            Assert.AreEqual(1, tops, "every tile sits on the same floor line, so they join up");
        }

        [Test] public void Era_ColoursTheSunAndSky()
        {
            var before = Services.Get<GameView>().Sun.color; SceneryRenderer.Build(Sim.Era(6));
            Assert.AreNotEqual(before, Services.Get<GameView>().Sun.color);
        }
    }
}
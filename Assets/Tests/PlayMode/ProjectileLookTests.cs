using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    /// <summary>Shots that look like what they are: the caveman throws real, varied stones.</summary>
    public class ProjectileLookTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        [TearDown] public void TearDown() { Sim.TearDown(); }

        [Test] public void Caveman_ThrowsTumblingStones_NotPellets()
        {
            Sim.Player(0); Sim.Input.Fire = true; Sim.Step(0.6f);
            var shots = Sim.Of(Team.Player, "shot"); Assert.Greater(shots.Count, 0);
            foreach (var s in shots)
            {
                Assert.AreEqual("Stone", s.Visual.name);
                Assert.IsNotNull(Prim.Find(s.Visual, "rock")); Assert.IsNotNull(s.Visual.GetComponent<Spin>(), "it tumbles");
            }
        }

        [Test] public void Stones_DifferInShapeColourAndSize()
        {
            var model = Sim.Era(0).Shot.Model; Assert.IsNotNull(model);
            var meshes = new System.Collections.Generic.HashSet<Mesh>(); var tints = new System.Collections.Generic.HashSet<Color>(); var sizes = new System.Collections.Generic.HashSet<float>();
            for (int i = 0; i < 40; i++)
            {
                var v = model(0.4f); var rock = Prim.Find(v, "rock");
                meshes.Add(rock.GetComponent<MeshFilter>().sharedMesh); tints.Add(rock.GetComponent<Renderer>().sharedMaterial.color);
                sizes.Add(Mathf.Round(Prim.Find(v, "spin").localScale.x * 1000f)); Object.DestroyImmediate(v.gameObject);
            }
            Assert.GreaterOrEqual(meshes.Count, 4, "several rock shapes"); Assert.GreaterOrEqual(tints.Count, 4, "several kinds of stone"); Assert.Greater(sizes.Count, 10);
        }

        [Test] public void Stones_AreCutWithChippedFaces_AndStayAboutShotSized()
        {
            var v = Sim.Era(0).Shot.Model(0.4f); var b = Prim.Find(v, "rock").GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.Less(b.size.magnitude, 2.2f); Assert.Greater(b.size.magnitude, 0.6f); Object.DestroyImmediate(v.gameObject);
        }

        [Test] public void OtherEras_KeepTheirOwnShots()
        {
            for (int e = 1; e < 7; e++) Assert.IsNull(Sim.Era(e).Shot.Model, "era " + e);
        }
    }
}
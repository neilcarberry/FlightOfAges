using System.Linq;
using NUnit.Framework;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    /// <summary>The sculpted Stone Age hero: what the animations and the art depend on.</summary>
    public class CavemanTests
    {
        Transform model;
        [SetUp] public void SetUp() { Sim.TearDown(); Sim.Setup(); model = Sim.Era(0).PlayerModel(); }
        [TearDown] public void TearDown() { if (model != null) Object.DestroyImmediate(model.gameObject); Sim.TearDown(); }

        [Test] public void HasEveryPivotTheRigsAnimate()
        {
            foreach (var n in new[] { "pose", "head", "wingL", "wingR", "legL", "legR" }) Assert.IsNotNull(Prim.Find(model, n), n);
            Assert.AreEqual(-84f, Mathf.DeltaAngle(0f, Prim.Find(model, "pose").localEulerAngles.z), 0.01f, "flies prone");
        }

        [Test] public void IsSculpted_NotBuiltFromBoxes()
        {
            var filters = model.GetComponentsInChildren<MeshFilter>();
            Assert.Greater(filters.Length, 60);
            Assert.IsFalse(filters.Any(f => f.sharedMesh != null && (f.sharedMesh.name.StartsWith("Cube") || f.sharedMesh.name.StartsWith("Sphere"))), "no primitive boxes or balls");
            Assert.Greater(filters.Sum(f => f.sharedMesh.vertexCount), 8000, "smooth, detailed meshes");
        }

        [Test] public void EachArmCarriesAFullWingOfFeathers()
        {
            foreach (var w in new[] { "wingL", "wingR" })
                Assert.GreaterOrEqual(Prim.Find(model, w).GetComponentsInChildren<Transform>().Count(t => t.name == "feather" || t.name == "primary"), 14, w);
        }

        [Test] public void WearsTexturedHairPeltAndLeather()
        {
            var textured = model.GetComponentsInChildren<Renderer>().Where(r => r.sharedMaterial.mainTexture != null).Select(r => r.sharedMaterial.mainTexture.name).Distinct().ToList();
            foreach (var slot in new[] { "e0_hair", "e0_pelt", "e0_leather", "e0_quill", "e0_skin" }) CollectionAssert.Contains(textured, slot);
        }

        [Test] public void StaysTheSameSizeAsBefore_SoHitboxesStillFit()
        {
            var b = new Bounds(model.position, Vector3.zero); foreach (var r in model.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            Assert.Less(b.size.x, 3.4f); Assert.Less(b.size.y, 2.4f);
        }

        [Test] public void RebuildingReusesTheMeshes()
        {
            var again = Sim.Era(0).PlayerModel();
            Assert.AreSame(Prim.Find(model, "head").GetComponentInChildren<MeshFilter>().sharedMesh, Prim.Find(again, "head").GetComponentInChildren<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(again.gameObject);
        }
    }
}
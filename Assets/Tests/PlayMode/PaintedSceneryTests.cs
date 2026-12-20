using System.Collections;
using System.Linq;
using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Game;
using SkyAges.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkyAges.Tests
{
    /// <summary>The Stone Age's painted look, through the real game wiring.</summary>
    public class PaintedSceneryTests
    {
        GameFlow flow;
        [SetUp] public void SetUp() { Sim.TearDown(); Bootstrap.Shutdown(); flow = Bootstrap.Start(new DebugArgs { ForceMemorySave = true }); }
        [TearDown] public void TearDown() { Bootstrap.Shutdown(); }

        static Camera Cam { get { return Services.Get<GameView>().Cam; } }

        static string Report(string kind)
        {
            var objs = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == kind).ToList();
            return kind + " x" + objs.Count + ": " + string.Join("; ", objs.Take(4).Select(o =>
            {
                var r = o.GetComponentInChildren<Renderer>(); if (r == null) return "no renderer";
                var b = r.bounds; var lo = Cam.WorldToViewportPoint(new Vector3(b.center.x, b.min.y, b.center.z)); var hi = Cam.WorldToViewportPoint(new Vector3(b.center.x, b.max.y, b.center.z));
                return "x=" + b.center.x.ToString("F0") + " z=" + b.center.z.ToString("F0") + " vp y " + lo.y.ToString("F2") + ".." + hi.y.ToString("F2") + " vis=" + r.isVisible + " en=" + r.enabled;
            }).ToArray());
        }

        static bool OnScreen(string kind, float minTop)
        {
            return Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == kind).Any(o =>
            {
                var r = o.GetComponentInChildren<Renderer>(); if (r == null) return false; var b = r.bounds;
                var hi = Cam.WorldToViewportPoint(new Vector3(b.center.x, b.max.y, b.center.z)); var x0 = Cam.WorldToViewportPoint(b.min).x; var x1 = Cam.WorldToViewportPoint(b.max).x;
                return hi.y > minTop && hi.y < 1.2f && x1 > 0f && x0 < 1f;
            });
        }

        [UnityTest] public IEnumerator TheStoneAge_IsPainted_WithEveryLayerOnScreen()
        {
            flow.StartLevel(0, 1);
            for (float t = 0; t < 20f && flow.Intro != null && !flow.Intro.Done; t += Time.unscaledDeltaTime) yield return null;     // after the leap, when the ground is back up
            yield return null;
            Assert.IsTrue(ModernScenery.Available, "the scenery materials exist");
            Assert.IsNotNull(GameObject.Find("PaintedSky")); Assert.IsNotNull(GameObject.Find("PostFX"));
            foreach (var k in new[] { "Ridge", "HillRow", "Tree", "Ground", "Fern", "CloudSoft" })
                Assert.IsTrue(OnScreen(k, k == "Ridge" || k == "CloudSoft" ? 0.25f : k == "Tree" ? 0.1f : -0.2f), Report(k));
        }

        [UnityTest] public IEnumerator OtherEras_KeepTheSimpleLook()
        {
            flow.StartLevel(2, 0); yield return null;
            Assert.IsNull(GameObject.Find("PaintedSky")); Assert.IsNull(GameObject.Find("PostFX"));
            flow.StartLevel(0, 0); yield return null; Assert.IsNotNull(GameObject.Find("PaintedSky"));
            flow.StartLevel(3, 0); yield return null; yield return null; Assert.IsNull(GameObject.Find("PaintedSky"), "switching eras removes the painted sky");
        }
    }
}
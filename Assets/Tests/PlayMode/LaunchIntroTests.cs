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
    /// <summary>The caveman's opening leap: running off a rock, crag, hill or mountain, each higher than the last.</summary>
    public class LaunchIntroTests
    {
        [SetUp] public void SetUp() { Sim.Setup(); }
        static readonly System.Collections.Generic.List<LaunchIntro> made = new System.Collections.Generic.List<LaunchIntro>();
        [TearDown] public void TearDown() { foreach (var i in made) i.Dispose(); made.Clear(); Sim.TearDown(); }

        static LaunchIntro Start(int level)
        {
            var player = Sim.Player(0, false); var intro = new LaunchIntro(Sim.Era(0), level, player); World.Instance.AddSystem(intro); made.Add(intro); return intro;
        }

        [Test] public void EveryLevelOfTheFirstEra_HasALaunch_EachHigherThanTheLast()
        {
            var era = Sim.Era(0); float last = 0f;
            for (int l = 0; l < era.Levels; l++)
            {
                var d = era.Launch(l); Assert.IsFalse(string.IsNullOrEmpty(d.Name)); Assert.Greater(d.Height, last, "level " + (l + 1) + " is higher"); last = d.Height;
            }
            StringAssert.Contains("rock", era.Launch(0).Name); StringAssert.Contains("hill", era.Launch(1).Name); StringAssert.Contains("mountain", era.Launch(2).Name); StringAssert.Contains("snowy", era.Launch(3).Name);
            Assert.AreEqual(LaunchStyle.Snow, era.Launch(3).Style);
        }

        [Test] public void OtherEras_JustStart() { for (int i = 1; i < 7; i++) Assert.IsNull(Sim.Era(i).Launch, "era " + i); }

        [Test] public void ItStartsWithTheCavemanStandingOnTheTop_AndTheGroundFarBelow()
        {
            var intro = Start(1); var p = Run.Player;
            Assert.IsTrue(Arena.Intro); Assert.AreEqual(15f, Arena.GroundDrop); Assert.AreEqual(0f, Arena.Scroll, "standing still on a hill");
            float feet = p.Pos.y - 0.98f; Assert.AreEqual(intro.Cliff.position.y, feet, 0.05f, "feet on the top");
            Assert.Less(p.Pos.x, -Arena.HalfW * 0.6f - 2f, "starting at the back of it"); Assert.IsNotNull(intro.Cliff);
        }

        [Test] public void HeRunsAlongTheTop_LegsSwinging_ThenOffTheEdge()
        {
            var intro = Start(0); var p = Run.Player; float x0 = p.Pos.x; var leg = Prim.Find(p.Visual, "legL");
            Sim.Step(0.3f); Assert.Greater(p.Pos.x, x0 + 1f, "running"); Assert.Less(p.Pos.y, 0f, "still on the ground"); Assert.AreEqual(0f, intro.Fell);
            float swing = 0f; for (int i = 0; i < 30; i++) { Sim.Frame(); swing = Mathf.Max(swing, Mathf.Abs(Mathf.DeltaAngle(0, leg.localEulerAngles.z))); }
            Assert.Greater(swing, 15f, "legs are moving");
            Sim.Step(1.2f); Assert.Greater(intro.Fell, 0f, "he has left the edge");
        }

        [Test] public void TheCaveman_StandsUprightWhileRunning_AndLaysFlatForFlight()
        {
            var intro = Start(1); var p = Run.Player; var pose = Prim.Find(p.Visual, "pose");
            Sim.Step(0.3f); Assert.AreEqual(0f, Mathf.DeltaAngle(0, pose.localEulerAngles.z), 1f, "upright");
            Sim.Step(4f); Assert.IsTrue(intro.Done); Assert.AreEqual(-84f, Mathf.DeltaAngle(0, pose.localEulerAngles.z), 1f, "flying pose");
        }

        [UnityTest] public IEnumerator AfterTheLeap_TheGroundHasRisenToItsNormalPlace_AndYouAreFlying()
        {
            Arena.Scroll = 4.5f; var intro = Start(1); var p = Run.Player; float guard = 0; while (!intro.Done && guard < 20f) { Sim.Step(0.02f); guard += 0.02f; } yield return null;
            Assert.IsTrue(intro.Done); Assert.IsFalse(Arena.Intro); Assert.AreEqual(0f, Arena.GroundDrop); Assert.AreEqual(Sim.Era(0).ScrollSpeed, Arena.Scroll, 0.01f);
            Assert.Less(Mathf.Abs(p.Pos.y), 2.1f); Assert.Greater(p.Pos.y - (-Arena.HalfH + 1.2f), 3f, "well above the ground, with room to react");
            Assert.AreEqual(5f, p.Get<Health>().Hp); Assert.IsFalse(p.Get<ModelRig>().Locked); Assert.AreEqual(0f, p.Get<Health>().Invuln, "no blinking after the leap");
            Assert.IsNotNull(intro.Cliff, "the place you jumped from does not pop out of existence"); Assert.IsFalse(intro.GoneFromView);
            float x0 = intro.Cliff.position.x; Sim.Step(0.5f); Assert.Less(intro.Cliff.position.x, x0 - 1f, "it scrolls away with the world");
            guard = 0; while (!intro.GoneFromView && guard < 30f) { Sim.Step(0.05f); guard += 0.05f; } yield return null; Assert.IsTrue(intro.GoneFromView, "and is removed once it has left the screen");
        }

        [Test] public void TheHigherThePlace_TheLongerTheFall()
        {
            float[] times = new float[6];
            for (int l = 0; l < 6; l++)
            {
                Sim.Setup(); var intro = Start(l); float t = 0; while (!intro.Done && t < 30f) { Sim.Step(0.05f); t += 0.05f; } times[l] = t; Assert.IsTrue(intro.Done, "level " + (l + 1));
            }
            for (int l = 1; l < 6; l++) Assert.Greater(times[l], times[l - 1] - 0.01f, "level " + (l + 1) + " takes longer than " + l);
            Assert.Greater(times[5], times[0] + 1.2f, "a mountain is a much longer fall than a rock"); Assert.Less(times[5], 9f, "but never a chore");
        }

        [Test] public void TheGroundRisesSmoothly_NeverJumpingBackwards()
        {
            var intro = Start(2); float last = Arena.GroundDrop; int frames = 0;
            while (!intro.Done && frames++ < 1000) { Sim.Frame(); Assert.LessOrEqual(Arena.GroundDrop, last + 0.0001f); last = Arena.GroundDrop; }
            Assert.IsTrue(intro.Done); Assert.AreEqual(0f, Arena.GroundDrop);
        }

        [Test] public void TheModelNeverBlinks_DuringOrAfterTheLeap()
        {
            var intro = Start(3); var p = Run.Player; var rend = p.Visual.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < 400 && !intro.Done; i++) { Sim.Frame(); foreach (var r in rend) Assert.IsTrue(r.enabled, "frame " + i); }
            for (int i = 0; i < 30; i++) { Sim.Frame(); foreach (var r in rend) Assert.IsTrue(r.enabled, "after, frame " + i); }
        }

        [Test] public void YouAreNotInControl_OrShooting_OrHurt_WhileItPlays()
        {
            var intro = Start(3); var p = Run.Player; Sim.Input.Fire = true; Sim.Input.MoveV = new Vector2(-1, 1); Sim.Step(1.5f);
            Assert.AreEqual(0, Sim.Of(Team.Player, "shot").Count, "no shooting"); Assert.AreEqual(5f, p.Get<Health>().Hp); Assert.IsFalse(intro.Done);
        }

        [Test] public void FlappingSkipsIt_ByPlayingItFast()
        {
            var intro = Start(3); Sim.Step(0.7f); Assert.IsFalse(intro.Done);
            Sim.Input.Flap = true; Sim.Frame(); Sim.Input.Flap = false; float t = 0; while (!intro.Done && t < 4f) { Sim.Step(0.05f); t += 0.05f; }
            Assert.IsTrue(intro.Done); Assert.Less(t, 2.5f, "the 44 unit fall took well under a normal playthrough");
        }

        [UnityTest] public IEnumerator Dispose_LeavesNothingBehind()
        {
            var intro = Start(3); Sim.Step(1.5f); intro.Dispose(); yield return null;
            Assert.IsFalse(Arena.Intro); Assert.AreEqual(0f, Arena.GroundDrop); Assert.IsTrue(intro.Cliff == null);
        }

        [Test] public void EveryStyleOfPlace_CanBeBuilt()
        {
            for (int l = 0; l < 6; l++) { var c = LaunchCliff.Build(Sim.Era(0).Launch(l), -8f, -1.5f);
                int verts = c.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh != null ? m.sharedMesh.vertexCount : 0);
                Assert.Greater(verts, 300, "level " + (l + 1)); Object.DestroyImmediate(c.gameObject); }
        }
    }

    /// <summary>The same thing through the real game flow.</summary>
    public class LaunchFlowTests
    {
        GameFlow flow;
        [SetUp] public void SetUp() { Sim.TearDown(); Bootstrap.Shutdown(); flow = Bootstrap.Start(new DebugArgs { ForceMemorySave = true }); }
        [TearDown] public void TearDown() { Bootstrap.Shutdown(); }

        [Test] public void FirstEraLevels_BeginWithALeap_AndAnnounceWhereFrom()
        {
            flow.StartLevel(0, 0); Assert.IsNotNull(flow.Intro); Assert.IsTrue(Arena.Intro); StringAssert.Contains("big rock", flow.BannerSub);
            flow.StartLevel(0, 2); StringAssert.Contains("mountain", flow.BannerSub); Assert.AreEqual(28f, Arena.GroundDrop);
            flow.StartLevel(0, 3); Assert.AreEqual("Boss level!", flow.BannerSub); Assert.IsNotNull(flow.Intro, "even the boss level begins with the leap");
        }

        [Test] public void OtherEras_HaveNoLeap() { flow.StartLevel(1, 0); Assert.IsNull(flow.Intro); Assert.IsFalse(Arena.Intro); }

        [UnityTest] public IEnumerator RestartingOrLeaving_ClearsTheLeapState()
        {
            flow.StartLevel(0, 3); var leap = flow.Intro; flow.ShowMenu(); yield return null; Assert.IsTrue(leap.Cliff == null); Assert.IsFalse(Arena.Intro); Assert.AreEqual(0f, Arena.GroundDrop); Assert.IsNull(flow.Intro);
        }

        [UnityTest] public IEnumerator TheLevelOnlyStartsOnceTheLeapIsOver()
        {
            Time.timeScale = 5f; flow.StartLevel(0, 1); float t = 0;
            while (!flow.Intro.Done && t < 20f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(flow.Intro.Done); Assert.AreEqual(0f, flow.LevelTime, 0.5f, "the level clock did not run during the leap");
            Assert.AreEqual(0, Sim.Of(Team.Enemy, "enemy").Count, "no enemies during the leap");
            t = 0; while (t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.Greater(Sim.Of(Team.Enemy, "enemy").Count, 0, "then the waves begin");
        }
    }
}
using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// The opening of a level: the player runs along the top of a high place (a rock, a hill, a mountain), leaps off and
    /// falls until the ground rises up to meet them, pulling out into normal flight. The higher the place, the longer
    /// the fall. Flap to skip it (it just plays fast). While it runs nothing else in the level happens.
    /// </summary>
    public class LaunchIntro : ISystem, System.IDisposable
    {
        public bool RunsWhilePaused { get { return false; } }
        public bool Done { get; private set; }
        public float Fell { get; private set; }
        public Transform Cliff { get { return cliff; } }
        public bool GoneFromView { get { return Done && cliff == null && clouds.Count == 0; } }
        public LaunchDef Def { get; private set; }
        public int CloudCount { get { return clouds.Count; } }

        const float FallAccel = 16f, TopSpeed = 26f, BrakeAccel = 20f, HopTime = 0.5f, TurnTime = 0.7f, RunSpeed = 4.2f, SkipSpeed = 8f;
        const float StandTop = -1.5f, FeetBelowPivot = 0.98f;          // cliff top at the start, and how far below its centre the caveman's feet are

        readonly Entity p; readonly float startX, edgeX, finalX, finalScroll, runTime;
        Transform cliff; readonly Transform pose, head, legL, legR, wingL, wingR; readonly List<Cloud> clouds = new List<Cloud>();
        float t, air; bool fast;

        class Cloud { public Transform T; public float Z; }

        public LaunchIntro(EraDef era, int level, Entity player)
        {
            Def = era.Launch(level); p = player; finalScroll = Arena.Scroll;
            finalX = p.Pos.x; edgeX = finalX - 1.3f;
            startX = Mathf.Max(-Arena.HalfW + 0.9f, edgeX - 4.5f); runTime = (edgeX - startX) / RunSpeed;
            pose = Prim.Find(p.Visual, "pose"); head = Prim.Find(p.Visual, "head");
            legL = Prim.Find(p.Visual, "legL"); legR = Prim.Find(p.Visual, "legR"); wingL = Prim.Find(p.Visual, "wingL"); wingR = Prim.Find(p.Visual, "wingR");
            Arena.Intro = true; Arena.GroundDrop = Def.Height; Arena.Scroll = 0f;
            cliff = LaunchCliff.Build(Def, edgeX, StandTop);
            bool painted = era.Look != null && ModernScenery.Available;
            for (int i = 0; i < Mathf.Max(2, Mathf.RoundToInt(Def.Height / (painted ? 6f : 3f))); i++) clouds.Add(NewCloud(Random.Range(-14f, 22f)));
            var rig = p.Get<ModelRig>(); if (rig != null) rig.Locked = true;
            Place(0f);
        }

        Cloud NewCloud(float y)
        {
            float z = Random.Range(4f, 38f), f = (Arena.CamDist + z) / Arena.CamDist;
            Transform root; var c = Color.Lerp(Run.Era != null ? Run.Era.SkyBottom : Color.white, Color.white, 0.75f);
            var look = Run.Era != null ? Run.Era.Look : null;
            if (look != null && ModernScenery.Available)
            {
                z = Random.Range(14f, 60f); f = (Arena.CamDist + z) / Arena.CamDist;
                root = ModernScenery.CloudPiece(new Color(1f, 0.96f, 0.91f), Color.Lerp(look.Horizon, look.SkyMid, 0.6f), Random.Range(0.8f, 1.5f), Random.Range(0, 99999));
                root.name = "FallCloud"; root.position = new Vector3(Random.Range(-Arena.HalfW * f, Arena.HalfW * f), y * f, z);
                return new Cloud { T = root, Z = z };
            }
            root = new GameObject("FallCloud").transform;
            Prim.Part(root, Prim.Sph, Vector3.zero, new Vector3(6f, 1.8f, 3f), c);
            Prim.Part(root, Prim.Sph, new Vector3(2f, 0.3f, 0), new Vector3(4f, 1.7f, 2.5f), c);
            Prim.Part(root, Prim.Sph, new Vector3(-2.1f, 0.2f, 0), new Vector3(4f, 1.4f, 2.5f), c);
            root.localScale = Vector3.one * Random.Range(0.8f, 1.8f);
            root.position = new Vector3(Random.Range(-Arena.HalfW * f, Arena.HalfW * f), y, z);
            return new Cloud { T = root, Z = z };
        }

        public void Tick(float dt)
        {
            if (Done) { Linger(dt); return; }
            if (p == null || !p.Alive) { Finish(); return; }
            var input = Services.Get<IInputSource>();
            if (!fast && t > 0.5f && input != null && input.FlapPressed) fast = true;      // flap to skip: it plays out quickly
            if (fast) dt *= SkipSpeed;
            t += dt;

            float height = Def.Height;
            if (t < runTime) { Place(0f); AnimateRun(); return; }                           // still running along the top

            air += dt; float rem = height - Fell;
            float v = Mathf.Min(Mathf.Min(TopSpeed, FallAccel * air), Mathf.Sqrt(2f * BrakeAccel * Mathf.Max(rem, 0f)) + 0.5f);
            Fell = Mathf.Min(height, Fell + v * dt);
            Arena.GroundDrop = height - Fell;
            Arena.Scroll = Mathf.Lerp(0f, finalScroll, Mathf.Clamp01(air / 1.2f));
            Place(v); AnimateAir();
            for (int i = 0; i < clouds.Count; i++)                                          // clouds stream past, upward
            {
                var c = clouds[i]; var pos = c.T.position; pos.y += v * dt;
                float f = (Arena.CamDist + c.Z) / Arena.CamDist;
                if (pos.y > Arena.HalfH * f + 6f && height - Fell > 10f) { pos.y = -Arena.HalfH * f - 4f; pos.x = Random.Range(-Arena.HalfW * f, Arena.HalfW * f); }
                c.T.position = pos;
            }
            if (Fell >= height - 0.01f) Finish();
        }

        /// <summary>Position the player and the cliff for the current moment.</summary>
        void Place(float v)
        {
            float cliffTop = StandTop + Fell, y0 = StandTop + FeetBelowPivot;
            if (cliff != null) cliff.position = new Vector3(edgeX, cliffTop, 0f);
            float x, y;
            if (t < runTime) { x = Mathf.Lerp(startX, edgeX, t / runTime); y = y0 + Mathf.Abs(Mathf.Sin(t * 14f)) * 0.07f; }
            else
            {
                float u = Mathf.Clamp01(air / HopTime);
                x = Mathf.Lerp(edgeX, finalX, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(air / 0.9f)));
                float settle = Def.Height > 0f ? Mathf.SmoothStep(0f, 1f, Fell / Def.Height) : 1f;
                y = Mathf.Lerp(y0, 0f, settle) + 0.9f * 4f * u * (1f - u) * (1f - settle);
            }
            p.Pos = new Vector2(x, y);
        }

        void AnimateRun()
        {
            float s = Mathf.Sin(t * 14f) * 42f;
            Pose(0f); if (legL != null) legL.localRotation = Quaternion.Euler(0, 0, s); if (legR != null) legR.localRotation = Quaternion.Euler(0, 0, -s);
            Arms(28f + Mathf.Sin(t * 14f) * 12f);
        }

        void AnimateAir()
        {
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(air / TurnTime));                // he throws himself forward into the flying pose
            Pose(u);
            float kick = (1f - u) * 30f; if (legL != null) legL.localRotation = Quaternion.Euler(0, 0, kick); if (legR != null) legR.localRotation = Quaternion.Euler(0, 0, -kick);
            Arms(Mathf.Lerp(40f, -15f + Mathf.Sin(air * 12f) * 40f, u));                       // arms flung out, then flapping
        }

        void Pose(float u)
        {
            if (pose != null) pose.localEulerAngles = new Vector3(0, 0, -84f * u);
            if (head != null) head.localEulerAngles = new Vector3(0, 0, 84f * u);
        }

        void Arms(float a)
        {
            if (wingL != null) wingL.localRotation = Quaternion.Euler(0, a, 0);
            if (wingR != null) wingR.localRotation = Quaternion.Euler(0, -a, 0);
        }

        void Finish()
        {
            if (Done) return; Done = true;
            Arena.Intro = false; Arena.GroundDrop = 0f; Arena.Scroll = finalScroll;
            if (p != null && p.Alive)
            {
                Pose(1f); if (legL != null) legL.localRotation = Quaternion.identity; if (legR != null) legR.localRotation = Quaternion.identity;
                var rig = p.Get<ModelRig>(); if (rig != null) rig.Locked = false;
                var m = p.Get<FlightMotor>(); if (m != null) m.Vy = -1f;
                p.Pos = new Vector2(finalX, Mathf.Clamp(p.Pos.y, -2f, 2f));
                var hp = p.Get<Health>(); if (hp != null) hp.Invuln = 0f;            // no blinking: nothing can reach you this early anyway
            }
        }

        /// <summary>After the leap the place you jumped from (and the clouds you fell through) scroll away with the world instead of vanishing.</summary>
        void Linger(float dt)
        {
            float dx = Arena.Scroll * dt;
            if (cliff != null)
            {
                cliff.position += new Vector3(-dx, 0f, 0f);
                if (cliff.position.x < -Arena.HalfW - 3f) { Object.Destroy(cliff.gameObject); cliff = null; }
            }
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                var c = clouds[i]; if (c.T == null) { clouds.RemoveAt(i); continue; }
                c.T.position += new Vector3(-dx, 0f, 0f);
                float f = (Arena.CamDist + c.Z) / Arena.CamDist;
                if (c.T.position.x < -Arena.HalfW * f - 12f || c.T.position.y > Arena.HalfH * f + 12f || c.T.position.y < -Arena.HalfH * f - 12f) { Object.Destroy(c.T.gameObject); clouds.RemoveAt(i); }
            }
        }

        void Cleanup()
        {
            if (cliff != null) Object.Destroy(cliff.gameObject);
            foreach (var c in clouds) if (c.T != null) Object.Destroy(c.T.gameObject);
            clouds.Clear();
        }

        public void Dispose() { Cleanup(); if (!Done) { Done = true; Arena.Intro = false; Arena.GroundDrop = 0f; } }
    }
}

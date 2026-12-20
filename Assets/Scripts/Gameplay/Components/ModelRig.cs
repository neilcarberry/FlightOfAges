using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Animates a model by named child pivots: "wingL"/"wingR" flap, "prop" spins, "wing" sways, and the whole
    /// visual banks with vertical speed. Models opt in simply by naming their parts.
    /// </summary>
    /// <summary>Put on a model's root to set how it flaps when the rig flaps it automatically (a big pterosaur beats slowly).</summary>
    public class FlapStyle : MonoBehaviour, IPoolSafe { public float Rate = 12f, Amp = 35f, Glide; }

    public class ModelRig : EntityComponent
    {
        public bool AutoFlap, YAxisFlap;                // enemies flap on their own; the player drives Flap manually
        public float FlapRate = 12f, FlapAmp = 35f, Flap, Glide;
        public float TiltFactor = 4f, TiltMax = 30f, PropSpin = 1500f;
        public bool Level;                              // suppress banking (dashing)
        public bool Locked;                             // something else (e.g. the top-down view) is posing the model
        Transform wl, wr, wing, prop; float t, phase;

        public override void OnStart()
        {
            wl = Prim.Find(E.Visual, "wingL"); wr = Prim.Find(E.Visual, "wingR");
            wing = Prim.Find(E.Visual, "wing"); prop = Prim.Find(E.Visual, "prop");
            phase = Random.value * 6f;
            var style = E.Visual.GetComponent<FlapStyle>(); if (style != null && AutoFlap) { FlapRate = style.Rate; FlapAmp = style.Amp; Glide = style.Glide; }
        }

        public override void Tick(float dt)
        {
            t += dt;
            float a = AutoFlap ? Mathf.Sin(t * FlapRate + phase) * FlapAmp : Flap;
            if (AutoFlap && Glide > 0f)                                         // soar: every few seconds hold the wings out for a moment
            {
                float cycle = Mathf.Repeat(t + phase, 3.2f);
                if (cycle < Glide) a = Mathf.Lerp(a, 6f, Mathf.Clamp01(Mathf.Min(cycle, Glide - cycle) * 4f));
            }
            if (wl != null) wl.localRotation = YAxisFlap ? Quaternion.Euler(0, a, 0) : Quaternion.Euler(a, 0, 0);
            if (wr != null) wr.localRotation = YAxisFlap ? Quaternion.Euler(0, -a, 0) : Quaternion.Euler(-a, 0, 0);
            if (wing != null) wing.localRotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 3f, 0, 0);
            if (prop != null) prop.Rotate(PropSpin * dt, 0, 0);
            if (TiltFactor > 0 && !Locked) E.Visual.rotation = Quaternion.Euler(0, 0, Level ? 0 : Mathf.Clamp(E.Vel.y * TiltFactor, -TiltMax, TiltMax));
        }
    }
}
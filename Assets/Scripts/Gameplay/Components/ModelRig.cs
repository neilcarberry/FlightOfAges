using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Animates a model by named child pivots: "wingL"/"wingR" flap, "prop" spins, "wing" sways, and the whole
    /// visual banks with vertical speed. Models opt in simply by naming their parts.
    /// </summary>
    public class ModelRig : EntityComponent
    {
        public bool AutoFlap, YAxisFlap;                // enemies flap on their own; the player drives Flap manually
        public float FlapRate = 12f, FlapAmp = 35f, Flap;
        public float TiltFactor = 4f, TiltMax = 30f, PropSpin = 1500f;
        public bool Level;                              // suppress banking (dashing)
        public bool Locked;                             // something else (e.g. the top-down view) is posing the model
        Transform wl, wr, wing, prop; float t, phase;

        public override void OnStart()
        {
            wl = Prim.Find(E.Visual, "wingL"); wr = Prim.Find(E.Visual, "wingR");
            wing = Prim.Find(E.Visual, "wing"); prop = Prim.Find(E.Visual, "prop");
            phase = Random.value * 6f;
        }

        public override void Tick(float dt)
        {
            t += dt;
            float a = AutoFlap ? Mathf.Sin(t * FlapRate + phase) * FlapAmp : Flap;
            if (wl != null) wl.localRotation = YAxisFlap ? Quaternion.Euler(0, a, 0) : Quaternion.Euler(a, 0, 0);
            if (wr != null) wr.localRotation = YAxisFlap ? Quaternion.Euler(0, -a, 0) : Quaternion.Euler(-a, 0, 0);
            if (wing != null) wing.localRotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 3f, 0, 0);
            if (prop != null) prop.Rotate(PropSpin * dt, 0, 0);
            if (TiltFactor > 0 && !Locked) E.Visual.rotation = Quaternion.Euler(0, 0, Level ? 0 : Mathf.Clamp(E.Vel.y * TiltFactor, -TiltMax, TiltMax));
        }
    }
}
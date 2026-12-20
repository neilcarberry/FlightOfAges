using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>
    /// Brings a bird's tail to life. `Fan` feathers spread open and fold, a wave ripples across them and each flutters
    /// on its own; `Chains` (long streamer plumes, a pivot per segment) whip in a wave that travels down their length.
    /// <see cref="Flare"/> throws the tail wide for a moment (a roar, a gale).
    /// </summary>
    public class TailSway : MonoBehaviour
    {
        public Transform Root;                                   // the whole tail, bobs with the wingbeat
        public List<Transform> Fan = new List<Transform>();
        public List<List<Transform>> Chains = new List<List<Transform>>();
        public float Spread = 0.22f, Speed = 1f;
        readonly List<Vector3> fanBase = new List<Vector3>(); readonly List<List<Quaternion>> chainBase = new List<List<Quaternion>>();
        Quaternion rootBase; float t, flare, flareT;

        public void Flare(float seconds) { flareT = Mathf.Max(flareT, seconds); }
        public float FlareAmount { get { return flare; } }

        void Start()
        {
            foreach (var f in Fan) fanBase.Add(f.localEulerAngles);
            foreach (var c in Chains) { var l = new List<Quaternion>(); foreach (var s in c) l.Add(s.localRotation); chainBase.Add(l); }
            if (Root != null) rootBase = Root.localRotation;
        }

        void LateUpdate()
        {
            float dt = GameTime.CosmeticDelta * Speed; t += dt;
            flareT -= dt; flare = Mathf.MoveTowards(flare, flareT > 0 ? 1f : 0f, dt * (flareT > 0 ? 5f : 1.5f));
            if (Root != null) Root.localRotation = rootBase * Quaternion.Euler(0, 0, Mathf.Sin(t * 3.4f) * 4f);

            float open = 1f + Spread * Mathf.Sin(t * 0.8f) + flare * 0.7f;                      // the fan breathes, flares wide
            for (int i = 0; i < Fan.Count; i++)
            {
                var b = fanBase[i]; float yaw = Mathf.DeltaAngle(0f, b.y);
                float wave = Mathf.Sin(t * 2.3f - i * 0.55f) * (5f + flare * 6f);                 // a ripple across the fan
                float flutter = Mathf.Sin(t * 11f + i * 1.7f) * (2.5f + flare * 6f);
                Fan[i].localEulerAngles = new Vector3(b.x + flutter, yaw * open, b.z + wave);
            }
            for (int c = 0; c < Chains.Count; c++)
            {
                var chain = Chains[c]; float side = c % 2 == 0 ? 1f : -1f;
                for (int j = 0; j < chain.Count; j++)
                {
                    float k = (j + 1f) / chain.Count;                                              // the whip grows towards the tip
                    float lift = Mathf.Sin(t * 2.6f - j * 0.75f + c * 1.3f) * (6f + 10f * k) * (1f + flare);
                    float sway = Mathf.Sin(t * 1.7f - j * 0.6f + c * 2.1f) * (4f + 7f * k) * side;
                    chain[j].localRotation = chainBase[c][j] * Quaternion.Euler(0, sway, lift - flare * 6f);
                }
            }
        }
    }
}

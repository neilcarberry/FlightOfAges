using System.Collections.Generic;
using UnityEngine;

namespace SkyAges
{
    /// <summary>Gradient sky, scrolling floor and parallax layers. Pieces sit at different depths, so the
    /// perspective camera makes far ones slide slower: that is the whole "2.5D" effect.</summary>
    public class Scenery : MonoBehaviour
    {
        class Piece { public Transform t; public float x, z, w, r; }
        class Layer
        {
            public int pick, anchor; // anchor: 0 = bottom of view, 1 = anywhere in sky, 2 = on the floor
            public float zMin, zMax, spacing, sMin = 1, sMax = 1, yMin, yMax;
            public Color color; public bool glow; public Theme theme;
            public List<Piece> pieces = new List<Piece>();
        }

        const float CamDist = 22f;
        List<Layer> layers = new List<Layer>();
        Transform sky, floor; EraDef era;

        public static Scenery Build(int eraIndex)
        {
            var go = new GameObject("Scenery");
            var s = go.AddComponent<Scenery>();
            s.Init(eraIndex);
            return s;
        }

        static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, t); }

        void Init(int eraIndex)
        {
            era = Eras.All[eraIndex];
            var cam = GameManager.I.Cam;
            // sky gradient quad parented to camera, drawn first
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < 64; i++) tex.SetPixel(0, i, Color.Lerp(era.skyBottom, era.skyTop, i / 63f));
            tex.Apply();
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            var mat = new Material(Resources.Load<Material>("Sky")); mat.mainTexture = tex; mat.renderQueue = 1000;
            q.GetComponent<Renderer>().sharedMaterial = mat;
            sky = q.transform; sky.SetParent(cam.transform, false); sky.localPosition = new Vector3(0, 0, 150f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Mix(era.skyBottom, Color.white, 0.55f) * 0.75f;
            var light = GameManager.I.Sun; light.color = Color.Lerp(Color.white, era.skyBottom, 0.25f);

            if (era.hasGround)
            {
                floor = ModelBuilder.Part(transform, PrimitiveType.Cube, Vector3.zero, new Vector3(100, 2.4f, 6f), era.ground);
            }
            BuildLayers();
            // prefill so the level starts populated
            for (int i = 0; i < 2; i++) foreach (var l in layers) Fill(l, true);
        }

        void BuildLayers()
        {
            Color far = era.skyBottom, g = era.ground, a = era.accent;
            Layer L(int pick, float z0, float z1, float spacing, int anchor, Color c, float s0 = 1, float s1 = 1, float y0 = 0, float y1 = 0, bool glow = false)
            { var l = new Layer { pick = pick, zMin = z0, zMax = z1, spacing = spacing, anchor = anchor, color = c, sMin = s0, sMax = s1, yMin = y0, yMax = y1, glow = glow, theme = era.theme }; layers.Add(l); return l; }

            Color cloud = Mix(era.skyBottom, Color.white, 0.6f);
            switch (era.theme)
            {
                case Theme.Prehistoric:
                    L(1, 55, 80, 26, 0, Mix(g, Color.gray, 0.4f), 1.1f, 1.8f, -3f, 0f);
                    L(0, 20, 40, 18, 0, Mix(g, a, 0.3f), 0.8f, 1.4f, -1f, 1f);
                    L(3, 25, 70, 22, 1, cloud, 0.8f, 1.6f);
                    break;
                case Theme.Medieval:
                    L(1, 55, 80, 28, 0, Mix(g, Color.gray, 0.5f), 1f, 1.6f, -3f, 0f);
                    L(0, 20, 40, 18, 0, g, 0.8f, 1.3f, -1f, 1f);
                    L(2, 14, 30, 30, 0, Mix(Color.gray, a, 0.3f), 0.8f, 1.5f, -0.5f, 0.5f);
                    L(3, 25, 70, 20, 1, cloud, 0.8f, 1.6f);
                    break;
                case Theme.Pioneer:
                    L(0, 30, 60, 20, 0, g, 1f, 1.6f, -1f, 1f);
                    L(0, 12, 22, 14, 0, Mix(g, Color.black, 0.15f), 0.7f, 1.1f, -1f, 0.5f);
                    L(2, 12, 26, 26, 0, a, 0.5f, 0.9f, -0.5f, 0.5f);
                    L(3, 25, 70, 16, 1, cloud, 0.8f, 1.8f);
                    break;
                case Theme.Warbird:
                    L(0, 30, 60, 20, 0, g, 1f, 1.6f, -1f, 1f);
                    L(2, 10, 28, 12, 0, Mix(Color.gray, g, 0.4f), 0.6f, 1.3f, -0.5f, 0.5f);
                    L(3, 20, 60, 12, 1, Mix(cloud, Color.gray, 0.5f), 0.8f, 1.8f);
                    break;
                case Theme.Jet:
                    L(1, 60, 85, 32, 0, g, 1.2f, 2f, -4f, 0f);
                    L(3, 15, 60, 8, 1, Mix(cloud, Color.white, 0.5f), 0.7f, 2f);
                    L(3, 6, 12, 22, 1, Mix(cloud, Color.white, 0.5f), 0.4f, 0.8f);
                    break;
                case Theme.Orbit:
                    L(4, 70, 120, 2.2f, 1, Color.white, 0.6f, 1.6f, 0, 0, true);
                    L(6, 85, 100, 70, 1, Mix(a, era.skyBottom, 0.4f), 0.8f, 1.5f);
                    L(3, 10, 40, 14, 1, Mix(Color.gray, era.skyBottom, 0.3f), 0.3f, 0.8f);
                    break;
                default:
                    L(4, 70, 120, 2f, 1, Color.white, 0.6f, 1.6f, 0, 0, true);
                    L(6, 95, 120, 80, 1, Mix(era.enemyColor, era.skyBottom, 0.6f), 0.8f, 1.4f);
                    L(3, 30, 80, 20, 1, Mix(a, era.skyTop, 0.7f), 1.5f, 3f, 0, 0, true);
                    L(3, 10, 30, 16, 1, Mix(Color.gray, era.skyBottom, 0.4f), 0.3f, 0.9f);
                    break;
            }
            if (era.hasGround) L(5, 0f, 0f, 5, 2, Mix(era.ground, Color.white, 0.12f), 0.6f, 1.4f);
        }

        float Edge(float z) { return GameManager.I.HalfW * (CamDist + z) / CamDist; }

        void Fill(Layer l, bool initial)
        {
            float rightmost = float.NegativeInfinity;
            foreach (var p in l.pieces) rightmost = Mathf.Max(rightmost, p.x);
            float zMid = (l.zMin + l.zMax) * 0.5f;
            if (float.IsNegativeInfinity(rightmost)) rightmost = -Edge(zMid) - 10f;
            int guard = 0;
            while (rightmost < Edge(zMid) + 12f && guard++ < 200)
            {
                float z = Random.Range(l.zMin, l.zMax);
                float x = rightmost + l.spacing * Random.Range(0.6f, 1.4f);
                rightmost = x;
                float h;
                var t = ModelBuilder.BuildScenery(l.theme, l.pick, Color.white, out h);
                float depthT = Mathf.Clamp01((z - 5f) / 100f);
                Color c = Mix(l.color, era.skyBottom, depthT * 0.7f) * Random.Range(0.9f, 1.05f); c.a = 1;
                float sc = Random.Range(l.sMin, l.sMax);
                t.SetParent(transform, false);
                t.localScale = Vector3.one * sc;
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    // recolour: re-fetch shared material by colour through a property block (keeps materials few)
                    var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c); r.SetPropertyBlock(mpb);
                }
                var piece = new Piece { t = t, x = x, z = z, w = 10f * sc, r = Random.value };
                l.pieces.Add(piece);
                PlacePiece(l, piece);
            }
        }

        void PlacePiece(Layer l, Piece p)
        {
            var gm = GameManager.I; float f = (CamDist + p.z) / CamDist;
            float y;
            if (l.anchor == 0) y = -gm.HalfH * f + Mathf.Lerp(l.yMin, l.yMax, p.r) * f;
            else if (l.anchor == 2) y = -gm.HalfH + 1.2f + 0.15f;
            else y = Mathf.Lerp(-gm.HalfH * f, gm.HalfH * f, p.r * 0.95f + 0.03f);
            p.t.position = new Vector3(p.x, y, p.z);
        }

        void LateUpdate()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            float dt = (gm.State == GameState.Paused) ? 0 : Time.deltaTime;
            float v = gm.Scroll * dt;
            // sky fills camera view
            float dist = sky.localPosition.z;
            float h = 2f * Mathf.Tan(gm.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist * 1.05f;
            sky.localScale = new Vector3(h * gm.Cam.aspect, h, 1);
            sky.localPosition = new Vector3(0, 0, dist); sky.localRotation = Quaternion.identity;
            if (floor != null) floor.position = new Vector3(0, -gm.HalfH, 0);
            foreach (var l in layers)
            {
                for (int i = l.pieces.Count - 1; i >= 0; i--)
                {
                    var p = l.pieces[i];
                    p.x -= v;
                    if (p.x < -Edge(p.z) - p.w - 8f) { Destroy(p.t.gameObject); l.pieces.RemoveAt(i); continue; }
                    PlacePiece(l, p);
                }
                Fill(l, false);
            }
        }
    }
}

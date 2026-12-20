using System.Collections.Generic;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>The camera and sun the game layer sets up; gameplay systems fetch them from Services.</summary>
    public class GameView { public Camera Cam; public Light Sun; }

    /// <summary>
    /// Gradient sky, scrolling floor and parallax layers described by the era's <see cref="SceneryDef"/>.
    /// Pieces sit at different depths so the perspective camera makes far ones slide slower: that is the 2.5D effect.
    /// </summary>
    public class SceneryRenderer : MonoBehaviour
    {
        class Piece { public Transform T; public float X, Z, W, R; }
        class LayerState { public LayerDef Def; public List<Piece> Pieces = new List<Piece>(); }

        List<LayerState> layers = new List<LayerState>();
        Transform sky, floor; EraDef era; Camera cam; bool painted;
        readonly List<Transform> camParts = new List<Transform>();       // sun, light shafts: attached to the camera like the sky
        /// <summary>This era is drawn with its modern look (painted sky, haze, post-processing).</summary>
        public bool Painted { get { return painted; } }

        public static SceneryRenderer Build(EraDef era)
        {
            var go = new GameObject("Scenery");
            var s = go.AddComponent<SceneryRenderer>();
            s.Init(era);
            return s;
        }

        void Init(EraDef e)
        {
            era = e; var view = Services.Get<GameView>(); cam = view.Cam;
            painted = era.Look != null && ModernScenery.Available;
            if (painted)
            {
                sky = ModernScenery.BuildSky(era.Look, cam, camParts);
                ModernScenery.ApplyLook(era.Look, view, transform);
                if (era.Look.Motes) MoteField.Build(transform, Color.Lerp(era.Look.SunColor, Color.white, 0.4f), 45);
                if (era.Scenery != null) foreach (var l in era.Scenery.Layers) layers.Add(new LayerState { Def = l });
                for (int i = 0; i < 2; i++) foreach (var l in layers) Fill(l);
                return;
            }
            ModernScenery.ClearLook(view);
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < 64; i++) tex.SetPixel(0, i, Color.Lerp(era.SkyBottom, era.SkyTop, i / 63f));
            tex.Apply();
            var q = new GameObject("Quad"); q.AddComponent<MeshFilter>().sharedMesh = UvMapper.Source(PrimitiveType.Quad); q.AddComponent<MeshRenderer>();
            var mat = new Material(Resources.Load<Material>("Sky")); mat.mainTexture = tex; mat.renderQueue = 1000;
            q.GetComponent<Renderer>().sharedMaterial = mat;
            sky = q.transform; sky.SetParent(cam.transform, false); sky.localPosition = new Vector3(0, 0, 150f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(era.SkyBottom, Color.white, 0.55f) * 0.75f;
            view.Sun.color = Color.Lerp(Color.white, era.SkyBottom, 0.25f);

            if (era.HasGround) floor = Prim.Part(transform, Prim.Cube, Vector3.zero, new Vector3(100, 2.4f, 6f), era.Ground);
            if (era.Scenery != null) foreach (var l in era.Scenery.Layers) layers.Add(new LayerState { Def = l });
            for (int i = 0; i < 2; i++) foreach (var l in layers) Fill(l);        // prefill so the level starts populated
        }

        static float Edge(float z) { return Arena.HalfW * (Arena.CamDist + z) / Arena.CamDist; }

        void Fill(LayerState l)
        {
            var d = l.Def; float rightmost = float.NegativeInfinity;
            foreach (var p in l.Pieces) rightmost = Mathf.Max(rightmost, p.X);
            float zMid = (d.ZMin + d.ZMax) * 0.5f;
            if (float.IsNegativeInfinity(rightmost)) rightmost = -Edge(zMid) - 10f;
            int guard = 0;
            while (rightmost < Edge(zMid) + 12f && guard++ < 200)
            {
                float z = d.Exact ? d.ZMin : Random.Range(d.ZMin, d.ZMax);
                float x = rightmost + (d.Exact ? d.Spacing : d.Spacing * Random.Range(0.6f, 1.4f));
                rightmost = x;
                if (ModernScenery.IsPainted(d.Kind))
                {
                    float psc = d.Exact ? 1f : Random.Range(d.SMin, d.SMax), half;
                    var pt = ModernScenery.Build(d, era, psc, new System.Random(Random.Range(0, int.MaxValue)), out half);
                    pt.SetParent(transform, false);
                    var pp = new Piece { T = pt, X = x, Z = z, W = half, R = Random.value };
                    l.Pieces.Add(pp); Place(l, pp); continue;
                }
                var t = BuildPiece(d.Kind, d.Glow);
                float depthT = Mathf.Clamp01((z - 5f) / 100f);
                Color c = Color.Lerp(d.Color, era.SkyBottom, depthT * 0.7f) * Random.Range(0.9f, 1.05f); c.a = 1;
                float sc = Random.Range(d.SMin, d.SMax);
                t.SetParent(transform, false); t.localScale = Vector3.one * sc;
                foreach (var r in t.GetComponentsInChildren<Renderer>())
                {
                    var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c); r.SetPropertyBlock(mpb);
                }
                var piece = new Piece { T = t, X = x, Z = z, W = 10f * sc, R = Random.value };
                l.Pieces.Add(piece); Place(l, piece);
            }
        }

        void Place(LayerState l, Piece p)
        {
            var d = l.Def; float f = (Arena.CamDist + p.Z) / Arena.CamDist, y;
            if (d.Kind == PieceKind.Ground) y = Arena.FloorTop - Arena.GroundDrop;                 // painted ground: its surface is the floor line
            else if (d.Anchor == Anchor.Bottom) y = -Arena.HalfH * f + Mathf.Lerp(d.YMin, d.YMax, p.R) * f - Arena.GroundDrop;
            else if (d.Anchor == Anchor.Floor) y = -Arena.HalfH + 1.2f + 0.15f - Arena.GroundDrop;
            else y = Mathf.Lerp(-Arena.HalfH * f, Arena.HalfH * f, p.R * 0.95f + 0.03f);
            p.T.position = new Vector3(p.X, y, p.Z);
        }

        // The sky hangs off the camera, so it must be released with the scenery or skies pile up.
        void OnDestroy() { if (sky != null) Destroy(sky.gameObject); foreach (var t in camParts) if (t != null) Destroy(t.gameObject); }

        void LateUpdate()
        {
            if (sky == null || cam == null) return;
            // the straight-ahead trench run has its own tunnel: hide the hills, clouds and floor while it lasts
            bool show = !Arena.Forward;
            if (floor != null && floor.gameObject.activeSelf != show) floor.gameObject.SetActive(show);
            foreach (var l in layers) foreach (var piece in l.Pieces) if (piece.T.gameObject.activeSelf != show) piece.T.gameObject.SetActive(show);
            float v = Arena.Scroll * GameTime.CosmeticDelta;
            float dist = sky.localPosition.z;
            float h = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * dist * 1.05f;
            sky.localScale = new Vector3(h * cam.aspect, h, 1);
            sky.localPosition = new Vector3(0, 0, dist); sky.localRotation = Quaternion.identity;
            if (floor != null) floor.position = new Vector3(0, -Arena.HalfH - Arena.GroundDrop, 0);
            foreach (var l in layers)
            {
                for (int i = l.Pieces.Count - 1; i >= 0; i--)
                {
                    var p = l.Pieces[i]; p.X -= v;
                    if (p.X < -Edge(p.Z) - p.W - 8f) { Destroy(p.T.gameObject); l.Pieces.RemoveAt(i); continue; }
                    Place(l, p);
                }
                Fill(l);
            }
        }

        // ---- scenery pieces, tinted by the caller ----
        static Transform BuildPiece(PieceKind kind, bool glow)
        {
            var root = new GameObject("Piece").transform; var c = Color.white; var zero = Vector3.zero;
            switch (kind)
            {
                case PieceKind.Hill: Prim.Part(root, Prim.Sph, zero, new Vector3(22f, 7f, 12f), c); break;
                case PieceKind.Mountain: Prim.Part(root, Prim.Cube, zero, new Vector3(14f, 14f, 10f), c, new Vector3(0, 0, 45)); break;
                case PieceKind.Tower:
                    Prim.Part(root, Prim.Cube, new Vector3(0, 3f, 0), new Vector3(2.5f, 6f, 2.5f), c);
                    Prim.Part(root, Prim.Cube, new Vector3(0, 6.6f, 0), new Vector3(3f, 0.6f, 3f), c * 0.8f); break;
                case PieceKind.Cloud:
                    Prim.Part(root, Prim.Sph, zero, new Vector3(6f, 2f, 3f), c);
                    Prim.Part(root, Prim.Sph, new Vector3(2f, 0.3f, 0), new Vector3(4f, 1.8f, 2.5f), c);
                    Prim.Part(root, Prim.Sph, new Vector3(-2f, 0.2f, 0), new Vector3(4f, 1.5f, 2.5f), c); break;
                case PieceKind.Bump: Prim.Part(root, Prim.Sph, zero, new Vector3(3f, 0.9f, 1.6f), c); break;
                case PieceKind.Planet:
                    Prim.Part(root, Prim.Sph, zero, Vector3.one * 18f, c);
                    Prim.Part(root, Prim.Cyl, zero, new Vector3(28f, 0.1f, 28f), c * 1.3f, new Vector3(75, 0, 12)); break;
                default: Prim.Part(root, Prim.Sph, zero, Vector3.one * 0.25f, c, default(Vector3), true); break;
            }
            return root;
        }
    }
}
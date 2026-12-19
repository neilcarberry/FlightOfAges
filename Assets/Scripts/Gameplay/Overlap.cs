using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Gameplay
{
    /// <summary>Collision tests between entities: circles by default, boxes for entities with a Half extent (bosses).</summary>
    public static class Overlap
    {
        /// <summary>Overlap in the play plane AND at about the same depth.</summary>
        public static bool Test(Entity a, Entity b)
        {
            return Mathf.Abs(a.Depth - b.Depth) <= a.DepthReach + b.DepthReach && TestXY(a, b);
        }

        public static bool TestXY(Entity a, Entity b) { return Test(a.Pos, a.Radius, a.Half, b.Pos, b.Radius, b.Half); }

        /// <summary>Did `a`, moving from depth `prevDepth` to its current one, pass through b's depth? (fast shots never tunnel)</summary>
        public static bool DepthHit(Entity a, float prevDepth, Entity b)
        {
            float reach = a.DepthReach + b.DepthReach;
            return b.Depth >= Mathf.Min(prevDepth, a.Depth) - reach && b.Depth <= Mathf.Max(prevDepth, a.Depth) + reach;
        }

        public static bool Test(Vector2 pa, float ra, Vector2 ha, Vector2 pb, float rb, Vector2 hb)
        {
            bool boxA = ha.x > 0, boxB = hb.x > 0;
            if (!boxA && !boxB) { float r = ra + rb; return (pa - pb).sqrMagnitude < r * r; }
            if (boxA && boxB) return Mathf.Abs(pa.x - pb.x) < ha.x + hb.x && Mathf.Abs(pa.y - pb.y) < ha.y + hb.y;
            // circle vs box: grow the box by the circle radius and test the centre
            if (boxA) return Mathf.Abs(pb.x - pa.x) < ha.x + rb && Mathf.Abs(pb.y - pa.y) < ha.y + rb;
            return Mathf.Abs(pa.x - pb.x) < hb.x + ra && Mathf.Abs(pa.y - pb.y) < hb.y + ra;
        }

        public static Team Opposing(Team t) { return t == Team.Player ? Team.Enemy : t == Team.Enemy ? Team.Player : Team.Neutral; }
    }
}
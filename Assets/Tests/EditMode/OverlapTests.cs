using NUnit.Framework;
using SkyAges.Core;
using SkyAges.Gameplay;
using UnityEngine;

namespace SkyAges.Tests
{
    public class OverlapTests
    {
        static readonly Vector2 NoBox = Vector2.zero;

        [Test] public void Circles_OverlapWhenCloserThanRadiusSum() { Assert.IsTrue(Overlap.Test(Vector2.zero, 1f, NoBox, new Vector2(1.9f, 0), 1f, NoBox)); }
        [Test] public void Circles_MissWhenFurtherThanRadiusSum() { Assert.IsFalse(Overlap.Test(Vector2.zero, 1f, NoBox, new Vector2(2.1f, 0), 1f, NoBox)); }
        [Test] public void Circles_AreSymmetric()
        {
            var a = new Vector2(0, 0); var b = new Vector2(1.5f, 1.5f);
            Assert.AreEqual(Overlap.Test(a, 1f, NoBox, b, 1f, NoBox), Overlap.Test(b, 1f, NoBox, a, 1f, NoBox));
        }
        [Test] public void CircleVsBox_HitsInsideTheGrownBox() { Assert.IsTrue(Overlap.Test(Vector2.zero, 0f, new Vector2(2, 1), new Vector2(2.4f, 0), 0.5f, NoBox)); }
        [Test] public void CircleVsBox_MissesOutsideTheGrownBox() { Assert.IsFalse(Overlap.Test(Vector2.zero, 0f, new Vector2(2, 1), new Vector2(2.6f, 0), 0.5f, NoBox)); }
        [Test] public void BoxVsCircle_IsSymmetric()
        {
            var box = new Vector2(2, 1);
            Assert.AreEqual(Overlap.Test(Vector2.zero, 0f, box, new Vector2(0, 1.2f), 0.5f, NoBox), Overlap.Test(new Vector2(0, 1.2f), 0.5f, NoBox, Vector2.zero, 0f, box));
        }
        [Test] public void BoxVsBox_RequiresOverlapOnBothAxes()
        {
            Assert.IsTrue(Overlap.Test(Vector2.zero, 0, new Vector2(1, 1), new Vector2(1.5f, 1.5f), 0, new Vector2(1, 1)));
            Assert.IsFalse(Overlap.Test(Vector2.zero, 0, new Vector2(1, 1), new Vector2(1.5f, 2.5f), 0, new Vector2(1, 1)));
        }
        [Test] public void Opposing_MapsTeams()
        {
            Assert.AreEqual(Team.Enemy, Overlap.Opposing(Team.Player));
            Assert.AreEqual(Team.Player, Overlap.Opposing(Team.Enemy));
            Assert.AreEqual(Team.Neutral, Overlap.Opposing(Team.Neutral));
        }
    }
}
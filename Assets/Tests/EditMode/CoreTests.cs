using System;
using NUnit.Framework;
using SkyAges.Core;
using UnityEngine;

namespace SkyAges.Tests
{
    public class EventBusTests
    {
        struct Ping { public int N; }
        struct Pong { }

        [SetUp] public void SetUp() { EventBus.Reset(); }
        [TearDown] public void TearDown() { EventBus.Reset(); }

        [Test] public void Publish_ReachesSubscriber()
        {
            int got = 0; EventBus.Subscribe<Ping>(p => got = p.N);
            EventBus.Publish(new Ping { N = 7 });
            Assert.AreEqual(7, got);
        }

        [Test] public void Publish_ReachesEverySubscriber()
        {
            int a = 0, b = 0; EventBus.Subscribe<Ping>(p => a++); EventBus.Subscribe<Ping>(p => b++);
            EventBus.Publish(new Ping()); EventBus.Publish(new Ping());
            Assert.AreEqual(2, a); Assert.AreEqual(2, b);
        }

        [Test] public void Events_AreTypedAndDoNotLeakAcrossTypes()
        {
            int pings = 0; EventBus.Subscribe<Ping>(p => pings++);
            EventBus.Publish(new Pong());
            Assert.AreEqual(0, pings);
        }

        [Test] public void Unsubscribe_StopsDelivery()
        {
            int n = 0; Action<Ping> h = p => n++;
            EventBus.Subscribe(h); EventBus.Publish(new Ping());
            EventBus.Unsubscribe(h); EventBus.Publish(new Ping());
            Assert.AreEqual(1, n);
        }

        [Test] public void Publish_WithNoSubscribers_IsHarmless() { Assert.DoesNotThrow(() => EventBus.Publish(new Pong())); }

        [Test] public void Reset_DropsAllSubscribers()
        {
            int n = 0; EventBus.Subscribe<Ping>(p => n++); EventBus.Subscribe<Pong>(p => n++);
            EventBus.Reset(); EventBus.Publish(new Ping()); EventBus.Publish(new Pong());
            Assert.AreEqual(0, n);
        }
    }

    public class RegistryTests
    {
        class Item : IHasId { public string Id { get; set; } }

        [Test] public void Add_ThenGet_ReturnsSameInstance()
        {
            var r = new Registry<Item>(); var a = r.Add(new Item { Id = "a" });
            Assert.AreSame(a, r.Get("a"));
        }

        [Test] public void Add_DuplicateId_Throws()
        {
            var r = new Registry<Item>(); r.Add(new Item { Id = "a" });
            Assert.Throws<InvalidOperationException>(() => r.Add(new Item { Id = "a" }));
        }

        [Test] public void Get_Missing_ThrowsWithUsefulMessage()
        {
            var r = new Registry<Item>();
            var ex = Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => r.Get("nope"));
            StringAssert.Contains("nope", ex.Message);
        }

        [Test] public void All_KeepsRegistrationOrder()
        {
            var r = new Registry<Item>(); r.Add(new Item { Id = "z" }); r.Add(new Item { Id = "a" }); r.Add(new Item { Id = "m" });
            CollectionAssert.AreEqual(new[] { "z", "a", "m" }, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(r.All, i => i.Id)));
            Assert.AreEqual(3, r.Count);
        }

        [Test] public void Clear_EmptiesIt()
        {
            var r = new Registry<Item>(); r.Add(new Item { Id = "a" }); r.Clear();
            Assert.AreEqual(0, r.Count); Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => r.Get("a"));
        }
    }

    public class ServicesTests
    {
        interface IThing { }
        class Thing : IThing { }
        [TearDown] public void TearDown() { Services.Clear(); }

        [Test] public void Register_ThenGet() { var t = new Thing(); Services.Register<IThing>(t); Assert.AreSame(t, Services.Get<IThing>()); }
        [Test] public void Get_Unregistered_Throws() { Services.Clear(); Assert.Throws<InvalidOperationException>(() => Services.Get<IThing>()); }
        [Test] public void Register_Twice_ReplacesTheService()
        {
            Services.Register<IThing>(new Thing()); var b = new Thing(); Services.Register<IThing>(b);
            Assert.AreSame(b, Services.Get<IThing>());
        }
    }

    public class GameTimeTests
    {
        [TearDown] public void TearDown() { GameTime.Paused = false; GameTime.Frozen = false; }

        [Test] public void Delta_IsZeroWhilePaused() { GameTime.Paused = true; Assert.AreEqual(0f, GameTime.Delta); }
        [Test] public void Delta_FollowsUnityTimeWhenRunning() { GameTime.Paused = false; Assert.AreEqual(Time.deltaTime, GameTime.Delta); }
        [Test] public void CosmeticDelta_KeepsRunningWhenOnlyPaused() { GameTime.Paused = true; GameTime.Frozen = false; Assert.AreEqual(Time.deltaTime, GameTime.CosmeticDelta); }
        [Test] public void CosmeticDelta_StopsWhenFrozen() { GameTime.Frozen = true; Assert.AreEqual(0f, GameTime.CosmeticDelta); }
    }
}
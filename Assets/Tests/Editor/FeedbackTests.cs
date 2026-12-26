using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class FeedbackTests
    {
        [Test]
        public void ReversalLeavesBothWingtipsBehindAndKeepsTheBladeAligned()
        {
            var f = new Flight();
            for (int i = 0; i < 24; i++) f.Tick(Vector2.right, false);
            f.Tick(Vector2.left, true);
            Assert.That(f.Feel.Turn, Is.EqualTo(1));
            var current = f.Feel.Wake[f.Feel.Head];
            Assert.That(current.left, Is.EqualTo(f.Wingtip(-1)));
            Assert.That(current.right, Is.EqualTo(f.Wingtip(1)));
            Assert.That(f.Shots[0].Position, Is.EqualTo(f.RiderCenter + Flight.Blade));
        }

        /// <summary>Nearby bomb contacts share a frame. The biggest one supplies both kick and position.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void StrongestBombDeterminesImpact(bool largeFirst)
        {
            var f = new Flight { Time = 1 };
            f.Feel.Vibration = false;
            f.Sparks.Add((Vector2.left, f.Time, 128, Ammo.Bomb));
            f.Sparks.Add((Vector2.right, f.Time, 40, Ammo.Bomb));
            if (!largeFirst) f.Sparks.Reverse();
            f.Feel.Observe(f);
            Assert.That(f.Feel.Strength, Is.EqualTo(.76f));
            Assert.That(f.Feel.Origin, Is.EqualTo(Vector2.left));
        }

        [Test]
        public void OnlyFirstVolleyAfterPickupIsCharged()
        {
            var f = new Flight();
            for (int i = 0; i < 2; i++)
            {
                var guard = Flight.Guard.Spawn(Machine.Skiff, 0);
                guard.Position = f.Saddle;
                f.Deploy(guard);
                f.HitGuard(guard, 4);
            }
            f.Tick(Vector2.zero, true);
            Assert.That(f.ChargedShot, Is.True);
            Assert.That(f.Shots[0].Position, Is.EqualTo(f.Tip));
            for (int i = 0; i < 12; i++) f.Tick(Vector2.zero, true);
            Assert.That(f.ChargedShot, Is.False);
            f.Damage();
            Assert.That(f.PowerDropped, Is.True);
        }

        /// <summary>Lifetime awards survive both an expired chain and a hit later in the same tick.</summary>
        [Test]
        public void GrazesAccumulateAcrossResets()
        {
            var f = new Flight();
            var pass = f.Saddle + Vector2.right * 18;
            for (int i = 0; i < 8; i++)
                f.Bullets.Add(new Flight.Bullet(pass, Vector2.down * 180, Ammo.Ember));
            f.Tick(Vector2.zero, false);
            f.Time += Flight.ChainWindow;
            f.Tick(Vector2.zero, false);
            Assert.That(f.Chain, Is.Zero);
            Assert.That(f.Grazes, Is.EqualTo(8));

            // Flight resolves the last bullet first.
            f.Bullets.Add(new Flight.Bullet(f.Saddle, Vector2.zero, Ammo.Ember));
            f.Bullets.Add(new Flight.Bullet(pass, Vector2.down * 180, Ammo.Ember));
            f.Tick(Vector2.zero, false);
            Assert.That(f.Life, Is.EqualTo(3));
            Assert.That(f.Chain, Is.Zero);
            Assert.That(f.Grazes, Is.EqualTo(9));
        }

        [Test]
        public void HeavyImpactsHoldOnceAndLeaveAimAlone()
        {
            var f = new Flight { Time = 1 };
            var tip = f.Tip;
            f.Feel.Vibration = false;
            f.Wrecks.Add((Vector2.right * 30, 1.1f, Machine.Tower));
            f.Feel.Observe(f);
            Assert.That(f.Feel.Stop, Is.Zero);
            f.Time = 1.1f;
            f.Feel.Observe(f);
            Assert.That(f.Feel.Stop, Is.InRange(.03f,.05f));
            Assert.That(f.Feel.Kick(f.Time).x, Is.LessThan(0));
            Assert.That(f.Tip, Is.EqualTo(tip));
            Assert.That(f.Feel.FrameTime(.05f), Is.EqualTo(.016f).Within(.0001f));
            f.Feel.Observe(f);
            Assert.That(f.Feel.Stop, Is.Zero);
            f.Feel.Shake = false;
            Assert.That(f.Feel.Kick(f.Time), Is.EqualTo(Vector2.zero));
            Assert.That(f.Feel.Wave(f.Time), Is.EqualTo(Vector4.zero));
        }
    }
}

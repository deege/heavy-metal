using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class AviaryTests
    {
        /// <summary>Every scheduled guard must visibly fire and every ground weapon must be bombable.</summary>
        [Test]
        public void AviaryRoster()
        {
            var f = new Flight(7);
            var types = new HashSet<Machine>();
            for (int tick = 120; tick < 240 * 120; tick += 120)
            {
                f.Aviary.Advance(f, tick, 120);
                foreach (var guard in f.Guards) types.Add(guard.Type);
                f.Guards.Clear();
            }
            Assert.That(types.Count, Is.EqualTo(11));
            var rounds = new HashSet<Ammo>();
            foreach (var type in types)
            {
                var guard = Flight.Guard.Spawn(type, 225);
                guard.Age = guard.Next = 2;
                Aviary.Move(f, guard);
                Assert.That(f.Muzzles, Is.Not.Empty, type.ToString());
                Assert.That(f.Bullets[0].Origin, Is.EqualTo(f.Muzzles[0].position));
                rounds.Add(f.Bullets[0].Style);
                f.Bullets.Clear();
                f.Muzzles.Clear();
            }
            Assert.That(rounds.Count, Is.GreaterThanOrEqualTo(10));
            var atlas = Resources.Load<Texture2D>("Art/AviaryRounds");
            Assert.That((atlas.width, atlas.height), Is.EqualTo((512, 384)));
            foreach (RailPost post in f.Sites) types.Add(post.Type);
            Assert.That(types.Count, Is.EqualTo(16));
            foreach (var type in types)
            {
                var strip = Resources.Load<Texture2D>("Art/" + type + "Strip");
                Assert.That((strip.width, strip.height), Is.EqualTo((1024, 2048)));
            }
        }

        /// <summary>Launch the first volley at the specified route time, independently of boss duration.</summary>
        static Flight Volley(Machine type, int second)
        {
            var f = new Flight(7);
            f.Ground.Tick(f, second, false);
            var guard = Flight.Guard.Spawn(type, 210);
            guard.Age = guard.Next = 1.6f;
            Aviary.Move(f, guard);
            return f;
        }

        /// <summary>Fly the actual fuse through release and check that the original line is now clear.</summary>
        [Test]
        public void SkiffSplitsAfterTheMarshal()
        {
            Assert.That(Volley(Machine.BoltSkiff, 71).Bullets[0].Fuse, Is.Zero);
            var f = Volley(Machine.BoltSkiff, 165);
            var spear = f.Bullets[0];
            for (int i = 0; i < 66; i++) f.Tick(Vector2.zero, false);
            Assert.That(f.Bullets.Count, Is.EqualTo(2));
            Assert.That(f.Bullets[0].Origin, Is.EqualTo(f.Bullets[1].Origin));
            foreach (var dart in f.Bullets)
            {
                Assert.That(dart.Style, Is.EqualTo(Ammo.Sting));
                Assert.That(Vector2.Angle(spear.Velocity, dart.Velocity), Is.InRange(22f, 23f));
            }
            Assert.That(Vector2.Angle(f.Bullets[0].Velocity, f.Bullets[1].Velocity), Is.GreaterThan(44));
        }

        /// <summary>The Dryad's safe lane shifts toward the center of the screen at the Cage Lifts.</summary>
        [TestCase(135, 0)]
        [TestCase(198, -61)]
        public void ThornFenceLeavesOneLane(int second, int gap)
        {
            var f = Volley(Machine.Briar, second);
            var seed = f.Bullets[0];
            f.Bullets.Clear();
            f.Aviary.Burst(f, seed);
            Assert.That(f.Bullets.Count, Is.EqualTo(6));
            foreach (var thorn in f.Bullets)
            {
                Assert.That(thorn.Style, Is.EqualTo(Ammo.Thorn));
                Assert.That(Mathf.Abs(thorn.Velocity.x - gap), Is.GreaterThanOrEqualTo(61));
                Assert.That(thorn.Gravity, Is.Positive);
            }
        }

        /// <summary>The magpie's blade rebounds once, then crosses the original rider mark.</summary>
        [Test]
        public void MagpieBanksOffTheWall()
        {
            var f = Volley(Machine.Magpie, 35);
            var blade = f.Bullets[0];
            Assert.That(blade.Ricochet, Is.True);
            for (int i = 0; i < 600 && blade.Position.y > f.Saddle.y; i++) blade.Advance();
            Assert.That(blade.Ricochet, Is.False);
            Assert.That(Mathf.Abs(blade.Position.x - f.Saddle.x), Is.LessThan(10));
        }

        /// <summary>Mine fragments leave the lane just below the mine open in both acts.</summary>
        [TestCase(85, 7)]
        [TestCase(162, 10)]
        public void MineOpensBetweenSpokes(int second, int count)
        {
            var f = Volley(Machine.Balloon, second);
            var mine = f.Bullets[0];
            Assert.That(mine.Fuse, Is.GreaterThan(1));
            f.Bullets.Clear();
            f.Aviary.Burst(f, mine);
            Assert.That(f.Bullets.Count, Is.EqualTo(count));
            foreach (var shot in f.Bullets)
                Assert.That(Vector2.Angle(shot.Velocity, Vector2.down), Is.GreaterThan(17));
        }

        /// <summary>Left and right guns keep separate clocks. The warning freezes a world-space mark
        /// as the carriage travels, and both muzzle flashes coincide with their shell origins.</summary>
        [TestCase(-224, 0)]
        [TestCase(224, 0)]
        [TestCase(224, 195)]
        public void TwinBatteryTracksThenLocks(int x, int second)
        {
            var f = new Flight(7);
            f.Ground.Tick(f, second, false);
            var post = new RailPost(Machine.RailPair, x, 640);
            f.Saddle = new Vector2(24, 124);
            post.Defend(f);
            var first = post.Heading;
            f.Saddle.x = -x;
            while (post.Countdown > BombRun.Post.Warning) post.Defend(f);
            Assert.That(post.Heading, Is.Not.EqualTo(first));
            var mark = f.Saddle;
            f.Saddle.x = x;
            for (int i = 0; i < 100 && f.Bullets.Count == 0; i++)
            {
                post.Position.y -= BombRun.Speed * Flight.Step;
                f.Time += Flight.Step;
                post.Defend(f);
            }
            Assert.That(post.Mark, Is.EqualTo(mark));
            Assert.That(post.Frame(f.Time, true), Is.EqualTo(24));
            Assert.That(f.Bullets.Count, Is.EqualTo(2));
            float difference = f.Bullets[1].Velocity.magnitude - f.Bullets[0].Velocity.magnitude;
            Assert.That(difference, Is.EqualTo(second == 0 ? 0 : 96).Within(.01f));
            Assert.That(f.Muzzles.Count, Is.EqualTo(2));
            Assert.That(Vector2.Distance(f.Muzzles[0].position, f.Muzzles[1].position), Is.EqualTo(26).Within(.001f));
            for (int i = 0; i < 2; i++)
            {
                var shell = f.Bullets[i];
                Assert.That(shell.Origin, Is.EqualTo(post.Barrel(i == 0 ? -1 : 1)));
                Assert.That(shell.Origin, Is.EqualTo(f.Muzzles[i].position));
                Assert.That(Vector2.Angle(shell.Velocity, mark - shell.Origin), Is.LessThan(.1f));
            }
        }

        /// <summary>Compare repeated patrols and battery crews at the same time without advancing combat.</summary>
        [Test]
        public void IdleClocksAreIndependentAndRepeatable()
        {
            var left = Flight.Guard.Spawn(Machine.Magpie, -185);
            var right = Flight.Guard.Spawn(Machine.Magpie, 185);
            var a = new RailPost(Machine.RailPair, -224, 525);
            var b = new RailPost(Machine.RailPair, 224, 525);
            left.Next = right.Next = 10;
            int wingDifferences = 0, gunDifferences = 0;
            for (int i = 0; i < 60; i++)
            {
                float t = i / 30f;
                left.Age = right.Age = t;
                if (Aviary.Frame(left) != Aviary.Frame(right)) wingDifferences++;
                if (a.Frame(t, true) != b.Frame(t, true)) gunDifferences++;
            }
            Assert.That(wingDifferences, Is.GreaterThan(36));
            Assert.That(gunDifferences, Is.GreaterThan(36));
            Assert.That(a.Countdown, Is.Not.EqualTo(b.Countdown));
            Assert.That(a.Countdown, Is.EqualTo(new RailPost(Machine.RailPair, -224, 525).Countdown));
        }

        /// <summary>One bomb destroys the powder load and the paired battery beyond direct blast range.</summary>
        [Test]
        public void PowderTrainIgnitesEscort()
        {
            var f = new Flight(7);
            f.Saddle = new Vector2(224, 389);
            f.Tick(Vector2.zero, false, true);
            for (int i = 0; i < 60; i++) f.Tick(Vector2.zero, false);
            Assert.That(f.Sites[1].Wrecked && f.Sites[2].Wrecked);
            Assert.That(f.Score, Is.EqualTo(500));
        }

        /// <summary>Check the actual flight line of every round at saddle height on consecutive locks.</summary>
        [Test]
        public void MarshalAlternatesOpenLanes()
        {
            var f = new Flight(7);
            var m = new MarshalDuel();
            float previous = 0;
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 400 && f.Bullets.Count == 0; j++) m.Tick(f);
                Assert.That(f.Bullets, Is.Not.Empty);
                Assert.That(Mathf.Abs(m.Gap), Is.InRange(120, 200));
                if (i > 0) Assert.That(previous * m.Gap, Is.LessThan(0));
                foreach (var bullet in f.Bullets)
                {
                    float x = bullet.Origin.x + bullet.Velocity.x * (115 - bullet.Origin.y) / bullet.Velocity.y;
                    Assert.That(Mathf.Abs(x - m.Gap), Is.GreaterThan(109));
                }
                previous = m.Gap;
                f.Bullets.Clear();
            }
        }

        /// <summary>The firing point rotates, while the key holds its last mark through release.</summary>
        [Test]
        public void JailerMarksThenFires()
        {
            var f = new Flight(7);
            var jail = new Jailbreak { Health = 95 };
            f.Saddle = new Vector2(211, 110);
            for (int i = 0; i < 243; i++) jail.Tick(f);
            Assert.That(jail.Tracking);
            var first = f.Bullets[0].Origin;
            var mark = jail.Mark;
            f.Saddle = new Vector2(-175, 110);
            for (int i = 0; i < 64; i++) jail.Tick(f);
            Assert.That(jail.Mark, Is.EqualTo(mark));
            var key = f.Bullets[^2];
            Assert.That(key.Style, Is.EqualTo(Ammo.Key));
            Assert.That(Vector2.Angle(key.Velocity, mark - key.Origin), Is.LessThan(.1f));
            f.Bullets.Clear();
            for (int i = 0; i < 220; i++) jail.Tick(f);
            Assert.That(Vector2.Distance(first, f.Bullets[0].Origin), Is.GreaterThan(106));
        }

        /// <summary>After the first circuit, the opposite cage joins each shot with its own warning.</summary>
        [Test]
        public void AllSixCagesWarnAndRecoil()
        {
            var f = new Flight(7);
            var jail = new Jailbreak();
            var guns = new HashSet<int>();
            for (int shot = 0; shot < 6; shot++)
            {
                while (jail.Until > .5f) jail.Tick(f);
                var warned = new List<int>();
                for (int i = 0; i < 6; i++)
                    if (jail.Charging(i)) warned.Add(i);
                Assert.That(warned.Count, Is.EqualTo(shot < 3 ? 1 : 2));
                f.Muzzles.Clear();
                for (int tick = 0; tick < 65 && f.Muzzles.Count == 0; tick++) jail.Tick(f);
                Assert.That(f.Muzzles.Count, Is.EqualTo(warned.Count));
                foreach (int i in warned)
                {
                    guns.Add(i);
                    Assert.That(jail.Recoiling(i), Is.True);
                    Assert.That(f.Muzzles.Exists(m => m.position == jail.Cage(i) + Vector2.down * 42), Is.True);
                }
            }
            Assert.That(guns.Count, Is.EqualTo(6));
        }

        /// <summary>Verify a real loss and a fresh, immediate retry from the seventh chapter.</summary>
        [Test]
        public void RetryAviary()
        {
            var run = new Run();
            run.Select(-1);
            run.Update(0, true, false);
            run.Update(0, true, false);
            for (int i = 0; i < 180 * 120 && run.Level.Life > 0; i++) run.Level.Tick(Vector2.zero, false);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Lost));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            Assert.That(run.Level.Aviary, Is.Not.Null);
            Assert.That(run.Level.Life, Is.EqualTo(4));
        }

        /// <summary>Fly through both encounters with ordinary movement, fire and optional ground attacks.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void FreeTheFirstBats(bool bombs)
        {
            var f = new Flight(7);
            bool marshal = false, mark = false;
            while (f.Time < 330 && !f.Cleared && f.Life > 0)
            {
                marshal |= f.Duel is MarshalDuel;
                mark |= f.Duel is Jailbreak { Tracking: true };
                float dx = Pilot.Target(f) - f.Saddle.x;
                var move = Mathf.Abs(dx) > 3 ? Vector2.right * Mathf.Sign(dx) : Vector2.zero;
                bool bomb = bombs && f.Ground.Target != null;
                f.Tick(move, true, bomb);
                f.Tick(move, true, bomb);
            }
            Debug.Log($"Aviary bombs={bombs} t={f.Time} lives={f.Life} score={f.Score}");
            Assert.That(marshal && mark && f.Cleared, Is.True);
            Assert.That(f.Aviary.Released, Is.GreaterThan(0));
            Assert.That(f.Time - f.Aviary.Released, Is.GreaterThanOrEqualTo(4.2f));
            Assert.That(f.Time, Is.InRange(270, 330));
        }
    }
}

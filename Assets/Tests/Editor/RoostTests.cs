using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class RoostTests
    {
        /// <summary>Exercise each formation and check the imported idle and release strips.</summary>
        [Test]
        public void FullRosterFiresFromVisibleSockets()
        {
            var f = new Flight(10);
            var cast = new HashSet<Machine>();
            for (int i = 1; i < 240; i++)
            {
                f.Cavern.Advance(f, i * 120, 120);
                f.Duel = null;
                foreach (var g in f.Guards)
                {
                    if (!cast.Add(g.Type)) continue;
                    for (int j = 0; j < 300 && g.Beat == 0; j++)
                    {
                        g.Age += Flight.Step;
                        Roost.Move(f, g);
                    }
                    CheckMuzzle(g.Type);
                }
                f.Guards.Clear();
            }
            Assert.That(cast.Count, Is.EqualTo(10));
            foreach (RoostPost post in f.Sites)
            {
                if (!cast.Add(post.Type)) continue;
                post.Position.y = 526;
                for (int j = 0; j < 260 && post.FiredAt < 0; j++) post.Defend(f);
                CheckMuzzle(post.Type);
            }
            Assert.That(cast.Count, Is.EqualTo(16));
            CheckStrip(Machine.RoostGate, 448);
            CheckStrip(Machine.Counterweight, 448);

            void CheckMuzzle(Machine type)
            {
                CheckStrip(type, 256);
                Assert.That(f.Bullets, Is.Not.Empty, type.ToString());
                foreach (var bullet in f.Bullets)
                    Assert.That(f.Muzzles.Exists(m => m.position == bullet.Origin), Is.True, type.ToString());
                f.Bullets.Clear();
                f.Muzzles.Clear();
            }

            void CheckStrip(Machine type, int size)
            {
                var texture = Resources.Load<Texture2D>("Art/" + type + "Strip");
                Assert.That((texture.width, texture.height), Is.EqualTo((4 * size, 8 * size)), type.ToString());
            }
        }

        /// <summary>Use the normal bomb window once per emplacement type.</summary>
        [Test]
        public void AllSixEmplacementsAcceptBombs()
        {
            var f = new Flight(10);
            var hit = new HashSet<Machine>();
            foreach (RoostPost post in f.Sites)
            {
                if (!hit.Add(post.Type)) continue;
                f.Saddle.x = post.World.x;
                float route = (post.World.y - f.Saddle.y - 165) / BombRun.Speed;
                f.Ground.Tick(f, route, true);
                Assert.That(f.Ground.Target, Is.SameAs(post));
                for (int i = 0; i < 120; i++) f.Ground.Tick(f, route, false);
                Assert.That(post.Wrecked, Is.True);
            }
            Assert.That(hit.Count, Is.EqualTo(6));
        }

        /// <summary>Exercise real blade travel through the buckler, including the former escort shield zone.</summary>
        [Test]
        public void EclipseStoresOnlyOneBladeAndReturnsItAtRelease()
        {
            var f = new Flight(10);
            var eclipse = Flight.Guard.Spawn(Machine.Eclipse, 0);
            eclipse.Age = 1;
            eclipse.Health = 8;
            eclipse.Next = 1.45f;
            eclipse.Shield = 1;
            f.Guards.Add(eclipse);
            Roost.Move(f, eclipse);
            f.Shots.Add(new Flight.SwordShot(eclipse.Position + Vector2.down * 75));
            f.Shots.Add(new Flight.SwordShot(eclipse.Position + Vector2.down * 90));
            for (int i = 0; i < 65; i++) f.Tick(Vector2.zero, false);
            Assert.That(eclipse.Health, Is.EqualTo(7));
            Assert.That(f.Bullets.FindAll(b => b.Style == Ammo.SunCross).Count, Is.EqualTo(1));
        }

        /// <summary>Compare the announced opening with the moving jaw on both sides of the shaft.</summary>
        [Test]
        public void ShuttersAlternateAndOnlyDamageOutsideTheGap()
        {
            var lift = new CounterweightDuel();
            var f = new Flight(10) { Duel = lift };
            for (int cycle = 0; cycle < 4; cycle++)
            {
                float gap = lift.Gap;
                Assert.That(Mathf.Abs(f.Saddle.x - gap), Is.LessThan(330 * 1.96f));
                while (lift.Phase < 2.95f)
                {
                    f.Saddle.x = gap;
                    lift.Tick(f);
                }
                Assert.That(lift.Edge, Is.EqualTo(lift.Width / 2));
                Assert.That(f.Life, Is.EqualTo(4));
                f.Saddle.x = gap + lift.Edge + 1;
                lift.Tick(f);
                Assert.That(f.Life, Is.EqualTo(3));
                while (lift.Phase > 1) lift.Tick(f);
                Assert.That(lift.Gap, Is.EqualTo(-gap));
                f.Invulnerable = 0;
                f.Life = 4;
            }
        }

        /// <summary>Only one lock can take damage. After the third, finish the flight into daylight before clearing.</summary>
        [Test]
        public void GateOpensInStagesAndEachSocketAddsAnAttack()
        {
            var gate = new RoostGateDuel();
            var f = new Flight(10) { Duel = gate, Time = 1 };
            Assert.That(gate.Intercept(f, gate.Target), Is.False);
            for (int i = 0; i < 3; i++)
            {
                while (gate.Phase < 3) gate.Tick(f);
                Assert.That(gate.Broken, Is.EqualTo(i));
                Assert.That(gate.Iris, Is.EqualTo(10 * i));
                Assert.That(f.Bullets.Exists(b => b.Style == Ammo.Eye), Is.True);
                Assert.That(f.Bullets.Exists(b => b.Style == Ammo.Harpoon), Is.EqualTo(i > 0));
                Assert.That(f.Bullets.Exists(b => b.Style == Ammo.Sickle), Is.EqualTo(i > 1));
                Assert.That(gate.Intercept(f, gate.Lock((i + 1) % 3)), Is.False);
                for (int j = 0; j < RoostGateDuel.Armor; j++) Assert.That(gate.Intercept(f, gate.Lock(i)), Is.True);
                Assert.That(f.Bullets, Is.Empty);
            }
            Assert.That(f.Cleared, Is.False);
            Assert.That(f.Duel, Is.Null);
            for (int i = 0; i < 120 * Roost.Daybreak + 1; i++) f.Tick(Vector2.zero, true);
            Assert.That(f.Cleared, Is.True);
            Assert.That(f.Shots, Is.Empty);
        }

        /// <summary>Measure sustained pressure in each lock phase without counting shots outside the camera.</summary>
        [Test]
        public void EachLockSustainsMoreCrossfire()
        {
            var gate = new RoostGateDuel();
            var f = new Flight(10) { Duel = gate };
            int previous = 0;
            for (int stage = 0; stage < 3; stage++)
            {
                int sum = 0, peak = 0;
                for (int i = 0; i < 120 * 9; i++)
                {
                    f.Invulnerable = 1;
                    f.Tick(Vector2.zero, false);
                    if (i < 360 || i % 12 != 0) continue;
                    int count = 0;
                    foreach (var shot in f.Bullets)
                        if (Mathf.Abs(shot.Position.x) <= 640 && shot.Position.y is >= 0 and <= 800) count++;
                    sum += count;
                    peak = Mathf.Max(count, peak);
                }
                int mean = sum / 60;
                TestContext.WriteLine($"Lock {stage + 1} mean {mean}, peak {peak}");
                Assert.That(mean, Is.GreaterThan(previous + 15));
                previous = mean;
                for (int i = 0; i < RoostGateDuel.Armor; i++) gate.Intercept(f, gate.Target);
            }
            Assert.That(previous, Is.GreaterThan(130));
        }

        /// <summary>Exercise terminal loss, direct retry, an armed clear and the chapter boundary.</summary>
        [Test]
        public void RetrySkipsCardAndDaybreakReturnsToCover()
        {
            var run = new Run();
            run.Select(-1);
            run.Update(0, true, false);
            Assert.That(run.Chapter, Is.EqualTo(10));
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            run.Update(0, true, false);
            for (int i = 0; i < 120 * 180 && run.Level.Life > 0; i++) run.Level.Tick(Vector2.zero, false);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Lost));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            var f = run.Level;
            for (int i = 0; i < 585 * 120 && f.Life > 0 && !f.Cleared; i += 2)
            {
                float dx = Pilot.Target(f) - f.Saddle.x;
                var move = Mathf.Abs(dx) > 3 ? Vector2.right * Mathf.Sign(dx) : Vector2.zero;
                bool bomb = f.Ground.Target != null;
                f.Tick(move, true, bomb);
                f.Tick(move, true, bomb);
            }
            Assert.That(f.Cavern.Released, Is.Positive, $"Stopped at {f.Time:F1}s, health {f.Duel?.Health}");
            Assert.That(f.Time, Is.InRange(450f, 585f));
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Clear));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Cover));
        }
    }
}

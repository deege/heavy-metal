using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class SyrinxTests
    {
        /// <summary>The knight follows its marked lane after firing, even when the rider dodges.</summary>
        [Test]
        public void ChimeKnightDivesAlongTheWarning()
        {
            var f = new Flight(8);
            var g = Flight.Guard.Spawn(Machine.ChimeKnight, 160);
            g.Next = 1.8f;
            g.Age = .95f;
            Syrinx.Move(f, g);
            var lane = g.Dive;
            f.Saddle.x = 350;
            g.Age = g.Next;
            Syrinx.Move(f, g);
            Assert.That(g.Beat, Is.EqualTo(1));
            var start = g.Position;
            g.Age += .68f;
            Syrinx.Move(f, g);
            Assert.That(Vector2.Distance(g.Position, start + lane * 154.5f), Is.LessThan(.01f));
        }

        /// <summary>A delayed first volley cannot send a diving guard back to its starting altitude.</summary>
        [TestCase(8, Machine.ChimeKnight, 2, 309)]
        [TestCase(9, Machine.Huntsman, 14, 343)]
        public void DelayedVolleyKeepsDiveClock(int chapter, Machine type, int hold, int speed)
        {
            var f = new Flight(chapter);
            f.Saddle.y = 516;
            var g = Flight.Guard.Spawn(type, 160);
            g.Dive = chapter == 8 ? Vector2.down : new Vector2(.6f, -.8f);
            g.Age = g.Next = 1.8f;
            f.Guards.Add(g);
            for (int tick = 0; tick < 90 && g.Beat == 0; tick++)
                f.Tick(tick < hold ? Vector2.zero : Vector2.down, false);

            Assert.That(g.Beat, Is.EqualTo(1));
            Assert.That(g.FiredAt, Is.GreaterThan(2));
            var before = g.Position;
            f.Tick(Vector2.down, false);
            Assert.That(Vector2.Distance(g.Position, before + g.Dive * (speed * Flight.Step)), Is.LessThan(.01f));
            Assert.That(g.Beat, Is.EqualTo(1));
        }

        /// <summary>Check the actual route, including launch points, artwork and timed fragments.</summary>
        [Test]
        public void TempleRoster()
        {
            var f = new Flight(8);
            var cast = new HashSet<Machine>();
            var rounds = new HashSet<Ammo>();
            for (int tick = 120; tick < 240 * 120; tick += 120)
            {
                f.Temple.Advance(f, tick, 120);
                foreach (var g in f.Guards)
                {
                    if (!cast.Add(g.Type)) continue;
                    f.Bullets.Clear();
                    f.Muzzles.Clear();
                    while (g.Age < 3 && f.Bullets.Count == 0)
                    {
                        g.Age += Flight.Step;
                        Syrinx.Move(f, g);
                    }
                    CheckOrigins();
                }
                f.Guards.Clear();
            }
            Assert.That(cast.Count, Is.EqualTo(10));
            f.Duel = null;
            foreach (TemplePost post in f.Sites)
            {
                if (!cast.Add(post.Type)) continue;
                f.Bullets.Clear();
                f.Muzzles.Clear();
                post.Position = new Vector2(post.World.x, 515);
                for (int i = 0; i < 3 * 120 && f.Bullets.Count == 0; i++) post.Defend(f);
                CheckOrigins();
            }
            Assert.That(cast.Count, Is.EqualTo(16));
            Assert.That(rounds.Count, Is.EqualTo(12));
            foreach (var type in cast) CheckStrip(type, 256);
            foreach (var type in new[] { Machine.TempleSentinel, Machine.BeamCore, Machine.RingCore, Machine.BurstCore })
                CheckStrip(type, 448);
            var atlas = Resources.Load<Texture2D>("Art/SyrinxRounds");
            Assert.That((atlas.width, atlas.height), Is.EqualTo((512, 384)));

            void CheckOrigins()
            {
                Assert.That(f.Bullets, Is.Not.Empty);
                foreach (var b in f.Bullets)
                {
                    Assert.That(f.Muzzles.Exists(m => m.position == b.Origin), Is.True, b.Style.ToString());
                    rounds.Add(b.Style);
                }
            }

            void CheckStrip(Machine type, int size)
            {
                var image = Resources.Load<Texture2D>("Art/" + type + "Strip");
                Assert.That((image.width, image.height), Is.EqualTo((4 * size, 8 * size)), type.ToString());
            }
        }

        /// <summary>Drop a bomb on each emplacement through the normal target window.</summary>
        [Test]
        public void SixGroundTargets()
        {
            Pilot.CheckBombTargets<TemplePost>(new Flight(8));
        }

        /// <summary>The charge and break are safe even at the centre of the projected ray.</summary>
        [TestCase(.53f, 4)]
        [TestCase(1.65f, 3)]
        [TestCase(2.2f, 4)]
        [TestCase(2.91f, 3)]
        public void BeamContact(float phase, int life)
        {
            var f = new Flight(8);
            var beam = new TempleBeam();
            var start = new Vector2(0, 666);
            f.Saddle = new Vector2(611, 516);
            beam.Sweep(f, start, phase, 1);
            f.Saddle = Vector2.Lerp(start, beam.End, .7f);
            beam.Sweep(f, start, phase, 1);
            Assert.That(f.Life, Is.EqualTo(life));
        }

        /// <summary>Choose each first kill and confirm that its attack stays silent through the next full cycle.</summary>
        [TestCase(0, 1, 2)]
        [TestCase(0, 2, 1)]
        [TestCase(1, 0, 2)]
        [TestCase(1, 2, 0)]
        [TestCase(2, 0, 1)]
        [TestCase(2, 1, 0)]
        public void CoreOrder(int first, int second, int third)
        {
            var boss = new ThreeCores();
            var f = new Flight(8) { Duel = boss };
            Assert.That(boss.Intercept(f, boss.Center(first)), Is.False);
            for (int i = 0; i < 390; i++) boss.Tick(f);
            foreach (int target in new[] { first, second, third })
            {
                float tempo = boss.Tempo;
                for (int i = 0; i < ThreeCores.Armor; i++)
                    Assert.That(boss.Intercept(f, boss.Center(target)), Is.True);
                Assert.That(boss.Intercept(f, boss.Center(target)), Is.False);
                if (target == third) break;
                Assert.That(boss.Tempo, Is.GreaterThan(tempo));
                Assert.That(f.Cleared, Is.False);
                float start = boss.Age;
                for (int i = 0; i < 600; i++)
                {
                    boss.Tick(f);
                    if (boss.Plates[0] == 0) Assert.That(boss.Beam.Live, Is.False);
                }
                for (int i = 0; i < boss.Plates.Length; i++)
                    Assert.That(boss.Fired[i] > start, Is.EqualTo(boss.Plates[i] > 0));
            }
            Assert.That(f.Duel, Is.Null);
            Assert.That(f.Cleared, Is.True);
            Assert.That(f.Bullets, Is.Empty);
        }

        /// <summary>Detonating ink should surround its break point. Eyes use the rider's
        /// current position, and the mortar scatters its fragments downward.</summary>
        [TestCase(Ammo.InkNova, 9)]
        [TestCase(Ammo.Eye, 3)]
        [TestCase(Ammo.Censer, 5)]
        public void TimedRounds(Ammo type, int count)
        {
            var f = new Flight(8);
            var p = new Vector2(-270, 501);
            f.Bullets.Add(new Flight.Bullet(p, Vector2.zero, type) { Fuse = Flight.Step });
            f.Tick(Vector2.zero, false);
            Assert.That(f.Bullets.Count, Is.EqualTo(count));
            Assert.That(f.Sparks.Count, Is.EqualTo(1));
            Assert.That(f.Muzzles[0].position, Is.EqualTo(p));
            foreach (var b in f.Bullets) Assert.That(b.Origin, Is.EqualTo(p));
            if (type == Ammo.InkNova) Assert.That(f.Bullets.Exists(b => b.Velocity.y > 0), Is.True);
            if (type == Ammo.Censer) Assert.That(f.Bullets.TrueForAll(b => b.Velocity.y < 0), Is.True);
            if (type == Ammo.Eye)
                Assert.That(Vector2.Dot(f.Bullets[1].Velocity.normalized, (f.Saddle - p).normalized), Is.GreaterThan(.999f));
        }

        /// <summary>Exercise the temple menu slot, a terminal loss, a direct retry and an armed clear.</summary>
        [Test]
        public void TempleRetryAndClear()
        {
            var run = new Run();
            run.Select(7);
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            run.Update(0, true, false);
            Assert.That(run.Level.Temple, Is.Not.Null);
            Pilot.LoseAndRetry(run, 180);
            var f = run.Level;
            Assert.That(f.Life, Is.EqualTo(4));
            for (int i = 0; i < 585 * 120 && f.Life > 0 && !f.Cleared; i += 2)
            {
                var move = Pilot.Move(f);
                bool bomb = f.Ground.Target != null;
                f.Tick(move, true, bomb);
                f.Tick(move, true, bomb);
            }
            Assert.That(f.Cleared, Is.True);
            Assert.That(f.Time, Is.InRange(450f, 585f));
            Assert.That(System.Array.Exists(f.Sites, site => site.Wrecked), Is.True);
            for (int i = 0; i < 240; i++) f.Tick(Vector2.zero, false);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Clear));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            Assert.That(run.Chapter, Is.EqualTo(9));
        }
    }
}

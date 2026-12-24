using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class KeepTests
    {
        /// <summary>Exercise each formation and check the imported idle and release strips.</summary>
        [Test]
        public void FullRosterFiresFromVisibleSockets()
        {
            var f = new Flight(9);
            var cast = new HashSet<Machine>();
            for (int i = 1; i < 240; i++)
            {
                f.Fortress.Advance(f, i * 120, 120);
                f.Duel = null;
                foreach (var g in f.Guards)
                {
                    if (!cast.Add(g.Type)) continue;
                    for (int j = 0; j < 300 && g.Beat == 0; j++)
                    {
                        g.Age += Flight.Step;
                        Keep.Move(f, g);
                    }
                    CheckMuzzle(g.Type);
                }
                f.Guards.Clear();
            }
            Assert.That(cast.Count, Is.EqualTo(10));
            foreach (KeepPost post in f.Sites)
            {
                if (!cast.Add(post.Type)) continue;
                post.Position.y = 526;
                for (int j = 0; j < 260 && post.FiredAt < 0; j++) post.Defend(f);
                CheckMuzzle(post.Type);
            }
            Assert.That(cast.Count, Is.EqualTo(16));
            CheckStrip(Machine.ChiefWarden, 448);
            CheckStrip(Machine.LastWard, 448);
            CheckStrip(Machine.Unbound, 448);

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
                Assert.That((texture.width, texture.height), Is.EqualTo((4 * size, (type == Machine.Unbound ? 4 : 8) * size)), type.ToString());
            }
        }

        /// <summary>Use the normal bomb window once per emplacement type.</summary>
        [Test]
        public void AllSixEmplacementsAcceptBombs()
        {
            var f = new Flight(9);
            var hit = new HashSet<Machine>();
            foreach (KeepPost post in f.Sites)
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

        /// <summary>Compare the advertised opening to the row that follows it.</summary>
        [Test]
        public void GateAdvertisesReachableGapAndFiresFromBehind()
        {
            var ward = new LastWardDuel();
            var f = new Flight(9) { Duel = ward };
            for (int i = 0; i < 6; i++)
            {
                while (ward.Row > f.Saddle.y)
                {
                    f.Saddle.x = ward.Gap;
                    ward.Tick(f);
                }
                Assert.That(f.Life, Is.EqualTo(4));
                Assert.That(f.Bullets.Exists(b => b.Velocity.y > 0), Is.True);
                float preview = ward.NextGap, width = ward.NextWidth;
                Assert.That(Mathf.Abs(preview - ward.Gap), Is.LessThan(330));
                f.Saddle.x = ward.Gap - ward.Width;
                ward.Tick(f);
                Assert.That(f.Life, Is.EqualTo(3));
                while (ward.Row < 0 || ward.Phase > 1) ward.Tick(f);
                Assert.That(ward.Gap, Is.EqualTo(preview));
                Assert.That(ward.Width, Is.EqualTo(width));
                f.Invulnerable = 0;
                f.Life = 4;
            }
        }

        /// <summary>Moving away after the warning leaves the committed lane safe to pass beside.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void BatCommitsBeforeDiving(bool dodge)
        {
            var warden = new WardenDuel { Age = 3.4f };
            var f = new Flight(9) { Duel = warden };
            f.Saddle.x = 121;
            while (!warden.Marking) warden.Tick(f);
            if (dodge) f.Saddle.x -= 167;
            while (!warden.Diving) warden.Tick(f);
            Assert.That(warden.Lane, Is.EqualTo(121));
            Assert.That(warden.Open, Is.False);
            Assert.That(f.Life, Is.EqualTo(4));
            while (warden.Diving) warden.Tick(f);
            Assert.That(f.Life, Is.EqualTo(dodge ? 4 : 3));
        }

        /// <summary>Either order frees the captive once, then the escape runs without player fire.</summary>
        [TestCase(0)]
        [TestCase(1)]
        public void OnlyHarnessLocksCanBeHitInEitherOrder(int first)
        {
            var w = new WardenDuel { Age = 2 };
            var f = new Flight(9) { Duel = w, Time = 1 };
            Assert.That(w.Intercept(f, w.Center), Is.False);
            foreach (int side in new[] { first, 1 - first })
            {
                for (int i = 0; i < WardenDuel.Armor; i++) Assert.That(w.Intercept(f, w.Lock(side)), Is.True);
                Assert.That(w.Intercept(f, w.Lock(side)), Is.False);
            }
            Assert.That(f.Cleared, Is.False);
            Assert.That(f.Duel, Is.Null);
            for (int i = 0; i < 490; i++) f.Tick(Vector2.zero, true);
            Assert.That(f.Cleared, Is.True);
            Assert.That(f.Shots, Is.Empty);
        }

        /// <summary>Exercise terminal loss, direct retry, an armed clear and the chapter boundary.</summary>
        [Test]
        public void RetrySkipsCardAndRescueOpensTheRoost()
        {
            var run = new Run();
            run.Select(-2);
            run.Update(0, true, false);
            Assert.That(run.Chapter, Is.EqualTo(9));
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            run.Update(0, true, false);
            for (int i = 0; i < 120 * 180 && run.Level.Life > 0; i++) run.Level.Tick(Vector2.zero, false);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Lost));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            var f = run.Level;
            for (int i = 0; i < 330 * 120 && f.Life > 0 && !f.Cleared; i += 2)
            {
                float dx = Pilot.Target(f) - f.Saddle.x;
                var move = Mathf.Abs(dx) > 3 ? Vector2.right * Mathf.Sign(dx) : Vector2.zero;
                bool bomb = f.Ground.Target != null;
                f.Tick(move, true, bomb);
                f.Tick(move, true, bomb);
            }
            Assert.That(f.Fortress.Released, Is.Positive, $"Stopped at {f.Time:F1}s, health {f.Duel?.Health}");
            Assert.That(f.Time, Is.InRange(270f, 330f));
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Clear));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            Assert.That(run.Chapter, Is.EqualTo(10));
        }
    }
}

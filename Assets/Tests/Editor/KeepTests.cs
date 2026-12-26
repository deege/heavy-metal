using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class KeepTests
    {
        /// <summary>Exercise each formation and check the imported idle and release strips.</summary>
        [Test]
        public void FullRosterShotsMatchMuzzleFlashes()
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
                    CheckStrip(g.Type, 256);
                    Pilot.CheckMuzzle(f, g.Type);
                }
                f.Guards.Clear();
            }
            Assert.That(cast.Count, Is.EqualTo(10));
            foreach (KeepPost post in f.Sites)
            {
                if (!cast.Add(post.Type)) continue;
                post.Position.y = 526;
                for (int j = 0; j < 260 && post.FiredAt < 0; j++) post.Defend(f);
                CheckStrip(post.Type, 256);
                Pilot.CheckMuzzle(f, post.Type);
            }
            Assert.That(cast.Count, Is.EqualTo(16));
            CheckStrip(Machine.ChiefWarden, 448);
            CheckStrip(Machine.LastWard, 448);
            CheckStrip(Machine.Unbound, 448);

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
            Pilot.CheckBombTargets<KeepPost>(new Flight(9));
        }

        /// <summary>Compare the advertised opening to the row that follows it.</summary>
        [Test]
        public void GateAdvertisesReachableGapAndFiresFromBehind()
        {
            var ward = new LastWardDuel();
            var f = new Flight(9) { Duel = ward };
            for (int i = 0; i < 6; i++)
            {
                f.Bullets.Clear();
                Pilot.AdvanceWhile(() => ward.Row > f.Saddle.y, () =>
                {
                    f.Saddle.x = ward.Gap;
                    ward.Tick(f);
                });
                Assert.That(f.Life, Is.EqualTo(4));
                Assert.That(f.Bullets.Exists(b => b.Velocity.y > 0), Is.True);
                float preview = ward.NextGap, width = ward.NextWidth;
                Assert.That(Mathf.Abs(preview - ward.Gap), Is.LessThan(330));
                f.Saddle.x = ward.Gap - ward.Width;
                ward.Tick(f);
                Assert.That(f.Life, Is.EqualTo(3));
                Pilot.AdvanceWhile(() => ward.Row < 0 || ward.Phase > 1, () => ward.Tick(f));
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
            Pilot.AdvanceWhile(() => !warden.Marking, () => warden.Tick(f));
            if (dodge) f.Saddle.x -= 167;
            Pilot.AdvanceWhile(() => !warden.Diving, () => warden.Tick(f));
            Assert.That(warden.Lane, Is.EqualTo(121));
            Assert.That(warden.Open, Is.False);
            Assert.That(f.Life, Is.EqualTo(4));
            Pilot.AdvanceWhile(() => warden.Diving, () => warden.Tick(f));
            Assert.That(f.Life, Is.EqualTo(dodge ? 4 : 3));
        }

        /// <summary>The first fan adds aimed keys at half health even if both locks remain intact.</summary>
        [TestCase(0, 3)]
        [TestCase(1, 0)]
        public void SplitDamageTriggersAimedKeysAtHalfHealth(int aboveHalf, int keys)
        {
            var warden = new WardenDuel { Age = 1.39f };
            var f = new Flight(9) { Duel = warden };
            for (int hit = 0; hit < WardenDuel.Armor - aboveHalf; hit++)
                Assert.That(warden.Intercept(f, warden.Lock(hit % 2)), Is.True);
            Assert.That(warden.Locks, Is.All.Positive);
            warden.Tick(f);
            Assert.That(f.Bullets, Is.Not.Empty);
            Assert.That(f.Bullets.FindAll(b => b.Style == Ammo.Key && b.Origin == warden.Target),
                Has.Count.EqualTo(keys));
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
            Pilot.LoseAndRetry(run, 180);
            var f = run.Level;
            for (int i = 0; i < 585 * 120 && f.Life > 0 && !f.Cleared; i += 2)
            {
                var move = Pilot.Move(f);
                bool bomb = f.Ground.Target != null;
                f.Tick(move, true, bomb);
                f.Tick(move, true, bomb);
            }
            Assert.That(f.Fortress.Released, Is.Positive, $"Stopped at {f.Time:F1}s, health {f.Duel?.Health}");
            Assert.That(f.Time, Is.InRange(450f, 585f));
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Clear));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            Assert.That(run.Chapter, Is.EqualTo(10));
        }
    }
}

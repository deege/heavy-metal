using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class SideATests
    {
        /// <summary>Both stone fliers replace the floating bells. Each cache must stay on a dock or bridge.</summary>
        [Test]
        public void CanalRouteHasGargoylesAndGroundedCaches()
        {
            var f = new Flight(3);
            var district = f.Land;
            for (int i = 0; i < district.Sites.Length; i++)
            {
                Vector2 point = district.Sites[i].World;
                Assert.That(point.y, Is.EqualTo(650 + i * 395));
                Assert.That(i % 2 == 0 ? -point.x : point.x, Is.InRange(90f, 218f));
            }
            for (int second = 1; second < 112; second++) district.Advance(f, second * 120, 120);
            Assert.That(f.Guards.Exists(g => g.Type == Machine.Chorister), Is.True);
            Assert.That(f.Guards.Exists(g => g.Type == Machine.Cantor), Is.True);
            Assert.That(f.Guards.Exists(g => g.Type == Machine.Bell), Is.False);
        }

        /// <summary>On the first toll the diving twin remains vulnerable and emits its fan at the marked chest.</summary>
        [Test]
        public void GargoyleDiveMovesTheTargetAndShotOriginTogether()
        {
            var f = new Flight(3);
            var twins = new Bells(false);
            Vector2 perch = twins.Target;
            for (int i = 0; i < 120 && f.Toll == 0; i++) twins.Tick(f);
            Assert.That(f.Toll, Is.EqualTo(1));
            Assert.That(twins.Target.y, Is.LessThan(perch.y - 75));
            Assert.That(f.Muzzles[0].position, Is.EqualTo(twins.Target));
            Assert.That(twins.Intercept(f, perch), Is.False);
            Assert.That(twins.Intercept(f, twins.Target), Is.True);
        }

        /// <summary>Advance the clear prompt and confirm that retry preserves each selection.</summary>
        [Test]
        public void ChaptersAdvanceInSongOrder()
        {
            var run = new Run();
            run.Update(0, true, false);
            for (int chapter = 1; chapter <= 4; chapter++)
            {
                Assert.That(run.Page, Is.EqualTo(Page.Chapter));
                run.Update(0, true, false);
                Assert.That(run.Level.Chapter, Is.EqualTo(chapter));
                run.Level.Life = 0;
                run.Update(0, false, false);
                run.Update(0, true, false);
                Assert.That(run.Page, Is.EqualTo(Page.Flight));
                Assert.That(run.Level.Chapter, Is.EqualTo(chapter));
                Assert.That(run.Level.Life, Is.EqualTo(4));
                run.Level.Cleared = true;
                run.Update(0, false, false);
                run.Update(0, true, false);
            }
            Assert.That(run.Page, Is.EqualTo(Page.Cover));
            run.Select(1);
            Assert.That(run.Chapter, Is.EqualTo(1));
        }

        /// <summary>Check both travel clocks and late patterns with the ordinary flight controls.</summary>
        [TestCase(2, false)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        [TestCase(3, true)]
        public void ClearHighlands(int chapter, bool bombs)
        {
            var f = new Flight(chapter);
            bool mid = false, last = false, overlap = false;
            for (int i = 0; i < 330 * 60 && !f.Cleared && f.Life > 0; i++)
            {
                mid |= f.Duel is { Final: false };
                last |= f.Duel is { Final: true };
                overlap |= f.Bullets.Count > 0 && (f.Duel is DragonPass { Sweep: true, Phase: > 2.5f }
                    || f.Duel is Bells { Final: true, Phase: > 3.5f });
                float dx = Pilot.Target(f) - f.Saddle.x;
                Vector2 move = Mathf.Abs(dx) > 3 ? Vector2.right * Mathf.Sign(dx) : Vector2.zero;
                bool drop = bombs && f.Ground.Target != null;
                f.Tick(move, true, drop);
                f.Tick(move, true, drop);
            }
            Debug.Log($"Chapter {chapter} bombs={bombs} t={f.Time} lives={f.Life}");
            Assert.That(f.Cleared && mid && last && overlap, Is.True);
            Assert.That(f.Time, Is.InRange(270, 330));
        }

        /// <summary>Only a complete set of submerged seals unlocks the optional fight.</summary>
        [TestCase(2)]
        [TestCase(3)]
        public void SealsOpenSecretRoute(int count)
        {
            var f = new Flight(4);
            for (int i = 0; i < count; i++)
            {
                f.Guards.Add(Flight.Guard.Spawn(Machine.Seal, 0));
                f.Coast.Bomb(f, Vector2.zero, 72);
                f.Coast.Bomb(f, Vector2.zero, 72);
            }
            Assert.That(f.Coast.Seals, Is.EqualTo(count));
            f.Coast.Advance(f, 99 * 120, 120);
            Assert.That(f.Coast.Boss is { Queen: true }, Is.EqualTo(count == 3));
        }

        /// <summary>The tail is harmless while hollow, then hits exactly where the joints are drawn.</summary>
        [Test]
        public void TailWarnsBeforeContact()
        {
            var f = new Flight(2);
            var boss = new DragonPass(true) { Health = 30 };
            while (boss.Phase < 2) boss.Tick(f);
            Assert.That(boss.Sweep, Is.True);
            f.Saddle = boss.Joint(27);
            boss.Tick(f);
            Assert.That(f.Life, Is.EqualTo(4));
            while (boss.Phase < 2.6f) boss.Tick(f);
            Assert.That(f.Life, Is.EqualTo(3));
        }
    }
}

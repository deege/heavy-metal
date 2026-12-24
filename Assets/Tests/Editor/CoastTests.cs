using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WingRiot
{
    internal sealed class CoastTests : InputTestFixture
    {
        /// <summary>Both visible volleys leave the same socket as the warning on the open-jaw pose.</summary>
        [Test]
        public void EelFiresFromOpenJaws()
        {
            var f = new Flight(4);
            var eel = Flight.Guard.Spawn(Machine.Eel, 198);
            for (int volley = 0; volley < 2; volley++)
            {
                eel.Age = eel.Next - Flight.Guard.EelPeriod / 4;
                Assert.That(eel.EelFrame, Is.EqualTo(8));
                eel.Age = eel.Next + Flight.Step * .5f;
                DrownedCoast.Move(f, eel);
                Assert.That(eel.EelFrame, Is.Zero);
                var mouth = eel.Position + new Vector2(46, 28);
                Assert.That(f.Muzzles[^1].position, Is.EqualTo(mouth));
                Assert.That(f.Bullets.Count, Is.EqualTo(3));
                foreach (var round in f.Bullets) Assert.That(round.Origin, Is.EqualTo(mouth));
                f.Bullets.Clear();
            }
        }

        /// <summary>Check the last unsafe pixel and the first safe one for each projectile core.</summary>
        [TestCase(nameof(Ammo.Flare), 7)]
        [TestCase(nameof(Ammo.Harpoon), 9)]
        [TestCase(nameof(Ammo.Pulse), 10)]
        [TestCase(nameof(Ammo.Saw), 11)]
        [TestCase(nameof(Ammo.Shell), 17)]
        [TestCase(nameof(Ammo.Tempest), 20)]
        [TestCase(nameof(Ammo.Pearl), 32)]
        public void SolidCoreMatchesDamage(string name, int radius)
        {
            var f = new Flight(4);
            var ammo = System.Enum.Parse<Ammo>(name);
            Vector2 edge = f.Saddle + Vector2.right * (Flight.SaddleRadius + radius);
            f.Bullets.Add(new Flight.Bullet(edge + Vector2.right, Vector2.zero, ammo));
            f.Tick(Vector2.zero, false);
            Assert.That(f.Life, Is.EqualTo(4));
            f.Bullets.Add(new Flight.Bullet(edge, Vector2.zero, ammo));
            f.Tick(Vector2.zero, false);
            Assert.That(f.Life, Is.EqualTo(3));
            Assert.That(f.Sparks[0].ammo, Is.EqualTo(ammo));
        }

        /// <summary>Removing a deck gun cancels only its harpoon. Closed engine plates block sword hits.</summary>
        [Test]
        public void BombDisablesBroadside()
        {
            var f = new Flight(4);
            var ship = f.Coast.Boss = new CoastBoss(false);
            var cannon = ship.Mounts[0];
            f.Saddle = cannon.Position - Vector2.up * 165;
            f.Tick(Vector2.zero, false, true);
            Assert.That(f.Ground.Target, Is.SameAs(cannon));
            for (int i = 0; i < 194; i++) f.Tick(Vector2.zero, false);
            Assert.That(cannon.Wrecked, Is.True);
            Assert.That(f.Bullets.Count, Is.EqualTo(1));
            Assert.That(f.Bullets[0].Style, Is.EqualTo(Ammo.Harpoon));
            Assert.That(ship.Intercept(f, ship.Center), Is.True);
            Assert.That(ship.Health, Is.EqualTo(ship.Maximum));
        }

        /// <summary>Both menu devices can pick the coast without changing the flight bindings.</summary>
        [Test]
        public void SelectAndRetryCoast()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var keys = InputSystem.AddDevice<Keyboard>();
            Press(keys.upArrowKey);
            Assert.That(new Controls(keys, null).DifficultyAxis, Is.EqualTo(1));
            Release(keys.upArrowKey);
            Press(pad.dpad.down);
            Assert.That(new Controls(null, pad).DifficultyAxis, Is.EqualTo(-1));
            Release(pad.dpad.down);
            Press(keys.rightArrowKey);
            Assert.That(new Controls(keys, null).ChapterAxis, Is.EqualTo(1));
            Press(pad.dpad.left);
            Assert.That(new Controls(null, pad).ChapterAxis, Is.EqualTo(-1));
            var run = new Run();
            run.Select(3);
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            run.Update(0, true, false);
            var lost = run.Level;
            for (int i = 0; i < 120 * 120 && lost.Life > 0; i++) lost.Tick(Vector2.zero, false);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Lost));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            Assert.That(run.Level.Coast, Is.Not.Null);
            Assert.That(run.Level.Time, Is.Zero);
            Assert.That(run.Level.Life, Is.EqualTo(4));
        }

        /// <summary>Escape's clear screen offers the next chapter and a fresh flight.</summary>
        [Test]
        public void EscapeLeadsToBoneGorge()
        {
            var run = new Run();
            run.Update(0, true, false);
            run.Update(0, true, false);
            run.Level.Cleared = true;
            run.Update(0, false, false);
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            run.Update(10, false, false);
            Assert.That(run.Level.Chapter, Is.EqualTo(2));
        }

        /// <summary>The patrol is below sword height. Its lock follows the moving target until impact.</summary>
        [TestCase(nameof(Machine.Archer))]
        [TestCase(nameof(Machine.Corsair))]
        [TestCase(nameof(Machine.Eel))]
        [TestCase(nameof(Machine.Crusher))]
        public void BombSurfaceTargets(string name)
        {
            var type = System.Enum.Parse<Machine>(name);
            var f = new Flight(4);
            var g = new Flight.Guard { Type = type, Age = type == Machine.Eel ? 4 : 5.8f, Health = 2, Next = 8 };
            DrownedCoast.Move(f, g);
            f.Guards.Add(g);
            f.Saddle.x = g.Position.x;
            f.Shots.Add(new Flight.SwordShot(g.Position));
            f.Tick(Vector2.zero, false, true);
            Assert.That(f.Ground.Target, Is.SameAs(g));
            Assert.That(g.Health, Is.EqualTo(2));
            for (int i = 0; i < 55; i++) f.Tick(Vector2.zero, false);
            Assert.That(g.Wrecked, Is.True);
            Assert.That(f.Score, Is.EqualTo(250));
        }

        /// <summary>Both passes leave the same wide central opening between falling needles.</summary>
        [TestCase(-1)]
        [TestCase(1)]
        public void RazorfinSkipsCentre(int side)
        {
            var f = new Flight(4);
            var g = Flight.Guard.Spawn(Machine.Razorfin, side * 300);
            for (int i = 0; i < 540; i++)
            {
                g.Age += Flight.Step;
                if (!DrownedCoast.Move(f, g)) break;
            }
            Assert.That(f.Bullets.Count, Is.EqualTo(8));
            foreach (var shot in f.Bullets)
            {
                Assert.That(Mathf.Abs(shot.Position.x), Is.GreaterThan(120));
                Assert.That(shot.Velocity.x, Is.Zero);
            }
        }

        /// <summary>Both claw ports fire at the same point beneath the shell.</summary>
        [Test]
        public void CrusherCrossesBothShotsBelowTheClaws()
        {
            var f = new Flight(4);
            var g = new Flight.Guard { Type = Machine.Crusher, Age = 1.36f, Next = 1.36f };
            DrownedCoast.Move(f, g);
            Assert.That(f.Bullets.Count, Is.EqualTo(2));
            foreach (var shot in f.Bullets)
            {
                Assert.That(shot.Style, Is.EqualTo(Ammo.Shell));
                float time = -230 / shot.Velocity.y;
                Assert.That(shot.Position.x + time * shot.Velocity.x, Is.EqualTo(g.Position.x).Within(.01f));
            }
        }

        /// <summary>Only living guard arms shoot. Their central pearl leaves the curled tip.</summary>
        [Test]
        public void GuardPearlUsesSurvivingArm()
        {
            var f = new Flight(4);
            var queen = f.Coast.Boss = new CoastBoss(true);
            queen.BreakMount(f, queen.Mounts[0]);
            for (int i = 0; i < 193; i++) queen.Tick(f);
            Assert.That(f.Bullets.Count, Is.EqualTo(3));
            Assert.That(f.Bullets[1].Style, Is.EqualTo(Ammo.Pearl));
            Assert.That(Vector2.Distance(f.Bullets[1].Position, CoastBoss.GuardTip(queen.Mounts[1])), Is.LessThan(1));
        }

        /// <summary>The second guard triggers one uninterrupted rise before the first live telegraph.</summary>
        [Test]
        public void QueenSurfacesBeforeAttacking()
        {
            var f = new Flight(4);
            var queen = f.Coast.Boss = new CoastBoss(true);
            queen.BreakMount(f, queen.Mounts[0]);
            Assert.That(queen.Rising, Is.False);
            queen.BreakMount(f, queen.Mounts[1]);
            Assert.That(queen.Rising, Is.True);
            Vector2 surface = queen.Surface;
            int ticks = 0;
            while (queen.Rising && ticks++ < 300)
            {
                Assert.That(queen.Clock, Is.Zero);
                Assert.That(queen.Intercept(f, queen.Center), Is.False);
                Assert.That(queen.Surface, Is.EqualTo(surface));
                queen.Tick(f);
            }
            Assert.That(ticks * Flight.Step, Is.EqualTo(CoastBoss.RiseTime).Within(Flight.Step * 1.1f));
            Assert.That(queen.Rising, Is.False);
            Assert.That(queen.Mark, Is.EqualTo(f.Saddle));
            Assert.That(queen.LashFrame(-1), Is.Zero);
            Assert.That(f.Bullets, Is.Empty);
            Assert.That(queen.Intercept(f, queen.Center), Is.True);
        }

        /// <summary>The two whips take turns. A telegraph predicts exactly one launch, even across a fan reset.</summary>
        [Test]
        public void QueenWhipsAlternateAtTheMarkedTips()
        {
            var f = new Flight(4);
            var queen = f.Coast.Boss = new CoastBoss(true);
            foreach (var arm in queen.Mounts) queen.BreakMount(f, arm);
            for (int i = 0; i < 300 && queen.Rising; i++) queen.Tick(f);
            int count = 0;
            var predicted = queen.ReleasePoint(-1);
            for (int i = 0; i < 7 * 120; i++)
            {
                queen.Tick(f);
                int side = count % 2 == 0 ? -1 : 1;
                if (queen.LashFrame(side) == 0) predicted = queen.ReleasePoint(side);
                foreach (var round in f.Bullets)
                {
                    if (round.Style != Ammo.Pearl) continue;
                    Assert.That(queen.LashFrame(side), Is.EqualTo(CoastBoss.ReleaseFrame));
                    Assert.That(round.Position, Is.EqualTo(queen.ThrowTip(side)));
                    Assert.That(Vector2.Distance(round.Position, predicted), Is.LessThan(.1f));
                    Assert.That(round.Velocity.y, Is.LessThan(0));
                    count++;
                }
                f.Bullets.Clear();
            }
            Assert.That(count, Is.EqualTo(7));
        }

        /// <summary>A committed bubble strike must give time to move off the old position.</summary>
        [Test]
        public void BubblesLockBeforeStrike()
        {
            var f = new Flight(4);
            var queen = f.Coast.Boss = new CoastBoss(true);
            for (int i = 0; i < 96; i++) f.Tick(Vector2.zero, false);
            var mark = f.Saddle;
            for (int i = 0; i < 110; i++) f.Tick(Vector2.right, false);
            Assert.That(queen.Mark, Is.EqualTo(mark));
            Assert.That(f.Life, Is.EqualTo(4));
            f.Saddle = mark;
            f.Tick(Vector2.zero, false);
            Assert.That(f.Life, Is.EqualTo(3));
        }

        /// <summary>Exercise every attack and boss phase with ordinary movement, hits and damage enabled.</summary>
        [TestCase(false, Difficulty.Normal)]
        [TestCase(true, Difficulty.Easy)]
        [TestCase(true, Difficulty.Normal)]
        [TestCase(true, Difficulty.Hard)]
        public void ClearCoast(bool bombs, Difficulty mode)
        {
            var f = new Flight(4, mode);
            int queenFrames = 0;
            bool ship = false, arms = false, heart = false, storm = false, cloud = false, strike = false;
            for (int i = 0; i < 810 * 60 && !f.Cleared && f.Life > 0; i++)
            {
                var boss = f.Coast.Boss;
                if (boss?.Queen == true) queenFrames++;
                ship |= boss is { Queen: false };
                cloud |= f.Duel is Cloudbreaker;
                strike |= boss?.Lightning == true;
                arms |= boss is { Guarded: true };
                heart |= boss is { Queen: true, Guarded: false, Enraged: false };
                storm |= boss is { Enraged: true };
                float dx = Pilot.Target(f) - f.Saddle.x;
                Vector2 move = Mathf.Abs(dx) > 3 ? Vector2.right * Mathf.Sign(dx) : Vector2.zero;
                bool drop = bombs && f.Ground.Target != null;
                f.Tick(move, true, drop);
                f.Tick(move, true, drop);
            }
            TestContext.WriteLine($"Coast {mode} bombs={bombs} t={f.Time} lives={f.Life} Queen={queenFrames / 60f:F1}s");
            Assert.That(ship && cloud && strike && f.Cleared, Is.True);
            Assert.That(f.Coast.Seals, Is.EqualTo(bombs ? 3 : 0));
            Assert.That(arms && heart && storm, Is.EqualTo(bombs));
            if (bombs) Assert.That(queenFrames / 60f, Is.InRange(150f, 210f));
            Assert.That(f.Time, Is.InRange(bombs ? 600 : 450, bombs ? 810 : 585));
        }
    }
}

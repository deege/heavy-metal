using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed class FarShoreTests
    {
        /// <summary>The Rampart atlas fits four columns and two rows of 512 by 448 frames.</summary>
        [Test]
        public void RampartAtlasHasEightFrames()
        {
            var sheet = Resources.Load<Texture2D>("Art/RampartStrip");
            Assert.That((sheet.width, sheet.height), Is.EqualTo((4 * 512, 2 * 448)));
        }

        /// <summary>Release on a real shot, then recover even if the quay scrolls out of range.</summary>
        [TestCase(Machine.Rampart, 5, 7)]
        [TestCase(Machine.Battery, 12, 15)]
        [TestCase(Machine.Lobber, 12, 15)]
        public void ShoreWeaponsReleaseAndRecover(Machine type, int release, int recovery)
        {
            var f = new Flight(5);
            var post = new RoyalPost(type, 130, 540);
            post.Defend(f);
            post.Countdown = Flight.Step;
            Assert.That(post.WeaponFrame(f.Time, true), Is.EqualTo(release - 1));
            post.Defend(f);
            Assert.That(f.Bullets, Is.Not.Empty);
            Assert.That(post.WeaponFrame(f.Time, true), Is.EqualTo(release));
            post.Position.y = 300;
            Assert.That(post.WeaponFrame(f.Time + .16f, true), Is.EqualTo(recovery));
            Assert.That(post.WeaponFrame(f.Time + .3f, true), Is.LessThan(release - 1));
        }

        /// <summary>Track the saddle until the warning, then keep the center bolt on the marked point as the quay scrolls.</summary>
        [TestCase(-1)]
        [TestCase(1)]
        public void BallistaTracksAndFiresAlongTheBow(int side)
        {
            var f = new Flight(5);
            var tower = new RoyalPost(Rampart, side * 216, 720);
            tower.Defend(f);
            Assert.That(tower.Aim, Is.EqualTo((f.Saddle - tower.Position).normalized));
            tower.Position.y = 600;
            f.Saddle.x = side * 420;
            var mark = f.Saddle;
            tower.Countdown = BombRun.Post.Warning + Flight.Step * .5f;
            tower.Defend(f);
            Assert.That(tower.Mark, Is.EqualTo(mark));
            f.Saddle.x = -side * 240;
            tower.Position.y -= 40;
            tower.Countdown = Flight.Step;
            tower.Defend(f);
            Assert.That(tower.Mark, Is.EqualTo(mark));
            Assert.That(f.Bullets.Count, Is.EqualTo(3));
            Vector2 aim = (mark - tower.Position).normalized;
            Assert.That(tower.Aim, Is.EqualTo(aim));
            Assert.That(f.Muzzles[0].position, Is.EqualTo(tower.Position + aim * (176 * .27f)));
            foreach (var bolt in f.Bullets)
                Assert.That(bolt.Origin, Is.EqualTo(tower.Muzzle));
            Assert.That(Vector2.Angle(f.Bullets[1].Velocity, aim), Is.LessThan(.1f));
            tower.Defend(f);
            Assert.That(tower.Mark, Is.EqualTo(f.Saddle));
            Assert.That(tower.BowAngle(f.Time + .05f), Is.EqualTo(Vector2.SignedAngle(Vector2.down, aim)).Within(.01f));
            Assert.That(tower.BowAngle(f.Time + .3f), Is.EqualTo(Vector2.SignedAngle(Vector2.down, tower.Aim)).Within(.01f));
        }

        /// <summary>Each quarter-resolution district must have a cell in the linear relief atlas.</summary>
        [Test]
        public void ReliefMatchesEstateGrid()
        {
            var atlas = Resources.Load<Texture2D>("Art/ShoreRelief");
            Assert.That((atlas.width, atlas.height), Is.EqualTo((1280, 1160)));
            Assert.That(atlas.isDataSRGB, Is.False);
        }

        /// <summary>The regular Falcon launches its fan at the point of the lance in the locked lane.</summary>
        [TestCase(-1)]
        [TestCase(1)]
        public void FalconFiresFromLance(int side)
        {
            var f = new Flight(5);
            var g = Flight.Guard.Spawn(Falcon, 150 * side);
            g.Dive = new Vector2(-.6f * side, -.8f);
            g.Age = 1.86f;
            FarShore.Move(f, g);
            Vector2 tip = g.Position + g.Dive * (202f * 128 / 448);
            Assert.That(f.Muzzles[0].position, Is.EqualTo(tip));
            Assert.That(f.Bullets.Count, Is.EqualTo(3));
            foreach (var shot in f.Bullets)
                Assert.That(shot.Origin, Is.EqualTo(tip));
        }

        /// <summary>Each thorn wall must start at the open rose on the flying bed.</summary>
        [Test]
        public void ThornWallStartsAtBloom()
        {
            var f = new Flight(5);
            var witch = Flight.Guard.Spawn(Thorn, 150);
            witch.Age = witch.Next;
            Assert.That(FarShore.CourtFrame(witch), Is.Zero);
            FarShore.Move(f, witch);
            Assert.That(FarShore.CourtFrame(witch), Is.Zero);
            Assert.That(f.Bullets.Count, Is.EqualTo(7));
            Vector2 bloom = witch.Position + Vector2.down * (146f * 128 / 448);
            Assert.That(f.Muzzles[0].position, Is.EqualTo(bloom));
            foreach (var shot in f.Bullets)
                Assert.That(Vector2.Distance(shot.Origin, bloom), Is.LessThan(.001f));
        }

        /// <summary>An oblique first wall and a direct second wall must leave room between their cores.</summary>
        [Test]
        public void ThornWallsStaySeparatedOnRetarget()
        {
            var f = new Flight(5);
            var witch = Flight.Guard.Spawn(Thorn, 340);
            witch.Age = witch.Next;
            FarShore.Move(f, witch);
            var first = f.Bullets[0];
            f.Saddle.x = witch.Position.x;
            for (int tick = 0; tick < 240 && witch.Beat == 1; tick++)
            {
                first.Advance();
                witch.Age += Flight.Step;
                FarShore.Move(f, witch);
            }
            Assert.That(witch.Beat, Is.EqualTo(2));
            var second = f.Bullets[^1];
            for (int tick = 0; tick < 72; tick++)
            {
                first.Advance();
                second.Advance();
            }
            Assert.That(second.Position.y - first.Position.y,
                Is.GreaterThan(2 * (first.Radius + second.Radius + 2 * Flight.SaddleRadius)));
        }

        /// <summary>Check both sides of the reset of the attack countdown.</summary>
        [Test]
        public void CastingPosesFollowAbilities()
        {
            var f = new Flight(5);
            var priestess = Flight.Guard.Spawn(Priestess, 100);
            var twin = Flight.Guard.Spawn(Twin, 150);
            foreach (int pose in new[] { 4, 12 })
            {
                priestess.Age = priestess.Next;
                twin.Age = twin.Next;
                Assert.That(FarShore.CourtFrame(twin), Is.EqualTo(pose));
                FarShore.Move(f, priestess);
                FarShore.Move(f, twin);
                Assert.That(FarShore.CourtFrame(priestess), Is.EqualTo(8));
                Assert.That(FarShore.CourtFrame(twin), Is.EqualTo(pose));
                Vector2 hand = f.Muzzles[^2].position;
                Assert.That(hand.x - twin.Position.x, Is.EqualTo(pose == 4 ? -32 : 36).Within(.001f));
                Assert.That(f.Muzzles[^1].position, Is.EqualTo(new Vector2(-hand.x, hand.y)));
            }
        }

        /// <summary>Check that the spill masks register with the full plate, including its upper overlap.</summary>
        [Test]
        public void CurrentsAlignWithTheirDistricts()
        {
            foreach (int i in new[] { 0, 2, 6, 7, 8, 9, 10, 11, 12, 13, 14 })
            {
                var plate = Resources.Load<Texture2D>($"Art/Estate{i:D2}");
                var mask = Resources.Load<Texture2D>($"Art/Current{i:D2}");
                Assert.That(mask, Is.Not.Null, $"Missing current for district {i}");
                Assert.That((mask.width * 2, mask.height * 2), Is.EqualTo((plate.width, plate.height)));
            }
        }

        /// <summary>Keep the face and diadem at two source pixels per gameplay pixel in each of 16 poses.</summary>
        [Test]
        public void PursuerKeepsFullRenderResolution()
        {
            var sheet = Resources.Load<Texture2D>("Art/PursuerStrip");
            Assert.That((sheet.width, sheet.height), Is.EqualTo((4 * 1216, 4 * 696)));
        }

        /// <summary>Count patrols and military decks separately. Neither bosses nor scenery count.</summary>
        [Test]
        public void PatrolsDeployElevenFliersAndFiveBatteryTypes()
        {
            var f = new Flight(5);
            var air = new HashSet<Machine>();
            var ground = new HashSet<Machine>();
            foreach (RoyalPost site in f.Sites) ground.Add(site.Type);
            for (int second = 0; second < 240; second++)
            {
                f.Shore.Advance(f, second * 120, 120);
                foreach (var g in f.Guards) air.Add(g.Type);
                f.Guards.Clear();
            }
            Assert.That(air.Count, Is.EqualTo(11));
            Assert.That(ground, Is.EquivalentTo(new[] { Wagon, Lobber, Battery, Rampart, Alchemist }));
        }

        /// <summary>Holding fire into a raised shield returns one pulse per intercepted blade.</summary>
        [Test]
        public void RoseShieldReturnsShotsThenOpens()
        {
            var f = new Flight(5);
            var rose = Flight.Guard.Spawn(Duelist, 132);
            f.Guards.Add(rose);
            rose.Age = 1.3f;
            FarShore.Move(f, rose);
            f.Shots.Add(new Flight.SwordShot(rose.Position));
            f.Tick(Vector2.zero, false);
            Assert.That(rose.Health, Is.EqualTo(8));
            Assert.That(f.Bullets.Count, Is.EqualTo(1));
            Assert.That(f.Bullets[0].Style, Is.EqualTo(Ammo.Pulse));
            f.Bullets.Clear();
            rose.Age = 2.1f;
            FarShore.Move(f, rose);
            f.Shots.Add(new Flight.SwordShot(rose.Position));
            f.Tick(Vector2.zero, false);
            Assert.That(rose.Health, Is.EqualTo(7));
            Assert.That(f.Bullets, Is.Empty);
        }

        /// <summary>Bombing the powder wagon can clear a passing flier at the same time.</summary>
        [Test]
        public void WagonCatchesNearbyPatrol()
        {
            var f = new Flight(5);
            var wagon = (RoyalPost)f.Sites[0];
            f.Saddle = wagon.World - Vector2.up * 165;
            f.Ground.Tick(f, 0, true);
            var scout = Flight.Guard.Spawn(Scout, 0);
            scout.Position = wagon.World + Vector2.left * 100;
            f.Guards.Add(scout);
            for (int i = 0; i < 60; i++) f.Ground.Tick(f, 0, false);
            Assert.That(wagon.Wrecked, Is.True);
            Assert.That(f.Guards, Is.Empty);
        }

        /// <summary>The port rotor is an optional target. Losing it removes one set of rotating shots.</summary>
        [Test]
        public void RotorLossSilencesOneSide()
        {
            var f = new Flight(5);
            var ship = new Squadron { Age = 1.51f };
            for (int shot = 0; shot < 17; shot++) ship.Intercept(f, ship.Rotor(-1));
            ship.Tick(f);
            Assert.That(ship.Engines, Is.EqualTo(new[] { 0, 17 }));
            Assert.That(f.Bullets.FindAll(b => b.Style == Ammo.Saw).Count, Is.EqualTo(4));
            Assert.That(ship.Health, Is.EqualTo(ship.Maximum));
        }

        /// <summary>Spiral shots, aimed bursts and their flashes all leave the animated lance tip.</summary>
        [Test]
        public void PursuerAttacksTrackTheRenderedLance()
        {
            var f = new Flight(5);
            var duel = new Pursuit();
            var poses = new HashSet<int>();
            var styles = new HashSet<Ammo>();
            int shots = 0;
            while (duel.Age < 12)
            {
                f.Bullets.Clear();
                f.Muzzles.Clear();
                duel.Tick(f);
                foreach (var bullet in f.Bullets)
                {
                    Assert.That(bullet.Position, Is.EqualTo(duel.Lance));
                    styles.Add(bullet.Style);
                }
                foreach (var muzzle in f.Muzzles)
                {
                    Assert.That(muzzle.position, Is.EqualTo(duel.Lance));
                    if (muzzle.ammo != Ammo.Harpoon) continue;
                    poses.Add(duel.Frame);
                    shots++;
                }
            }
            Assert.That(styles, Is.EquivalentTo(new[] { Ammo.Pulse, Ammo.Ember, Ammo.Harpoon }));
            Assert.That(shots, Is.EqualTo(4));
            Assert.That(poses.Count, Is.EqualTo(4));
        }

        /// <summary>Only the final phase keeps the spiral running through the targeted volley.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void LanceOverlapsSpiralAtLowHealth(bool overlap)
        {
            var f = new Flight(5);
            var duel = new Pursuit();
            duel.Health = duel.Maximum / 3 + (overlap ? 0 : 1);
            for (int tick = 0; tick < 1320; tick++) duel.Tick(f);
            f.Bullets.Clear();
            for (int tick = 0; tick < 60; tick++) duel.Tick(f);
            Assert.That(f.Bullets.Exists(b => b.Style == Ammo.Harpoon), Is.True);
            Assert.That(f.Bullets.Exists(b => b.Style != Ammo.Harpoon), Is.EqualTo(overlap));
        }

        /// <summary>The transport appears only after the duel and controls no longer fire during the turn.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void CompleteFarShore(bool bombs)
        {
            var f = new Flight(5);
            bool ship = false, knight = false, cargo = false;
            while (f.Time < 585 && !f.Cleared && f.Life > 0)
            {
                ship |= f.Duel is Squadron;
                knight |= f.Duel is Pursuit;
                if (f.Shore.Revealed)
                {
                    Assert.That(f.Duel, Is.Null);
                    Assert.That(f.Shots.Count + f.Guards.Count + f.Bullets.Count, Is.Zero);
                    cargo = true;
                }
                var move = Pilot.Move(f);
                bool drop = bombs && f.Ground.Target != null;
                f.Tick(move, true, drop);
                f.Tick(move, true, drop);
            }
            Debug.Log($"Far Shore bombs={bombs} t={f.Time} lives={f.Life} score={f.Score}");
            Assert.That(ship && knight && cargo && f.Cleared, Is.True);
            Assert.That(f.Time, Is.InRange(450, 585));
        }
    }
}

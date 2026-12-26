using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class SideATests
    {
        /// <summary>The Rider and Wyvern reach the open-jaw frame at both fans on either pass.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void DragonsBiteOnEachVolley(bool final)
        {
            var f = new Flight(2);
            var boss = new DragonPass(final);
            int volleys = 0;
            while (boss.Age < 8)
            {
                boss.Tick(f);
                if (f.Bullets.Count == 0) continue;
                Assert.That(boss.BiteFrame, Is.Zero);
                volleys++;
                f.Bullets.Clear();
            }
            Assert.That(volleys, Is.EqualTo(4));
        }

        /// <summary>Check the entrance shot and the repeat volley against the displayed wing pose.</summary>
        [Test]
        public void GlasswingOpensAllFourPanesWhenFiring()
        {
            var f = new Flight(3);
            var guard = Flight.Guard.Spawn(Machine.Glasswing, 170);
            int volleys = 0;
            while (guard.Age < 4)
            {
                guard.Age += Flight.Step;
                BellTowers.Move(f, guard);
                if (f.Bullets.Count == 0) continue;
                volleys++;
                Assert.That(f.Bullets.Count, Is.EqualTo(4));
                Assert.That(BellTowers.Pose(guard), Is.Zero);
                f.Bullets.Clear();
            }
            Assert.That(volleys, Is.EqualTo(2));
            Assert.That(guard.Beat, Is.EqualTo(2));
        }

        /// <summary>Both stone fliers replace the floating bells. Each cache must stay on a dock or bridge.</summary>
        [Test]
        public void CanalRouteHasGargoylesAndGroundedCaches()
        {
            var f = new Flight(3);
            var district = f.Land;
            for (int i = 0; i < 30; i++)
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

        /// <summary>Each district has distinct art and maps its table offsets to sniper positions on both banks.</summary>
        [Test]
        public void CanalSnipersMatchDistrictTable()
        {
            var sites = new Highlands(false).Sites;
            var plates = new HashSet<string>();
            int index = 30;
            foreach (var district in Highlands.City)
            {
                float centre = Highlands.FirstDistrict + Highlands.Span * plates.Count;
                Assert.That(plates.Add(district.plate), Is.True);
                Assert.That(Resources.Load<Texture2D>("Art/" + district.plate), Is.Not.Null);
                if (district.left is int left) CheckRoof(-472, centre + left);
                if (district.right is int right) CheckRoof(472, centre + right);
            }
            Assert.That(plates.Count, Is.EqualTo(16));
            Assert.That(index, Is.EqualTo(40));
            Assert.That(sites.Length, Is.EqualTo(index));

            void CheckRoof(float x, float y)
            {
                var post = (CanalPost)sites[index++];
                Assert.That(post.Type, Is.EqualTo(Machine.Sniper));
                Assert.That(post.World, Is.EqualTo(new Vector2(x, y)));
            }
        }

        /// <summary>Count actual spawns and armed sites, excluding caches, bosses and the earlier chapters' fliers.</summary>
        [Test]
        public void CanalFieldsElevenFliersAndFiveDefenders()
        {
            var f = new Flight(3) { Invulnerable = 500 };
            var air = new HashSet<Machine>();
            var ground = new HashSet<Machine>();
            for (int tick = 0; tick < 240 * 120; tick++)
            {
                f.Tick(Vector2.zero, false);
                f.Duel = null;
                foreach (var guard in f.Guards) air.Add(guard.Type);
                foreach (var site in f.Land.Sites)
                    if (site is CanalPost post && post.Active) ground.Add(post.Type);
            }
            Assert.That(air, Is.EquivalentTo(new[] { Machine.Chorister, Machine.Cantor, Machine.Glasswing,
                Machine.Rook, Machine.Censer, Machine.Reaper, Machine.Organist, Machine.Seraph, Machine.Prism,
                Machine.Binder, Machine.Chimera }));
            Assert.That(ground, Is.EquivalentTo(new[] { Machine.Watchman, Machine.Brazier, Machine.Capstan, Machine.Basilisk, Machine.Sniper }));
        }

        /// <summary>FlightView positions the weak points relative to the centre of each untrimmed pose.</summary>
        [TestCase("Stonewing", 340, 288)]
        [TestCase("Cantor", 340, 288)]
        [TestCase("Sanctum", 1040, 508)]
        public void CanalBossPosesKeepTheirFrameAndAnimate(string name, int width, int height)
        {
            var poses = new HashSet<Hash128>();
            for (int i = 0; i < 16; i++)
            {
                var pose = Resources.Load<Texture2D>($"Art/{name}{i}");
                Assert.That(pose, Is.Not.Null, $"{name}{i}");
                Assert.That((pose.width, pose.height), Is.EqualTo((width, height)), pose.name);
                Assert.That(poses.Add(pose.imageContentsHash), Is.True, pose.name);
            }
        }

        /// <summary>Give the player a full warning, hold the original mark, then disarm with one tracked bomb.</summary>
        [TestCase(Machine.Sniper, Ammo.Lance, 1)]
        [TestCase(Machine.Watchman, Ammo.Harpoon, 1)]
        [TestCase(Machine.Brazier, Ammo.Shell, 2)]
        [TestCase(Machine.Capstan, Ammo.Saw, 2)]
        [TestCase(Machine.Basilisk, Ammo.Tempest, 1)]
        public void CanalBatteryWarnsFiresAndCanBeBombed(Machine type, Ammo ammo, int count)
        {
            var f = new Flight(3);
            var post = new CanalPost(type, 150, 450);
            f.Land.Sites[0] = post;
            Vector2 mark = f.Saddle;
            for (int i = 0; i < 100; i++) post.Defend(f);
            Assert.That(post.Mark, Is.EqualTo(mark));
            Assert.That(f.Bullets, Is.Empty);
            Vector2 lockedMuzzle = post.Muzzle;
            f.Saddle = new Vector2(150, 285);
            for (int i = 0; i < 94; i++) post.Defend(f);
            Assert.That(f.Bullets.Count, Is.EqualTo(count));
            foreach (var shot in f.Bullets) Assert.That(shot.Style, Is.EqualTo(ammo));
            if (post.Type is Machine.Watchman or Machine.Sniper)
            {
                Assert.That(f.Bullets[0].Position, Is.EqualTo(lockedMuzzle));
                Assert.That(Vector2.Angle(f.Bullets[0].Velocity, mark - lockedMuzzle), Is.LessThan(.1f));
            }

            f.Shots.Add(new Flight.SwordShot(post.Position));
            f.Tick(Vector2.zero, false, true);
            Assert.That(f.Ground.Target, Is.SameAs(post));
            Assert.That(f.Shots, Is.Not.Empty);
            for (int i = 0; i < 54; i++) f.Tick(Vector2.zero, false);
            Assert.That(post.Wrecked, Is.True);
            Assert.That(f.Wrecks[0].type, Is.EqualTo(post.Type));
            f.Bullets.Clear();
            post.Countdown = 0;
            post.Defend(f);
            Assert.That(f.Bullets, Is.Empty);
        }

        /// <summary>Split once at the moving projectile, even if the original shooter is gone.</summary>
        [TestCase(Machine.Censer, 8)]
        [TestCase(Machine.Prism, 3)]
        public void FusedRoundsBreakIntoDistinctPatterns(Machine type, int fragments)
        {
            var f = new Flight(3);
            var guard = Flight.Guard.Spawn(type, 170);
            guard.Age = 1.3f;
            BellTowers.Move(f, guard);
            Assert.That(f.Bullets.Count, Is.EqualTo(1));
            var parent = f.Bullets[0];
            Assert.That(parent.Fuse, Is.GreaterThan(.8f));
            Vector2 end = parent.Position + parent.Velocity * parent.Fuse;
            for (int i = 0; i < 180 && f.Bullets.Count == 1; i++) f.Tick(Vector2.zero, false);
            Assert.That(f.Bullets.Count, Is.EqualTo(fragments));
            foreach (var child in f.Bullets)
            {
                Assert.That(child.Fuse, Is.Zero);
                Assert.That(Vector2.Distance(child.Position, end), Is.LessThan(2));
            }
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

        /// <summary>The rose opens after the entrance. Only the wounded Guardian echoes, leaving a centre lane.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void GuardianOpensAndSoundsTheGreatToll(bool wounded)
        {
            var boss = new Bells(true);
            var f = new Flight(3) { Duel = boss };
            if (wounded) boss.Health = boss.Maximum / 2;
            Assert.That(boss.Intercept(f, boss.Target), Is.False);
            while (boss.Age < Bells.Entrance + Bells.TollAt + .1f) boss.Tick(f);
            Assert.That(f.Toll, Is.EqualTo(4));
            int beforeEcho = f.Bullets.Count;
            while (boss.Age < Bells.Entrance + Bells.EchoAt + .1f) boss.Tick(f);
            Assert.That(f.Toll, Is.EqualTo(wounded ? 5 : 4));
            Assert.That(f.Bullets.Count - beforeEcho, Is.EqualTo(wounded ? 16 : 0));
            for (int i = beforeEcho; i < f.Bullets.Count; i++)
            {
                Vector2 v = f.Bullets[i].Velocity;
                if (v.y < 0) Assert.That(Mathf.Abs(v.x), Is.GreaterThan(60));
            }

            boss.Health = 1;
            Assert.That(boss.Intercept(f, boss.Target), Is.True);
            Assert.That(f.Cleared, Is.True);
            Assert.That(f.Bullets, Is.Empty);
            Assert.That(f.Wrecks[0].type, Is.EqualTo(Machine.Sanctum));
            Assert.That(f.Wrecks[^1].born, Is.GreaterThan(f.Time + .6f));
        }

        /// <summary>Advance the clear prompt and confirm that retry preserves each selection.</summary>
        [Test]
        public void ChaptersAdvanceInSongOrder()
        {
            var run = new Run();
            run.Update(0, true, false);
            for (int chapter = 1; chapter <= Run.Titles.Length; chapter++)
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
            for (int i = 0; i < 585 * 60 && !f.Cleared && f.Life > 0; i++)
            {
                mid |= f.Duel is { Final: false };
                last |= f.Duel is { Final: true };
                overlap |= f.Bullets.Count > 0 && (f.Duel is DragonPass { Sweep: true, Phase: > 2.5f }
                    || f.Duel is Bells { Final: true, Phase: > 3.5f });
                var move = Pilot.Move(f);
                bool drop = bombs && f.Ground.Target != null;
                f.Tick(move, true, drop);
                f.Tick(move, true, drop);
            }
            Debug.Log($"Chapter {chapter} bombs={bombs} t={f.Time} lives={f.Life}");
            Assert.That(f.Cleared && mid && last && overlap, Is.True);
            Assert.That(f.Time, Is.InRange(450, 585));
        }

        /// <summary>Only a complete set of submerged seals unlocks the optional fight.</summary>
        [TestCase(2)]
        [TestCase(3)]
        public void SealsOpenSecretRoute(int count)
        {
            var f = new Flight(4);
            Assert.That(f.Coast.Awakening(0), Is.Zero);
            for (int i = 0; i < count; i++)
            {
                f.Time = 30 + i * 18;
                f.Guards.Add(Flight.Guard.Spawn(Machine.Seal, 0));
                f.Coast.Bomb(f, Vector2.zero, 72);
                f.Coast.Bomb(f, Vector2.zero, 72);
                Assert.That(f.Coast.Awakening(f.Time), Is.EqualTo(i / 3f).Within(.001f));
                Assert.That(f.Coast.Awakening(f.Time + 2), Is.EqualTo((i + 1) / 3f).Within(.001f));
            }
            Assert.That(f.Coast.Seals, Is.EqualTo(count));
            Assert.That(f.Wrecks.Count, Is.EqualTo(count));
            f.Time = 99;
            f.Coast.Advance(f, 99 * 120, 120);
            Assert.That(f.Coast.Boss is { Queen: true }, Is.EqualTo(count == 3));
            if (count == 3)
            {
                f.Time += 40;
                Assert.That(f.Coast.Awakening(f.Time), Is.EqualTo(1));
                f.Coast.Boss = null;
            }
            f.Coast.Advance(f, 99 * 120 + 1, 120);
            Assert.That(f.Coast.Awakening(f.Time + 1), Is.InRange(.01f, count / 3f));
            Assert.That(f.Coast.Awakening(f.Time + 3), Is.Zero);
            Assert.That(new Flight(4).Coast.Seals, Is.Zero);
        }

        /// <summary>The tail is harmless while hollow, then hits exactly where the joints are drawn.</summary>
        [Test]
        public void TailWarnsBeforeContact()
        {
            var f = new Flight(2);
            var boss = new DragonPass(true) { Health = 30 };
            Pilot.AdvanceWhile(() => boss.Phase < 2, () => boss.Tick(f));
            Assert.That(boss.Sweep, Is.True);
            f.Saddle = boss.Joint(27);
            boss.Tick(f);
            Assert.That(f.Life, Is.EqualTo(4));
            Pilot.AdvanceWhile(() => boss.Phase < 2.6f, () => boss.Tick(f));
            Assert.That(f.Life, Is.EqualTo(3));
        }
    }
}

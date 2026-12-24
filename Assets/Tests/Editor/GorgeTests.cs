using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class GorgeTests
    {
        /// <summary>The riverbed, cliffs and firing decks each have a separate render.</summary>
        [Test]
        public void GorgeTerrainHasDistinctLayers()
        {
            var layers = new HashSet<Hash128>();
            foreach (string name in new[] { "GorgeWash", "GorgeBluff", "Crag", "Strata", "Burial", "Talons", "Thorax", "Jawbone" })
            {
                var texture = Resources.Load<Texture2D>("Art/" + name);
                Assert.That(texture, Is.Not.Null, name);
                Assert.That(layers.Add(texture.imageContentsHash), Is.True, name);
            }
        }

        /// <summary>Keep the painted flier pivots aligned with the shared firing and dive poses.</summary>
        [TestCase("Drone", 4)]
        [TestCase("Gargoyle", 6)]
        [TestCase("Harrier", 4)]
        [TestCase("Imp", 4)]
        [TestCase("Moth", 4)]
        public void GorgeFliersPreserveFrameSize(string name, int rows)
        {
            var frame = Resources.Load<Texture2D>("Art/" + name + (name == "Drone" ? "" : "0"));
            var sheet = Resources.Load<Texture2D>($"Art/Gorge{name}Strip");
            Assert.That(frame, Is.Not.Null);
            Assert.That(sheet, Is.Not.Null);
            Assert.That((sheet.width, sheet.height), Is.EqualTo((frame.width * 4, frame.height * rows)));
        }

        /// <summary>The second Kite crosses the first powder ledge after it comes into bomb range.</summary>
        [TestCase(12.4f, false)]
        [TestCase(13.3f, true)]
        public void FirstKegRewardsTimingTheFlyover(float dropTime, bool catchesKite)
        {
            var f = new Flight(2) { Invulnerable = 20 };
            var keg = f.Land.Sites[1];
            f.Saddle.x = keg.World.x;
            while (f.Time < dropTime) f.Tick(Vector2.zero, false);
            Assert.That(f.Ground.Target, Is.SameAs(keg));
            f.Tick(Vector2.zero, false, true);
            while (f.Ground.Remaining > 0) f.Tick(Vector2.zero, false);
            Assert.That(keg.Wrecked, Is.True);
            Assert.That(f.Wrecks.Exists(w => w.type == Machine.Kite), Is.EqualTo(catchesKite));
            Assert.That(f.Score, Is.EqualTo(catchesKite ? 350 : 250));
        }

        /// <summary>Only kegs amplify a bomb. A survivor can take another hit, but a spent keg cannot detonate again.</summary>
        [Test]
        public void PowderHitsMultipleFliersOnceWithinItsRadius()
        {
            var f = new Flight(2);
            var keg = f.Land.Sites[0] = new BombRun.Depot(0, 289);
            var heavy = Flight.Guard.Spawn(Machine.Herald, 0);
            var far = Flight.Guard.Spawn(Machine.Kite, 0);
            heavy.Position = keg.Position + Vector2.right * BombRun.KegRadius;
            far.Position = heavy.Position + Vector2.right;
            f.Guards.Add(heavy);
            f.Guards.Add(far);
            foreach (int x in new[] { -120, 85 })
                f.Guards.Add(new Flight.Guard { Type = Machine.Kite, Health = 4, Position = new Vector2(x, 289) });
            for (int i = 0; i < 170; i++) f.Ground.Tick(f, 0, true);
            Assert.That(f.Guards, Is.EquivalentTo(new[] { heavy, far }));
            Assert.That(heavy.Health, Is.EqualTo(4));
            Assert.That(far.Health, Is.EqualTo(4));
            Assert.That(f.Score, Is.EqualTo(450));
            Assert.That(f.Life, Is.EqualTo(4));
        }

        /// <summary>A bomb on the adjacent post alone cannot set off the powder across the gap.</summary>
        [TestCase(5, true)]
        [TestCase(16, true)]
        [TestCase(5, false)]
        public void PairedLedgesRewardTargetingThePowder(int index, bool targetKeg)
        {
            var f = new Flight(2);
            var keg = f.Land.Sites[index];
            var post = (GorgePost)f.Land.Sites[index - 1];
            var aim = targetKeg ? keg : post;
            f.Saddle.x = aim.World.x;
            float route = (aim.World.y - 289) / BombRun.Speed;
            f.Ground.Tick(f, route, true);
            while (f.Ground.Remaining > 0) f.Ground.Tick(f, route, false);
            Assert.That(post.Wrecked, Is.True);
            Assert.That(keg.Wrecked, Is.EqualTo(targetKeg));
            Assert.That(f.Score, Is.EqualTo(targetKeg ? 500 : 250));
        }

        /// <summary>Count the actual route with every ground post left alive and the two boss pauses skipped.</summary>
        [Test]
        public void GorgeFieldsElevenFliersAndFourGroundDefenders()
        {
            var level = new Flight(2) { Invulnerable = 500 };
            var fliers = new HashSet<Machine>();
            var posts = new HashSet<Machine>();
            for (int i = 0; i < 240 * 120; i++)
            {
                level.Tick(Vector2.zero, false);
                level.Duel = null;
                foreach (var g in level.Guards) fliers.Add(g.Type);
                foreach (var site in level.Land.Sites)
                    if (site is GorgePost post && post.Active) posts.Add(post.Type);
            }
            Assert.That(fliers.Count, Is.EqualTo(11));
            Assert.That(posts, Is.EquivalentTo(new[] { Machine.Ballista, Machine.Scorpion, Machine.Mortar, Machine.Oracle }));
            Assert.That(posts.Overlaps(fliers), Is.False);
            Assert.That(new Highlands(false).Sites, Has.None.InstanceOf<GorgePost>());
        }

        /// <summary>Exercise the firing pose, shot immunity, bomb tracking and disarm for every post.</summary>
        [TestCase("Ballista", "Harpoon", 1)]
        [TestCase("Mortar", "Shell", 1)]
        [TestCase("Scorpion", "Lance", 2)]
        [TestCase("Oracle", "Pulse", 6)]
        public void PostsFireAndCanBeBombed(string name, string ammo, int count)
        {
            var f = new Flight(2);
            var post = new GorgePost(System.Enum.Parse<Machine>(name), 0, 450) { Countdown = Flight.Step };
            f.Land.Sites[0] = post;
            f.Shots.Add(new Flight.SwordShot(new Vector2(0, 440)));
            f.Saddle = new Vector2(0, 285);
            f.Tick(Vector2.zero, false, true);
            Assert.That(f.Shots.Count, Is.EqualTo(1));
            Assert.That(f.Ground.Target, Is.SameAs(post));
            Assert.That(f.Bullets.Count, Is.EqualTo(count));
            foreach (var bullet in f.Bullets)
            {
                Assert.That(bullet.Style.ToString(), Is.EqualTo(ammo));
                Assert.That(Vector2.Distance(bullet.Position, post.Muzzle), Is.LessThan(3));
            }
            for (int i = 0; i < 53; i++) f.Tick(Vector2.zero, false);
            Assert.That(post.Wrecked, Is.True);
            Assert.That(f.Score, Is.EqualTo(250));
            Assert.That(f.Wrecks[0].type, Is.EqualTo(post.Type));
            post.Countdown = 0;
            f.Bullets.Clear();
            post.Defend(f);
            Assert.That(f.Bullets, Is.Empty);
        }
    }
}

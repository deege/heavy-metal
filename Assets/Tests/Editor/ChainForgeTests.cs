using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class ChainForgeTests
    {
        /// <summary>The 20-pixel side margin must cover the moving machinery at either edge of play.</summary>
        [Test]
        public void RaisedForgeLayerFitsTheDeck()
        {
            for (int k = 0; k < 16; k++)
            {
                var deck = Resources.Load<Texture2D>($"Art/Works{k:D2}");
                var rig = Resources.Load<Texture2D>($"Art/Rig{k:D2}");
                Assert.That((deck.width, deck.height), Is.EqualTo((1280, 1120)));
                Assert.That((rig.width, rig.height), Is.EqualTo((1320, 1120)));
            }
            Assert.That(FlightView.RigOffset(400, Vector2.zero), Is.EqualTo(Vector2.zero));
            var right = FlightView.RigOffset(800, new Vector2(48, 0));
            Assert.That(right.x, Is.InRange(-19f, -1f));
            Assert.That(right.y, Is.GreaterThan(0));
            Assert.That(FlightView.RigOffset(0, new Vector2(-48, 0)), Is.EqualTo(-right));
        }

        /// <summary>Every airborne and rail type has a playable formation and a complete Blender atlas.</summary>
        [Test]
        public void AllForgePatrolsDeployed()
        {
            var f = new Flight(6);
            var types = new HashSet<Machine>();
            foreach (ForgePost site in f.Sites)
            {
                Assert.That(Mathf.Abs(site.World.x), Is.EqualTo(224));
                types.Add(site.Type);
            }
            Assert.That(types.Count, Is.EqualTo(6));
            for (int second = 1; second < 240; second++)
            {
                f.Forge.Advance(f, second, 1);
                foreach (var guard in f.Guards) types.Add(guard.Type);
                f.Guards.Clear();
            }
            Assert.That(types.Count, Is.EqualTo(16));
            types.Add(Machine.StampingPress);
            types.Add(Machine.Forgemaster);
            foreach (var type in types)
            {
                var atlas = Resources.Load<Texture2D>("Art/" + type + "Strip");
                int pixels = type is Machine.StampingPress or Machine.Forgemaster ? 1792 : 1024;
                int height = type is Machine.StampingPress or Machine.Forgemaster or Machine.FuseCart ? pixels : 2 * pixels;
                Assert.That((atlas.width, atlas.height), Is.EqualTo((pixels, height)), type.ToString());
            }
        }

        /// <summary>Every actual launch, including the later rounds of rapid bursts, uses the attack take and shares its emitter with a muzzle flash.</summary>
        [Test]
        public void ForgeWeaponsFireFromTheReleasePose()
        {
            var f = new Flight(6);
            var roster = new HashSet<Machine>();
            for (int second = 1; second < 240; second++)
            {
                f.Forge.Advance(f, second, 1);
                foreach (var guard in f.Guards) roster.Add(guard.Type);
                f.Guards.Clear();
            }
            foreach (var type in roster)
            {
                var guard = Flight.Guard.Spawn(type, 210);
                bool windup = false, fired = false, recoil = false;
                for (int tick = 0; tick < 500; tick++)
                {
                    f.Time = guard.Age += Flight.Step;
                    f.Muzzles.Clear();
                    f.Bullets.Clear();
                    if (!ChainForge.Move(f, guard)) break;
                    int pose = ChainForge.Frame(guard);
                    windup |= pose is >= 16 and < 24;
                    recoil |= fired && pose >= 25;
                    if (f.Bullets.Count == 0) continue;
                    Assert.That(pose, Is.EqualTo(24), type.ToString());
                    CheckRelease(f, type);
                    fired = true;
                }
                Assert.That(windup && fired && recoil, Is.True, type.ToString());
            }
        }

        /// <summary>Only live guns use a release take. The fuse cart remains an explosive bomb target.</summary>
        [Test]
        public void RailWeaponsAndLoadedHarpoon()
        {
            var f = new Flight(6);
            foreach (ForgePost post in f.Sites)
            {
                post.Position.y = 590;
                f.Bullets.Clear();
                f.Muzzles.Clear();
                for (int i = 0; i < 200 && f.Bullets.Count == 0; i++)
                {
                    f.Time += Flight.Step;
                    post.Defend(f);
                }
                if (post.Type == Machine.FuseCart)
                {
                    Assert.That(f.Bullets, Is.Empty);
                    Assert.That(post.Frame(f.Time, true), Is.LessThan(16));
                    continue;
                }
                CheckRelease(f, post.Type);
                Assert.That(post.Frame(f.Time, true), Is.EqualTo(24));
                Assert.That(post.Frame(f.Time + .09f, true), Is.GreaterThan(24));
                if (post.Type == Machine.NailBattery) Assert.That(f.Muzzles.Count, Is.EqualTo(3));
                if (post.Type != Machine.WinchGuard) continue;
                var shot = f.Bullets[0];
                Assert.That((shot.Position - post.Position).magnitude, Is.EqualTo(42).Within(.01f));
                Assert.That(Vector2.Dot(shot.Velocity.normalized, post.Aim), Is.GreaterThan(.999f));
            }
        }

        static void CheckRelease(Flight f, Machine type)
        {
            Assert.That(f.Bullets, Is.Not.Empty, type.ToString());
            foreach (var shot in f.Bullets)
            {
                Assert.That(f.Muzzles.Exists(m => m.position == shot.Position && m.born == f.Time && m.ammo == shot.Style),
                    Is.True, type.ToString());
                var moved = shot;
                moved.Advance();
                Assert.That(moved.Position, Is.Not.EqualTo(moved.Origin));
            }
        }

        /// <summary>A projectile crossing the saddle leaves a style-matched impact and retires immediately.</summary>
        [Test]
        public void ForgeHitsEmitImpactEffects()
        {
            foreach (var style in new[] { Ammo.Lance, Ammo.Harpoon, Ammo.Ember, Ammo.Pulse, Ammo.Shell, Ammo.Saw, Ammo.Pearl, Ammo.Flare })
            {
                var f = new Flight(6);
                f.Fan(f.Saddle + Vector2.up, 0, 0, 0, 120, style);
                f.Tick(Vector2.zero, false);
                Assert.That(f.Life, Is.EqualTo(3));
                Assert.That(f.Bullets, Is.Empty);
                Assert.That(f.Sparks.Exists(s => s.ammo == style && s.position == f.Saddle && s.size > 40), Is.True);
            }
        }

        /// <summary>Both the rising furnace fire and the hammer fan light their physical sources.</summary>
        [Test]
        public void SmithLightsEachVentAndStrikesOnTheVolley()
        {
            var f = new Flight(6);
            var smith = new Smith();
            bool hammer = false, vents = false;
            for (int i = 0; i < 7 * 120; i++)
            {
                f.Time += Flight.Step;
                f.Bullets.Clear();
                f.Muzzles.Clear();
                smith.Tick(f);
                if (f.Bullets.Count == 0) continue;
                if (f.Muzzles.Count == 5) vents = f.Bullets.TrueForAll(b => b.Position.y == 17);
                if (f.Muzzles.Count == 1)
                    hammer = smith.Frame == 8 && f.Muzzles[0].position == smith.Hammer && f.Bullets.TrueForAll(b => b.Position == smith.Hammer);
            }
            Assert.That(hammer && vents, Is.True);
        }

        /// <summary>The cart's secondary blast reaches its paired gun beyond the ordinary bomb radius.</summary>
        [Test]
        public void BlastDisablesAdjacentBattery()
        {
            var f = new Flight(6);
            int i = System.Array.FindIndex(f.Sites, p => p is ForgePost { Type: Machine.FuseCart });
            var cart = f.Sites[i];
            f.Saddle.x = cart.World.x;
            float route = (cart.World.y - f.Saddle.y - 165) / BombRun.Speed;
            f.Ground.Tick(f, route, true);
            Assert.That(f.Ground.Target, Is.SameAs(cart));
            for (int tick = 0; tick < 55; tick++) f.Ground.Tick(f, route, false);
            Assert.That(cart.Wrecked && f.Sites[i + 1].Wrecked, Is.True);
        }

        /// <summary>Only the raised press accepts hits. Impact spawns exactly one fan.</summary>
        [Test]
        public void PressFiresOnContact()
        {
            var f = new Flight(6);
            var press = new Press { Age = 1.596f };
            Assert.That(press.Intercept(f, press.Target), Is.False);
            press.Tick(f);
            press.Tick(f);
            Assert.That(press.Frame, Is.EqualTo(8));
            Assert.That(f.Bullets.Count, Is.EqualTo(14));
            Assert.That(f.Muzzles[0].position, Is.EqualTo(press.Anvil));
            Assert.That(f.Bullets.TrueForAll(b => b.Origin == press.Anvil), Is.True);
            press.Age = 2.25f;
            Assert.That(press.Intercept(f, press.Target), Is.True);
        }

        /// <summary>A reversal holds the chain still before retracing the sweep. The low escape lane stays open.</summary>
        [Test]
        public void ChainBrakesBeforeReversal()
        {
            var f = new Flight(6);
            var boss = new Smith { Age = 1.5f, Health = 51 };
            boss.Tick(f);
            Assert.That(boss.Strikes(boss.Weight), Is.False);
            boss.Age = 4.2f;
            Assert.That(boss.Braking && boss.Strikes((boss.Hook + boss.Weight) * .5f), Is.True);
            var stop = boss.Weight;
            boss.Age = 4.8f;
            Assert.That(boss.Weight, Is.EqualTo(stop));
            Assert.That(boss.Strikes(new Vector2(stop.x, 60)), Is.False);
            boss.Age = 5.8f;
            Assert.That(boss.Weight.x, Is.LessThan(stop.x));
        }

        /// <summary>Wrap left from Escape, lose without input and retry straight into a fresh flight.</summary>
        [Test]
        public void RetryRaid()
        {
            var run = new Run();
            run.Select(-1);
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            run.Update(0, true, false);
            var lost = run.Level;
            for (int i = 0; i < 120 * 120 && lost.Life > 0; i++) lost.Tick(Vector2.zero, false);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Lost));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            Assert.That(run.Level.Forge, Is.Not.Null);
            Assert.That(run.Level.Time, Is.Zero);
            Assert.That(run.Level.Life, Is.EqualTo(4));
        }

        /// <summary>Clear both fights through ordinary player inputs with and without bombing the rails.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void ClearForge(bool bombs)
        {
            var f = new Flight(6);
            bool press = false, reversal = false;
            while (f.Time < 330 && !f.Cleared && f.Life > 0)
            {
                press |= f.Duel is Press;
                reversal |= f.Duel is Smith { Braking: true };
                float dx = Pilot.Target(f) - f.Saddle.x;
                var move = Mathf.Abs(dx) > 3 ? Vector2.right * Mathf.Sign(dx) : Vector2.zero;
                bool bomb = bombs && f.Ground.Target != null;
                f.Tick(move, true, bomb);
                f.Tick(move, true, bomb);
            }
            Debug.Log($"Forge bombs={bombs} t={f.Time} lives={f.Life} score={f.Score}");
            Assert.That(press && reversal && f.Cleared, Is.True);
            Assert.That(f.Time, Is.InRange(270, 330));
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed class StormFlightTests
    {
        /// <summary>Count deployed regular enemies. Seals and boss parts are objectives.</summary>
        [Test]
        public void StormlineDeploysElevenFliersAndFourSurfaceEnemies()
        {
            var f = new Flight(4);
            var air = new HashSet<Machine>();
            var water = new HashSet<Machine>();
            for (int second = 0; second < DrownedCoast.Abyss; second++)
            {
                f.Coast.Advance(f, second * 120, 120);
                foreach (var guard in f.Guards)
                    if (guard.Type != Seal) (guard.Surface ? water : air).Add(guard.Type);
                f.Guards.Clear();
            }
            Assert.That(water, Is.EquivalentTo(new[] { Archer, Corsair, Crusher, Eel }));
            Assert.That(air, Is.EquivalentTo(new[] { Harrier, Moth, Thunder, Lancer, Siren, Razorfin,
                Escort, Updraft, StormRay, Squall, Dragoon }));
        }

        /// <summary>The rear silhouette is harmless, then climbs before launching curved saws.</summary>
        [Test]
        public void UpdraftWarnsBeforeContactAndFiresAboveTheStartingLane()
        {
            var f = new Flight(4) { Saddle = new Vector2(475, 60) };
            var jet = Flight.Guard.Spawn(Updraft, 475);
            f.Guards.Add(jet);
            f.Shots.Add(new Flight.SwordShot(f.Saddle));
            for (int i = 0; i < 100; i++) f.Tick(Vector2.zero, false);
            Assert.That(jet.InCloud, Is.True);
            Assert.That(jet.Health, Is.EqualTo(4));
            Assert.That(f.Life, Is.EqualTo(4));
            Assert.That(f.Bullets, Is.Empty);
            for (int i = 0; i < 6; i++) f.Tick(Vector2.zero, false);
            Assert.That(f.Life, Is.EqualTo(3));
            jet.Age = StormFlight.Reveal + 1.53f;
            StormFlight.Move(f, jet);
            Assert.That(f.Bullets.Count, Is.EqualTo(2));
            var saw = f.Bullets[0];
            Assert.That(saw.Velocity.y, Is.Positive);
            for (int i = 0; i < 100; i++) saw.Advance();
            Assert.That(saw.Velocity.y, Is.Negative);
        }

        /// <summary>Three sword hits exhaust a shield, including shots outside the ship's hull.</summary>
        [Test]
        public void EscortShieldCanBeBroken()
        {
            var f = new Flight(4);
            var ship = Flight.Guard.Spawn(Escort, 430);
            ship.Age = 2;
            f.Guards.Add(ship);
            StormFlight.Move(f, ship);
            for (int i = 0; i < 4; i++)
            {
                f.Shots.Add(new Flight.SwordShot(ship.Position + new Vector2(67, -StormFlight.ShieldDepth(67) - 7)));
                f.Tick(Vector2.zero, false);
            }
            Assert.That(f.Shots.Count, Is.EqualTo(1));
            Assert.That(ship.Health, Is.EqualTo(4));
            Assert.That(ship.Shield, Is.Zero);
        }

        /// <summary>The dragoon locks once, throws through the old mark, then recalls on the same line.</summary>
        [Test]
        public void DragoonRecallsSpearPastTheLockedPoint()
        {
            var f = new Flight(4);
            var knight = Flight.Guard.Spawn(Dragoon, -275);
            knight.Age = StormFlight.LanceLock;
            StormFlight.Move(f, knight);
            var mark = f.Saddle;
            f.Saddle += Vector2.right * 200;
            knight.Age = StormFlight.LanceFire;
            StormFlight.Move(f, knight);
            var shot = f.Bullets[0];
            var direction = (mark - shot.Position).normalized;
            Assert.That(Vector2.Angle(shot.Velocity, direction), Is.LessThan(.1f));
            for (int i = 0; i < 360 && shot.Recall > 0; i++) shot.Advance();
            Assert.That(Vector2.Dot(shot.Position - mark, direction), Is.Positive);
            Assert.That(Vector2.Angle(shot.Velocity, -direction), Is.LessThan(.1f));
        }

        /// <summary>Eight accelerating charges bracket a double gap at mid-crossing.</summary>
        [Test]
        public void SquallSkipsTheCentralDrop()
        {
            var f = new Flight(4);
            var ship = Flight.Guard.Spawn(Squall, -300);
            for (int i = 0; i < 820; i++)
            {
                ship.Age += Flight.Step;
                StormFlight.Move(f, ship);
            }
            Assert.That(f.Bullets.Count, Is.EqualTo(8));
            foreach (var shot in f.Bullets)
            {
                Assert.That(shot.Gravity, Is.Positive);
                Assert.That(Mathf.Abs(shot.Position.x), Is.GreaterThan(100));
            }
        }

        /// <summary>Both sides of the ray's safe lane move together as the stream descends.</summary>
        [Test]
        public void StormRayMovesAnOpenGap()
        {
            var f = new Flight(4);
            var ray = Flight.Guard.Spawn(StormRay, 320);
            ray.Age = StormFlight.Reveal + .83f;
            StormFlight.Move(f, ray);
            Assert.That(f.Bullets.Count, Is.EqualTo(4));
            var left = f.Bullets[1];
            var right = f.Bullets[2];
            float x = left.Position.x;
            for (int i = 0; i < 49; i++)
            {
                left.Advance();
                right.Advance();
                Assert.That(right.Position.x - left.Position.x, Is.EqualTo(64).Within(.01f));
            }
            Assert.That(left.Position.x, Is.GreaterThan(x + 30));
        }
    }
}

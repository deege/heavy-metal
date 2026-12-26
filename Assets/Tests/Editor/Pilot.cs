using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal static class Pilot
    {
        /// <summary>Fail a stalled encounter after ten simulated seconds.</summary>
        internal static void AdvanceWhile(System.Func<bool> waiting, System.Action tick)
        {
            int remaining = Mathf.RoundToInt(10 / Flight.Step);
            while (waiting())
            {
                if (remaining-- == 0) Assert.Fail("Encounter did not advance within ten seconds");
                tick();
            }
        }

        /// <summary>Duck under the returning chain using the same movement limit as a human pilot.</summary>
        internal static Vector2 Move(Flight level)
        {
            if (level.Duel is Smith { Return: true } && level.Saddle.y > 88) return Vector2.down;
            float dx = Target(level) - level.Saddle.x;
            return Mathf.Abs(dx) > 3 ? Vector2.right * Mathf.Sign(dx) : Vector2.zero;
        }

        /// <summary>Acquire and destroy one post of each type through the normal bomb window.</summary>
        internal static void CheckBombTargets<T>(Flight f) where T : BombRun.Post
        {
            var hit = new HashSet<Machine>();
            foreach (T post in f.Sites)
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

        /// <summary>Require a fresh volley with a matching flash at each origin, then isolate the next weapon.</summary>
        internal static void CheckMuzzle(Flight f, Machine type)
        {
            Assert.That(f.Bullets, Is.Not.Empty, type.ToString());
            foreach (var bullet in f.Bullets)
                Assert.That(f.Muzzles.Exists(m => m.position == bullet.Origin), Is.True, type.ToString());
            f.Bullets.Clear();
            f.Muzzles.Clear();
        }

        /// <summary>Exercise loss and immediate retry through the run's usual page transitions.</summary>
        internal static void LoseAndRetry(Run run, int seconds)
        {
            int deadline = Mathf.RoundToInt(seconds / Flight.Step);
            for (int i = 0; i < deadline && run.Level.Life > 0; i++) run.Level.Tick(Vector2.zero, false);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Lost));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
        }

        /// <summary>The scripted pilot reads encounter cues and leads the dragon using its future position.</summary>
        internal static float Target(Flight level, bool pursueSentry = false)
        {
            var boss = level.Boss;
            if (boss != null)
            {
                if (boss.Gate) return boss.Clock < 4.97f ? boss.Gap : -Flight.Blade.x;
                float approach = pursueSentry ? 1.1f : 1.35f;
                return boss.Clock > 2.78f || boss.Clock < approach ? -346.5f : boss.Center.x - Flight.Blade.x;
            }

            float aim = 0;
            float nearest = float.MaxValue;
            foreach (var guard in level.Guards)
            {
                if (guard.Position.y < level.Tip.y || guard.Position.y >= nearest) continue;
                nearest = guard.Position.y;
                aim = guard.Position.x - Flight.Blade.x;
            }

            if (level.Coast?.Boss != null) aim = level.Coast.Boss.Target.x - Flight.Blade.x;
            if (level.Duel != null) aim = level.Duel.Target.x - Flight.Blade.x;
            if (level.Duel is DragonPass dragon)
            {
                float travel = (dragon.Target.y - level.Tip.y) / Flight.BladeSpeed;
                aim = dragon.Sweep ? -dragon.Side * 290 : dragon.At(dragon.Age + travel).x - Flight.Blade.x;
            }
            // Wait near the middle while the lens passes the left target, then return in the break.
            if (level.Duel is ThreeCores { Beam: var beam, Plates: var plates } && plates[0] > 0 &&
                (beam.Warning || beam.Live || beam.Crossing) && beam.End.x < 480)
                aim = Mathf.Max(-5, aim);
            if (level.Duel is LastWardDuel ward)
                aim = ward.Phase > 2.53f ? ward.NextGap : Mathf.Clamp(aim, ward.Gap - 88, ward.Gap + 88);
            if (level.Duel is WardenDuel warden && (warden.Marking || warden.Diving))
                aim = warden.Lane < 0 ? warden.Lane + 175 : warden.Lane - 175;
            if (level.Duel is ShutterDuel shutter && shutter.Row > 78 && shutter.Phase > .86f)
                aim = Mathf.Clamp(aim, shutter.Gap - 64, shutter.Gap + 64);
            var storm = level.Coast?.Boss;
            bool avoid = storm != null && (storm.Warning || storm.Lightning);
            if (avoid) aim = storm.StrikeX > 0 ? -124 : 124;
            float best = float.MaxValue, target = level.Saddle.x;
            for (int direction = -1; direction <= 1; direction++)
            {
                Vector2 velocity = Vector2.right * (direction * Flight.RiderSpeed);
                float x = level.Saddle.x + velocity.x / 60;
                if (Mathf.Abs(x) > 605) continue;
                float cost = Mathf.Abs(x - aim);
                foreach (var shot in level.Bullets)
                    cost += Risk(shot.Position - level.Saddle, shot.Velocity - velocity, 17 + shot.Radius);
                foreach (var guard in level.Guards)
                {
                    if (guard.Surface) continue;
                    var speed = level.Temple != null || level.Fortress != null || level.Cavern != null ? guard.Velocity : guard.Type is Machine.Gargoyle or Machine.Lancer ? guard.Dive * 465 :
                        Vector2.down * (guard.Type == Machine.Drone ? 158 : 124);
                    cost += Risk(guard.Position - level.Saddle, speed - velocity, 62);
                }
                if (level.Coast?.Boss is { Queen: true } queen && queen.Clock > .72f && queen.Clock < 2.1f)
                    cost += Mathf.Max(0, 104 - Mathf.Abs(x - queen.Mark.x)) * 13;
                if (avoid)
                    cost += Mathf.Max(0, 92 - Mathf.Abs(x - storm.StrikeX)) * 18;
                if (cost >= best) continue;
                best = cost;
                target = x;
            }
            return target;
        }

        /// <summary>Penalize a predicted close pass, giving priority to imminent danger.</summary>
        static float Risk(Vector2 offset, Vector2 relative, float margin)
        {
            float t = Mathf.Clamp(-Vector2.Dot(offset, relative) / Mathf.Max(relative.sqrMagnitude, 1), 0, .55f);
            float distance = (offset + relative * t).magnitude;
            return Mathf.Max(0, margin - distance) * (20 - t * 30);
        }
    }
}

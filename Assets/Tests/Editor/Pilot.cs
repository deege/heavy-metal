using UnityEngine;

namespace WingRiot
{
    internal static class Pilot
    {
        /// <summary>Duck under the returning chain using the same movement limit as a human pilot.</summary>
        internal static Vector2 Move(Flight level)
        {
            if (level.Duel is Smith { Return: true } && level.Saddle.y > 88) return Vector2.down;
            float dx = Target(level) - level.Saddle.x;
            return Mathf.Abs(dx) > 3 ? Vector2.right * Mathf.Sign(dx) : Vector2.zero;
        }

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

            // Choose left, right or hold using only visible positions and velocities.
            if (level.Coast?.Boss != null) aim = level.Coast.Boss.Target.x - Flight.Blade.x;
            if (level.Duel != null) aim = level.Duel.Target.x - Flight.Blade.x;
            if (level.Duel is DragonPass dragon)
            {
                float travel = (dragon.Target.y - level.Tip.y) / 840;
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
                Vector2 velocity = Vector2.right * (direction * 330);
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

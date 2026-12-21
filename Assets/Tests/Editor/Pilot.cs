using UnityEngine;

namespace WingRiot
{
    internal static class Pilot
    {
        internal static float Target(Flight level, bool pursueSentry = false)
        {
            var boss = level.Boss;
            if (boss != null)
            {
                if (boss.Gate) return boss.Clock < 4.97f ? boss.Gap : -Flight.Blade.x;
                if (pursueSentry) return boss.Center.x - Flight.Blade.x;
                return boss.Clock > 2.65f || boss.Clock < 1.64f ? -346.5f : boss.Center.x - Flight.Blade.x;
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
            float best = float.MaxValue, target = level.Saddle.x;
            for (int direction = -1; direction <= 1; direction++)
            {
                Vector2 velocity = Vector2.right * (direction * 330);
                float x = level.Saddle.x + velocity.x / 60;
                if (Mathf.Abs(x) > 605) continue;
                float cost = Mathf.Abs(x - aim);
                foreach (var shot in level.Bullets)
                    cost += Risk(shot.Position - level.Saddle, shot.Velocity - velocity, 24);
                foreach (var guard in level.Guards)
                {
                    var speed = guard.Type == Machine.Gargoyle ? guard.Dive * 465 :
                        Vector2.down * (guard.Type == Machine.Drone ? 158 : 124);
                    cost += Risk(guard.Position - level.Saddle, speed - velocity, 62);
                }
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

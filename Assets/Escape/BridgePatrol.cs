using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>One sloped deck and its two wardens share the same projection for combat and drawing.</summary>
    internal sealed class BridgePatrol
    {
        internal sealed class Guard : BombRun.GroundTarget
        {
            const float Warning = .7f, Interval = 4.6f;
            readonly int side;
            internal float Stride, Facing, Kick;
            internal Vector2 Lantern;
            internal Vector2? Aim;
            internal float Charge => Aim.HasValue ? Clamp01(1 - countdown / Warning) : 0;
            /// <summary>Walk by distance, brace during the warning and hold the lantern through the flash.</summary>
            internal int Pose => Aim.HasValue ? 16 + RoundToInt(Charge * 7)
                : countdown > Interval - .12f ? 23 : FloorToInt(Repeat(Stride * .4f, 16));
            float countdown;

            internal Guard(int side, float height)
            {
                this.side = side;
                Stride = height + side * 322;
                countdown = side < 0 ? 1.25f : 3.55f;
            }

            /// <summary>Stop walking to aim, but keep travelling with the bridge.</summary>
            internal void Move(BridgePatrol bridge)
            {
                if (!Wrecked && !Aim.HasValue)
                {
                    Stride += Flight.Step * (side < 0 ? 68 : 81);
                    Facing = Repeat(Stride, 1880) < 940 ? 1 : -1;
                }
                Position = bridge.Center + bridge.Along * (PingPong(Stride, 940) - 470)
                    + bridge.Up * (34 + side * 7);
                Lantern = Position + bridge.Along * (13 * Facing) - bridge.Up * 7;
            }

            /// <summary>Flash the lantern and commit to one spot so the rider can sidestep.</summary>
            internal void Attack(Flight level, bool active)
            {
                if (Wrecked) return;
                if (!active)
                {
                    // A boss can interrupt the windup. Always replay the full warning on resume.
                    countdown = Max(countdown, Warning);
                    Aim = null;
                    return;
                }
                countdown -= Flight.Step;
                if (countdown > Warning) return;
                Aim ??= level.Saddle;
                if (countdown > 0) return;
                Vector2 shot = Aim.Value - Lantern;
                if ((level.Saddle - Lantern).sqrMagnitude > 135 * 135 && shot.sqrMagnitude > 1)
                {
                    level.Fan(Lantern, Atan2(shot.x, -shot.y), 0, 0, 180, Ammo.Lance);
                    level.Volley?.Invoke(this);
                }
                Aim = null;
                countdown = Interval;
            }

            internal void KnockBack(Vector2 impact, float time)
            {
                Wrecked = true;
                Ignited = time;
                Aim = null;
                Kick = Abs(Position.x - impact.x) < 1 ? side : Sign(Position.x - impact.x);
            }
        }

        readonly float height;
        internal readonly float Angle;
        internal readonly Vector2 Along, Up;
        internal readonly Guard[] Guards;
        internal Vector2 Center { get; private set; }

        internal BridgePatrol(float height, float angle)
        {
            this.height = height;
            Angle = angle;
            Along = new Vector2(Cos(angle * Deg2Rad), Sin(angle * Deg2Rad));
            Up = Vector2.Perpendicular(Along);
            Center = Vector2.up * height;
            Guards = new[] { new Guard(-1, height), new Guard(1, height) };
        }

        internal void Move(Flight level)
        {
            const float depth = 1.24f;
            Center = Vector2.up * (height - level.Ground.Scroll * depth) - level.Parallax * (depth - 1);
            foreach (var guard in Guards) guard.Move(this);
        }

        /// <summary>Resolve bomb damage first. No last-second shots from a defeated or offscreen patrol.</summary>
        internal void ReturnFire(Flight level)
        {
            bool active = level.Boss == null && Center.y <= 680 && Center.y >= 135;
            foreach (var guard in Guards) guard.Attack(level, active && guard.Lantern.y >= 225);
        }
    }
}

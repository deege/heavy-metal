using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Two breakable flanks protect a central target. Damage persists across attack cycles.</summary>
    internal sealed class CoastBoss
    {
        internal sealed class Mount : BombRun.GroundTarget
        {
            internal readonly int Side;
            internal int Health = 12;
            internal Mount(int side) => Side = side;
        }

        internal readonly Mount[] Mounts = { new(-1), new(1) };
        internal readonly bool Queen;
        internal readonly int Maximum;
        internal int Health;
        internal float Clock, Hit, Age;
        internal const float RiseTime = 2.1f;
        internal float BreachAge { get; private set; } = -1;
        internal bool Rising => BreachAge >= 0 && BreachAge < RiseTime;
        internal Vector2 Surface { get; private set; }
        internal Vector2 Mark;
        int cycle, volley;
        bool escort, charged;
        internal float StrikeX { get; private set; }
        internal bool Warning => charged && Clock >= 2 && Clock < 3.48f;
        internal bool Lightning => charged && Clock >= 3.48f && Clock < 3.87f;
        int lashTicks;
        Vector2 throwTarget;
        internal const int LashFrames = 40, ReleaseFrame = 16;
        const int TicksPerPose = 6;

        // Blender's terminal bulb, relative to the heart, at 1.6 game units per model unit.
        static readonly Vector2[] ThrowPath =
        {
            new(309, 37), new(304, 48), new(297, 56), new(289, 60), new(280, 63), new(272, 66),
            new(266, 69), new(255, 76), new(244, 83), new(238, 86), new(246, 85), new(296, 77),
            new(364, 62), new(402, 26), new(380, -50), new(327, -146), new(277, -216)
        };

        /// <summary>Stagger the two throws by half a loop. Their timing survives a volley reset.</summary>
        internal int LashFrame(int side) =>
            (lashTicks / TicksPerPose + (side > 0 ? LashFrames / 2 : 0)) % LashFrames;

        /// <summary>Both the charging light and the live round use the animated tip.</summary>
        internal Vector2 ThrowTip(int side)
        {
            var tip = ThrowPath[LashFrame(side)];
            return Center + new Vector2(side * tip.x, tip.y);
        }

        /// <summary>Commit the aim before the downswing and release once, on the first tick of contact.</summary>
        void Lash(Flight f)
        {
            if (++lashTicks % TicksPerPose != 0) return;
            int side = LashFrame(-1) < LashFrames / 2 ? -1 : 1;
            int frame = LashFrame(side);
            if (frame == 9) throwTarget = f.Saddle;
            if (frame != ReleaseFrame) return;
            var tip = ThrowTip(side);
            float angle = Atan2(throwTarget.x - tip.x, Max(145, tip.y - throwTarget.y));
            f.Fan(tip, Clamp(angle, -1.04f, 1.04f), 0, 0, Enraged ? 231 : 190, Ammo.Pearl);
        }

        /// <summary>Frame four of the mirrored guard arm is the inward snap.</summary>
        internal static Vector2 GuardTip(Mount arm) => arm.Position + new Vector2(-24 * arm.Side, 16);
        bool Disarmed => !Queen && Mounts[0].Wrecked && Mounts[1].Wrecked;
        internal bool Guarded => Queen && (!Mounts[0].Wrecked || !Mounts[1].Wrecked);
        internal bool Enraged => Queen && Health <= Maximum / 2;
        internal bool Open => !Guarded && (Enraged || Clock >= (Queen ? 2.65f : 2.1f));
        static Vector2 QueenCenter(float age) => new(115 * Sin(age * .68f), 618);
        internal Vector2 Center => Queen ? QueenCenter(Age) : new Vector2(60 * Sin(Age * .46f), 618);
        internal Vector2 Target => Guarded ? Mounts[Mounts[0].Wrecked ? 1 : 0].Position : Center;
        internal string Cue => Rising ? "RISING" : Guarded ? "BREAK ARMS" : Queen ?
            (Enraged ? "MAELSTROM" : Open ? "HEART OPEN" : "SURGE") :
            (Warning ? "MOVE" : Lightning ? "LIGHTNING" : Open ? "ENGINE OPEN" : Disarmed ? "ESCORTS" : Clock < 1.6f ? "HARPOONS" : "BROADSIDE");

        internal CoastBoss(bool queen)
        {
            Queen = queen;
            Health = Maximum = queen ? 830 : 862;
            if (!queen)
                foreach (var mount in Mounts) mount.Health = 132;
            PositionMounts();
        }

        /// <summary>Show the landing point early enough to dodge even when flying close to the boss.</summary>
        internal Vector2 ReleasePoint(int side)
        {
            int ticks = (ReleaseFrame - LashFrame(side)) * TicksPerPose - lashTicks % TicksPerPose;
            var tip = ThrowPath[ReleaseFrame];
            return QueenCenter(Age + ticks * Flight.Step) + new Vector2(side * tip.x, tip.y);
        }

        void PositionMounts()
        {
            foreach (var m in Mounts)
                m.Position = Queen ? new Vector2(m.Side * (188 + 42 * Sin(Age)), 505 + Sin(Age * 2) * 26)
                    : Center + new Vector2(m.Side * 176, -18);
        }

        internal void Tick(Flight f)
        {
            // Keep the first full warning and throw windup until the water clears.
            if (BreachAge >= 0) BreachAge += Flight.Step;
            if (Rising) return;
            Age += Flight.Step;
            Clock += Flight.Step;
            Hit -= Flight.Step;
            if (Clock >= 5.6f)
            {
                Clock = 0;
                volley = 0;
                cycle++;
                escort = charged = false;
            }
            PositionMounts();
            if (Clock < .72f) Mark = f.Saddle;
            if (Queen)
            {
                if (!Guarded) Lash(f);
                // One fixed patch of bubbles becomes a short, avoidable strike.
                if (Clock >= 1.6f && Clock < 2.08f && f.Touches(Mark, 45)) f.Damage();
                if (Guarded)
                {
                    if (Clock >= 1.6f + volley * 1.6f)
                    {
                        foreach (var arm in Mounts)
                            if (!arm.Wrecked) f.Fan(GuardTip(arm), -arm.Side * .34f, 1, .56f, 174, Ammo.Pulse, accent: Ammo.Pearl);
                        volley++;
                    }
                }
                else if (volley < (Enraged ? 13 : 6) && Clock >= .9f + volley * (Enraged ? .32f : .55f))
                {
                    float sweep = Sin(volley * .54f + cycle) * .48f;
                    f.Fan(Center, sweep, 3, Enraged ? .42f : .36f, 176, Ammo.Flare,
                        accent: volley % 3 == 0 ? Ammo.Tempest : Ammo.Flare);
                    volley++;
                }
                return;
            }
            if (!escort && Clock >= 1.85f)
            {
                escort = true;
                charged = Health <= Maximum * .72f;
                StrikeX = f.Saddle.x;
                bool rear = cycle % 3 == 2;
                int side = cycle % 2 == 0 ? -1 : 1;
                f.Guards.Add(Flight.Guard.Spawn(rear ? Machine.Updraft : Machine.Escort, side * (rear ? 475 : 420)));
                // Once both guns fall, cover the exposed engine with a destroyable, flash-cued wingman.
                if (charged && Disarmed)
                    f.Guards.Add(Flight.Guard.Spawn(Machine.StormRay, -side * 450));
            }
            if (Lightning && Abs(f.Saddle.x - StrikeX) <= 62) f.Damage();
            if (volley >= 4 || Clock < 1.6f + volley * .46f) return;
            foreach (var cannon in Mounts)
            {
                if (cannon.Wrecked) continue;
                Vector2 p = cannon.Position;
                // A low broadside follows each pair of ranging shots. Keep the lightning lane readable.
                if (volley is 1 or 3)
                {
                    f.Fan(p, cannon.Side * .48f, 3, .13f, 143, Ammo.Quill);
                    f.Fan(p, cannon.Side * 1.05f, 0, 0, 164, Ammo.Saw);
                }
                if (volley == 0)
                    f.Fan(p, Atan2(Mark.x - p.x, p.y - Mark.y), 0, 0, 326, Ammo.Harpoon);
                else if ((volley + cycle) % 2 == (cannon.Side + 1) / 2)
                    f.Fan(p, -cannon.Side * .19f, charged ? 4 : 3, .255f, 225, Ammo.Ember, accent: Ammo.Shell);
            }
            if (volley == 2 && !charged)
            {
                // Lightning replaces the center salvo. Keep the middle lane open for the return.
                for (int i = -3; i <= 3; i++)
                    if (i != 0) f.Fan(Center, i * .31f, 0, 0, 187, Ammo.Saw);
            }
            volley++;
        }

        internal void BreakMount(Flight f, Mount m)
        {
            m.Wrecked = true;
            f.Score += 350;
            f.Wrecks.Add((m.Position, f.Time, Queen ? Machine.Arm : Machine.Corsair));
            if (!Queen || Guarded) return;
            Surface = Center - Vector2.up * 100;
            BreachAge = 0;
            Clock = volley = 0;
            f.Bullets.Clear();
        }

        /// <summary>Return true only if the shot is consumed. A shield absorbs shots without taking damage.</summary>
        internal bool Intercept(Flight f, Vector2 p)
        {
            if (Rising) return false;
            foreach (var m in Mounts)
            {
                if (m.Wrecked || (p - m.Position).sqrMagnitude > 48 * 48) continue;
                f.Sparks.Add((p, f.Time, 24, Ammo.Blade));
                if (--m.Health == 0) BreakMount(f, m);
                return true;
            }
            if (Guarded || Abs(p.x - Center.x) > 62 || p.y < Center.y - 32 || p.y > Center.y + 54) return false;
            f.Sparks.Add((p, f.Time, Open ? 36 : 16, Ammo.Blade));
            if (!Open) return true;
            Hit = .06f;
            if (--Health > 0) return true;
            f.Bullets.Clear();
            f.Score += Queen ? 6500 : 2500;
            f.Cleared = !Queen;
            f.Guards.Clear();
            f.Coast.WreckCenter = Center;
            f.Coast.DefeatedAt = f.Time;
            f.Coast.Boss = null;
            for (int i = -2; i <= 2; i++)
                f.Wrecks.Add((Center + new Vector2(i * 104, -Abs(i) * 16), f.Time + Abs(i) * .11f,
                    Queen ? Machine.Queen : Machine.Leviathan));
            return true;
        }
    }
}

using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Emplacements share a warning clock with Bone Gorge but guard the canal in different ways.</summary>
    internal sealed class CanalPost : BombRun.Post
    {
        internal Vector2 Mark;
        internal Vector2 Aim => (Mark - Position).normalized;
        internal override Vector2 Muzzle => Type == Sniper ? Position + Aim * 49 : Position + Vector2.down * (Type switch
        {
            Watchman => 39, Brazier => 4, Basilisk => 18, _ => 0
        });

        internal CanalPost(Machine type, float x, float y) : base(type, x, y) { }

        protected override void Track(Flight f) => Mark = f.Saddle;

        protected override void Fire(Flight f)
        {
            Vector2 p = Muzzle;
            if (Type is Watchman or Sniper)
            {
                // Keep aiming at the old saddle position as the bridge scrolls.
                float aim = Atan2(Mark.x - p.x, p.y - Mark.y);
                if (Type == Sniper) f.Fan(p, aim, 0, 0, 455, Ammo.Lance);
                else f.Fan(p, aim, 0, 0, 356, Ammo.Harpoon);
                return;
            }
            if (Type == Basilisk)
            {
                float side = Sign(p.x);
                BellTowers.Launch(f, new Flight.Bullet(p, new Vector2(side * 358, -148), Ammo.Tempest)
                    { Ricochet = true });
                return;
            }
            for (int u = -1; u <= 1; u += 2)
            {
                if (Type == Brazier)
                    BellTowers.Launch(f, new Flight.Bullet(p, new Vector2(u * 105, 102), Ammo.Shell)
                        { Gravity = 254 });
                else
                    BellTowers.Launch(f, new Flight.Bullet(p + Vector2.right * (u * 29), Vector2.down * 162, Ammo.Saw)
                        { Weave = u * 223 });
            }
        }
    }

    /// <summary>Track animated sockets by the same discrete pose the player sees.</summary>
    internal static class BellTowers
    {
        internal const float Rush = 2.16f;
        const float GlasswingPeriod = 2.14f;

        /// <summary>Glasswing opens all four panes on the volley, with three wing strokes between shots.</summary>
        internal static int Pose(Flight.Guard g)
        {
            if (g.Type == Glasswing)
                return (int)(Repeat((g.Age - g.Next) * 3 / GlasswingPeriod, 1) * 16) % 16;
            return (int)(g.Age * (g.Type switch
            {
                Rook => 29, Censer => 10, Binder => 13, Chimera => g.Age < Rush ? 17 : 33, _ => 16
            })) % 16;
        }

        internal static void Launch(Flight f, Flight.Bullet shot)
        {
            f.Muzzles.Add((shot.Position, f.Time, shot.Style));
            f.Bullets.Add(shot);
        }

        /// <summary>Replace a spent mine or prism with fragments, once, at the end of its warning.</summary>
        internal static void Burst(Flight f, Vector2 p, Ammo style)
        {
            f.Sparks.Add((p, f.Time, 58, style));
            if (style == Ammo.Shell)
            {
                for (int i = 0; i < 8; i++)
                    f.Fan(p, (i + .5f) * PI / 4, 0, 0, 155, Ammo.Ember);
            }
            else
            {
                f.Fan(p, -.77f, 0, 0, 233, Ammo.Lance);
                f.Fan(p, .77f, 0, 0, 233, Ammo.Lance);
                f.Fan(p, 0, 0, 0, 134, Ammo.Pulse);
            }
        }

        /// <summary>Crossing bombers, hovering casters and a marked lane dive all retire before the next district.</summary>
        internal static bool Move(Flight f, Flight.Guard g)
        {
            float a = g.Age, side = Sign(g.Home);
            g.Hit -= Flight.Step;
            if (g.Type == Chimera)
            {
                g.Position = new Vector2(g.Home, Max(585, 902 - 311 * a) - Max(0, a - Rush) * 488);
                if (a >= Rush && g.Beat == 0)
                {
                    g.Beat++;
                    for (int u = -1; u <= 1; u += 2)
                        f.Fan(g.Position + Vector2.right * (u * 50), u * 1.04f, 0, 0, 207, Ammo.Ember);
                }
            }
            else if (g.Type == Censer)
                g.Position = new Vector2(side * (730 - a * 245), 546 + 66 * Cos(a * 2));
            else if (g.Type == Glasswing)
                g.Position = new Vector2(g.Home + side * 146 * Sin(2.5f * Min(a, PI)), 884 - a * 156 + 27 * Sin(5 * a));
            else if (g.Type == Rook)
                g.Position = new Vector2(side * (695 - a * 255), 810 - 411 * Sin(.58f * a));
            else if (g.Type == Reaper)
                g.Position = new Vector2(g.Home * Cos(a * 1.2f), 898 - 126 * a);
            else if (g.Type == Binder)
                g.Position = new Vector2(g.Home + 162 * Sin(a * 1.7f), 861 - a * 105);
            else
            {
                float drift = g.Type == Seraph ? 166 * Sin(1.4f * a) : g.Type == Prism ? 98 * Sin(3 * a) : 0;
                g.Position = new Vector2(g.Home + drift, Max(574, 884 - 262 * a) + Max(0, a - 4.6f) * 301);
            }
            Vector2 p = g.Position;
            if (a > 9 || p.y < -100 || p.y > 940 || Abs(p.x) > 755) return false;
            if (f.Touches(p, 29)) f.Damage();
            if (g.Type != Chimera && a >= g.Next && p.y >= 285 && p.y <= 703 && Abs(p.x) < 587)
                Fire(f, g, side);
            return true;
        }

        /// <summary>Each instrument plays a short phrase, then rests. Shots from moving hands use the rendered angle.</summary>
        static void Fire(Flight f, Flight.Guard g, float side)
        {
            int beat = g.Beat++;
            float phase = Pose(g) * PI / 8;
            Vector2 p = g.Position;
            if (g.Type == Censer)
            {
                float angle = .62f * Sin(phase);
                p -= new Vector2(22 * Sin(angle), 22 * Cos(angle) - 3);
                Launch(f, new Flight.Bullet(p, Vector2.down * 51, Ammo.Shell) { Fuse = 1.42f });
                g.Next += 1.81f;
            }
            else if (g.Type == Prism)
            {
                Launch(f, new Flight.Bullet(p, Vector2.down * 182, Ammo.Tempest) { Fuse = .94f });
                g.Next += 2.4f;
            }
            else if (g.Type == Rook)
            {
                // Snapshot the bearing once. Sidestepping beats all three quills.
                if (beat % 3 == 0) g.Dive = (f.Saddle - g.Muzzle).normalized;
                Launch(f, new Flight.Bullet(g.Muzzle, g.Dive * 237, Ammo.Harpoon));
                g.Next += beat % 3 == 2 ? 2.1f : .16f;
            }
            else if (g.Type == Organist)
            {
                int pipe = beat % 6;
                int x = (pipe < 3 ? pipe - 3 : pipe - 2) * (int)side;
                Vector2 port = p + new Vector2(x * 14, -20 + Abs(x) * 4);
                f.Fan(port, x * .096f, 0, 0, 168 + 14 * pipe, Ammo.Lance);
                g.Next += pipe == 5 ? 1.57f : .16f;
            }
            else if (g.Type == Seraph)
            {
                float a = (beat % 10) * .59f * side;
                f.Fan(p, a, 0, 0, 146, Ammo.Pulse);
                f.Fan(p, a + PI, 0, 0, 146, Ammo.Pulse);
                g.Next += beat % 10 == 9 ? 1.53f : .16f;
            }
            else if (g.Type == Binder)
            {
                int hand = beat % 8 < 4 ? -1 : 1;
                float angle = .61f * Sin(phase + hand * .8f);
                p += new Vector2(hand * 28 - 33 * Sin(angle), 3 - 33 * Cos(angle));
                Launch(f, new Flight.Bullet(p, Vector2.down * 208, beat % 4 == 0 ? Ammo.Saw : Ammo.Ember,
                    turn: -hand * .31f));
                g.Next += beat % 4 == 3 ? .94f : .153f;
            }
            else if (g.Type == Reaper)
            {
                for (int u = -1; u <= 1; u += 2)
                    Launch(f, new Flight.Bullet(p + new Vector2(u * 31, 23), new Vector2(-u * 157, -220),
                        Ammo.Saw, turn: u * 1.46f) { TurnDuration = 2.2f });
                g.Next += 2.86f;
            }
            else
            {
                // Cross two pairs of panes in an X at different depths.
                for (int u = -1; u <= 1; u += 2)
                {
                    f.Fan(p + new Vector2(u * 38, 12), -u * .31f, 0, 0, 201, Ammo.Flare);
                    f.Fan(p + new Vector2(u * 28, -14), -u * .097f, 0, 0, 166, Ammo.Pulse);
                }
                g.Next += GlasswingPeriod;
            }
        }
    }
}

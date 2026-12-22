using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Bombable emplacements use the same rock anchors and blast radius as powder caches.</summary>
    internal sealed class GorgePost : BombRun.Depot
    {
        internal readonly Machine Type;
        internal const float Period = 3.2f, Warning = .8f;
        internal float Countdown = 1.6f;
        internal bool Active => !Wrecked && Position.y <= 668 && Position.y >= 335;
        internal Vector2 Muzzle => Position + Vector2.up * (Type switch
        {
            Ballista => -38, Mortar => -7, Scorpion => 18, _ => -14
        });

        internal GorgePost(Machine type, float x, float y) : base(x, y) => Type = type;

        /// <summary>Arm only while the ledge is visible. Stop firing well before passing under the saddle.</summary>
        internal void Defend(Flight f)
        {
            if (!Active || f.Duel != null) return;
            Countdown -= Flight.Step;
            if (Countdown > 0) return;
            Countdown += Period;
            var p = Muzzle;
            if (p.y - f.Saddle.y < 100) return;
            if (Type == Ballista)
            {
                float angle = Clamp(Atan2(f.Saddle.x - p.x, p.y - f.Saddle.y), -.88f, .88f);
                f.Fan(p, angle, 0, 0, 273, Ammo.Harpoon);
            }
            else if (Type == Mortar)
                f.Fan(p, -.18f * Sign(Position.x), 0, 0, 132, Ammo.Shell);
            else if (Type == Scorpion)
            {
                f.Fan(p, -.27f, 0, 0, 214, Ammo.Lance);
                f.Fan(p, .27f, 0, 0, 214, Ammo.Lance);
            }
            else
            {
                // A slow half-ring with a double-width opening below the orb.
                for (int i = -3; i <= 3; i++)
                    if (i != 0) f.Fan(p, i * .39f, 0, 0, 147, Ammo.Pulse);
            }
        }
    }

    internal static class GorgeFlight
    {
        internal static int Pose(Flight.Guard g) => (int)(g.Age * (g.Type switch
        {
            Wasp => 41, Wraith => 10, Herald => 18, Kite => 16, _ => 25
        })) % 16;

        /// <summary>Use the rendered pendulum angle so rounds leave the wraith's lantern even at full swing.</summary>
        internal static Vector2 Lantern(Flight.Guard g)
        {
            float angle = .64f * Sin(Pose(g) * PI / 8);
            return g.Position - new Vector2(51 * Sin(angle), 12 + 51 * Cos(angle)) * .68f;
        }

        internal static bool Move(Flight f, Flight.Guard g)
        {
            float a = g.Age, side = Sign(g.Home);
            g.Hit -= Flight.Step;
            if (g.Type == Kite)
                g.Position = new Vector2(side * (718 - 250 * a), 877 - 494 * Sin(a * .55f));
            else if (g.Type == Wraith)
                g.Position = new Vector2(g.Home + 102 * Sin(a * 1.25f), 872 - 101 * a);
            else if (g.Type == Spinner)
                g.Position = new Vector2(g.Home + side * 211 * Sin(a * 1.65f), 875 - 155 * a);
            else if (g.Type == Wasp)
                g.Position = new Vector2(g.Home + side * 127 * Sin(a * 3.6f), 846 - 168 * a + 36 * Sin(a * 6));
            else
                g.Position = new Vector2(g.Home - side * Max(0, a - 1.25f) * 92,
                    Max(572, 898 - 340 * a) + 23 * Sin(a * 3) + Max(0, a - 4.2f) * 267);

            if (a > 10 || g.Position.y < -90 || g.Position.y > 930 || Abs(g.Position.x) > 768) return false;
            if (f.Touches(g.Position, 29)) f.Damage();
            if (a < g.Next || g.Position.y < 270 || g.Position.y > 720) return true;
            if (g.Type == Kite)
            {
                // One feather from each wing, falling in parallel.
                for (int u = -1; u <= 1; u += 2)
                    f.Fan(g.Position + Vector2.right * (u * 52), 0, 0, 0, 185, Ammo.Harpoon);
                g.Next += 1.25f;
            }
            else if (g.Type == Wraith)
            {
                var p = Lantern(g);
                f.Muzzles.Add((p, f.Time, Ammo.Flare));
                f.Bullets.Add(new Flight.Bullet(p, Vector2.down * 166, Ammo.Flare, turn: side * .34f));
                g.Next += .8f;
            }
            else if (g.Type == Spinner)
            {
                for (int i = 0; i < 6; i++) f.Fan(g.Position, a + i * PI / 3, 0, 0, 163, Ammo.Saw);
                g.Next += 1.8f;
            }
            else if (g.Type == Wasp)
            {
                f.Fan(g.Muzzle, -side * .12f, 0, 0, 264, Ammo.Lance);
                g.Next += g.ShellPrimed ? 1.35f : .21f;
                g.ShellPrimed = !g.ShellPrimed;
            }
            else
            {
                // Fire the six wing ports in mirrored pairs, outside to inside.
                int bank = 2 - (int)Min(2, (a - 1) / .65f);
                for (int u = -1; u <= 1; u += 2)
                {
                    var port = g.Position + new Vector2(u * (32 + 17 * bank), -37 + 13 * bank) * .72f;
                    f.Fan(port, u * (.13f + .11f * bank), 0, 0, 205, Ammo.Ember);
                }
                g.Next += bank == 0 ? 10 : .65f;
            }
            return true;
        }
    }
}

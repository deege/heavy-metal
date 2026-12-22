using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Storm patrols break cover on the same flash cue as Cloudbreaker.</summary>
    internal static class StormFlight
    {
        internal const float Reveal = .86f;
        internal const float LanceLock = Reveal + .38f, LanceFire = LanceLock + .78f;

        /// <summary>The escort's forward shield can intercept three shots bound for ships behind it.</summary>
        internal static bool Blocks(Flight.Guard g, Vector2 shot)
        {
            Vector2 d = shot - g.Position;
            return Abs(d.x) <= 92 && Abs(d.y + ShieldDepth(d.x)) < 10;
        }

        internal static float ShieldDepth(float x) => 67 - .0026f * x * x;

        /// <summary>Hold the silhouette at the entry point before enabling contact, fire and sword hits.</summary>
        internal static bool Move(Flight f, Flight.Guard g)
        {
            float t = Max(0, g.Age - Reveal);
            float side = Sign(g.Home);
            g.Hit -= Flight.Step;
            if (g.Type == Updraft)
                g.Position = new Vector2(g.Home, 43 + 203 * t);
            else if (g.Type == Dragoon)
                g.Position = new Vector2(g.Home, 615 + Max(0, t - 4.6f) * 297);
            else if (g.Type == StormRay)
                g.Position = new Vector2(side * (553 - t * 202), 574 - 144 * Sin(t * 1.53f));
            else if (g.Type == Squall)
                g.Position = new Vector2(side * (550 - t * 202), 669 + 26 * Sin(t * 2.4f));
            else
                g.Position = new Vector2(side * (561 - t * 263), 498 + 53 * Sin(t * 2.3f));

            if (g.InCloud) return true;
            if (t > 7 || Abs(g.Position.x) > 730 || g.Position.y < -100 || g.Position.y > 900) return false;
            if (f.Touches(g.Position, 29)) f.Damage();
            if (g.Type == Dragoon)
            {
                if (g.Age >= LanceLock && g.Dive == Vector2.zero)
                {
                    g.Dive = f.Saddle - g.Muzzle;
                }
                if (g.Age >= LanceFire && g.Beat == 0)
                {
                    g.Beat++;
                    // Reverse just beyond the original mark, before the spear can leave the screen.
                    const float speed = 473;
                    BellTowers.Launch(f, new Flight.Bullet(g.Muzzle, g.Dive.normalized * speed, Ammo.Harpoon)
                        { Recall = (g.Dive.magnitude + 22) / speed });
                }
            }
            else if (g.Type == Updraft)
            {
                // The rising interceptor peels two hooks inward after it passes the rider's starting height.
                if (g.Beat < 2 && t >= 1.52f + g.Beat * .87f)
                {
                    foreach (float speed in HookSpeeds)
                        BellTowers.Launch(f, new Flight.Bullet(g.Muzzle, new Vector2(-side * speed, 96),
                            Ammo.Saw, turn: side * 1.68f) { TurnDuration = 1.05f });
                    g.Beat++;
                }
            }
            else if (g.Type == Squall)
            {
                // The bomber skips the central drop. The shells accelerate vertically after release.
                if (g.Beat < 9 && t >= .52f + g.Beat * .55f)
                {
                    if (g.Beat != 4)
                        BellTowers.Launch(f, new Flight.Bullet(g.Muzzle, Vector2.down * 34, Ammo.Shell) { Gravity = 227 });
                    g.Beat++;
                }
            }
            else if (g.Type == StormRay)
            {
                // Parallel streams sway together so the gap moves without closing.
                if (g.Beat < 3 && t >= .82f + g.Beat * 1.91f)
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        if (i == 0) continue;
                        Vector2 p = g.Muzzle + Vector2.right * (i * 32);
                        BellTowers.Launch(f, new Flight.Bullet(p, new Vector2(0, -146 - 22 * Abs(i)), Ammo.Pulse)
                            { Weave = side * 189 });
                    }
                    g.Beat++;
                }
            }
            else if (g.Beat < 6 && t >= .52f + g.Beat / 3 * 2.13f + g.Beat % 3 * .24f)
            {
                // The moving guns rake the lane in two three-shot bursts.
                f.Fan(g.Muzzle, -side * (g.Beat < 3 ? .4f : -.19f), 0, 0, 269, Ammo.Lance);
                g.Beat++;
            }
            return true;
        }

        static readonly float[] HookSpeeds = { 155, 262 };
    }
}

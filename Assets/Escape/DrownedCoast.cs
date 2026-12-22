using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Travel time excludes both encounters. Coordinates match the coastal scenery at 50 units per second.</summary>
    internal sealed class DrownedCoast
    {
        internal const int Blockade = 118, Abyss = 232;
        internal int Seals { get; private set; }
        internal CoastBoss Boss;
        internal Vector2 WreckCenter;
        internal float DefeatedAt = float.NegativeInfinity;
        int wave;

        // Surface patrols follow open channels between the rotated shore silhouettes.
        static readonly (int at, Machine type, int x)[] Waves =
        {
            // Prison outfall. Familiar pursuit gives way to surface fire and marked charges.
            (0, Harrier, -112), (2, Harrier, 112), (4, Corsair, 0), (7, Lancer, 340),
            (10, Razorfin, -225), (12, Corsair, -40), (14, Lancer, -375), (16, Moth, 205),
            (19, Harrier, -118), (19, Harrier, 118), (22, Crusher, 100), (23, Lancer, 420),
            (26, Seal, -145), (28, Lancer, -355), (30, Archer, 96), (32, Razorfin, 224),
            (35, Crusher, -12), (36, Harrier, -148), (37, Lancer, 346), (39, Archer, 0),
            // Graveyard. Follow curved streams between the wrecks.
            (41, Siren, -220), (44, Moth, 210), (46, Seal, 111), (48, Lancer, -310),
            (50, Siren, -75), (52, Crusher, -224), (53, Archer, 83), (54, Razorfin, 265),
            (56, Siren, 295), (57, Siren, -300), (60, Lancer, 370), (62, Seal, -12),
            (63, Moth, 180), (65, Thunder, 0), (68, Siren, -295), (69, Crusher, 49),
            (71, Lancer, 440), (73, Razorfin, -380), (75, Thunder, 175), (77, Harrier, -172),
            // Blockade. Two flanks rehearse the battleship's broadside.
            (80, Corsair, -93), (80, Corsair, 93), (82, Harrier, 320), (83, Harrier, -320),
            (85, Crusher, 0), (86, Razorfin, 320), (88, Moth, -130), (89, Thunder, -290),
            (91, Corsair, -260), (91, Corsair, 260), (93, Lancer, -388), (95, Harrier, 166),
            // The last eels emerge as the fleet crosses the shelf.
            (102, Eel, 0), (105, Crusher, -143), (105, Siren, 278), (108, Eel, 198),
            (110, Siren, -154), (112, Razorfin, 400), (113, Harrier, -168),
            // Rise through the squall. Side entries lead into the flagship's returning escorts.
            (120, Escort, -430), (123, Lancer, -366), (125, Thunder, 0), (127, Moth, 182),
            (130, Escort, 410), (132, Harrier, -185), (132, Harrier, 185), (135, Siren, 76),
            (137, Thunder, 242), (139, Escort, -360), (141, Lancer, 275), (143, Moth, -117),
            (146, Siren, -248), (147, Siren, 248), (149, Thunder, 0), (151, Escort, 400),
            (154, Harrier, -175), (155, Harrier, 228), (157, Lancer, 0), (159, Thunder, -322),
            (161, Moth, 140), (163, Escort, -372), (166, Thunder, 290), (167, Lancer, -383),
            // Cloud canyons. The first rear guard climbs up the outer lane.
            (169, Escort, 1), (172, Siren, -265), (174, Moth, -106), (176, Escort, 390),
            (178, Thunder, 178), (180, Harrier, -164), (180, Harrier, 164), (183, Escort, -1),
            (185, Lancer, -296), (187, Thunder, 0), (189, Siren, -220), (189, Siren, 220),
            (192, Escort, -360), (194, Moth, 290), (196, Thunder, -300), (198, Lancer, 120),
            // Eye wall.
            (201, Escort, 386), (203, Harrier, -176), (203, Harrier, 176), (205, Thunder, 0),
            (207, Lancer, -318), (209, Lancer, 318), (211, Escort, -1), (213, Moth, 230),
            (215, Siren, -180), (216, Thunder, 250), (218, Escort, -390), (221, Harrier, -220),
            (222, Harrier, 220), (223, Lancer, 0), (225, Thunder, -184), (226, Escort, 1)
        };

        internal void Advance(Flight f, int tick, int rate)
        {
            if (tick == Blockade * rate || tick == Abyss * rate || (tick == 99 * rate && Seals == 3))
            {
                f.Guards.Clear();
                f.Bullets.Clear();
                if (tick == Blockade * rate) f.Duel = new Cloudbreaker();
                else Boss = new CoastBoss(tick != Abyss * rate);
            }
            while (wave < Waves.Length && Waves[wave].at * rate <= tick)
            {
                var (_, type, x) = Waves[wave++];
                f.Guards.Add(Flight.Guard.Spawn(type, x));
            }
        }

        /// <summary>Surface adversaries share the bomb lock but never collide with a flying rider.</summary>
        internal static bool Move(Flight f, Flight.Guard g)
        {
            if (g.Wrecked) return false;
            float a = g.Age;
            g.Hit -= Flight.Step;
            if (g.Type == Seal)
            {
                g.Position = new Vector2(g.Home + 44 * Sin(a * .93f), 876 - a * 86);
                return g.Position.y > -80;
            }
            if (g.Type == Lancer) g.Swoop(f.Saddle);
            else if (g.Type == Razorfin)
            {
                g.Facing = -Sign(g.Home);
                g.Position = new Vector2(g.Facing * (a * 340 - 740), 649 + 62 * Sin(3 * a));
            }
            else if (g.Type == Crusher)
                g.Position = new Vector2(g.Home + 87 * Clamp(Sin(a * 2) * 1.5f, -1, 1), 875 - a * 93);
            else if (g.Type == Eel) g.Position = new Vector2(g.Home + 64 * Sin(a * 1.4f), 625 - a * 66);
            else if (g.Type == Thunder) g.Position = new Vector2(g.Home + 82 * Sin(a), 866 - 117 * a);
            else if (g.Type == Siren) g.Position = new Vector2(g.Home + 137 * Sin(a * 1.64f), 866 - 139 * a);
            else g.Position = new Vector2(g.Home + 44 * Sin(a * .93f), 876 - a * (g.Type == Corsair ? 97 : 86));
            if (g.Position.y < -98 || Abs(g.Position.x) > 750 || g.Type == Eel && a > 5.1f) return false;
            if (g.Type == Archer && a < g.Next - .55f) g.Facing = Sign(f.Saddle.x - g.Position.x);
            if (!g.Surface && f.Touches(g.Position, 29)) f.Damage();
            if (g.Type == Lancer || a < g.Next || g.Position.y < 212 || g.Submerged) return true;
            Vector2 p = g.Muzzle;
            float aim = Clamp(Atan2(f.Saddle.x - p.x, Max(100, p.y - f.Saddle.y)), -1, 1);
            if (g.Type == Razorfin)
            {
                // Skip the middle beat of the pass, leaving a double-width lane.
                if (Abs(p.x) > Flight.HalfWidth) return true;
                f.Fan(p, 0, 0, 0, 223, Ammo.Harpoon);
                g.Next += Abs(g.Position.x) < 175 && g.Position.x * g.Facing < 0 ? .8f : .4f;
            }
            else if (g.Type == Crusher)
            {
                // The two claw shots cross 230 units below the ports, then separate.
                float angle = Atan2(54, 230);
                f.Fan(g.Claw(-1), angle, 0, 0, 172, Ammo.Shell);
                f.Fan(g.Claw(1), -angle, 0, 0, 172, Ammo.Shell);
                g.Next += Flight.Guard.ClawPeriod;
            }
            else if (g.Type == Thunder)
            {
                // Leave a double-width opening that changes sides on the second ring.
                float gap = a < 3 ? -.3f : .3f;
                for (int i = 1; i < 22; i++) f.Fan(p, gap + i * PI / 11, 0, 0, 155, i % 4 == 0 ? Ammo.Tempest : Ammo.Pulse);
                g.Next += 2.5f;
            }
            else if (g.Type == Siren)
            {
                f.Muzzles.Add((p, f.Time, Ammo.Flare));
                for (int i = -2; i <= 2; i++)
                {
                    float angle = i * .26f + Sign(g.Home) * .36f;
                    f.Bullets.Add(new Flight.Bullet(p, new Vector2(Sin(angle), -Cos(angle)) * 186,
                        i == 0 ? Ammo.Saw : Ammo.Flare, turn: -Sign(g.Home) * .24f));
                }
                g.Next += 1.91f;
            }
            else if (g.Type == Corsair)
            {
                float side = a < 3 || a > 5 ? 1 : -1;
                f.Fan(p + new Vector2(side * 47, 16), .34f * side, 2, .19f, 180, Ammo.Ember, accent: Ammo.Shell);
                g.Next += 1.92f;
            }
            else if (g.Type == Archer)
            {
                f.Fan(p, aim, 0, 0, 233, Ammo.Harpoon);
                g.Next += 2.18f;
            }
            else
            {
                f.Fan(p + Vector2.up * 40, aim, 1, .32f, 198, Ammo.Pulse, accent: Ammo.Tempest);
                g.Next += 1.73f;
            }
            return true;
        }

        internal bool Bomb(Flight f, Vector2 impact, float radius)
        {
            bool hit = false;
            foreach (var g in f.Guards)
            {
                if (!g.Surface || g.Submerged || g.Wrecked || (g.Position - impact).sqrMagnitude > radius * radius) continue;
                g.Wrecked = true;
                if (g.Type == Seal) Seals++;
                f.Wrecks.Add((g.Position, f.Time, g.Type));
                f.Score += 250;
                hit = true;
            }
            if (Boss != null)
                foreach (var mount in Boss.Mounts)
                    if (!mount.Wrecked && (mount.Position - impact).sqrMagnitude <= radius * radius)
                    {
                        Boss.BreakMount(f, mount);
                        hit = true;
                    }
            return hit;
        }
    }
}

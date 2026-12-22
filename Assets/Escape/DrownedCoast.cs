using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Travel time excludes both encounters. Coordinates match the coastal scenery at 50 units per second.</summary>
    internal sealed class DrownedCoast
    {
        internal const int Blockade = 100, Abyss = 240;
        internal CoastBoss Boss;
        internal Vector2 WreckCenter;
        internal float DefeatedAt = float.NegativeInfinity;
        int wave;

        // Surface patrols follow open channels between the rotated shore silhouettes.
        // Keep the Crusher at 128 clear of the two eels that surface behind it.
        static readonly (int at, Machine type, int x)[] Waves =
        {
            // Prison outfall. Familiar pursuit gives way to surface fire and marked charges.
            (0, Harrier, -112), (2, Harrier, 112), (4, Corsair, 0), (7, Lancer, 340),
            (10, Razorfin, -225), (12, Corsair, -40), (14, Lancer, -375), (16, Moth, 205),
            (19, Harrier, -118), (19, Harrier, 118), (22, Crusher, 100), (23, Lancer, 420),
            (26, Archer, -145), (28, Lancer, -355), (30, Archer, 96), (32, Razorfin, 224),
            (35, Crusher, -12), (36, Harrier, -148), (37, Lancer, 346), (39, Archer, 0),
            // Graveyard. Follow curved streams between the wrecks.
            (41, Siren, -220), (44, Moth, 210), (46, Archer, 111), (48, Lancer, -310),
            (50, Siren, -75), (52, Crusher, -224), (53, Archer, 83), (54, Razorfin, 265),
            (56, Siren, 295), (57, Siren, -300), (60, Lancer, 370), (62, Archer, -12),
            (63, Moth, 180), (65, Thunder, 0), (68, Siren, -295), (69, Crusher, 49),
            (71, Lancer, 440), (73, Razorfin, -380), (75, Thunder, 175), (77, Harrier, -172),
            // Blockade. Two flanks rehearse the battleship's broadside.
            (80, Corsair, -93), (80, Corsair, 93), (82, Harrier, 320), (83, Harrier, -320),
            (85, Crusher, 0), (86, Razorfin, 320), (88, Moth, -130), (89, Thunder, -290),
            (91, Corsair, -260), (91, Corsair, 260), (93, Lancer, -388), (95, Harrier, 166),
            // Flooded temples. Bubbles announce eels before they can attack.
            (102, Eel, 0), (105, Crusher, -143), (106, Siren, 278), (108, Eel, 198),
            (110, Siren, -154), (112, Razorfin, 400), (114, Eel, -168), (115, Archer, 213),
            (117, Thunder, 0), (120, Moth, -325), (120, Siren, 325), (123, Archer, -63),
            (125, Eel, 143), (126, Lancer, -417), (128, Thunder, -206), (128, Crusher, 55),
            (131, Siren, 120), (133, Eel, -158), (134, Eel, 102), (137, Razorfin, -126),
            (138, Harrier, 126), (140, Corsair, -105), (141, Lancer, 295), (143, Siren, -92),
            (145, Archer, -92), (146, Thunder, 336), (149, Lancer, -330), (150, Eel, -70),
            (152, Archer, 138), (153, Siren, 178), (155, Moth, -227), (157, Razorfin, 442),
            (159, Eel, -48), (160, Crusher, 63), (162, Thunder, -144), (164, Harrier, 330),
            // Maelstrom. Stagger the rings so that they can be crossed one at a time.
            (166, Thunder, 275), (168, Eel, -76), (170, Siren, 125), (171, Lancer, -397),
            (174, Thunder, -284), (175, Crusher, -32), (177, Moth, 324), (179, Eel, 249),
            (180, Lancer, 392), (182, Razorfin, -370), (184, Siren, -279), (184, Siren, 279),
            (187, Thunder, 0), (189, Eel, -182), (190, Eel, 198), (193, Moth, -100),
            (194, Archer, 310), (196, Lancer, 343), (198, Thunder, -310), (200, Siren, 183),
            (202, Eel, 276), (203, Crusher, -108), (205, Lancer, -437), (206, Razorfin, 170),
            // Abyss. The last machines disappear beneath the swell.
            (209, Thunder, 202), (210, Siren, -339), (212, Eel, -127), (214, Siren, 87),
            (216, Lancer, 390), (217, Moth, -142), (219, Eel, 119), (221, Eel, -319),
            (223, Siren, -202), (224, Siren, 260), (226, Thunder, 43), (228, Razorfin, -345),
            (230, Eel, 221), (232, Siren, 247), (232, Siren, -247), (234, Eel, 0)
        };

        internal void Advance(Flight f, int tick, int rate)
        {
            if (tick == Blockade * rate || tick == Abyss * rate)
            {
                f.Guards.Clear();
                f.Bullets.Clear();
                Boss = new CoastBoss(tick == Abyss * rate);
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

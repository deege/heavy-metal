using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] freed = new Sprite[16];
        readonly Sprite[] lash = new Sprite[CoastBoss.LashFrames];
        readonly Material sea = new(Resources.Load<Shader>("Coast"));
        readonly Material surf = new(Resources.Load<Shader>("Coast"));
        readonly Material emergence = new(Resources.Load<Shader>("Coast"));
        readonly Material breakers = new(Resources.Load<Shader>("Coast"));
        readonly Dictionary<Machine, Sprite[]> fleet = new();
        static readonly int TideId = Shader.PropertyToID("_Tide");
        static readonly int AwakeningId = Shader.PropertyToID("_Awakening");
        readonly Sprite sealRing = Paint(192, (x, y, r) =>
        {
            float spoke = Abs(Sin(Atan2(y, x) * 6));
            float edge = Abs(r - .78f);
            if (edge < .036f || edge + spoke * .39f < .21f || (Abs(r - .64f) < .014f && spoke > .55f))
                return Color.white;
            return edge < .062f || edge + spoke * .39f < .25f ? Color.black : Color.clear;
        });
        readonly Sprite sealEye = Paint(128, (x, y, r) =>
        {
            float lid = Abs(y) + x * x;
            if (lid > .98f) return Color.clear;
            if (lid > .82f || Abs(x) * 5 + Abs(y) < .74f) return Color.black;
            return r < .58f ? Color.white : new Color(1, .19f, .71f);
        });
        static readonly Color Foam = new(.45f, .93f, 1, .73f);
        readonly Sprite jet = Paint(128, (x, y, r) =>
        {
            float h = (y + 1) * .5f;
            float ripple = PerlinNoise(9 + x * 5, 10 + y * 2);
            float edge = 1 - h - Abs(x - .36f * (1 - y * y)) + (ripple - .53f) * .65f;
            float alpha = InverseLerp(0, .09f, edge) * InverseLerp(0, .38f, h) * (1 - InverseLerp(.9f, 1, r));
            var water = Color.Lerp(new Color(.02f, .45f, .66f), Color.white, h + ripple - .48f * edge);
            water.a = alpha;
            return water;
        });
        static readonly Color Alert = new(1, .55f, .14f);

        // Anchor is distance along the route when the object passes the middle of the screen.
        // Distant ruins stay visible longer than nearby spars and mist.
        internal static readonly (string name, int x, int anchor, int width, float depth, int rotation)[] Coastline =
        {
            ("Pavement", 45, 560, 725, .48f, -8), ("Hulk", -180, 1670, 664, .72f, -36),
            ("Ribs", 217, 2470, 654, .74f, 44), ("Reef", -410, 3300, 615, .68f, -31),
            ("Pavement", 122, 4200, 587, .55f, 23), ("Hulk", -240, 5090, 900, .71f, -49),
            ("Temple", 92, 5670, 720, .65f, 11), ("Pavement", -120, 6750, 896, .58f, 0),
            ("Regent", 200, 7770, 810, .7f, -48), ("Ribs", -153, 8480, 673, .71f, 18),
            ("Eye", 75, 9960, 970, .69f, -18), ("Temple", -335, 11100, 774, .52f, -31),
            ("Outfall", -488, 10, 680, 1, 0), ("Outfall", 502, 165, 685, 1, 0),
            ("Span", -475, 702, 726, 1, -13), ("Wharf", 520, 910, 638, 1, 0),
            ("Beacon", -546, 1290, 681, 1, 0), ("Fang", 485, 1465, 585, 1, 12),
            ("Reef", 400, 1960, 494, 1, -11), ("Hulk", -434, 2070, 741, 1, 29),
            ("Ribs", 471, 2470, 636, 1, -17), ("Fang", -655, 2810, 713, 1, -25),
            ("Hulk", 360, 3120, 610, 1, -39), ("Ribs", -319, 3504, 622, 1, 24),
            ("Wharf", 483, 3840, 764, 1, 13), ("Beacon", -460, 4250, 642, 1, 0),
            ("Fang", 570, 4470, 504, 1, 35), ("Ribs", -596, 4880, 566, 1, -26),
            ("Hulk", 581, 5270, 516, 1, 18), ("Regent", -593, 5680, 789, 1, 0),
            ("Regent", 593, 5680, 789, 1, 0), ("Span", -490, 6325, 680, 1, 0),
            ("Temple", 583, 6630, 830, 1, 0), ("Reef", -502, 6980, 637, 1, 19),
            ("Regent", 448, 7360, 653, 1, 0), ("Temple", -488, 7700, 760, 1, 0),
            ("Fang", 534, 8100, 758, 1, -28), ("Span", -537, 8370, 744, 1, 22),
            ("Hulk", 408, 8660, 556, 1, 52), ("Ribs", -485, 9080, 678, 1, -41),
            ("Reef", 548, 9440, 696, 1, 5), ("Fang", -552, 9960, 622, 1, -20),
            ("Wharf", 582, 10460, 500, 1, 47), ("Ribs", -464, 10767, 492, 1, 66),
            ("Fang", 513, 11240, 767, 1, 14), ("Reef", -575, 11655, 640, 1, 0)
        };

        void LoadCoast()
        {
            foreach (var type in new[] { Escort, Updraft, StormRay, Squall, Dragoon })
                fleet[type] = GridFrames(art[type + "Strip"].texture, 4);
            surf.EnableKeyword("SHORE");
            emergence.EnableKeyword("EMERGE");
            breakers.EnableKeyword("BREAKERS");
            for (int i = 0; i < freed.Length; i++) freed[i] = art["Freed" + i];
            for (int i = 0; i < lash.Length; i++) lash[i] = art["Lash" + i];
            foreach (var type in new[] { Lancer, Siren, Thunder, Corsair, Eel, Archer, Arm, Leviathan, Queen, Razorfin, Crusher })
            {
                var frames = fleet[type] = new Sprite[type is Queen or Archer ? 24 : 16];
                for (int i = 0; i < frames.Length; i++) frames[i] = art[type.ToString() + i];
            }
        }

        Sprite Pose(Machine type, float t)
        {
            var frames = fleet[type];
            float fps = type switch
            {
                Lancer => 24, Siren => 21, Thunder => 26, Queen => 16, _ => 20
            };
            return frames[(int)(t * fps) % frames.Length];
        }

        void Ocean(Flight f)
        {
            System.Array.Clear(casters, 0, casters.Length);
            float y = f.Ground.Scroll, t = f.Time;
            float shallows = SmoothStep(0, 1, (y - 1270) / 640) * (1 - InverseLerp(3140, 4200, y))
                + InverseLerp(5040, 5800, y) * (1 - InverseLerp(7400, 8370, y));
            float storm = InverseLerp(7780, 8830, y) * (1 - InverseLerp(9450, 10500, y));
            float elapsed = t - f.Coast.DefeatedAt;
            if (f.Coast.Boss?.Enraged == true) storm = 1;
            if (f.Cleared) storm = 1 - SmoothStep(0, 1, elapsed);
            var tide = new Vector4(t, y, shallows, storm);
            sea.SetVector(TideId, tide);
            sea.SetFloat(AwakeningId, f.Coast.Awakening(t));
            surf.SetVector(TideId, tide);
            var center = new Vector2(0, 400);
            Draw(beam, center, 1280, 800, new Color(.018f, .065f, .15f));
            bool surface = false;
            foreach (var (name, x, anchor, width, depth, rotation) in Coastline)
            {
                if (depth == 1 && !surface)
                {
                    Draw(beam, center, 1280, 800, light: sea);
                    surface = true;
                }
                var p = Project(f, x, 400 + anchor * depth, depth);
                if (Abs(p.y - 400) > 400 + width * .78f) continue;
                float h = width * 7f / 6;
                if (depth < 1)
                {
                    Draw(art[name], p, width, h, new Color(.56f, .45f, .75f, .77f), rotation, scenery);
                    continue;
                }
                Draw(art[name], p + new Vector2(13, -26), width, h, new Color(0, .02f, .08f, .65f), rotation);
                Draw(art[name], p, width, h, null, rotation, surf);
                if (name == "Outfall")
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var outlet = p + new Vector2(side * 105, -53);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = Repeat(t * 1.36f + i * .125f, 1);
                            Draw(mist, outlet - Vector2.up * (98 * a), 85 + 124 * a, 145, new Color(.56f, .92f, 1, .74f * (1 - a)));
                        }
                        Wake(outlet - Vector2.up * 70, t, 170);
                    }
            }
            for (int i = 0; i < 9; i++)
            {
                float depth = 1.23f + i % 3 * .45f;
                Vector2 p = Project(f, 500 * Sin(i * 4.1f + t * .14f), i * 487, depth);
                p.y = Repeat(p.y - t * 11 + 200, 1200) - 200;
                Draw(mist, p, 680, 238, new Color(.52f, .44f, .68f, .3f), -15);
            }
            if (elapsed < Flight.WreckLifetime && !f.Cleared) Sink(f, elapsed);
            Stormline(f);
            foreach (var g in f.Guards)
                if (g.Surface) SeaGuard(g, t);
            if (f.Ground.Target != null) Draw(sight, f.Ground.Target.Position, 117 + Sin(t * 12) * 5, 103);
        }

        /// <summary>The Queen slips beneath the surface as the coast resumes scrolling.</summary>
        void Sink(Flight f, float elapsed)
        {
            float a = elapsed / Flight.WreckLifetime;
            Vector2 p = f.Coast.WreckCenter;
            var hulk = Pose(Queen, f.Time);
            var tint = Color.Lerp(Color.white, new Color(.12f, .09f, .21f, 0), SmoothStep(0, 1, a));
            Draw(hulk, p - Vector2.up * (a * 107), 606, 272, tint, -22 * a * a);
            Wake(p - Vector2.up * 78, f.Time, 485);
        }

        void Wake(Vector2 p, float t, float size)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = Repeat(t * .93f + i / 3f, 1);
                float w = size * (.54f + a);
                Draw(ring, p + Vector2.up * (a * 24), w, w * .38f, new Color(.47f, .92f, 1, .68f * (1 - a)));
            }
        }

        /// <summary>Keep the nock drawn until the shot, then let the string snap and the hand recover.</summary>
        Sprite ArcherPose(float untilShot)
        {
            float recovery = 2.18f - untilShot;
            // Frames 16–23 keep the loose headcloth moving while the next arrow is nocked.
            int frame = recovery < .48f ? 8 + (int)(recovery * 16)
                : untilShot > 1 ? 16 + Min(7, (int)(InverseLerp(.48f, 1.18f, recovery) * 8))
                : Clamp((int)((1 - untilShot) * 8), 0, 7);
            return fleet[Archer][frame];
        }

        /// <summary>Use the same crest on the coast and under the score. Broken seals open an eye.</summary>
        internal void SealIndicators(DrownedCoast coast, float time)
        {
            for (int i = 0; i < DrownedCoast.RequiredSeals; i++)
            {
                float x = 1154 + 40 * i;
                bool awake = i < coast.Seals;
                float pulse = i == coast.Seals - 1 ? 1 - SmoothStep(0, 1, time - coast.LastSealAt) : 0;
                float radius = 18 + 5 * pulse;
                GUI.color = awake ? new Color(1, .36f + .6f * pulse, .83f) : new Color(.62f, .56f, .77f);
                GUI.DrawTexture(new Rect(x - radius, 126 - radius, 2 * radius, 2 * radius), sealRing.texture);
                GUI.color = Color.white;
                if (awake) GUI.DrawTexture(new Rect(x - 11, 119, 22, 14), sealEye.texture);
            }
        }

        /// <summary>Instead of machine debris, the seal leaves a blinking eye in a spreading ripple.</summary>
        void BreakSeal(Vector2 p, float age, int count)
        {
            float u = Clamp01(age / Flight.WreckLifetime);
            float fade = 1 - SmoothStep(0, 1, (u - .54f) / .46f);
            float spread = 1 - (1 - u) * (1 - u);
            float wave = 96 + (180 + 58 * count) * spread;
            Draw(ring, p, wave, wave * .68f, new Color(.81f, .56f, 1, .62f * (1 - u)));
            Draw(halo, p, 344, 255, new Color(.66f, .04f, 1, fade));
            float size = 124 + 62 * spread;
            Draw(sealRing, p, size, size, new Color(1, .47f, .84f, fade), spread * 95);
            float open = SmoothStep(0, 1, (u - .1f) * 4) * fade;
            Draw(sealEye, p, 104, 54 * open, new Color(1, 1, 1, fade));
            for (int i = 0; i < 12; i++)
            {
                float a = i * PI / 6 + spread * 1.4f;
                Vector2 point = p + new Vector2(Cos(a), Sin(a) * .75f) * wave * .45f;
                Draw(flash, point, 9 * fade, (i % 2 == 0 ? 42 : 22) * fade, new Color(1, .81f, 1, fade), a * Rad2Deg);
            }
        }

        void SeaGuard(Flight.Guard g, float t)
        {
            if (g.Type == Seal)
            {
                Draw(halo, g.Position, 205, 205, new Color(.76f, .05f, .93f, .66f));
                Draw(art["Nautilus"], g.Position, 90, 90, new Color(.78f, .55f, 1), t * 28);
                Draw(sealRing, g.Position, 136, 136, new Color(1, .41f + .16f * Sin(t * 5), .81f), -t * 32);
                Bubbles(g.Position, t);
                return;
            }
            float phase = g.Age + (g.Home < 0 ? .29f : 0);
            Sprite image = g.Type switch
            {
                Archer => ArcherPose(g.Next - g.Age),
                Eel => fleet[Eel][g.EelFrame],
                Crusher => fleet[Crusher][RoundToInt(Repeat((g.Age - g.Next) / Flight.Guard.ClawPeriod, 1) * 32) % 16],
                _ => Pose(g.Type, phase)
            };
            var p = g.Position;
            float bank = g.Type switch
            {
                Siren => 15 * Cos(g.Age * 1.64f),
                Lancer => 32 * g.Dive.x * SmoothStep(0, 1, InverseLerp(.72f, 1.6f, g.Age)),
                Archer or Corsair => 4 * Sin(phase * 4.3f) * Clamp01(Abs(g.Next - g.Age) * 4),
                _ => 0
            };
            float scale = g.Type == Archer ? .35f : .45f;
            float w = image.rect.width * scale, h = image.rect.height * scale;
            if (g.Surface) Wake(p - Vector2.up * 23, t, w);
            if (g.Submerged)
            {
                Draw(image, p, w, h, new Color(0, .18f, .28f, .62f));
                Bubbles(p, t);
                return;
            }
            if (g.Dive != Vector2.zero && g.Age < Flight.Guard.DiveTime) MarkLane(p, g.Dive);
            Draw(image, p + new Vector2(11, -17), w * g.Facing, h, new Color(0, 0, 0, .47f), bank);
            Draw(image, p, w * g.Facing, h, null, bank);
            if (g.Hit > 0) Draw(halo, p, 92, 92);
            if (g.Surface && g.Age > g.Next - .5f && p.y > 212)
            {
                if (g.Type == Crusher)
                {
                    Draw(halo, g.Claw(-1), 85, 85, Alert);
                    Draw(halo, g.Claw(1), 85, 85, Alert);
                }
                else Draw(halo, g.Muzzle, 64, 64, Alert);
            }
        }

        void MarkLane(Vector2 p, Vector2 direction)
        {
            float angle = Atan2(direction.x, -direction.y) * Rad2Deg;
            for (float d = 66; d < 1250; d += 55)
                Draw(chevron, p + d * direction, 23, 17, null, angle);
        }

        void Bubbles(Vector2 p, float t)
        {
            for (int j = 0; j < 15; j++)
            {
                float a = Repeat(t * 1.47f + j * .27f, 1);
                float r = 4 + 13 * a;
                Draw(ring, p + new Vector2(42 * Sin(j * 15 + a), 68 * a - 26), r, r, Foam);
            }
        }

        /// <summary>Mirror the Blender lash around the heart. The hollow charge becomes solid only on release.</summary>
        void DrawLash(CoastBoss boss, int side)
        {
            int frame = boss.LashFrame(side);
            Draw(lash[frame], boss.Center + new Vector2(224 * side, -72), 448 * side, 416);
            if (frame >= CoastBoss.ReleaseFrame) return;
            var tip = boss.ThrowTip(side);
            float size = 16 + 49 * frame / (float)CoastBoss.ReleaseFrame;
            float warning = 152 - size;
            Draw(ring, boss.ReleasePoint(side), warning, warning, Alert);
            Draw(halo, tip, size * 2, size * 2, Hue(Ammo.Pearl));
            Draw(ring, tip, size, size, Color.white);
            Draw(flash, tip, size * .8f, size * .8f, null, boss.Age * 220);
        }

        /// <summary>Lift the crown first, then let the arms unfurl and the foam run off the breastplate.</summary>
        void Rise(CoastBoss boss, Vector4 tide)
        {
            float t = boss.BreachAge;
            float lift = SmoothStep(0, 1, InverseLerp(.16f, 1.62f, t));
            float settle = SmoothStep(0, 1, InverseLerp(1.62f, CoastBoss.RiseTime, t));
            Vector2 p = boss.Center + Vector2.up * (-300 + 313 * lift - 13 * settle);
            tide.w = 216 * SmoothStep(0, 1, InverseLerp(1.26f, 2.06f, t));
            emergence.SetVector(TideId, tide);
            for (int side = -1; side <= 1; side += 2)
            {
                int frame = (boss.LashFrame(side) + lash.Length - (int)((1 - lift) * 12)) % lash.Length;
                Draw(lash[frame], p + new Vector2(224 * side, -72), 448 * side, 416, light: emergence);
            }
            // End on the same 24-frame loop and phase as the first live combat tick.
            Draw(Pose(Queen, boss.Age + 3 + t - CoastBoss.RiseTime), p, 606, 272, light: emergence);
            if (t > 1.1f)
                Draw(art["Nautilus"], p, 114, 110, new Color(1, 1, 1, InverseLerp(1.1f, 1.61f, t)),
                    (boss.Age + t - CoastBoss.RiseTime) * 110);
            BreachSpray(boss.Surface, t);
        }

        /// <summary>Delayed jets follow the shoulders outwards. Droplets turn with their ballistic velocity.</summary>
        void BreachSpray(Vector2 origin, float t)
        {
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                float age = t - .18f - i * .068f;
                if (age <= 0 || age >= 1) continue;
                Vector2 source = origin + new Vector2(side * (29 + 18 * i), 12 * Sin(i * 26));
                float plume = Sin(PI * age);
                Vector2 drift = new(side * 103 * age, 49 * plume);
                float angleOut = (34 + 16 * Cos(i * 9) + 28 * age) * Deg2Rad;
                float length = (136 + 54 * Sin(i * 7)) * plume;
                Vector2 crest = source + new Vector2(side * Sin(angleOut), Cos(angleOut)) * (.44f * length);
                Draw(jet, crest, side * 62, length, new Color(1, 1, 1, .86f * plume), -side * angleOut * Rad2Deg);
                Draw(mist, source + drift, 92 + 130 * age, 97 + 115 * plume,
                    new Color(.44f, .9f, 1, .63f * plume), -side * 38);
                Draw(mist, source + drift * .5f, 180, 75, new Color(.87f, 1, 1, plume));
                for (int j = 0; j < 11; j++)
                {
                    float seed = i * 17 + j * 41;
                    float a = age - .014f * j;
                    float speed = 149 + 88 * Sin(seed);
                    float up = 405 + 160 * Cos(seed * 4);
                    float height = a * (up - 608 * a);
                    if (height <= 0) continue;
                    Vector2 drop = source + new Vector2(side * a * speed, height);
                    float angle = Atan2(-side * speed, up - 1216 * a) * Rad2Deg;
                    float size = 5 + 2 * Sin(seed * 7);
                    Draw(trail, drop, size * 2, size * (4 - 2 * a),
                        new Color(.72f, .98f, 1, Clamp01(height / 18)), angle);
                }
            }
        }

        void DrawEncounter(CoastBoss boss)
        {
            var p = boss.Center;
            float t = boss.Age;
            if (boss.BreachAge >= 0 && boss.BreachAge < 3.35f)
            {
                var tide = new Vector4(boss.BreachAge, boss.Surface.x, boss.Surface.y - 400, 0);
                breakers.SetVector(TideId, tide);
                Draw(beam, boss.Surface, 1280, 600, light: breakers);
                if (boss.Rising)
                {
                    Rise(boss, tide);
                    return;
                }
            }
            if (boss.Queen && boss.Clock < 2.1f)
            {
                var mark = boss.Mark;
                Draw(ring, mark, 102, 102, Alert);
                if (boss.Clock < 1.6f) Bubbles(mark, t);
                else Draw(Pose(Arm, (boss.Clock - 1.6f) * 1.6f), mark, 108, 138);
            }
            if (!boss.Guarded)
            {
                if (boss.Queen) Wake(p - Vector2.up * 74, t, 536);
                else
                {
                    if (t < 1.46f)
                        CloudEntry(airship[0], p + Vector2.up * 26, 769, 298, 1 + t * .34f);
                    Draw(airship[(int)(t * 26) % 16], p + Vector2.up * 26, 769, 298);
                    if (boss.Warning || boss.Lightning) BoltLane(boss);
                }
                if (boss.Queen)
                {
                    DrawLash(boss, -1);
                    DrawLash(boss, 1);
                }
                var sprite = Pose(boss.Queen ? Queen : Leviathan, t);
                Draw(sprite, p, 606, 272);
                if (boss.Open)
                {
                    Color glow = boss.Queen ? new Color(1, .22f, .68f) : Alert;
                    glow.a = .46f;
                    Draw(halo, p, 114, 114, glow);
                    Draw(ring, p, 94, 94, glow);
                    Draw(ring, p, 100, 100, Color.white);
                }
                else Draw(art[boss.Queen ? "Nautilus" : "Bulkhead"], p, 114, 110, null, boss.Queen ? t * 110 : 0);
                if (boss.Hit > 0) Draw(halo, p, 89, 89, new Color(1, 1, 1, .55f));
            }
            foreach (var m in boss.Mounts)
            {
                if (m.Wrecked)
                {
                    if (!boss.Queen) Draw(mist, m.Position, 135, 133, new Color(.04f, .06f, .09f, .95f));
                    continue;
                }
                if (boss.Queen)
                {
                    Wake(m.Position - Vector2.up * 65, t, 158);
                    Draw(Pose(Arm, boss.Clock + .2f), m.Position, -151 * m.Side, 187);
                    float charge = InverseLerp(1.12f, 1.6f, Repeat(boss.Clock, 1.6f));
                    if (charge > 0) Draw(halo, CoastBoss.GuardTip(m), charge * 100, charge * 100, Hue(Ammo.Pearl));
                }
                else if (boss.Clock < 1.6f) MarkLane(m.Position, (boss.Mark - m.Position).normalized);
                Draw(ring, m.Position, 96, 96, Alert);
            }
        }
    }
}

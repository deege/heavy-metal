using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        // Cell order in Wreckage.blend.
        enum Part { Wing, Lamp, Weight, Teeth, Stone, Lens, Pinion, Talons,
            Skull, Clapper, Bell, Planks, Ratchet, Link, Vent, Bolt }

        static readonly Dictionary<Machine, Part[]> Fragments = new()
        {
            [Machine.Skiff] = new[] { Part.Wing, Part.Bolt, Part.Wing, Part.Lamp },
            [Machine.Drone] = new[] { Part.Weight, Part.Teeth, Part.Weight, Part.Lens, Part.Link },
            [Machine.Tower] = new[] { Part.Stone, Part.Lamp, Part.Stone, Part.Lens, Part.Bolt },
            [Machine.Gargoyle] = new[] { Part.Pinion, Part.Talons, Part.Pinion, Part.Talons },
            [Machine.Harrier] = new[] { Part.Pinion, Part.Vent, Part.Bolt, Part.Pinion, Part.Ratchet },
            [Machine.Bell] = new[] { Part.Bell, Part.Skull, Part.Link, Part.Bell, Part.Clapper },
            [Machine.Maiden] = new[] { Part.Pinion, Part.Lens, Part.Link, Part.Pinion, Part.Bolt },
            [Machine.Imp] = new[] { Part.Vent, Part.Teeth, Part.Bolt, Part.Clapper },
            [Machine.Moth] = new[] { Part.Wing, Part.Skull, Part.Wing, Part.Talons },
            [Machine.Razorfin] = new[] { Part.Teeth, Part.Pinion, Part.Talons, Part.Pinion },
            [Machine.Crusher] = new[] { Part.Talons, Part.Lens, Part.Skull, Part.Talons },
            [Machine.Sentry] = new[] { Part.Vent, Part.Lamp, Part.Lens, Part.Bolt, Part.Vent, Part.Lens, Part.Ratchet },
            [Machine.Gatekeeper] = new[] { Part.Planks, Part.Link, Part.Lens, Part.Ratchet, Part.Planks, Part.Link, Part.Vent, Part.Bolt },
            [Machine.Lancer] = new[] { Part.Wing, Part.Pinion, Part.Bolt, Part.Talons },
            [Machine.Siren] = new[] { Part.Pinion, Part.Talons, Part.Pinion },
            [Machine.Thunder] = new[] { Part.Weight, Part.Vent, Part.Bolt, Part.Lens },
            [Machine.Corsair] = new[] { Part.Planks, Part.Vent, Part.Ratchet, Part.Planks },
            [Machine.Archer] = new[] { Part.Skull, Part.Planks, Part.Planks },
            [Machine.Eel] = new[] { Part.Teeth, Part.Talons },
            [Machine.Leviathan] = new[] { Part.Ratchet, Part.Link, Part.Vent, Part.Bolt, Part.Skull },
            [Machine.Arm] = new[] { Part.Talons, Part.Pinion },
            [Machine.Queen] = new[] { Part.Pinion, Part.Lens, Part.Talons, Part.Pinion },
            [Machine.Kite] = new[] { Part.Pinion, Part.Skull, Part.Talons, Part.Wing },
            [Machine.Wraith] = new[] { Part.Lamp, Part.Link, Part.Lens },
            [Machine.Spinner] = new[] { Part.Teeth, Part.Skull, Part.Ratchet },
            [Machine.Wasp] = new[] { Part.Wing, Part.Lens, Part.Talons },
            [Machine.Herald] = new[] { Part.Vent, Part.Skull, Part.Wing, Part.Lamp },
            [Machine.Ballista] = new[] { Part.Bolt, Part.Planks, Part.Skull },
            [Machine.Mortar] = new[] { Part.Vent, Part.Skull, Part.Bolt, Part.Lens },
            [Machine.Scorpion] = new[] { Part.Talons, Part.Bolt, Part.Talons, Part.Skull },
            [Machine.Oracle] = new[] { Part.Lens, Part.Skull, Part.Stone },
            [Machine.Whelp] = new[] { Part.Pinion, Part.Skull, Part.Talons, Part.Pinion },
            [Machine.Sanctum] = new[] { Part.Stone, Part.Link, Part.Wing, Part.Skull, Part.Talons, Part.Stone },
            [Machine.Chorister] = new[] { Part.Stone, Part.Wing, Part.Talons, Part.Stone, Part.Skull },
            [Machine.Cantor] = new[] { Part.Stone, Part.Wing, Part.Pinion, Part.Stone, Part.Skull },
            [Machine.Updraft] = new[] { Part.Wing, Part.Vent, Part.Ratchet },
            [Machine.StormRay] = new[] { Part.Wing, Part.Talons, Part.Lens },
            [Machine.Squall] = new[] { Part.Planks, Part.Lamp, Part.Vent, Part.Skull },
            [Machine.Dragoon] = new[] { Part.Pinion, Part.Link, Part.Bolt, Part.Wing },
            [Machine.Escort] = new[] { Part.Wing, Part.Vent, Part.Lens, Part.Ratchet },
            [Machine.Glasswing] = new[] { Part.Wing, Part.Lens, Part.Wing },
            [Machine.Rook] = new[] { Part.Pinion, Part.Talons, Part.Wing },
            [Machine.Censer] = new[] { Part.Link, Part.Skull, Part.Lamp },
            [Machine.Reaper] = new[] { Part.Teeth, Part.Skull, Part.Teeth },
            [Machine.Organist] = new[] { Part.Vent, Part.Lens, Part.Vent },
            [Machine.Seraph] = new[] { Part.Wing, Part.Lens, Part.Pinion },
            [Machine.Prism] = new[] { Part.Lens, Part.Stone, Part.Lens },
            [Machine.Binder] = new[] { Part.Link, Part.Weight, Part.Link },
            [Machine.Chimera] = new[] { Part.Talons, Part.Wing, Part.Stone },
            [Machine.Watchman] = new[] { Part.Bolt, Part.Planks, Part.Stone },
            [Machine.Brazier] = new[] { Part.Skull, Part.Lamp, Part.Stone },
            [Machine.Capstan] = new[] { Part.Link, Part.Ratchet, Part.Bolt },
            [Machine.Sniper] = new[] { Part.Bolt, Part.Lens, Part.Stone },
            [Machine.Basilisk] = new[] { Part.Teeth, Part.Lens, Part.Stone },
            [Machine.Depot] = new[] { Part.Planks, Part.Bolt, Part.Planks, Part.Bolt }
        };

        readonly Sprite[] pieces, fireball;
        readonly Sprite[] gateEnds = new Sprite[2];
        readonly Sprite soot = Paint(96, (x, y, r) =>
        {
            float rim = r + .48f * PerlinNoise(x * 2 + 3, y * 2 + 4);
            if (rim > .99f) return Color.clear;
            if (rim > .92f) return new Color(.075f, .063f, .12f);
            return y > .05f + .18f * Sin(x * 9) ? new Color(.34f, .31f, .41f) : new Color(.18f, .15f, .22f);
        });

        /// <summary>Both 4×4 sheets read from the upper left, with padding around every cel.</summary>
        static Sprite[] BreakupSheet(Texture2D texture)
        {
            var cells = new Sprite[16];
            int size = texture.width / 4;
            for (int i = 0; i < cells.Length; i++)
            {
                var rect = new Rect(i % 4 * size, (3 - i / 4) * size, size, size);
                cells[i] = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
            }
            return cells;
        }

        internal static bool GroundWreck(Machine type) => type is Machine.Depot or Machine.Ballista or Machine.Mortar or Machine.Scorpion or Machine.Oracle
            or Machine.Watchman or Machine.Brazier or Machine.Capstan or Machine.Basilisk or Machine.Sniper
            or Machine.Rampart or Machine.Alchemist or Machine.Wagon or Machine.Battery or Machine.Lobber
            or Machine.RailRam or Machine.Ladle or Machine.NailBattery or Machine.WinchGuard or Machine.Sluice or Machine.FuseCart
            or Machine.RailPair or Machine.VineBow or Machine.RedEngine or Machine.Marksman or Machine.PowderTrain
            or Machine.GateRam or Machine.Deacon or Machine.ForkTower or Machine.HymnMortar or Machine.MirrorCrab or Machine.RelayShrine
            or Machine.RearGuard or Machine.Harpoon or Machine.Locksmith or Machine.IronHound or Machine.CoilMine or Machine.Redoubt
            or Machine.Boreworm or Machine.Floodgate or Machine.Splicer or Machine.CrystalBed or Machine.ChainDog or Machine.PipeOrgan;

        /// <summary>Use simulation age for every trajectory so a slow frame cannot skip the breakup.</summary>
        void DrawWrecks(Flight level)
        {
            foreach (var (position, born, type) in level.Wrecks)
            {
                float age = level.Time - born;
                if (age < 0)
                {
                    if (level.Chapter != 1 || type != Machine.Sentry) continue;
                    // The two lamp housings stay intact until the blast reaches them.
                    Draw(gateEnds[position.x < 0 ? 0 : 1], position - Vector2.up * 2, 200, 196);
                    Draw(optics[8], position, 384 * .47f, 328 * .47f);
                    continue;
                }
                if (type == Machine.Seal)
                {
                    BreakSeal(position, age, level.Coast.Seals);
                    continue;
                }
                if (type == Machine.Sanctum && age < .84f)
                {
                    Vector2 falling = position + new Vector2(8 * Sin(age * 61), 54 - 195 * age * age);
                    Draw(sanctum[(int)(age * 14) % 16], falling, 1040, 508,
                        new Color(1, .76f, .57f, 1 - InverseLerp(.31f, .84f, age)), age * 8);
                }
                bool depot = GroundWreck(type);
                Vector2 center = depot ? level.Ground.OnScreen(position) : position;
                if (type is Machine.Depot or Machine.Wagon or Machine.FuseCart or Machine.PowderTrain && age < .36f)
                {
                    float t = age / .36f;
                    float diameter = 2 * BombRun.KegRadius * (1 - (1 - t) * (1 - t));
                    Draw(ring, center, diameter, diameter, new Color(1, .63f, .22f, 1 - t * t));
                }
                float scale = type is Machine.Gatekeeper or Machine.Leviathan or Machine.Queen or Machine.Sanctum or Machine.StampingPress or Machine.Forgemaster or Machine.RailMarshal or Machine.Jailer
                    or Machine.TempleSentinel or Machine.BeamCore or Machine.RingCore or Machine.BurstCore or Machine.LastWard or Machine.ChiefWarden or Machine.Counterweight or Machine.RoostGate ? 1.85f : type == Machine.Sentry ? 1.5f : depot ? 1.2f : 1;
                float seed = born * 13 + position.x * .31f;
                if (!depot && age < .42f)
                    Illuminate(center, Ammo.Bomb, (180 + age * 128) * scale, Pow(1 - age / .42f, 2));

                // Soot rises behind the blast and thins out after the fire dies.
                float smoke = SmoothStep(0, 1, age * 5) * (1 - InverseLerp(.37f, Flight.WreckLifetime, age));
                for (int i = 0; i < 5; i++)
                {
                    float angle = seed + i * 2.4f;
                    Vector2 drift = new Vector2(Cos(angle) * 58 + 16, 81 + 32 * Sin(angle));
                    float width = scale * (58 + 105 * age + 19 * Sin(angle));
                    Draw(soot, center + drift * (age * scale), width * .72f, width * .72f,
                        new Color(1, 1, 1, .7f * smoke), 25 * Sin(angle) + 43 * age);
                }

                float burn = age / .8f;
                if (burn < 1)
                {
                    float diameter = scale * (85 + 106 * SmoothStep(0, 1, age * 6));
                    var core = center + Vector2.up * (age * 45 * scale);
                    float alpha = 1 - InverseLerp(.46f, 1, burn);
                    Draw(halo, core, diameter * 1.8f, diameter * 1.8f,
                        new Color(1, .27f, .03f, Clamp01(1 - burn * 2)));
                    Draw(fireball[(int)(burn * fireball.Length)], core, diameter, diameter,
                        new Color(1, 1, 1, alpha), seed * Rad2Deg);
                }

                var parts = Fragments[type switch
                {
                    Machine.Blindspot or Machine.CrystalWasp or Machine.SkyPick => Machine.Gargoyle,
                    Machine.CaveCantor or Machine.FuseSisters or Machine.NeedleRain => Machine.Siren,
                    Machine.Undertow or Machine.Eclipse or Machine.RivetJack or Machine.Ripsaw => Machine.Harrier,
                    Machine.Boreworm or Machine.Floodgate or Machine.Splicer or Machine.CrystalBed or Machine.ChainDog or Machine.PipeOrgan => Machine.Tower,
                    Machine.Counterweight or Machine.RoostGate => Machine.Drone,
                    Machine.Shrike or Machine.RedKite or Machine.WardHerald or Machine.Huntsman => Machine.Gargoyle,
                    Machine.Gaoler or Machine.Needle or Machine.Switchback or Machine.PikeGuard => Machine.Harrier,
                    Machine.Widow or Machine.Headsman => Machine.Siren,
                    Machine.RearGuard or Machine.Harpoon or Machine.Locksmith or Machine.IronHound or Machine.CoilMine or Machine.Redoubt => Machine.Tower,
                    Machine.LastWard or Machine.ChiefWarden => Machine.Drone,
                    Machine.GlassSwift or Machine.VeilRay or Machine.PrismWasp or Machine.ChoirAngel => Machine.Gargoyle,
                    Machine.HighCantor or Machine.ChimeKnight or Machine.Seer => Machine.Siren,
                    Machine.InkSquid or Machine.HaloHound or Machine.PipeViper => Machine.Harrier,
                    Machine.GateRam or Machine.Deacon or Machine.ForkTower or Machine.HymnMortar or Machine.MirrorCrab or Machine.RelayShrine => Machine.Tower,
                    Machine.TempleSentinel or Machine.BeamCore or Machine.RingCore or Machine.BurstCore => Machine.Drone,
                    Machine.Kestrel or Machine.Falconer or Machine.RavenLord or Machine.MaskOwl or Machine.Magpie => Machine.Gargoyle,
                    Machine.Emerald or Machine.Lunary or Machine.Stinger or Machine.Briar => Machine.Harrier,
                    Machine.BoltSkiff or Machine.Balloon or Machine.PowderTrain => Machine.Skiff,
                    Machine.VineBow or Machine.Marksman or Machine.RailPair or Machine.RedEngine => Machine.Tower,
                    Machine.RailMarshal or Machine.Jailer or Machine.CageGun => Machine.Drone,
                    Machine.TongHawk or Machine.Bellows or Machine.SlagRay or Machine.AshReaver => Machine.Harrier,
                    Machine.Leech or Machine.CinderImp or Machine.QuenchWitch => Machine.Siren,
                    Machine.RailRam or Machine.Ladle or Machine.Sluice or Machine.NailBattery or Machine.StampingPress => Machine.Tower,
                    Machine.SparkWheel or Machine.ChainHarrier or Machine.WinchGuard or Machine.Forgemaster => Machine.Drone,
                    Machine.Riveter or Machine.FuseCart or Machine.Wagon or Machine.Millwing or Machine.Scout => Machine.Skiff,
                    Machine.Duelist or Machine.Falcon or Machine.Griffin or Machine.Arbalest => Machine.Harrier,
                    Machine.Priestess or Machine.Keeper or Machine.Twin or Machine.Thorn => Machine.Siren,
                    Machine.Scythe or Machine.Standard => Machine.Drone,
                    Machine.Lobber or Machine.Battery or Machine.Rampart or Machine.Alchemist => Machine.Tower,
                    _ => type
                }];
                for (int i = 0; i < parts.Length; i++)
                {
                    float angle = i * 2 * PI / parts.Length + .44f * Sin(seed);
                    ThrowPart(parts[i], center, age, angle, seed + i * 5, scale);
                }
                if (age < .57f) ScatterSparks(center, age, seed, scale);
            }
        }

        /// <summary>A brief outward kick gives way to gravity. The fragments have no colliders.</summary>
        void ThrowPart(Part part, Vector2 center, float age, float angle, float phase, float scale)
        {
            float speed = 245 + 78 * Cos(phase);
            float spin = (Sin(phase) > 0 ? 1 : -1) * (255 + 140 * Cos(phase));
            float fade = 1 - InverseLerp(.48f, .91f + .12f * Sin(phase), age);
            if (fade <= 0) return;
            Vector2 velocity = new Vector2(Cos(angle), Sin(angle)) * speed;
            float travel = (1 - Exp(-1.65f * age)) / 1.65f;
            Vector2 p = center + scale * (velocity * (travel + .065f) + Vector2.up * (58 - 212 * age) * age);
            float size = (part == Part.Bolt ? 23 : 47) * scale * (1 - .35f * age);
            float width = size * (.32f + .68f * Abs(Cos(age * 9 + phase * .24f)));
            float tilt = angle * Rad2Deg + spin * age;
            Sprite fragment = pieces[(int)part];
            Draw(fragment, p + new Vector2(5, -10), width, size, new Color(0, 0, 0, .52f * fade), tilt);
            Draw(fragment, p, width, size, new Color(1, 1, 1, fade), tilt);
        }

        void ScatterSparks(Vector2 center, float age, float seed, float scale)
        {
            for (int i = 0; i < 24; i++)
            {
                float angle = seed + i * 2.4f;
                float life = .36f + .2f * Sin(seed + i * 4);
                if (age >= life) continue;
                float heat = 1 - age / life;
                Vector2 speed = new Vector2(Cos(angle), Sin(angle)) * (520 + 217 * Cos(i * 7));
                Vector2 p = center + scale * (speed * age * (1 - .79f * age) + Vector2.down * (138 * age * age));
                Vector2 tangent = speed * (1 - 1.58f * age) + Vector2.down * (276 * age);
                float tilt = Atan2(-tangent.x, tangent.y) * Rad2Deg;
                float length = (9 + 54 * heat) * scale;
                Draw(shard, p, 5 * heat + 2, length, new Color(1, .26f + .48f * heat, .025f, Sqrt(heat)), tilt);
                Draw(shard, p + tangent.normalized * (.24f * length), 3.5f, length * .46f,
                    new Color(1, .96f, .6f, Sqrt(heat)), tilt);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Dictionary<Texture2D, Material> structures = new();
        readonly Sprite[] colony = new Sprite[6];
        readonly Sprite[] patrol = new Sprite[24];
        readonly Sprite[] drive = new Sprite[12];
        // Up to two visible decks, the cross-chain, then both foreground chains.
        readonly Vector4[] casters = new Vector4[5];
        readonly Sprite mist = Paint(192, (x, y, r) =>
        {
            float billow = PerlinNoise(x * 3 + 10, y * 2 + 10) + .42f * PerlinNoise(x * 10 + 12, y * 7 + 12);
            return new Color(1, 1, 1, Clamp01((billow - .27f) * (1 - r)));
        });

        /// <summary>Depth one is the depot floor. Only scenery responds to the rider's movement.</summary>
        static Vector2 Project(Flight level, float x, float y, float depth) =>
            new Vector2(x, y - level.Ground.Scroll * depth) - level.Parallax * (depth - 1);

        void Atmosphere(Flight level)
        {
            float time = level.Time;
            float heat = InverseLerp(BombRun.GateY * .6f, BombRun.GateY, level.Ground.Scroll);
            Color smoke = Color.Lerp(new Color(.38f, .56f, .74f, .32f), new Color(.55f, .44f, .63f, .27f), heat);
            for (int i = 0; i < 7; i++)
            {
                Vector2 p = Project(level, (i % 2 == 0 ? -273 : 281) + 105 * Sin(time * .33f + i), i * 208, .74f);
                p.y = Repeat(p.y + time * 11 + 292, 1456) - 292;
                if (p.y > -168 && p.y < 968) Draw(mist, p, 812, 238, smoke, 14 * Sin(i * 2));
            }

            // The flock crosses below the bridges and banks towards the gorge.
            for (int i = 0; i < 9; i++)
            {
                float t = Repeat(time + 1.8f - i * .18f, 10);
                Vector2 p = Project(level, -684 + 181 * t, 265 + 72 * t + 74 * Sin(i * 3.7f + t), .56f);
                p.y = Repeat(p.y + 80, 960) - 80;
                if (p.x > 684 || p.y < -30 || p.y > 830) continue;
                float size = 31 + 10 * Sin(i * 2);
                Draw(colony[((int)(time * 14) + i) % colony.Length], p, size, size * .7f,
                    new Color(.75f, .78f, 1, .8f), -52 + 8 * Sin(t + i));
            }
        }

        void LampGlow(Vector2 p, float size, float time)
        {
            float flicker = .4f + .06f * Sin(13 * time + p.x) + .08f * Sin(22 * time);
            Draw(halo, p, size, size, new Color(1, .38f, .05f, flicker));
            Draw(halo, p, size * .34f, size * .36f, new Color(1, .67f, .4f, flicker));
        }

        /// <summary>Match the sockets projected from PrisonWorld. Each cycle advances one spoke.</summary>
        void GateDrives(Flight level)
        {
            float scroll = Round(level.Ground.Scroll) - (BombRun.GateY - 3200);
            if (scroll < 2325) return;
            var tint = new Color(.78f, .8f, .86f);
            for (int row = 0; row < 3; row++)
            {
                float y = 3253 + 269 * row - scroll;
                if (y > 928) break;
                int frame = ((int)(level.Time * 18) + row * 4) % drive.Length;
                Draw(drive[frame], new Vector2(-510, y), 320, 256, tint);
                Draw(drive[drive.Length - 1 - frame], new Vector2(510, y), 320, 256, tint);
            }
            // Run the chain between the upper left and middle right axles, under their caps.
            Vector2 center = new(0, 3253 + 269 * 1.5f + 20 - scroll);
            if (center.y < 1020)
                casters[2] = Chain(center, 36, Atan2(1020, 269) * Rad2Deg, level.Time * 48, tint);
            // Tie the gate housing to the upper bearings with short trussed arms.
            float upper = 3253 + 269 * 2 + 25 - scroll;
            if (upper < 830)
            {
                for (int side = -1; side <= 1; side += 2)
                    Draw(art["EscapeGantry"], new Vector2(side * 325, upper + 16), 144, 44, tint, -side * 14);
            }
            for (int row = 0; row < 3; row++)
            {
                float y = 3253 + 269 * row + 25 - scroll;
                if (y > 900) break;
                Draw(art["EscapeBearing"], new Vector2(-510, y), 310, 139, tint);
                Draw(art["EscapeBearing"], new Vector2(510, y), 310, 139, tint);
            }
        }

        /// <summary>Keep each prison texture bound to its own material when Metal batches scenery beside mist and explosions.</summary>
        void DrawStructure(Sprite image, Vector2 p, float w, float h, Color? tint = null, float angle = 0)
        {
            var texture = image.texture;
            if (!structures.TryGetValue(texture, out var material))
            {
                material = new Material(spriteMaterial) { mainTexture = texture };
                structures.Add(texture, material);
            }
            Draw(image, p, w, h, tint, angle, material);
        }

        void Architecture(Flight level)
        {
            casters[0] = casters[1] = casters[2] = Vector4.zero;
            GateDrives(level);
            // Alternate shadow slots for neighboring decks as they cross the viewport.
            var bridges = level.Ground.Bridges;
            for (int i = 0; i < bridges.Length; i++)
                Footbridge(bridges[i], level.Time, i % 2);

            int room = (int)level.Ground.Scroll / 800;
            if (BombRun.Rooms[room] != "Gorge") room++;
            if (room >= BombRun.Rooms.Length || BombRun.Rooms[room] != "Gorge") return;
            float y = room * 800 + 346 - Round(level.Ground.Scroll);
            if (y < -220 || y > 1020) return;
            casters[2] = Chain(new Vector2(0, y), 36, 75, level.Time * 48, new Color(.64f, .65f, .74f));
            for (int side = -1; side <= 1; side += 2)
            {
                var anchor = new Vector2(side * 552, y - side * 148);
                DrawStructure(art["Cantilever"], anchor + Vector2.right * (side * 45), side * 225, 138, new Color(.73f, .76f, .88f));
            }
        }

        void Footbridge(BridgePatrol bridge, float time, int caster)
        {
            Vector2 center = bridge.Center;
            Vector2 along = bridge.Along;
            // Include the raised end of the sloped piers and the down-screen deck shadow.
            float reach = 590 * Abs(along.y);
            if (center.y < -182 - reach || center.y > 800 + 156 + 56 + reach) return;
            float angle = bridge.Angle;
            casters[caster] = new Vector4(center.x, center.y, along.x / 1180, along.y / 1180);
            // Both abutments travel with the deck, including its parallax and slope.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 pier = center + along * (side * 587);
                DrawStructure(art["Bastion"], pier + new Vector2(-side * 17, -23), -side * 242, 363, new Color(0, 0, 0, .66f));
                DrawStructure(art["Bastion"], pier, -side * 242, 363, new Color(.73f, .76f, .86f));
            }
            DrawStructure(art["Walkway"], center + new Vector2(18, -56), 1180, 312, new Color(0, 0, 0, .62f), angle);
            DrawStructure(art["Walkway"], center, 1180, 312, new Color(.79f, .8f, .86f), angle);
            for (int side = -1; side <= 1; side += 2)
                LampGlow(center + along * (side * 516) + bridge.Up * 48, 74, time);
        }

        /// <summary>Show the locked firing direction before the lantern fires. A bomb interrupts the tell.</summary>
        void DrawPatrol(BridgePatrol bridge, float time)
        {
            foreach (var guard in bridge.Guards)
            {
                Vector2 p = guard.Position;
                if (p.y < -90 || p.y > 850) continue;
                Sprite warden = patrol[guard.Pose];
                if (guard.Wrecked)
                {
                    float age = time - guard.Ignited;
                    if (age >= .52f) continue;
                    float t = age / .52f;
                    Draw(fireball[(int)(t * fireball.Length)], p, 68, 68);
                    ScatterSparks(p, age, guard.Ignited, .42f);
                    Vector2 offset = new(guard.Kick * 114 * t, 252 * t - 295 * t * t);
                    float fade = 1 - InverseLerp(.48f, 1, t);
                    Draw(warden, p + offset, guard.Facing * 42, 49, new Color(1, 1, 1, fade),
                        bridge.Angle - guard.Kick * 285 * t);
                    continue;
                }
                Draw(warden, p - bridge.Up * 17, guard.Facing * 42, 23, new Color(0, 0, 0, .65f), bridge.Angle);
                Draw(warden, p, guard.Facing * 42, 49, null, bridge.Angle);
                LampGlow(guard.Lantern, 49, time);
                if (guard.Aim is not Vector2 aim) continue;
                Vector2 direction = (aim - guard.Lantern).normalized;
                float angle = Atan2(direction.x, -direction.y) * Rad2Deg;
                float size = 32 + guard.Charge * 65;
                Draw(halo, guard.Lantern, size, size, Hue(Ammo.Lance));
                Draw(chevron, guard.Lantern + direction * (28 + guard.Charge * 33), 22, 16, null, angle);
            }
        }

        /// <summary>Return the tile center and inverse transform used to project the moving links.</summary>
        Vector4 Chain(Vector2 anchor, float width, float angle, float travel, Color color)
        {
            Vector2 direction = new(-Sin(angle * Deg2Rad), Cos(angle * Deg2Rad));
            float length = width * 9.6f;
            float phase = Repeat(travel, length);
            Vector2 center = anchor - direction * phase;
            float extent = Abs(direction.x) * 660 + Abs(direction.y) * 420;
            for (float s = -Ceil(extent / length) * length; s < extent + length * 1.5f; s += length)
            {
                var p = center + direction * s;
                if (Abs(p.y - 400) < 420 + length * .5f && Abs(p.x) < 660 + length * .5f)
                    DrawStructure(art["EscapeHoistChain"], p, width, length + 1, color, angle);
            }
            return new Vector4(center.x, center.y, direction.y / width, -direction.x / width);
        }

        void Hoists(Flight level)
        {
            for (int room = 0; room < BombRun.Rooms.Length; room++)
            {
                if (BombRun.Rooms[room] != "Cellblock" && BombRun.Rooms[room] != "Intake") continue;
                Vector2 cage = Project(level, 489, 465 + room * 800 * 1.86f, 1.86f);
                if (cage.y >= -732 && cage.y < 940) DrawHoist(cage, level.Time);
            }
        }

        void DrawHoist(Vector2 cage, float time)
        {
            Vector2 axle = cage + new Vector2(-14, 592);
            float swing = 1.33f * Sin(time * 2.3f);
            Vector2 down = new(Sin(swing * Deg2Rad), -Cos(swing * Deg2Rad));
            cage = axle + down * 520 + new Vector2(14, -72);
            DrawStructure(art["EscapeHoistChain"], axle + down * 130, 27, 261, null, swing);
            DrawStructure(art["EscapeHoistChain"], axle + down * 390, 27, 261, null, swing);
            DrawStructure(art["EscapeFlywheel"], axle, 132, 132, new Color(.49f, .49f, .61f), swing);
            DrawStructure(art["Cantilever"], axle + Vector2.right * 65, 325, 200, new Color(.72f, .77f, .86f));
            DrawStructure(art["EmptyCage"], cage + new Vector2(22, -23), 235, 235, new Color(0, 0, 0, .67f));
            DrawStructure(art["EmptyCage"], cage, 235, 235, new Color(.93f, .95f, 1));
            LampGlow(cage + new Vector2(-80, -5), 56, time);
            LampGlow(cage + new Vector2(53, -5), 56, time);
        }

        void ForegroundChains(Flight level)
        {
            float time = level.Time;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 p = new Vector2(side * 608, 400) - level.Parallax * 1.28f;
                float tilt = side * 7 + Sin(time * .85f + side);
                float travel = level.Ground.Scroll * 2.28f + time * side * 31;
                Chain(p + new Vector2(-side * 21, -14), 57, tilt, travel, new Color(0, 0, 0, .52f));
                casters[side < 0 ? 3 : 4] = Chain(p, 57, tilt, travel, new Color(.38f, .35f, .43f));
            }
        }

        void Embers(Flight level)
        {
            float time = level.Time;
            for (int i = 0; i < 27; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (437 + 145 * Sin(5 * i + time * .9f));
                Vector2 p = Project(level, x, i * 187 + time * (59 + i * 3), 2.65f);
                p.y = Repeat(p.y + 30, 860) - 30;
                Draw(shard, p, 3, 7 + i % 5, new Color(1, .4f, .23f, .38f + .3f * Sin(i + time * 5)), -24);
            }
        }

        void BurningDepot(Vector2 p, float age)
        {
            float strength = Clamp01(1 - age / 5);
            if (strength <= 0) return;
            for (int i = 0; i < 3; i++)
            {
                float t = Repeat(age * .67f + i * .33f, 1);
                Draw(mist, p + new Vector2(t * 32, t * 114), 99 + 94 * t, 140 + t * 95,
                    new Color(.12f, .095f, .17f, strength * (1 - t)), age * 19 + i * 77);
            }
            LampGlow(p, 126 * strength, age);
            for (int i = 0; i < 7; i++)
            {
                float t = Repeat(age * 1.6f + i * .41f, 1);
                Vector2 spark = p + new Vector2(Sin(i * 5 + t) * 24 + 15 * t, 62 * t);
                Draw(shard, spark, 3, 10, new Color(1, .46f, .08f, strength * (1 - t)), -25);
            }
        }
    }
}

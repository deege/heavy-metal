using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Dictionary<Ammo, Sprite> rounds = new();
        readonly Sprite trail = Paint(96, (x, y, r) =>
        {
            float width = (y + 1) / 2;
            return new Color(1, 1, 1, Clamp01(width - Abs(x)) * width);
        });
        readonly Sprite shard = Paint(64, (x, y, r) => Abs(x) + Abs(y) < .96f ? Color.white : Color.clear);

        static Color Hue(Ammo ammo) => ammo switch
        {
            Ammo.Splinter or Ammo.InkNova or Ammo.Thunder => new Color(1, .04f, .5f),
            Ammo.Veil or Ammo.Eye => new Color(.74f, .17f, 1),
            Ammo.Barb or Ammo.Halo or Ammo.Fang => new Color(.72f, 1, .07f),
            Ammo.Censer => new Color(1,.25f,.04f),
            Ammo.Tone or Ammo.Diapason or Ammo.SunCross or Ammo.Quill or Ammo.Sting or Ammo.Key => new Color(1, .75f, .04f),
            Ammo.Spinner or Ammo.Crescent => new Color(.73f, .21f, 1),
            Ammo.Seed or Ammo.Thorn or Ammo.Pincer or Ammo.Sickle => new Color(1, .04f, .43f),
            Ammo.Fork or Ammo.Mine or Ammo.Rivet => new Color(1, .32f, .03f),
            Ammo.Blade => new Color(.02f, .92f, 1),
            Ammo.Bomb => new Color(1, .46f, .04f),
            Ammo.Saw => new Color(.95f, .20f, 1),
            Ammo.Lance => new Color(1, .21f, .05f),
            Ammo.Shell => new Color(1, .31f, .055f),
            Ammo.Harpoon => new Color(1, .63f, .09f),
            Ammo.Tempest => new Color(.87f, .18f, 1),
            Ammo.Pearl => new Color(1, .08f, .58f),
            Ammo.Pulse => new Color(1, .12f, .61f),
            _ => new Color(1, .035f, .25f)
        };

        /// <summary>Keep bright cores distinct from the trail and the outer decorative rings.</summary>
        void PaintRounds()
        {
            var aviary = GridFrames(art["AviaryRounds"].texture, 4, 3);
            for (int i = 0; i < aviary.Length; i++) rounds[Ammo.Quill + i] = aviary[i];
            var temple = GridFrames(art["SyrinxRounds"].texture, 4, 3);
            for (int i = 0; i < temple.Length; i++) rounds[Ammo.Splinter + i] = temple[i];
            rounds[Ammo.Ember] = orb;
            rounds[Ammo.Pearl] = Paint(192, (x, y, r) =>
            {
                // A solid 64-unit pearl sits inside a spinning crown of harmless barbs.
                float a = Atan2(y, x);
                float barb = Pow(Max(0, Cos(8 * a + 5 * r)), 4);
                if (r > .77f + .22f * barb) return Color.clear;
                if (r > .71f + .17f * barb || r > .61f && r < .68f) return Color.black;
                if (r > .68f) return Hue(Ammo.Pearl);
                if (r > .52f || (x + .21f) * (x + .21f) + (y - .26f) * (y - .26f) < .019f) return Color.white;
                float swirl = Sin(3 * a + 12 * r);
                return r < .14f ? Color.white : Color.Lerp(new Color(.24f, .01f, .39f), Hue(Ammo.Pearl), .57f + .43f * swirl);
            });
            rounds[Ammo.Shell] = Paint(128, (x, y, r) =>
            {
                if (r > .99f) return Color.clear;
                if (r > .86f) return Color.black;
                if (r > .73f) return Hue(Ammo.Shell);
                if ((x + .26f) * (x + .26f) + (y - .31f) * (y - .31f) < .045f) return Color.white;
                if (r < .52f) return new Color(.22f, .035f, .12f);
                return y < -.28f ? new Color(1, .76f, .22f) : new Color(.86f, .08f, .07f);
            });
            rounds[Ammo.Tempest] = Paint(128, (x, y, r) =>
            {
                float lobe = r - .066f * Sin(Atan2(y, x) * 6 + 8 * r);
                if (lobe > .93f) return Color.clear;
                if (lobe > .82f || r < .61f && r > .51f) return Color.black;
                if (r < .25f || Abs(x * y) < .022f) return Color.white;
                return r < .52f ? new Color(1, .08f, .51f) : Hue(Ammo.Tempest);
            });
            rounds[Ammo.Harpoon] = Paint(128, (x, y, r) =>
            {
                float a = Abs(x);
                float d = Min(Max(a - (y + 1) * 1.24f, y + .48f - a * .54f),
                    Max(a - .19f - Max(0, y - .44f) * .53f, y - .95f));
                if (d > 0) return Color.clear;
                if (d > -.12f) return Color.black;
                return a < .15f ? Color.white : Hue(Ammo.Harpoon);
            });
            rounds[Ammo.Saw] = Paint(96, (x, y, r) =>
            {
                float tooth = Repeat(Atan2(y, x) * 4 / PI, 1);
                if (r > .67f + .32f * tooth) return Color.clear;
                if (r < .22f) return Color.white;
                if (r > .54f + .25f * tooth || r < .32f) return Color.black;
                return Hue(Ammo.Saw);
            });
            rounds[Ammo.Lance] = Paint(96, (x, y, r) =>
            {
                float d = Max(Abs(x) - y * .52f, y + Abs(x) * .5f);
                if (d > .60f) return Color.clear;
                if (d > .43f) return Color.black;
                return d < .2f ? Color.white : Hue(Ammo.Lance);
            });
            rounds[Ammo.Pulse] = Paint(96, (x, y, r) =>
            {
                if (r > .97f) return Color.clear;
                if (r > .83f || r < .35f) return Color.black;
                return r < .52f ? Color.white : Hue(Ammo.Pulse);
            });
            rounds[Ammo.Flare] = Paint(96, (x, y, r) =>
            {
                float edge = r - .12f * Cos(Atan2(y, x) * 4);
                if (edge > .87f) return Color.clear;
                if (edge > .70f) return Color.black;
                return edge < .38f ? Color.white : Hue(Ammo.Flare);
            });
        }

        void Muzzle(Vector2 p, Ammo ammo, float age)
        {
            float fade = 1 - Clamp01(age);
            float size = (ammo is Ammo.Shell or Ammo.Tempest or Ammo.Pearl or Ammo.Mine or Ammo.Seed ? 113 : ammo == Ammo.Flare ? 79 : 53) * (.45f + .55f * fade);
            Color color = Hue(ammo);
            color.a = fade;
            Draw(halo, p, size * 1.7f, size * 1.7f, color);
            Draw(flash, p, size, size * .7f, color, 45);
            Draw(flash, p, size * .9f, size * .9f, new Color(1, 1, 1, fade));
            Draw(ring, p, size + age * 22, size + age * 22, color);
        }

        static Vector2 BombArc(BombRun ground, float t) =>
            Vector2.Lerp(ground.Launch, ground.Impact, t) + Vector2.up * (62 * Sin(PI * t));

        void Illuminate(Vector2 p, Ammo ammo, float radius, float strength)
        {
            if (strength <= 0) return;
            Color color = ammo == Ammo.Blade ? new Color(.035f, .63f, 1) : Hue(ammo);
            color.a = strength;
            Draw(beam, p, radius * 2, radius * 2, color, light: combatLight);
        }

        /// <summary>Project light onto the prison before drawing the rider, enemies and bullet cores.</summary>
        void LightWeaponFire(Flight level)
        {
            combatLight.SetVectorArray(CastersId, casters);
            foreach (var shot in level.Shots)
                Illuminate(shot.Position, Ammo.Blade, shot.IsShard ? 55 : 112, shot.IsShard ? .23f : .68f);
            if (level.Flash > 0) Illuminate(level.Tip, Ammo.Blade, 105, .42f * level.Flash / Flight.FlashDuration);
            var ground = level.Ground;
            if (ground.Remaining > 0)
                Illuminate(BombArc(ground, 1 - ground.Remaining / BombRun.Duration), Ammo.Bomb, 86, .42f);

            foreach (var m in level.Muzzles)
                Illuminate(m.position, m.ammo, 102, .56f * (1 - (level.Time - m.born) / level.MuzzleLifetime));
            foreach (var bullet in level.Bullets)
            {
                // Let the muzzle light cover a fan until its projectiles separate.
                float intensity = bullet.Style == Ammo.Flare ? .09f : .2f;
                Illuminate(bullet.Position, bullet.Style, 18 + bullet.Radius * 3.8f, intensity * SmoothStep(0, 1, bullet.LaunchProgress * 2));
            }
            foreach (var spark in level.Sparks)
            {
                float t = (level.Time - spark.born) / Flight.SparkLifetime;
                float radius = (60 + spark.size * 2.3f) * (1 + .45f * t);
                Illuminate(spark.position, spark.ammo, radius, (1 - t) * (1 - t));
            }
        }

        void RenderBomb(BombRun ground)
        {
            if (ground.Remaining <= 0) return;
            float t = 1 - ground.Remaining / BombRun.Duration;
            Vector2 p = BombArc(ground, t);
            for (int i = 1; i <= 5; i++)
            {
                float u = t - i * .034f;
                if (u < 0) break;
                Draw(flash, BombArc(ground, u), 14 - 2 * i, 15 - 2 * i, Hue(Ammo.Bomb), i * 27);
            }
            float size = 30 - t * 14;
            Draw(halo, p, size * 2, size * 2, Hue(Ammo.Bomb));
            Draw(bomb, p, size, size);
        }

        /// <summary>Draw a short directional jet from the release point. Keep the streak behind
        /// the projectile, including when a harpoon or spinning weight reverses.</summary>
        void ForgeTrail(Flight.Bullet bullet, float direction, float time)
        {
            var p = bullet.Position;
            var axis = bullet.Velocity.normalized;
            float radius = bullet.Radius;
            float travel = (p - bullet.Origin).magnitude;
            float length = Min(travel, 16 + radius + bullet.Velocity.magnitude * .095f);
            var color = Hue(bullet.Style);
            float fade = Clamp01(1 - bullet.LaunchProgress * 3.6f);
            if (fade > 0)
            {
                var start = bullet.Origin;
                float jet = 18 + 33 * fade;
                Draw(shard, start + axis * (jet * .38f), 13 * fade, jet, new Color(1,.96f,.73f,fade), direction);
                for (int side = -1; side <= 1; side += 2)
                {
                    var spark = start + (axis + Vector2.Perpendicular(axis) * (.63f * side)) * (35 - 24 * fade);
                    Draw(shard, spark, 6 * fade, 24 * fade, color, direction + side * 32);
                }
            }
            if (length <= 1) return;
            color.a = .79f;
            Draw(trail, p - axis * (length * .5f), radius * 1.7f, length, color, direction + 180);
            float pulse = .8f + .2f * Sin(time * 27 + p.y * .07f);
            color.a = .56f * pulse;
            Draw(halo, p, radius * 5, radius * 5, color);
            Draw(shard, p - axis * (length * .55f), 3 * pulse, length * .76f, new Color(1,.86f,.62f,.79f), direction);
        }

        readonly Sprite[] blades = new Sprite[Flight.MaxPower + 1];
        readonly Sprite gem;
        internal Texture2D PowerIcon(int rank) => blades[rank].texture;

        /// <summary>Ink the sword family as linked spear points. Negative rank paints the collectible.</summary>
        internal static Color SwordInk(int rank, float x, float y)
        {
            float u = Abs(x);
            var ink = new Color(.015f, .03f, .13f);
            if (rank < 0)
            {
                float jewel = u * 2.65f + Abs(y) * 1.14f;
                if (jewel < 1)
                {
                    if (jewel > .83f) return ink;
                    if (jewel > .67f) return Color.white;
                    if (Abs(x) + Abs(y) * .4f < .092f) return Color.white;
                    return x > 0 ? new Color(.02f, .7f, .45f) : new Color(.36f, 1, .68f);
                }
                float feather = y - (u - .38f) * .96f;
                if (u < .25f || u > .97f || feather > .14f || feather < -.63f + (u - .25f) * .65f) return Color.clear;
                return feather > .05f || Repeat(.05f - feather, .24f) > .15f ? ink : new Color(.52f, 1, .78f);
            }

            // Two forward tines join at the tail. Later ranks add a spine and swept barbs.
            float edge = u + (y > .17f ? (y - .17f) * 1.18f : (.17f - y) * .84f);
            if (rank == 5 && u > .42f && y > -.24f)
            {
                // Tall gold outer points distinguish the crown at a glance, even over the muzzle flash.
                float tine = Abs(u - .68f - y * .31f) * 5 + Abs(y - .27f) * 1.68f;
                if (tine < 1) return tine > .72f ? ink : tine > .32f ? new Color(1, .64f, .09f) : Color.white;
            }
            if (rank > 0)
            {
                float tip = rank == 1 ? .94f : .61f;
                float t = (y + .72f) / (tip + .72f);
                float fork = Abs(u - .68f * t) * 3.3f + Abs(t - .48f) * 1.9f;
                edge = rank == 1 ? fork : Min(edge + .58f * u, fork);
                if (rank >= 3)
                {
                    float barb = Abs(y - 1.18f * u + .94f) * 3.4f + Abs(u - .51f) * 2.1f;
                    edge = Min(edge, barb);
                }
                if (rank >= 4)
                {
                    float wing = Abs(y - .62f * u + .88f) * 4.6f + Abs(u - .46f) * 2.3f;
                    edge = Min(edge, wing);
                }
                if (rank == 5) edge = Min(edge, Abs(y - .05f) * 2.7f + u * 1.12f);
            }
            if (edge > .98f) return Color.clear;
            if (edge > .77f) return ink;
            if (edge < .38f) return Color.white;
            if (rank == 5 && y < -.25f) return new Color(1, .69f, .17f);
            if (rank == 4 && y < -.25f) return new Color(.7f, .53f, 1);
            return rank == 5 ? new Color(.47f, 1, 1) : Color.cyan;
        }

        void RenderFire(Flight level)
        {
            foreach (var g in level.Glints)
            {
                float t = (level.Time - g.born) / .19f;
                if (g.born <= 0 || t >= 1) continue;
                var p = g.point + g.direction * (38 * t);
                var normal = Vector2.Perpendicular(g.direction);
                var tint = new Color(.19f, 1, 1, 1 - t);
                Stroke(g.point, p + g.direction * 9, 4, tint);
                Stroke(p - normal * 9, p + normal * 9, 3, tint);
                Draw(halo, p, 28, 28, tint);
            }
            RenderBomb(level.Ground);
            SwordEnergy(level);
            if (level.Gem is Vector2 gemPosition)
            {
                float beat = Sin(level.Time * 7);
                Draw(halo, gemPosition, 86 + 10 * beat, 86 + 10 * beat, new Color(.05f, 1, .51f));
                Draw(gem, gemPosition, 52, 42 + 3 * beat);
            }
            foreach (var round in level.Shots)
            {
                var shot = round.Position;
                if (round.IsShard)
                {
                    if (round.Travel == 0) continue;
                    // Fade the shorter rays at their range limit. Leave a single flash at the sword tip.
                    float alpha = SmoothStep(.32f, 1, (round.ShardRange - round.Travel) / 50);
                    float length = Min(46, round.Travel);
                    Draw(halo, shot, 32, 54, new Color(.08f, .53f, 1, .62f * alpha), -round.Angle);
                    Draw(trail, shot - round.Direction * (length * .5f), 12, length,
                        new Color(.14f, .86f, 1, alpha), -round.Angle);
                    Draw(blades[0], shot, 15, 28, new Color(1, 1, 1, alpha), -round.Angle);
                    continue;
                }
                float pulse = Sin(level.Time * 22 + shot.y * .05f);
                Draw(halo, shot, 58 + pulse * 6, 92, new Color(0, .65f, 1, .83f));
                Draw(trail, shot - Vector2.up * 30, 24, 67, Color.cyan);
                Draw(shard, shot - Vector2.up * 25, 4, 44, new Color(.52f, 1, 1));
                Draw(blades[round.Power], shot, 22 + round.Power * 5 + pulse * 2, 43 + pulse * 3);
                Draw(flash, shot + Vector2.up * 3, 16 + pulse * 4, 12);
            }
            if (level.Flash > 0) Muzzle(level.Tip, Ammo.Blade, 1 - level.Flash / Flight.FlashDuration);
            foreach (var m in level.Muzzles) Muzzle(m.position, m.ammo, (level.Time - m.born) / level.MuzzleLifetime);
            foreach (var spark in level.Sparks)
                Impact(spark.position, spark.ammo, (level.Time - spark.born) / Flight.SparkLifetime, spark.size);

            // The dangerous cores stay on top even when two fans cross a blast.
            foreach (var bullet in level.Bullets)
            {
                Vector2 p = bullet.Position;
                Vector2 velocity = bullet.Velocity;
                Ammo ammo = bullet.Style;
                float direction = Atan2(velocity.x, -velocity.y) * Rad2Deg;
                Color color = Hue(ammo);
                color.a = .7f;
                float d = bullet.Radius * 2;
                if (level.Chapter >= 6) ForgeTrail(bullet, direction, level.Time);
                else Draw(trail, p - velocity * .078f, d + 3, 22 + d, color, direction + 180);
                if (ammo is Ammo.Shell or Ammo.Tempest or Ammo.Pearl or Ammo.Mine or Ammo.Seed)
                {
                    color.a = .56f;
                    Draw(halo, p, d * 2.45f, d * 2.45f, color);
                }
                if (bullet.Fuse > 0)
                {
                    float warning = d + 16 + 58 * bullet.Fuse;
                    Draw(ring, p, warning, warning, new Color(1, .77f, .36f, .89f));
                }
                if (ammo == Ammo.Pulse)
                {
                    float t = Repeat(level.Time * 3 + p.y * .002f, 1);
                    color.a = .55f * (1 - t);
                    Draw(ring, p, 28 + 18 * t, 28 + 18 * t, color);
                }
                if (ammo == Ammo.Harpoon)
                {
                    // The shaft trails the point, which sits directly over the collision disk.
                    Draw(rounds[ammo], p - velocity.normalized * (level.Forge == null ? 15 : 24), 32, 56, null, direction);
                    continue;
                }
                float size = ammo switch
                {
                    Ammo.Splinter or Ammo.Barb => 32, Ammo.Fang or Ammo.Veil or Ammo.Thunder => 37,
                    Ammo.Tone => 28, Ammo.SunCross or Ammo.Diapason => 41, Ammo.Eye or Ammo.Halo => 43,
                    Ammo.InkNova or Ammo.Censer => 54,
                    Ammo.Quill or Ammo.Key or Ammo.Fork => 40, Ammo.Sting => 30, Ammo.Thorn => 31,
                    Ammo.Sickle or Ammo.Crescent => 46, Ammo.Spinner or Ammo.Pincer or Ammo.Rivet => 36,
                    Ammo.Seed or Ammo.Mine => 54,
                    Ammo.Saw => 38, Ammo.Lance => 26, Ammo.Pulse => 28, Ammo.Shell => 42,
                    Ammo.Tempest => 50, Ammo.Pearl => 94, _ => 19
                };
                bool spins = ammo is Ammo.InkNova or Ammo.Halo or Ammo.SunCross or Ammo.Censer or Ammo.Saw or Ammo.Tempest or Ammo.Pearl or Ammo.Sickle or Ammo.Spinner or Ammo.Mine or Ammo.Seed;
                Draw(rounds[ammo], p, size, size, null, spins ? level.Time * 265 : direction);
            }
        }

        void Impact(Vector2 p, Ammo ammo, float t, float size)
        {
            // Give small hits more reach while keeping boss explosions inside the arena.
            size *= Lerp(1.7f, 1.2f, InverseLerp(35, 100, size));
            float fade = Clamp01(1 - t);
            float radius = size * (1 - fade * fade);
            Color color = Hue(ammo);
            color.a = fade;
            Draw(halo, p, size * 2.3f, size * 2.3f, color);
            Draw(flash, p, size * fade, size * fade, new Color(1, 1, 1, fade), t * 72);
            Draw(ring, p, 6 + radius * 1.6f, 6 + radius * 1.6f, color);
            if (ammo == Ammo.Bomb)
            {
                for (int i = 0; i < 7; i++)
                {
                    float angle = i * 2 * PI / 7;
                    Vector2 ember = p + new Vector2(Cos(angle), Sin(angle)) * (radius * .52f);
                    float width = size * fade * (.55f + .21f * Cos(i * 3));
                    Draw(halo, ember, width, width, new Color(1, .15f, .02f, fade));
                    Draw(flash, ember, width * .55f, width, new Color(1, .85f, .31f, fade), angle * Rad2Deg);
                }
            }
            int count = size > 45 ? 12 : 6;
            for (int i = 0; i < count; i++)
            {
                float a = i * 360f / count + p.x;
                Vector2 offset = new Vector2(Cos(a * Deg2Rad), Sin(a * Deg2Rad)) * (radius * (1 + .21f * Sin(i * 8)));
                Draw(shard, p + offset, 9 * fade, size * .72f * fade, color, a + 90);
            }
        }
    }
}

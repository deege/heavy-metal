using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] roostWalls = new Sprite[16];

        Sprite[] flock;
        readonly Material dawn = new(Resources.Load<Shader>("ChapterInk"));
        static readonly int DawnId = Shader.PropertyToID("_Dawn");
        readonly Material waterfalls = new(Resources.Load<Shader>("ChapterInk"));

        void LoadRoost()
        {
            flock = GridFrames(art["FlockStrip"].texture, 8, 6);
            waterfalls.SetFloat(ChapterId, 10);
            waterfalls.SetFloat("_Falls", 1);
            for (int i = 0; i < roostWalls.Length; i++) roostWalls[i] = art[$"Roost{i:D2}"];
            foreach (var type in new[] { Blindspot, RivetJack, CrystalWasp, CaveCantor, Ripsaw, Undertow, FuseSisters,
                NeedleRain, Eclipse, SkyPick, Boreworm, Floodgate, Splicer, CrystalBed, ChainDog, PipeOrgan, Counterweight, RoostGate })
                fleet[type] = GridFrames(art[type + "Strip"].texture, 4, 8);
        }

        /// <summary>Keep the sockets and rails on the ledges. Mist and hoists recede into the chasm below.</summary>
        void DrawRoost(Flight f)
        {
            System.Array.Clear(casters, 0, casters.Length);
            float t = f.Time, scroll = f.Ground.Scroll;
            scenery.SetFloat(ClockId, t);
            waterfalls.SetFloat(ClockId, t);
            var abyss = Project(f, 0, 0, .23f);
            int bottom = FloorToInt(-abyss.y / 486);
            for (int i = bottom - 1; i <= bottom + 2; i++)
                Draw(art["RoostAbyss"], abyss + Vector2.up * (231 + 486 * i), 709, 598,
                    new Color(.54f,.62f,.78f), light: waterfalls);
            for (int i = 0; i < 10; i++)
            {
                var p = Project(f, Sin(i * 4.32f + t * .18f) * 231, i * 133, .41f);
                p.y = Repeat(p.y - t * 23, 1210) - 205;
                Draw(mist, p, 678, 275, new Color(.43f,.66f,.98f,.23f), 17);
            }
            // Pass small groups in the distance before the mass escape.
            for (int j = 0; j < 11; j++)
            {
                float crossing = Repeat(t - 1.73f - j * .12f, 14);
                if (crossing > 3.4f) continue;
                var p = Project(f, (crossing - 1.7f) * 181, 0, .62f);
                p.y = Repeat(p.y + 276, 800) + (crossing - 1.7f) * 54 + 61 * Sin(j * 2.73f);
                Draw(fleet[Unbound][(int)(t * 28 + j * 9) % 16], p, 59, 59, new Color(.13f,.15f,.29f,.83f), 106);
            }
            int k = FloorToInt(scroll / 800);
            for (int i = Min(k + 1, 15); i >= Max(0, k - 1); i--)
            {
                float y = 500 + i * 800 - scroll;
                Draw(roostWalls[i], new Vector2(0, y), 1280, 1120, light: scenery);
                for (int d = -1; d <= 1; d += 2)
                {
                    if (i < 3)
                    {
                        var cart = new Vector2(454 * d, y - 90 + 311 * Sin(t * .45f + i + d));
                        Draw(art["RoostCart"], cart, 132, 162, light: scenery);
                    }
                    if (i is >= 8 and <= 10)
                    {
                        var pool = new Vector2(420 * d, y - 118);
                        Draw(halo, pool, 316, 682, new Color(.04f,.52f,1,.38f + .15f * Sin(t * 3 + i)));
                        Draw(mist, pool + Vector2.up * (96 * Cos(t + d)), 282, 472, new Color(.41f,.79f,1,.52f));
                    }
                }
            }
            if (k is 6 or 7 or 11 or 12)
            {
                for (int d = -1; d <= 1; d += 2)
                {
                    var weight = Project(f, d * 174, 0, .76f);
                    weight.y = 400 + d * 583 * Cos((scroll / 800 - (k < 8 ? 6 : 11)) * PI * 3);
                    float fade = Clamp01((1 - Abs(scroll / 800 - (k < 8 ? 7 : 12))) * 8);
                    Draw(beam, new Vector2(weight.x, 400), 9, 815, new Color(.08f,.08f,.14f,fade));
                    Draw(art["RoostWeight"], weight, 129, 176, light: scenery);
                }
            }
            foreach (RoostPost post in f.Cavern.Sites)
            {
                if (Abs(post.Position.y - 400) > 480) continue;
                if (!post.Wrecked) DrawPost(post, f.Duel == null, t);
                else
                {
                    Draw(art["Crater"], post.Position, 103, 103);
                    BurningDepot(post.Position, t - post.Ignited);
                }
            }
            var rocks = Project(f, 0, 0, 1.32f);
            rocks.y = Repeat(rocks.y + 708, 1440) - 300;
            Draw(art["RoostSpurs"], rocks, 1340, 537, light: scenery);
            for (int i = 0; i < 57; i++)
            {
                var p = Project(f, 624 * Sin(3.91f * i) + 42 * Cos(i + t), i * 237, 1.69f);
                p.y = Repeat(p.y + t * 49, 884) - 42;
                Draw(shard, p, 4, 10, new Color(.49f,.91f,1,.34f + .28f * Sin(t * 2 + i)), i + 51 * t);
            }
            if (f.Ground.Target != null) Draw(sight, f.Ground.Target.Position, 130, 130);
        }

        /// <summary>Fit whole wingbeats between releases. Avoid reversing a wing or rotor
        /// to find the first frame of the windup.</summary>
        static int RoostPose(float rate, float until, float since)
        {
            int attack = ChainForge.AttackFrame(0, until, since);
            if (attack >= 16) return attack;
            if (until <= 0) return RoundToInt((since - .32f) * rate) % 16;
            if (since >= 10) return RoundToInt(Repeat((.32f - until) * rate, 16)) % 16;
            float span = Max(.01f, until + since - .64f);
            int cycles = Max(1, RoundToInt(rate * span / 16));
            return RoundToInt((since - .32f) * 16 * cycles / span) % 16;
        }

        void DrawRoostFlier(Flight.Guard g)
        {
            float until = g.Next - g.Age;
            float rate = g.Type switch { CrystalWasp => 42, SkyPick or Blindspot => 28, Eclipse => 14, _ => 20 };
            int frame = RoostPose(rate, until, g.Age - g.FiredAt);
            float size = g.Type switch { CrystalWasp => 126, FuseSisters or Undertow => 184, CaveCantor or Eclipse => 166, _ => 146 };
            float angle = Roost.Tracks(g.Type) ? Atan2(g.Dive.x, -g.Dive.y) * Rad2Deg : 0;
            var sprite = fleet[g.Type][frame];
            Draw(sprite, g.Position + new Vector2(19, -37), size, size, new Color(0,0,0,.53f), angle);
            Draw(sprite, g.Position, size, size, angle: angle);
            var p = Roost.Socket(g);
            if (Roost.Tracks(g.Type) && until is > 0 and < .58f) MarkLane(p, p + g.Dive * 620, until / .58f);
            if (g.Shield == 2) Draw(halo, g.Position + new Vector2(28, -9), 80, 80, Frost);
            if (frame is >= 19 and < 24) Draw(halo, p, 88, 88, Alert);
            if (g.Hit > 0) Draw(halo, g.Position, 112, 112);
        }

        void DrawShutters(ShutterDuel boss)
        {
            for (int d = -1; d <= 1; d += 2)
            {
                var edge = new Vector2(boss.Gap + d * boss.Edge, boss.Row);
                Draw(art["RoostShutter"], edge + Vector2.right * (d * 464), 928, 84);
                Draw(halo, edge, 94, 115, Crimson);
                Draw(beam, edge, 6, 74, Alert);
                if (boss.Phase > 1.96f) continue;
                var stop = new Vector2(boss.Gap + d * boss.Width / 2, boss.Row);
                Draw(beam, stop, 5, 69, Frost);
                Draw(beam, stop + Vector2.right * (d * 465), 930, 3, Alert);
                for (int j = 1; j <= 2; j++)
                    Draw(beam, stop - Vector2.right * (d * 15) + Vector2.up * (j * 48 - 72), 30, 5, Frost);
            }
        }

        void DrawCounterweight(CounterweightDuel lift)
        {
            int frame = RoostPose(16, lift.Until, 4.2f - lift.Until);
            Draw(fleet[Counterweight][frame], lift.Center, 450, 450);
            if (lift.Until < .7f)
                for (int d = -1; d <= 1; d += 2)
                    Draw(halo, lift.Center + new Vector2(145 * d, -94), 104, 104, Alert);
            DrawShutters(lift);
        }

        void DrawRoostGate(RoostGateDuel gate)
        {
            Vector2 center = gate.Center;
            for (int d = -1; d <= 1; d += 2)
            {
                var port = RoostGateDuel.Battery(d);
                Draw(fleet[PipeOrgan][gate.BatteryFrame], port, 141, 141, angle: 180);
            }
            Draw(halo, center, 790, 790, new Color(.66f,.37f,1,.7f));
            Draw(halo, center, 293, 293, new Color(1,.75f,.44f,gate.Broken * .48f));
            Draw(fleet[RoostGate][Min(31, gate.Iris)], center, 736, 736);
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = gate.Lock(i);
                if (i < gate.Broken)
                {
                    Draw(art["Crater"], p, 91, 91);
                    Draw(halo, p, 91, 91, i == 0 ? Crimson : Frost);
                    continue;
                }
                bool active = i == gate.Broken;
                Draw(art["RoostLock"], p, 141, 141, active ? Color.white : Color.gray);
                if (!active || !gate.Open) continue;
                Draw(ring, p, 115, 115, Frost);
                Draw(beam, p + Vector2.down * 66, 92, 9, Color.black);
                float width = 88f * (gate.Health - (2 - i) * RoostGateDuel.Armor) / RoostGateDuel.Armor;
                Draw(beam, p + new Vector2(width / 2 - 44, -66), width, 5, Frost);
                if (gate.Hit > 0) Draw(halo, p, 139, 139);
            }
            if (gate.Broken > 0) Draw(halo, center, 355, 90, new Color(1,.66f,.27f,.28f));
            float until = gate.Phase < 1.35f ? 1.35f - gate.Phase : 3.51f - gate.Phase;
            if (until is > 0 and < .67f) Draw(ring, center, 66 + until * 198, 66 + until * 198, Alert);
            if (gate.Broken == 2 && gate.Phase > 1 && Repeat(gate.Phase - .5f, 1.08f) > .56f) Draw(halo, gate.Lock(1), 156, 156, Frost);
            DrawShutters(gate);
            if (gate.Marking) MarkLane(gate.Lock(0), gate.Mark, (1.86f - gate.Phase) / .79f);
        }

        /// <summary>Follow the rider through the blown iris, then let the flock overtake her at sunrise.</summary>
        void Daybreak(Flight f)
        {
            float t = f.Time - f.Cavern.Released;
            float sky = SmoothStep(0, 1, (t - 1.8f) / 1.32f);
            var heart = new Vector2(0, 523);
            if (sky < 1)
            {
                DrawRoost(f);
                float zoom = 1 + 1.46f * Pow(Clamp01((t - 1.2f) / 1.92f), 3);
                Draw(halo, heart, 480 * zoom, 480 * zoom, new Color(1,.77f,.38f));
                Draw(fleet[RoostGate][RoundToInt(SmoothStep(20, 31, t))], heart, 736 * zoom, 736 * zoom);
                // The first shafts of daylight escape through the iris before the walls fall away.
                for (int i = 0; i < 17; i++)
                {
                    float angle = i * 2.4f + t * .29f;
                    float reach = SmoothStep(0, 1, (t - i * .047f) / 1.63f) * (462 + 197 * Cos(i * 9.5f));
                    var axis = new Vector2(Cos(angle), Sin(angle));
                    Draw(shard, heart + axis * (.45f * reach), reach, 19 + i * 2,
                        new Color(1,.85f,.52f,.22f * Clamp01(t)), angle * Rad2Deg);
                }
                DrawWrecks(f);
                Draw(halo, heart, 431 * zoom, 431 * zoom, new Color(1,.94f,.71f,Clamp01(t - .32f)));
            }
            const float cut = 2.46f;
            float outside = Max(0, t - cut);
            if (sky > 0) Sunrise(outside, sky);
            var sun = new Vector2(0, 581);
            if (t < cut)
                FlyTo(heart, t - .33f, 38, 1.36f, .019f);
            else
                FlyTo(sun, outside + 1.56f, 192, 4.64f, .023f);

            // The cut switches to a chasing camera. Do not fly the rider backwards to reset her.
            float approach = SmoothStep(0, 1, (t - .21f) / 2.29f);
            var hero = Vector2.Lerp(f.RiderCenter, heart, approach);
            float span = Lerp(190, 56, approach);
            if (t >= cut)
            {
                float remaining = Pow(Clamp01(1 - outside / 6.73f), 1.62f);
                hero = sun + new Vector2(63 * Sin(outside * 1.38f), -540) * remaining;
                span = 27 + 337 * remaining;
            }
            Draw(rider[f.Frame], hero, span, span * (168 * Flight.RiderScale / 190));
            Draw(beam, new Vector2(0,400), 1280, 800, new Color(1,.98f,.87f, Pow(Clamp01(Sin(PI * sky)), 4)));
        }

        /// <summary>Fly past the last towers. Near mist crosses their feet independently of the painted valley.</summary>
        void Sunrise(float t, float opacity)
        {
            dawn.SetFloat(DawnId, t / (Roost.Daybreak - 2.46f));
            Draw(art["RoostSky"], new Vector2(0, 400), 1280, 800, new Color(1,1,1,opacity), light: dawn);
            for (int d = -1; d <= 1; d += 2)
            {
                float distance = t + (d > 0 ? .45f : 0);
                float scale = .76f + .095f * distance * distance;
                if (distance < 4)
                {
                    var center = new Vector2(d * (275 + 254 * scale), 392 - 342 * scale);
                    Draw(art["RoostViaduct"], center, 525 * scale * d, 404 * scale, new Color(1,.79f,.93f,opacity));
                }
                for (int j = 0; j < 3; j++)
                {
                    float phase = Repeat(t * .35f + .36f * j + .15f * d, 1);
                    float depth = phase * phase;
                    float size = 445 + depth * 708;
                    var p = new Vector2(d * (135 + 597 * depth), 319 - depth * 502);
                    Draw(mist, p, size, .44f * size, new Color(1,.73f,.86f,opacity * .85f * Sin(phase * PI)), d * 12);
                }
            }
        }

        /// <summary>Two converging streams seen from behind. Each bat gets smaller and climbs continuously.
        /// Both the bank take and the nose follow its path through the same vanishing point as the rider.</summary>
        void FlyTo(Vector2 destination, float clock, int count, float duration, float stagger)
        {
            for (int i = 0; i < count; i++)
            {
                float age = clock - i * stagger;
                if (age < 0) break;
                float seed = Repeat(i * .618034f, 1);
                float spread = .5f + .5f * Sin(i * 37.17f + 6 * seed);
                float life = age / (duration * (.82f + .32f * seed));
                if (life >= 1) continue;
                float side = i % 2 == 0 ? -1 : 1;
                float lane = 187 + 521 * Repeat(47.67f * Sin(7.141f * i), 1);
                float bend = life * 4.1f + 6.28f * seed;
                float remain = 1 - life;
                float scale = remain * remain;
                var aim = destination + new Vector2(side * (135 * spread - 29), 71 * Sin(71.12f * i));
                var p = aim + new Vector2(side * (lane + 59 * Sin(bend)), -772) * scale;
                float dx = side * (121 * Cos(bend) * remain - lane - 59 * Sin(bend));
                float angle = -Atan2(dx, 772) * Rad2Deg;
                int bank = lane > 386 ? (side > 0 ? 1 : 2) : 0;
                int pose = 16 * bank + (int)(age * (23 + 11 * seed) + i * 7) % 16;
                float width = 10 + (99 + 89 * spread) * scale;
                var ink = Color.Lerp(new Color(.13f,.09f,.22f), new Color(.82f,.66f,.79f), scale);
                ink.a = Clamp01(remain * 6);
                Draw(flock[pose], p, width, width * .875f, ink, angle);
            }
        }
    }
}

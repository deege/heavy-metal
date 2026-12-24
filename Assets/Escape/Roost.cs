using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Flight through the mountain. Each 16-second span is registered to a rendered ledge.</summary>
    internal sealed class Roost
    {
        internal const float Daybreak = 9;
        internal float Released;
        internal readonly BombRun.Depot[] Sites;
        static readonly (Machine lead, Machine pair, Machine anchor, Machine left, Machine right)[] Route =
        {
            (Blindspot, RivetJack, Ripsaw, Boreworm, CrystalBed),
            (CrystalWasp, Blindspot, RivetJack, PipeOrgan, Splicer),
            (Ripsaw, CrystalWasp, FuseSisters, ChainDog, Boreworm),
            (SkyPick, RivetJack, CaveCantor, Splicer, PipeOrgan),
            (Blindspot, FuseSisters, Eclipse, CrystalBed, ChainDog),
            (RivetJack, SkyPick, NeedleRain, Boreworm, Floodgate),
            (CrystalWasp, Ripsaw, Undertow, PipeOrgan, CrystalBed),
            (SkyPick, Blindspot, Eclipse, Splicer, ChainDog),
            (NeedleRain, Ripsaw, Undertow, Floodgate, Splicer),
            (Blindspot, CrystalWasp, NeedleRain, CrystalBed, Floodgate),
            (SkyPick, Undertow, CaveCantor, Floodgate, Boreworm),
            (RivetJack, Ripsaw, FuseSisters, Splicer, PipeOrgan),
            (Ripsaw, SkyPick, Eclipse, ChainDog, CrystalBed),
            (CrystalWasp, FuseSisters, CaveCantor, PipeOrgan, ChainDog),
            (SkyPick, NeedleRain, Eclipse, Boreworm, PipeOrgan)
        };

        internal static string District(float scroll) => (scroll / 800) switch
        {
            < 2.5f => "THE BREACH", < 5.5f => "THE NURSERY", < 7.5f => "WEIGHT SHAFT",
            < 10.5f => "THE SINK", < 12.5f => "THE WINCHES", < 14.5f => "THE THROAT", _ => "THE ROOST GATE"
        };

        internal Roost()
        {
            var ledges = new List<BombRun.Depot>();
            for (int i = 0; i < Route.Length; i++)
            {
                if (i == 7) continue;
                int offset = i % 2 == 0 ? 156 : -156;
                ledges.Add(new RoostPost(Route[i].left, -300, 400 + i * 800 + offset));
                ledges.Add(new RoostPost(Route[i].right, 300, 400 + i * 800 - offset));
            }
            Sites = ledges.ToArray();
        }

        /// <summary>Mirror each formation, with a delayed answer from the far wall after the lift.</summary>
        internal void Advance(Flight f, int tick, int rate)
        {
            if (tick % rate != 0) return;
            int second = tick / rate;
            if (second is 112 or 240)
            {
                f.Guards.Clear();
                f.Bullets.Clear();
                f.Duel = second == 112 ? new CounterweightDuel() : new RoostGateDuel();
                return;
            }
            int room = second / 16, beat = second % 16;
            var wave = Route[room];
            int side = room % 2 == 0 ? 1 : -1;
            void Spawn(Machine type, int lane)
            {
                var g = Flight.Guard.Spawn(type, lane * side);
                g.Health = type is Eclipse or Undertow or CaveCantor ? 8 : type == CrystalWasp ? 3 : 5;
                g.Shield = type == Eclipse ? 1 : 0;
                g.Next = (type is SkyPick or CrystalWasp ? 1.06f : 1.34f) + .35f * Aviary.Phase(type, g.Home);
                f.Deploy(g);
            }
            if (beat is 1 or 5 or 8 || beat == 11 && room is not (6 or 14)) Spawn(RivetJack, 450);
            if (beat is 2 or 7 || beat == 10 && room is not (6 or 14)) Spawn(CrystalWasp, -324);
            if (beat is 6 or 12 && room is not (6 or 14)) Spawn(Ripsaw, -265);
            if (beat == 4 || beat == 9 && room is not (6 or 14)) Spawn(NeedleRain, 505);
            if (f.Mode == Difficulty.Hard && beat is 2 or 3 or 6 or 7 or 8) Spawn(RivetJack, 145);
            if (beat == 1) Spawn(wave.lead, -314);
            if (beat == 2) Spawn(wave.pair, 218);
            if (beat == 3) Spawn(wave.anchor, -96);
            if (beat == 4 && room is 2 or 5 or 8 or 10 or 13) Spawn(wave.lead, 342);
            if (beat == 5) Spawn(wave.pair, -246);
            if (beat == 6 && room is 4 or 6 or 9 or 11 or 14) Spawn(wave.lead, 91);
            if (beat == 7) Spawn(wave.anchor, 225);
            if (beat == 8) Spawn(wave.lead, -201);
            if (room is 6 or 14) return;
            if (beat == 9 && room is 3 or 5 or 8 or 11 or 13) Spawn(wave.pair, 346);
            if (beat == 10) Spawn(wave.pair, -163);
            if (beat == 11) Spawn(wave.anchor, 39);
            if (beat == 12 && room is 7 or 9 or 12) Spawn(wave.lead, -365);
            if (beat == 13) Spawn(wave.lead, 299);
            if (beat == 14 && room is 8 or 10 or 12 or 13) Spawn(wave.pair, 84);
        }

        internal static bool Tracks(Machine type) => type is SkyPick or CrystalWasp or RivetJack;

        internal static Vector2 Socket(Flight.Guard g) => g.Position + (g.Type switch
        {
            SkyPick => g.Dive * 44, CrystalWasp => g.Dive * 53, RivetJack => g.Dive * 45,
            CaveCantor => new Vector2(0,-41), Eclipse => new Vector2(-28,-48),
            NeedleRain or Ripsaw => Vector2.zero, Undertow => Vector2.down * 64, _ => Vector2.down * 35
        });

        /// <summary>Lock aim before the strike. The raven commits to its dive and cannot retarget.</summary>
        internal static bool Move(Flight f, Flight.Guard g)
        {
            float t = g.Age, phase = Aviary.Phase(g.Type, g.Home) * PI * 2;
            g.Hit -= Flight.Step;
            var before = g.Position;
            float x = g.Type switch
            {
                Blindspot => g.Home * Cos(1.04f * t),
                SkyPick => g.Home,
                Ripsaw => Sign(g.Home) * (497 - t * 183),
                CrystalWasp => g.Home + 105 * Sin(t * 2.37f + phase),
                RivetJack => g.Home * Cos(.73f * t),
                _ => g.Home + 68 * Sin(t * 1.52f + phase)
            };
            float y = g.Type switch
            {
                SkyPick => Max(619, 893 - t * 298),
                CrystalWasp or Blindspot => 865 - t * 174,
                Ripsaw => 848 - t * 125 + 57 * Sin(t * 3),
                Undertow or Eclipse or CaveCantor => 890 - 244 * Min(t, 1) - 67 * Max(0,t-1) - 175 * Max(0,t-4),
                _ => 877 - t * 141
            };
            g.Position = new Vector2(x, y);
            if (g.Next - t > .58f && (g.Type != SkyPick || g.Beat == 0))
                g.Dive = (f.Saddle - g.Position).normalized;
            if (g.Type == SkyPick && g.Beat > 0) g.Position += g.Dive * (Max(0, t - g.FiredAt - .12f) * 382);
            g.Velocity = (g.Position - before) / Flight.Step;
            if (t >= g.Next && y > 385 && Socket(g).y > f.Saddle.y + 105) Fire(f, g);
            if (f.Touches(g.Position, 26)) f.Damage();
            return t < 8 && g.Position.y > -95 && Abs(g.Position.x) < 729;
        }

        /// <summary>Catch just one blade on the buckler. The stored shot joins the next sword volley.</summary>
        internal static bool Parry(Flight f, Flight.Guard g, Vector2 p)
        {
            if (g.Shield != 1 || g.Beat > 0 || (p - g.Position).sqrMagnitude > 45 * 45) return false;
            g.Shield = 2;
            f.Sparks.Add((p, f.Time, 61, Ammo.Halo));
            return true;
        }

        static void Fire(Flight f, Flight.Guard g)
        {
            Vector2 p = Socket(g);
            float a = Atan2(g.Dive.x, -g.Dive.y);
            g.FiredAt = g.Age;
            g.Next = g.Age + (f.Ground.Scroll >= 5600 ? 1.98f : 2.2f);
            g.Beat++;
            if (g.Type == Blindspot)
            {
                for (int i = -2; i <= 2; i++)
                    f.Launch(new Flight.Bullet(p, Vector2.down * (167 + 18 * Abs(i)), Ammo.Veil) { Weave = 83, Drift = i * 68 });
            }
            else if (g.Type == RivetJack)
            {
                for (int i = 0; i < 4; i++) f.Launch(new Flight.Bullet(p, g.Dive * (366 - 60 * i), Ammo.Rivet));
            }
            else if (g.Type == CrystalWasp)
            {
                f.Fan(p, a, 0, 0, 379, Ammo.Lance);
                for (int d = -1; d <= 1; d += 2)
                    f.Launch(new Flight.Bullet(p, new Vector2(225 * d, -177), Ammo.Splinter) { Ricochet = true });
            }
            else if (g.Type == CaveCantor)
                f.Fan(p, g.Beat * .17f, 6, 2 * PI / 13, 171, Ammo.Tone, accent: Ammo.Eye);
            else if (g.Type == Ripsaw)
            {
                for (int i = -3; i <= 3; i++)
                    f.Launch(new Flight.Bullet(p, new Vector2(102 * i, -165), Ammo.Saw, turn: Sign(g.Home) * .62f) { TurnDuration = .91f });
            }
            else if (g.Type == Undertow)
            {
                // Two streams converge, cross and fan back out below the lure.
                for (int d = -1; d <= 1; d += 2)
                    for (int i = 0; i < 4; i++)
                        f.Launch(new Flight.Bullet(p, new Vector2(d * (133 + 34 * i), -154), Ammo.Pincer, turn: -d * 1.24f) { TurnDuration = 1.28f });
            }
            else if (g.Type == FuseSisters)
            {
                for (int d = -1; d <= 1; d += 2)
                    f.Launch(new Flight.Bullet(g.Position + Vector2.right * (51 * d), new Vector2(82 * d, -103), Ammo.Mine)
                        { Fuse = .76f + d * .18f });
            }
            else if (g.Type == NeedleRain)
            {
                for (int i = -3; i <= 3; i++)
                    f.Launch(new Flight.Bullet(p + Vector2.right * (16 * i), new Vector2(i * 37, -99), Ammo.Barb) { Gravity = 111 + 50 * Abs(i) });
            }
            else if (g.Type == Eclipse)
            {
                if (g.Shield == 2) f.Fan(g.Position + new Vector2(28, -9), a, 0, 0, 288, Ammo.SunCross);
                g.Shield = 0;
                for (int d = -1; d <= 1; d += 2) f.Fan(p, a + d * .48f, 1, .188f, 216, Ammo.Fang);
            }
            else
            {
                for (int d = -1; d <= 1; d += 2) f.Fan(p, a + d * .66f, 2, .168f, 211, Ammo.Quill);
                g.Next = 20;
            }
        }

        internal static void Burst(Flight f, Flight.Bullet b)
        {
            f.Sparks.Add((b.Position, f.Time, 77, b.Style));
            f.Fan(b.Position, Sign(b.Velocity.x) * .25f, 3, 2 * PI / 7, 196, Ammo.Splinter, accent: Ammo.Rivet);
        }
    }

    internal sealed class RoostPost : BombRun.Post
    {
        internal float FiredAt = -10;
        internal Vector2 Heading = Vector2.down;
        internal bool Aimed => Type is Boreworm or Floodgate or ChainDog;
        internal RoostPost(Machine type, int x, int y) : base(type, x, y) => Countdown = 1 + Aviary.Phase(type, y);
        protected override void Track(Flight f) => Heading = (f.Saddle - Position).normalized;
        internal override Vector2 Muzzle => Position + (Aimed ? Heading * (Type == ChainDog ? 22 : 50) : Vector2.down * 9);

        protected override void Fire(Flight f)
        {
            FiredAt = f.Time;
            var p = Muzzle;
            float a = Atan2(Heading.x, -Heading.y);
            if (Type == Boreworm) f.Fan(p, a, 1, .45f, 224, Ammo.Saw, accent: Ammo.Shell);
            else if (Type == Floodgate)
            {
                for (int i = -3; i <= 3; i++) f.Fan(p, a + .09f * i, 0, 0, 242 + i * 24, Ammo.Pulse);
            }
            else if (Type == Splicer)
            {
                for (int d = -1; d <= 1; d += 2)
                    f.Launch(new Flight.Bullet(p + Vector2.right * (16 * d), Vector2.down * 207, Ammo.Thunder)
                        { Weave = 179 * d, Drift = -Sign(p.x) * 86 });
            }
            else if (Type == CrystalBed) f.Fan(p, .18f, 5, 2 * PI / 11, 198, Ammo.Splinter, accent: Ammo.Halo);
            else if (Type == ChainDog)
            {
                for (int i = 0; i < 4; i++)
                    f.Launch(new Flight.Bullet(p, Heading * (273 - i * 47), Ammo.Fang) { Recall = .84f + .04f * i });
            }
            else
                for (int i = -3; i <= 3; i++)
                    f.Fan(p + new Vector2(i * 15, 38 - Abs(i) * 9), i * .26f, 0, 0, i % 2 == 0 ? 266 : 165, Ammo.Censer);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Follow the cage census through the choir to the machines that carry its signal.</summary>
    internal sealed class Syrinx
    {
        internal readonly BombRun.Depot[] Sites;
        static readonly (Machine lead, Machine reply, Machine echo, Machine west, Machine east)[] Music =
        {
            (GlassSwift, HighCantor, PrismWasp, Deacon, GateRam),
            (PrismWasp, GlassSwift, VeilRay, HymnMortar, Deacon),
            (VeilRay, HighCantor, ChimeKnight, GateRam, ForkTower),
            (HaloHound, PrismWasp, InkSquid, MirrorCrab, Deacon),
            (InkSquid, ChimeKnight, GlassSwift, RelayShrine, HymnMortar),
            (PipeViper, Seer, HighCantor, ForkTower, MirrorCrab),
            (ChoirAngel, HaloHound, VeilRay, Deacon, RelayShrine),
            (GlassSwift, ChimeKnight, Seer, GateRam, ForkTower),
            (HighCantor, Seer, HaloHound, MirrorCrab, GateRam),
            (InkSquid, PipeViper, ChoirAngel, HymnMortar, RelayShrine),
            (ChimeKnight, VeilRay, GlassSwift, ForkTower, Deacon),
            (Seer, HaloHound, InkSquid, GateRam, MirrorCrab),
            (ChoirAngel, HighCantor, PrismWasp, RelayShrine, ForkTower),
            (PipeViper, PrismWasp, ChimeKnight, MirrorCrab, HymnMortar),
            (Seer, ChoirAngel, HighCantor, Deacon, RelayShrine)
        };

        internal static string District(float scroll) => (scroll / 800) switch
        {
            < 2.5f => "THE ASCENT", < 4.5f => "WEIGH HOUSE", < 6.5f => "THE CHOIR",
            < 8.5f => "COURT OF ECHOES", < 11.5f => "THE RELAY", _ => "INNER SANCTUM"
        };

        internal Syrinx()
        {
            var posts = new List<BombRun.Depot>();
            for (int i = 0; i < Music.Length; i++)
            {
                if (i == 7) continue;
                // Match the two onyx plinths in Precincts.py, including their projected height.
                int y = 800 * i + 405, shift = i % 2 == 0 ? 156 : -156;
                posts.Add(new TemplePost(Music[i].west, -272, y - shift));
                posts.Add(new TemplePost(Music[i].east, 272, y + shift));
            }
            Sites = posts.ToArray();
        }

        /// <summary>Each measure lasts sixteen seconds of travel. Rest before each arena.</summary>
        internal void Advance(Flight f, int tick, int rate)
        {
            if (tick % rate != 0) return;
            int second = tick / rate;
            if (second is 112 or 240)
            {
                f.Guards.Clear();
                f.Bullets.Clear();
                f.Duel = second == 112 ? new Sentinel() : new ThreeCores();
                return;
            }
            int bar = second / 16, beat = second % 16;
            var wave = Music[bar];
            int lane = 153 + 49 * bar % 212;
            void Add(Machine type, int x)
            {
                var g = Flight.Guard.Spawn(type, bar % 2 == 0 ? x : -x);
                g.Next = (type switch
                {
                    PrismWasp => .92f, GlassSwift => 1.05f, ChimeKnight => 1.74f,
                    Seer or ChoirAngel => 1.51f, _ => 1.25f
                }) + .28f * Aviary.Phase(type, g.Home);
                if (type is Seer or ChoirAngel or HighCantor or InkSquid) g.Health = 7;
                f.Guards.Add(g);
            }
            if (beat == 1) Add(wave.lead, lane);
            if (beat == 2 && bar >= 2) Add(wave.echo, -318);
            if (beat == 3) Add(wave.reply, -lane);
            if (beat == 4 && bar >= 1) Add(wave.lead, -49);
            if (beat == 5) Add(wave.echo, 297);
            if (beat == 6 && bar >= 7) Add(bar % 2 == 0 ? GlassSwift : PipeViper, -229);
            if (beat == 7) Add(wave.reply, 121);
            if (beat == 8 && bar >= 4) Add(wave.lead, -lane);
            if (bar is 6 or 14) return;
            if (beat == 9) Add(wave.echo, -170);
            if (beat == 10 && bar >= 7 && bar % 2 == 0) Add(HaloHound, 363);
            if (beat == 11) Add(wave.lead, 251);
            if (beat == 12 && bar > 0 && bar % 3 != 0) Add(wave.echo, 63);
            if (beat == 13 && bar >= 8) Add(wave.reply, -264);
            if (beat == 14) Add(wave.reply, lane);
        }

        internal static Vector2 Socket(Flight.Guard g) => g.Position + (g.Type switch
        {
            HighCantor => new Vector2(52, 31), Seer => new Vector2(42, 36),
            ChimeKnight => g.Dive * 66, PrismWasp => new Vector2(0, -34),
            GlassSwift => new Vector2(0, 1), PipeViper => new Vector2(0, -26),
            HaloHound => new Vector2(0, 10), _ => new Vector2(0, -15)
        });

        internal static bool Move(Flight f, Flight.Guard g)
        {
            g.Hit -= Flight.Step;
            var previous = g.Position;
            float t = g.Age, phase = Aviary.Phase(g.Type, g.Home) * PI * 2;
            if (g.Type == ChimeKnight)
            {
                g.Position = new Vector2(g.Home, Max(630, 872 - t * 317));
                if (g.Beat == 0 && g.Next - t > .79f) g.Dive = (f.Saddle - g.Position).normalized;
                // Commit on schedule even if the rider is too close for a safe volley.
                float launch = g.Beat == 0 ? g.Next : g.FiredAt;
                g.Position += g.Dive * (Max(0, t - launch - .18f) * 309);
            }
            else
            {
                float x = g.Type switch
                {
                    GlassSwift => g.Home * Cos(1.26f * t), HaloHound => Sign(g.Home) * (460 - 169 * t),
                    PipeViper => g.Home + 134 * Sin(t * 1.8f), InkSquid => g.Home - 74 * Sin(t * 2.1f + phase),
                    PrismWasp => g.Home + 124 * Sin(2.8f * t + phase), VeilRay => g.Home * Cos(.72f * t),
                    _ => g.Home + 91 * Cos(t + phase)
                };
                float y = g.Type switch
                {
                    HighCantor or ChoirAngel or Seer => 870 - Min(t, 1) * 226 - Max(0, t - 1) * 78 - Max(0, t - 4) * 147,
                    PrismWasp or GlassSwift => 874 - 178 * t,
                    HaloHound => 864 - 120 * t + 39 * Sin(4 * t),
                    _ => 870 - 134 * t
                };
                g.Position = new Vector2(x, y);
                if (g.Next - t > .48f) g.Dive = (f.Saddle - Socket(g)).normalized;
            }
            g.Velocity = (g.Position - previous) / Flight.Step;
            if (t >= g.Next && g.Position.y > 345 && Socket(g).y > f.Saddle.y + 106) Fire(f, g);
            if (f.Touches(g.Position, 26)) f.Damage();
            return g.Position.y > -105 && Abs(g.Position.x) < 745 && t < 9;
        }

        /// <summary>Give every curved, banked or timed round the same visible launch as a normal volley.</summary>
        internal static void Launch(Flight f, Flight.Bullet shot)
        {
            if (f.Muzzles.Count == 0 || f.Muzzles[^1].born != f.Time || f.Muzzles[^1].position != shot.Origin)
                f.Muzzles.Add((shot.Origin, f.Time, shot.Style));
            f.Bullets.Add(shot);
        }

        static void Fire(Flight f, Flight.Guard g)
        {
            Vector2 p = Socket(g);
            float bearing = Atan2(g.Dive.x, -g.Dive.y);
            bool late = f.Ground.Scroll >= 5600;
            g.FiredAt = g.Age;
            g.Beat++;
            g.Next = g.Age + (late ? 1.89f : 2.16f);
            if (g.Type == GlassSwift)
            {
                // Two unequal pairs leave the center line clear.
                for (int i = -2; i <= 2; i++)
                    if (i != 0) f.Fan(p, bearing + i * .182f, 0, 0, 270 - 33 * Abs(i), Ammo.Splinter);
            }
            else if (g.Type == HighCantor)
                f.Fan(p, 0, late ? 4 : 3, .36f, 187, Ammo.Tone);
            else if (g.Type == PrismWasp)
            {
                f.Fan(p, bearing, 0, 0, 311, Ammo.Barb);
                if (g.Beat % 3 != 0) g.Next = g.Age + .36f;
            }
            else if (g.Type == VeilRay)
            {
                for (int i = -1; i <= 1; i++)
                    Launch(f, new Flight.Bullet(p, Vector2.down * 172, Ammo.Veil) { Drift = 85 * i, Weave = 123 * Cos(i * PI) });
            }
            else if (g.Type == ChimeKnight)
            {
                f.Fan(p, bearing, 1, .25f, 341, Ammo.Diapason);
                g.Next = 20;
            }
            else if (g.Type == InkSquid)
                Launch(f, new Flight.Bullet(p, Vector2.down * 113, Ammo.InkNova) { Fuse = Min(.94f, (p.y - 269) / 113) });
            else if (g.Type == HaloHound)
            {
                for (int i = -1; i <= 1; i++)
                    Launch(f, new Flight.Bullet(p, new Vector2(315 * Sign(g.Home), -179 - 46 * i), Ammo.Halo) { Ricochet = true });
            }
            else if (g.Type == Seer)
            {
                // The oracle suspends a pair of eyes before locking onto the rider again.
                for (int side = -1; side <= 1; side += 2)
                    Launch(f, new Flight.Bullet(p, new Vector2(123 * side, -85), Ammo.Eye) { Fuse = .88f });
            }
            else if (g.Type == PipeViper)
            {
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 2; i++)
                        Launch(f, new Flight.Bullet(p, new Vector2(side * (74 + 59 * i), -181), Ammo.Fang, turn: -side * .91f) { TurnDuration = 1.24f });
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                    f.Fan(p + new Vector2(55 * side, -39), -.48f * side, 1, .273f, 229, Ammo.SunCross, accent: Ammo.Splinter);
            }
        }

        /// <summary>Only ink splits radially. Eyes reacquire the saddle, mortar shells shower downward.</summary>
        internal static void Burst(Flight f, Flight.Bullet shot)
        {
            Vector2 p = shot.Position;
            f.Sparks.Add((p, f.Time, 47, shot.Style));
            if (shot.Style == Ammo.InkNova) f.Fan(p, 0, 4, 2 * PI / 9, 174, Ammo.Veil);
            else if (shot.Style == Ammo.Eye)
            {
                Vector2 target = f.Saddle - p;
                f.Fan(p, Atan2(target.x, -target.y), 1, .24f, 210, Ammo.Splinter);
            }
            else f.Fan(p, 0, 2, .43f, 184, Ammo.SunCross);
        }
    }

    /// <summary>Bombable temple emplacements. The deacon locks his crossbow on the marked lane.</summary>
    internal sealed class TemplePost : BombRun.Post
    {
        internal Vector2 Heading = Vector2.down;
        internal float FiredAt = -10;
        internal TemplePost(Machine type, int x, int y) : base(type, x, y) => Countdown = 1.04f + Aviary.Phase(type, y);
        internal override Vector2 Muzzle => Position + (Type switch
        {
            Deacon => Heading * 51, HymnMortar or RelayShrine => Vector2.up * 24,
            ForkTower => Vector2.up * 30, GateRam => Vector2.down * 42, _ => Vector2.zero
        });

        protected override void Track(Flight f) => Heading = (f.Saddle - Position).normalized;

        protected override void Fire(Flight f)
        {
            FiredAt = f.Time;
            var p = Muzzle;
            if (Type == GateRam)
            {
                for (int i = 0; i < 3; i++) f.Fan(p, 0, 0, 0, 135 + i * 55, Ammo.Censer);
            }
            else if (Type == Deacon) f.Fan(p, Atan2(Heading.x, -Heading.y), 0, 0, 296, Ammo.Diapason);
            else if (Type == ForkTower)
            {
                for (int i = -2; i <= 2; i++)
                    Syrinx.Launch(f, new Flight.Bullet(p, Vector2.down * 186, Ammo.Thunder) { Drift = i * 86, Weave = 147 });
            }
            else if (Type == HymnMortar)
                Syrinx.Launch(f, new Flight.Bullet(p, new Vector2(-Sign(p.x) * 133, 53), Ammo.Censer) { Gravity = 290, Fuse = .94f });
            else if (Type == MirrorCrab)
            {
                // One ray travels straight across the court. Its mirror returns off the near wall.
                float side = Sign(p.x);
                Syrinx.Launch(f, new Flight.Bullet(p, new Vector2(354 * side, -142), Ammo.Halo) { Ricochet = true });
                f.Fan(p, -side * .82f, 0, 0, 254, Ammo.Splinter);
            }
            else f.Fan(p, 0, 3, .41f, 182, Ammo.Tone, accent: Ammo.Thunder);
        }
    }
}

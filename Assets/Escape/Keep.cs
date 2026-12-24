using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Escort flights converge over the Keep. Ground weapons occupy the stone sockets on either side.</summary>
    internal sealed class Keep
    {
        internal readonly BombRun.Depot[] Sites;
        internal float Released;
        internal Vector2 EscapeFrom;
        static readonly (Machine scout, Machine escort, Machine heavy, Machine west, Machine east)[] Patrols =
        {
            (Shrike, RedKite, PikeGuard, RearGuard, Harpoon),
            (Needle, Shrike, Gaoler, IronHound, Redoubt),
            (RedKite, Huntsman, PikeGuard, Harpoon, Locksmith),
            (Switchback, Gaoler, Widow, CoilMine, RearGuard),
            (Huntsman, RedKite, WardHerald, Locksmith, IronHound),
            (Needle, Switchback, Headsman, Redoubt, Harpoon),
            (Shrike, WardHerald, PikeGuard, RearGuard, CoilMine),
            (Switchback, Huntsman, Widow, Harpoon, Locksmith),
            (Huntsman, Gaoler, Headsman, Redoubt, IronHound),
            (RedKite, Needle, WardHerald, CoilMine, Harpoon),
            (Shrike, Switchback, Widow, Locksmith, RearGuard),
            (Needle, Gaoler, PikeGuard, IronHound, CoilMine),
            (Huntsman, Shrike, WardHerald, RearGuard, Redoubt),
            (Switchback, RedKite, Headsman, Harpoon, IronHound),
            (Needle, WardHerald, Widow, CoilMine, Locksmith)
        };

        internal static string District(float scroll) => (scroll / 800) switch
        {
            < 2.5f => "THE ASCENT", < 4.5f => "ROLL CALL", < 6.5f => "THE CROSSING",
            < 8.5f => "THE LAST WARD", < 13.5f => "KILL BOX", _ => "THE BLACK DOOR"
        };

        internal Keep()
        {
            var sites = new List<BombRun.Depot>();
            for (int i = 0; i < Patrols.Length; i++)
            {
                if (i == 7) continue;
                int y = 405 + i * 800, shift = i % 2 == 0 ? 156 : -156;
                sites.Add(new KeepPost(Patrols[i].west, -272, y - shift));
                sites.Add(new KeepPost(Patrols[i].east, 272, y + shift));
            }
            Sites = sites.ToArray();
        }

        /// <summary>Stagger pairs, then alternate the side that closes in. Leave each arena clear on entry.</summary>
        internal void Advance(Flight f, int tick, int rate)
        {
            if (tick % rate != 0) return;
            int second = tick / rate;
            if (second is 112 or 240)
            {
                f.Guards.Clear();
                f.Bullets.Clear();
                f.Duel = second == 112 ? new LastWardDuel() : new WardenDuel();
                return;
            }
            int room = second / 16, beat = second % 16;
            var patrol = Patrols[room];
            int lane = 166 + room * 37 % 190;
            void Spawn(Machine type, int x)
            {
                var g = Flight.Guard.Spawn(type, room % 2 == 0 ? x : -x);
                g.Health = type is Widow or PikeGuard or WardHerald or Headsman ? 7 : 4;
                g.Next = (type is Needle or Shrike ? .95f : type is Huntsman or Widow ? 1.57f : 1.21f)
                    + .32f * Aviary.Phase(type, g.Home);
                f.Deploy(g);
            }
            if (beat == 4) Spawn(Needle, 390);
            if (beat == 6) Spawn(Needle, 380);
            if (beat == 7 && room % 2 == 1) Spawn(PikeGuard, 330);
            if (f.Mode == Difficulty.Hard && beat is 2 or 5 or 8) Spawn(RedKite, -375);
            if (beat == 1) Spawn(patrol.scout, lane);
            if (beat == 2 && room > 0) Spawn(patrol.escort, -lane);
            if (beat == 3) Spawn(patrol.heavy, 40);
            if (beat == 4 && room >= 3) Spawn(patrol.scout, -324);
            if (beat == 5) Spawn(patrol.escort, 275);
            if (beat == 6 && room > 6) Spawn(Shrike, -181);
            if (beat == 7) Spawn(patrol.scout, -lane);
            if (beat == 8 && room >= 2) Spawn(patrol.heavy, 182);
            if (room is 6 or 14) return;
            if (beat == 9) Spawn(patrol.escort, -96);
            if (beat == 10 && room >= 7) Spawn(patrol.scout, 346);
            if (beat == 11) Spawn(patrol.heavy, -240);
            if (beat == 12 && room % 2 == 1) Spawn(patrol.escort, 77);
            if (beat == 13 && room >= 8) Spawn(patrol.scout, -319);
            if (beat == 14) Spawn(patrol.escort, lane);
        }

        internal static Vector2 Socket(Flight.Guard g) => g.Position + (g.Type switch
        {
            Gaoler => new Vector2(52, -34), Headsman => new Vector2(-48, -26),
            Huntsman => g.Dive * 47, WardHerald => Vector2.down * 42,
            Switchback => Vector2.up * 45, Widow => Vector2.down * 68,
            PikeGuard => Vector2.down * 56, _ => Vector2.down * 49
        });

        internal static bool Move(Flight f, Flight.Guard g)
        {
            g.Hit -= Flight.Step;
            float t = g.Age, phase = Aviary.Phase(g.Type, g.Home) * PI * 2;
            var previous = g.Position;
            float x = g.Type switch
            {
                Shrike => g.Home * Cos(t * 1.28f),
                RedKite => Sign(g.Home) * (446 - 145 * t),
                Huntsman => g.Home,
                Switchback => g.Home + 155 * Sin(t * 2.3f),
                Needle => g.Home + 94 * Cos(3 * t + phase),
                Headsman => -g.Home * Cos(t * .78f),
                _ => g.Home + 81 * Sin(phase + t * 1.36f)
            };
            float y = g.Type switch
            {
                Huntsman => Max(637, 868 - 287 * t),
                Shrike or Needle => 864 - 172 * t,
                PikeGuard or Widow or WardHerald => 874 - 227 * Min(t, 1) - 73 * Max(0, t - 1) - 166 * Max(0, t - 4),
                RedKite => 858 - 126 * t + 40 * Sin(t * 3),
                _ => 876 - 137 * t
            };
            g.Position = new Vector2(x, y);
            if (g.Next - t > .57f && (g.Type != Huntsman || g.Beat == 0))
                g.Dive = (f.Saddle - g.Position).normalized;
            if (g.Type == Huntsman)
                g.Position += g.Dive * (Max(0, t - (g.Beat == 0 ? g.Next : g.FiredAt) - .16f) * 343);
            g.Velocity = (g.Position - previous) / Flight.Step;
            if (t >= g.Next && y > 365 && Socket(g).y > f.Saddle.y + 106) Fire(f, g);
            if (f.Touches(g.Position, 26)) f.Damage();
            return g.Position.y > -106 && Abs(g.Position.x) < 732 && t < 9;
        }

        static void Fire(Flight f, Flight.Guard g)
        {
            var p = Socket(g);
            float a = Atan2(g.Dive.x, -g.Dive.y);
            g.FiredAt = g.Age;
            g.Next = g.Age + (f.Ground.Scroll >= 5600 ? 1.82f : 2.07f);
            g.Beat++;
            if (g.Type == Shrike)
            {
                for (int i = -2; i <= 2; i++)
                    if (i != 0) f.Fan(p, a + i * .205f, 0, 0, 299 - 39 * Abs(i), Ammo.Quill);
            }
            else if (g.Type == RedKite)
            {
                f.Fan(p, a, 0, 0, 338, Ammo.Harpoon);
                f.Fan(p, a, 1, .31f, 190, Ammo.Sting);
            }
            else if (g.Type == Gaoler)
                f.Launch(new Flight.Bullet(p, g.Dive * 140, Ammo.Mine) { Fuse = .83f });
            else if (g.Type == Needle)
            {
                f.Fan(p, a, 0, 0, 309, Ammo.Barb);
                if (g.Beat % 3 != 0) g.Next = g.Age + .32f;
            }
            else if (g.Type == Huntsman)
            {
                for (int d = -1; d <= 1; d += 2) f.Fan(p, a + d * .43f, 1, .19f, 233, Ammo.Fang);
                g.Next = 20;
            }
            else if (g.Type == Widow)
            {
                for (int i = -3; i <= 3; i++)
                    f.Launch(new Flight.Bullet(p, Vector2.down * (204 - 14 * Abs(i)), Ammo.Pincer) { Drift = i * 56, Weave = 72 });
            }
            else if (g.Type == Switchback)
            {
                for (int d = -1; d <= 1; d += 2)
                    f.Launch(new Flight.Bullet(p, new Vector2(361 * d, -182), Ammo.Spinner) { Ricochet = true });
            }
            else if (g.Type == PikeGuard)
            {
                for (int i = -2; i <= 2; i++)
                    f.Fan(p + Vector2.right * (17 * i), i * .16f, 0, 0, 252 - 14 * Abs(i), Ammo.Lance);
            }
            else if (g.Type == WardHerald)
                f.Fan(p, g.Beat * .16f, 7, 2 * PI / 15, 169, Ammo.Tone, accent: Ammo.Key);
            else
            {
                for (int i = -2; i <= 2; i++)
                    f.Launch(new Flight.Bullet(p, new Vector2(i * 96, -185), Ammo.Sickle, turn: -.34f * Sign(g.Home)) { TurnDuration = 1.27f });
            }
        }

        internal static void Burst(Flight f, Flight.Bullet shot)
        {
            f.Sparks.Add((shot.Position, f.Time, 64, shot.Style));
            f.Fan(shot.Position, 0, 4, 2 * PI / 9, 166, Ammo.Rivet, accent: Ammo.Sting);
        }
    }

    internal sealed class KeepPost : BombRun.Post
    {
        internal float FiredAt = -10;
        internal Vector2 Heading = Vector2.down;
        internal bool Aimed => Type is Harpoon or IronHound or Redoubt;
        internal KeepPost(Machine type, int x, int y) : base(type, x, y) => Countdown = .94f + Aviary.Phase(type, y);
        internal override Vector2 Muzzle => Position + (Aimed ? Heading * 51 : Vector2.down * (Type == CoilMine ? 0 : 39));
        protected override void Track(Flight f) => Heading = (f.Saddle - Position).normalized;

        protected override void Fire(Flight f)
        {
            FiredAt = f.Time;
            float a = Atan2(Heading.x, -Heading.y);
            var p = Muzzle;
            if (Type == RearGuard)
            {
                for (int i = -1; i <= 1; i++) f.Fan(p + Vector2.right * (16 * i), i * .32f, 0, 0, 226, Ammo.Shell);
            }
            else if (Type == Harpoon) f.Fan(p, a, 0, 0, 329, Ammo.Harpoon);
            else if (Type == Locksmith)
            {
                for (int i = 0; i < 4; i++)
                    f.Launch(new Flight.Bullet(p, new Vector2(-Sign(p.x) * (107 + 51 * i), -172), Ammo.Key) { Ricochet = true });
            }
            else if (Type == IronHound)
            {
                for (int d = -1; d <= 1; d += 2) f.Fan(p, a + d * .26f, 1, .115f, 248, Ammo.Fang);
            }
            else if (Type == CoilMine)
                f.Launch(new Flight.Bullet(p, new Vector2(-Sign(p.x) * 125, -69), Ammo.Mine) { Fuse = .91f });
            else f.Fan(p, a, 2, .28f, 198, Ammo.Rivet, accent: Ammo.Key);
        }
    }
}

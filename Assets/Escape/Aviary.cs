using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Each crossing covers sixteen seconds of travel. Both duels stop the rails.</summary>
    internal sealed class Aviary
    {
        internal readonly BombRun.Depot[] Sites;
        internal float Released;
        internal readonly Vector2[] Cages = new Vector2[6];
        static readonly (Machine lead, Machine wing, Machine tail, Machine left, Machine right)[] Crossings =
        {
            (Kestrel, Emerald, Kestrel, RailPair, PowderTrain),
            (BoltSkiff, Emerald, MaskOwl, VineBow, RailPair),
            (Magpie, Kestrel, Stinger, RedEngine, PowderTrain),
            (Lunary, Stinger, Emerald, Marksman, VineBow),
            (Falconer, Magpie, Briar, RailPair, RedEngine),
            (Balloon, Falconer, Kestrel, PowderTrain, Marksman),
            (Magpie, Emerald, Lunary, VineBow, RailPair),
            (MaskOwl, Stinger, Falconer, RedEngine, VineBow),
            (Briar, Kestrel, Balloon, PowderTrain, RailPair),
            (RavenLord, Magpie, Emerald, Marksman, RedEngine),
            (MaskOwl, Balloon, BoltSkiff, VineBow, PowderTrain),
            (Lunary, RavenLord, Stinger, RedEngine, Marksman),
            (Falconer, Briar, Magpie, RailPair, VineBow),
            (RavenLord, MaskOwl, Kestrel, PowderTrain, RedEngine),
            (Briar, BoltSkiff, Lunary, Marksman, RailPair)
        };

        internal static string District(float distance) => (distance / 800) switch
        {
            < 2 => "ROOT CROSSING", < 4 => "ROOKERY", < 6.5f => "TIMBER LINE",
            < 8 => "SWITCHYARD", < 11 => "MOTH GARDENS", < 14 => "CAGE LIFTS", _ => "THE LOCK"
        };

        internal Aviary()
        {
            var posts = new List<BombRun.Depot>();
            for (int i = 0; i < Crossings.Length; i++)
            {
                // Leave both lines clear at the Marshal's transfer table.
                if (i == 7) continue;
                float y = i * 800 + 400;
                int offset = i % 2 == 0 ? 154 : -154;
                Place(Crossings[i].left, -224, y - offset);
                Place(Crossings[i].right, 224, y + offset);
            }
            Sites = posts.ToArray();

            void Place(Machine type, int x, float y)
            {
                posts.Add(new RailPost(type, x, y));
                if (type == PowderTrain) posts.Add(new RailPost(RailPair, x, y + 138));
            }
        }

        internal void Advance(Flight f, int tick, int rate)
        {
            if (tick % rate != 0) return;
            int second = tick / rate;
            if (second is 112 or 240)
            {
                f.Guards.Clear();
                f.Bullets.Clear();
                f.Duel = second == 112 ? new MarshalDuel() : new Jailbreak();
                return;
            }
            int index = second / 16, beat = second % 16;
            var wave = Crossings[index];
            int sign = index % 2 == 0 ? 1 : -1;
            int lane = 170 + index * 37 % 180;
            void Add(Machine type, int x)
            {
                var g = Flight.Guard.Spawn(type, x * sign);
                g.Next = type switch
                {
                    Kestrel => Flight.Guard.DiveTime, BoltSkiff or Falconer => 1.6f,
                    Stinger => .83f, Balloon => 1.46f, MaskOwl => 1.08f,
                    Lunary => 1.35f, RavenLord => 1.12f, _ => 1.23f
                };
                // Divers must keep their attack and launch on the same tick.
                if (type is not (Kestrel or Falconer or BoltSkiff)) g.Next += (Phase(type, g.Home) - .5f) * .34f;
                if (type is RavenLord or Briar or Balloon or Lunary) g.Health = 7;
                f.Deploy(g);
            }
            if (beat is 3 or 6) Add(Balloon, 343);
            if (f.Mode == Difficulty.Hard && beat is 2 or 4 or 8) Add(Emerald, 382);
            if (beat == 1) Add(wave.lead, lane);
            if (beat == 2 && index % 3 == 1) Add(wave.tail, -370);
            if (beat == 2 && index >= 2 && index % 3 != 1) Add(index % 2 == 0 ? Balloon : Briar, -220);
            if (beat == (index == 0 ? 5 : 3)) Add(wave.wing, -lane);
            if (beat == 4 && index >= 2) Add(wave.wing, 30);
            if (beat == 5 && index >= 4) Add(index >= 11 ? wave.tail : wave.lead, 342);
            if (beat == 6 && index > 0) Add(wave.tail, -90);
            if (beat == 7 && index >= 1) Add(index % 2 == 0 ? Lunary : MaskOwl, 165);
            if (beat == 8) Add(wave.lead, -305);
            if (index is 6 or 14) return;
            if (beat == 9 && index >= 3) Add(wave.wing, 230);
            if (beat == 10 && index >= 7) Add(index % 2 == 0 ? Emerald : Stinger, -165);
            if (beat == 11) Add(wave.tail, 112);
            if (beat == 11 && index is 2 or 5) Add(Lunary, -197);
            if (beat == 12 && index >= 1) Add(index < 4 ? Emerald : wave.tail, -186);
            if (beat == 13 && index >= 7) Add(index % 2 == 0 ? MaskOwl : Balloon, 85);
            if (beat == 14) Add(wave.wing, -lane);
        }

        /// <summary>Stable per-lane timing keeps retries reproducible without a global random stream.</summary>
        internal static float Phase(Machine type, float lane) => Repeat(lane * .00873f + (int)type * .618034f, 1);

        /// <summary>Vary only the free-running take. Ease into its neutral pose at either end
        /// of the attack so the release still lands exactly on frame 24.</summary>
        internal static int Pose(float age, float phase, float rate, float until, float since)
        {
            int attack = ChainForge.AttackFrame(0, until, since);
            if (attack >= 16) return attack;
            float speed = rate * (.94f + phase * .12f);
            float clock = 16 * phase + age * speed;
            if (until <= 0) until = 10;
            float remaining = Min(until, since);
            if (remaining < .58f)
            {
                // Choose the nearest neutral frame once at the edge of the blend.
                float edge = clock + (until < since ? -1 : 1) * (.58f - remaining) * speed;
                clock = SmoothStep(Round(edge / 16) * 16, edge, InverseLerp(.32f, .58f, remaining));
            }
            return RoundToInt(clock) % 16;
        }

        internal static int Frame(Flight.Guard g)
        {
            float rate = g.Type switch
            {
                Stinger => 41, Magpie => 27, Kestrel => 23, Falconer => 18, Emerald => 25,
                MaskOwl => 14, Lunary => 16, Briar => 11, Balloon => 9, BoltSkiff => 15, _ => 19
            };
            return Pose(g.Age, Phase(g.Type, g.Home), rate, g.Next - g.Age, g.Age - g.FiredAt);
        }

        internal static float Bank(Flight.Guard g) => g.Type is Kestrel or BoltSkiff or Falconer
            ? g.Dive == Vector2.zero ? 0 : Atan2(g.Dive.x, -g.Dive.y) * Rad2Deg
            : g.Type is Magpie or RavenLord ? -Sign(g.Home) * 14 : 0;

        internal static Vector2 Socket(Flight.Guard g)
        {
            Vector2 offset = g.Type switch
            {
                BoltSkiff => new(0, -58), Balloon => new(0, -48), Stinger => new(0, -44), Falconer => new(2, -20),
                Lunary => new(-17, 54), Briar => new(16, 49), RavenLord => new(53, 34),
                MaskOwl => new(0, 8), Emerald => new(0, -31), _ => new(0, -12)
            };
            float a = Bank(g) * Deg2Rad;
            return g.Position + offset * Cos(a) + Vector2.Perpendicular(offset) * Sin(a);
        }

        /// <summary>Skiffs hold their bearing. The mounted lancer fires along the same line before charging.</summary>
        internal static bool Move(Flight f, Flight.Guard g)
        {
            g.Hit -= Flight.Step;
            float t = g.Age, side = Sign(g.Home);
            if (g.Type == Kestrel) g.Swoop(f.Saddle);
            else if (g.Type is BoltSkiff or Falconer)
            {
                g.Position = new Vector2(g.Home, Max(624, 858 - 318 * t));
                if (t <= .86f || g.Dive == Vector2.zero)
                    g.Dive = new Vector2(f.Saddle.x - g.Home, Min(-240, f.Saddle.y - g.Position.y)).normalized;
                g.Position += g.Dive * (Max(0, t - 1.84f) * (g.Type == Falconer ? 343 : 149));
            }
            else
            {
                float offset = Phase(g.Type, g.Home) * (2 * PI);
                float x = g.Type switch
                {
                    RavenLord => side * (474 - 159 * t),
                    Magpie => g.Home * Cos(t * .98f),
                    Stinger => g.Home + 95 * Sin(3.1f * t + offset),
                    MaskOwl => side * (304 - 78 * t),
                    Balloon => g.Home + 49 * Sin(t + offset),
                    Briar => g.Home + 71 * Sin(.96f * t + offset),
                    Lunary => g.Home + 128 * Cos(1.23f * t + offset),
                    _ => g.Home + side * 112 * Sin(t * 1.46f + offset)
                };
                float y = g.Type switch
                {
                    Balloon or Briar or Lunary => 860 - 237 * Min(1, t) - 72 * Max(0, t - 1) - 130 * Max(0, t - 4),
                    Stinger => 866 - 192 * t,
                    RavenLord => 863 - 138 * t + 54 * Sin(t * 3 + offset),
                    _ => 865 - 143 * t
                };
                g.Position = new Vector2(x, y);
            }
            if (t >= g.Next && g.Position.y > (g.Type == Stinger ? 365 : 248)) Fire(f, g);
            if (f.Touches(g.Position, 27)) f.Damage();
            return g.Position.y > -100 && Abs(g.Position.x) < 720 && t < 9;
        }

        // Use route distance so a longer duel never changes the difficulty of the next room.
        internal static bool PastMarshal(Flight f) => f.Ground.Scroll >= 5600;
        internal static bool CageLifts(Flight f) => f.Ground.Scroll >= 8800;

        static void Fire(Flight f, Flight.Guard g)
        {
            g.FiredAt = g.Age;
            var p = Socket(g);
            int beat = g.Beat++;
            float aim = Atan2(f.Saddle.x - p.x, p.y - f.Saddle.y);
            g.Next += g.Type switch
            {
                Balloon => 2.43f, Briar => 2.22f, Magpie => 2.14f, Emerald => 1.78f,
                Lunary => 2.07f, RavenLord => 1.92f, _ => 1.96f
            };
            if (g.Type is Kestrel or Falconer or BoltSkiff)
            {
                g.Next = 10;
                float bearing = Bank(g) * Deg2Rad;
                if (g.Type == Kestrel)
                {
                    foreach (int side in Sides) f.Fan(p, bearing + side * .46f, 0, 0, 261, Ammo.Quill);
                    if (CageLifts(f)) f.Fan(p, bearing, 0, 0, 174, Ammo.Quill);
                }
                else if (g.Type == Falconer) f.Fan(p, bearing, 0, 0, 449, Ammo.Lance);
                else Cast(f, new Flight.Bullet(p, g.Dive * 332, Ammo.Fork) { Fuse = PastMarshal(f) ? .54f : 0 });
                return;
            }
            if (g.Type == Stinger)
            {
                int sting = beat % 3;
                g.Next = g.Age + (sting < 2 ? .24f : 1.49f);
                // Fire successively faster darts. Late bursts bracket the rider's escape lane.
                float angle = CageLifts(f) && sting != 0 ? (sting == 1 ? .16f : -.16f) : 0;
                f.Fan(p, aim + angle, 0, 0, 246 + 48 * sting, Ammo.Sting);
            }
            if (g.Type == Magpie)
            {
                // Bank off the nearest wall and cross back at saddle height.
                float distance = 2 * (Flight.HalfWidth - 10) - Abs(p.x) - Sign(p.x) * f.Saddle.x;
                var bank = new Vector2(Sign(p.x) * distance, Min(-160, f.Saddle.y - p.y));
                Cast(f, new Flight.Bullet(p, bank.normalized * 438, Ammo.Spinner) { Ricochet = true });
            }
            if (g.Type == Balloon)
            {
                // Drift toward the previous rider lane, then open a ring with a gap directly below it.
                float dx = Clamp((f.Saddle.x - p.x) * .43f, -130, 130);
                Cast(f, new Flight.Bullet(p, new Vector2(dx, -104), Ammo.Mine) { Fuse = 1.18f });
            }
            if (g.Type == MaskOwl)
            {
                g.Next = g.Age + .36f;
                int step = beat % 8;
                float sweep = Sign(g.Home) * (.34f * Min(step, 8 - step) - .68f);
                f.Fan(p, sweep, 0, 0, 221, Ammo.Quill);
                if (PastMarshal(f) && step != 2 && step != 6) f.Fan(p, -sweep, 0, 0, 162, Ammo.Pincer);
            }
            if (g.Type == Lunary)
            {
                float drift = Clamp((f.Saddle.x - p.x) * .36f, -125, 125);
                foreach (int side in Sides)
                    Cast(f, new Flight.Bullet(p, Vector2.down * (CageLifts(f) ? 195 + 30 * side : 175), Ammo.Crescent)
                        { Weave = side * 246, Drift = drift });
            }
            if (g.Type == Briar)
            {
                float dx = Clamp(f.Saddle.x - p.x, -159, 159);
                Cast(f, new Flight.Bullet(p, new Vector2(dx, -117), Ammo.Seed) { Fuse = .86f });
            }
            if (g.Type == Emerald)
                foreach (int side in Sides)
                    Cast(f, new Flight.Bullet(p + Vector2.right * (side * 16), new Vector2(side * 165, -208),
                        Ammo.Pincer, turn: -side * .94f) { TurnDuration = PastMarshal(f) ? 1.48f : 1.21f });
            if (g.Type == RavenLord)
            {
                float side = Sign(g.Home);
                Cast(f, new Flight.Bullet(p, new Vector2(-side * 226, -72), Ammo.Sickle,
                    turn: side * 1.06f) { TurnDuration = 1.65f });
                if (CageLifts(f))
                    Cast(f, new Flight.Bullet(p, new Vector2(side * 164, -38), Ammo.Sickle,
                        turn: -side * 1.25f) { TurnDuration = 1.76f });
            }
        }

        /// <summary>The closing ring is a timer. Keep the skiff's old line clear after the fork,
        /// and leave a full missing strand in each falling curtain of thorns.</summary>
        internal void Burst(Flight f, Flight.Bullet shot)
        {
            var p = shot.Position;
            f.Sparks.Add((p, f.Time, 42, shot.Style));
            if (shot.Style == Ammo.Fork)
            {
                float a = Atan2(shot.Velocity.x, -shot.Velocity.y);
                foreach (int side in Sides) f.Fan(p, a + side * .39f, 0, 0, 308, Ammo.Sting);
            }
            else if (shot.Style == Ammo.Seed)
            {
                int gap = CageLifts(f) ? (int)Sign(shot.Velocity.x) : 0;
                for (int i = -3; i <= 3; i++)
                    if (i != gap) Cast(f, new Flight.Bullet(p, new Vector2(i * 61, -146), Ammo.Thorn) { Gravity = 134 });
            }
            else if (shot.Style == Ammo.Mine)
            {
                int count = PastMarshal(f) ? 10 : 7;
                for (int i = 0; i < count; i++)
                    f.Fan(p, (i + .5f) * (2 * PI / count), 0, 0, 165, Ammo.Flare);
            }
        }

        static readonly int[] Sides = { -1, 1 };

        /// <summary>Curved and fused weapons use the same flash and lighting as conventional volleys.</summary>
        internal static void Cast(Flight f, Flight.Bullet shot)
        {
            if (f.Muzzles.Count == 0 || f.Muzzles[^1].born != f.Time || f.Muzzles[^1].position != shot.Origin)
                f.Muzzles.Add((shot.Origin, f.Time, shot.Style));
            f.Bullets.Add(shot);
        }
    }

    internal sealed class RailPost : BombRun.Post
    {
        readonly float phase;
        float firedAt = -10;
        internal RailPost(Machine type, float x, float y) : base(type, x, y)
        {
            phase = Aviary.Phase(type, x + y * .37f);
            Countdown = 1.38f + .52f * phase;
        }

        internal Vector2 Mark;
        internal Vector2 Heading => (Mark - Position).normalized;
        internal bool Aimed => Type is Marksman or VineBow or RailPair;
        internal override Vector2 Muzzle => Position + (Aimed ? Heading * 51 : Vector2.down * 3);

        /// <summary>Only the traversing assembly rotates. Both painted bore centers are
        /// 13 units from the gun axis and 51 forward on the release frame.</summary>
        internal Vector2 Barrel(int side) => Muzzle + Vector2.Perpendicular(Heading) * (13 * side);

        internal int Frame(float time, bool travelling) => Aviary.Pose(time, phase, Type == RedEngine ? 24 : 15,
            Active && travelling && Type != PowderTrain ? Countdown : 10, time - firedAt);

        protected override void Track(Flight f) => Mark = f.Saddle;

        protected override void Fire(Flight f)
        {
            firedAt = f.Time;
            float a = Atan2(Heading.x, -Heading.y);
            if (Type == Marksman) f.Fan(Muzzle, a, 0, 0, 424, Ammo.Lance);
            if (Type == VineBow) f.Fan(Muzzle, a, Aviary.PastMarshal(f) ? 2 : 1, .29f, 224, Ammo.Thorn);
            if (Type == RedEngine) Aviary.Cast(f, new Flight.Bullet(Muzzle, Vector2.down * 93, Ammo.Tempest) { Gravity = 211 });
            if (Type == RailPair)
                for (int side = -1; side <= 1; side += 2)
                {
                    var origin = Barrel(side);
                    var aim = Mark - origin;
                    float speed = Aviary.CageLifts(f) ? 268 + 48 * side : 234;
                    f.Fan(origin, Atan2(aim.x, -aim.y), 0, 0, speed, Ammo.Rivet);
                }
        }
    }
}

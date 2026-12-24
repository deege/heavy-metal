using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Side B opens with a raid along two gun rails. Each formation spans one 800-unit deck.</summary>
    internal sealed class ChainForge
    {
        internal readonly BombRun.Depot[] Sites;
        static readonly (Machine lead, Machine escort, Machine rear, Machine left, Machine right)[] Decks =
        {
            (Riveter, TongHawk, Riveter, NailBattery, WinchGuard),
            (TongHawk, Bellows, Riveter, FuseCart, RailRam),
            (CinderImp, TongHawk, Bellows, WinchGuard, Ladle),
            (ChainHarrier, Riveter, CinderImp, RailRam, NailBattery),
            (SparkWheel, ChainHarrier, TongHawk, WinchGuard, FuseCart),
            (SlagRay, CinderImp, SparkWheel, Ladle, NailBattery),
            (Bellows, SlagRay, Riveter, FuseCart, Ladle),
            (AshReaver, TongHawk, ChainHarrier, RailRam, WinchGuard),
            (SparkWheel, AshReaver, Bellows, NailBattery, FuseCart),
            (Leech, ChainHarrier, Riveter, RailRam, NailBattery),
            (QuenchWitch, Leech, TongHawk, Sluice, WinchGuard),
            (Bellows, QuenchWitch, AshReaver, FuseCart, Sluice),
            (QuenchWitch, SlagRay, SparkWheel, Sluice, Ladle),
            (Leech, SparkWheel, AshReaver, WinchGuard, RailRam),
            (ChainHarrier, AshReaver, QuenchWitch, NailBattery, FuseCart)
        };

        internal static string District(float scroll) => (scroll / 800) switch
        {
            < 2.5f => "CINDER DOCKS", < 4.5f => "COAL LIFT", < 6.5f => "THE POUR",
            < 9.5f => "STAMPING HALL", < 12.5f => "QUENCH CANAL", _ => "CHAIN VAULT"
        };

        internal ChainForge()
        {
            var posts = new System.Collections.Generic.List<BombRun.Depot>();
            for (int i = 0; i < Decks.Length; i++)
            {
                float y = i * 800 + 400;
                int offset = i % 2 == 0 ? 150 : -150;
                Place(Decks[i].left, -224, y - offset);
                Place(Decks[i].right, 224, y + offset);
            }
            Sites = posts.ToArray();

            void Place(Machine type, int x, float y)
            {
                posts.Add(new ForgePost(type, x, y));
                if (type == FuseCart) posts.Add(new ForgePost(NailBattery, x, y + 135));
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
                f.Duel = second == 112 ? new Press() : new Smith();
                return;
            }
            int deck = second / 16, beat = second % 16;
            var wave = Decks[deck];
            int side = deck % 2 == 0 ? -1 : 1;
            int lane = 128 + deck * 61 % 180;
            void Spawn(Machine type, int x) => f.Deploy(Flight.Guard.Spawn(type, x * side));
            if (f.Mode == Difficulty.Hard && beat is 3 or 6 or 8) Spawn(Bellows, 325);
            if (beat == 1) Spawn(wave.lead, lane);
            if (beat == 2 && deck % 3 == 0) Spawn(wave.rear, -336);
            if (beat == 2 && deck >= 7 && deck % 3 != 0) Spawn(Riveter, -180);
            if (beat == 3 || beat == 9) Spawn(wave.escort, beat == 3 ? -lane : 204);
            if (beat == 4 && deck >= 2) Spawn(wave.escort, 52);
            if (beat == 5 && deck >= 3) Spawn(wave.escort, -362);
            if (beat == 6) Spawn(wave.rear, -96);
            if (beat == 7 && deck > 0) Spawn(deck == 2 ? Riveter : wave.lead, 330);
            if (beat == 8 && deck is >= 7 and < 14) Spawn(deck % 2 == 0 ? Bellows : TongHawk, -228);
            if (deck is 6 or 14) return;
            if (beat == 10 && deck >= 3) Spawn(wave.lead, -78);
            if (beat == 11) Spawn(wave.rear, -280);
            if (beat == 12 && deck >= 7) Spawn(ChainHarrier, 195);
            if (beat == 13) Spawn(wave.escort, 80);
            if (beat == 14 && deck >= 7) Spawn(wave.rear, -165);
        }

        /// <summary>Frames 0–15 loop in transit. The second take anticipates, fires at frame 24 and recoils.
        /// Compress both halves between consecutive rounds of a burst.</summary>
        internal static int AttackFrame(float time, float until, float since)
        {
            if (until <= 0) until = 10;
            float half = Min(.32f, (since + until) * .5f);
            if (since < half) return 24 + Clamp((int)(since * 8 / half), 0, 7);
            if (until < half) return 23 - Clamp((int)(until * 8 / half), 0, 7);
            return (int)(time * 20) % 16;
        }

        internal static int Frame(Flight.Guard g)
        {
            float next = g.Type == AshReaver ? (g.Beat == 0 ? Flight.Guard.DiveTime : 10) : g.Next;
            return AttackFrame(g.Age, next - g.Age, g.Age - g.FiredAt);
        }

        /// <summary>Bank into each turn and climb as the staff winds up. Sample the same path for the wake.</summary>
        internal static Vector2 RiderPath(float home, float t)
        {
            float side = Sign(home);
            float x = side * (Abs(home) - 84 + 186 * Cos(1.85f * t));
            float y = 866 - 267 * Min(t, 1) - 56 * Max(0, t - 1) - 180 * Max(0, t - 4);
            return new Vector2(x, y + 54 * Sin(t * 3.4f));
        }

        internal static float Bank(Flight.Guard g)
        {
            if (g.Type == QuenchWitch) return Sign(g.Home) * 24 * Sin(1.85f * g.Age);
            if (g.Type == ChainHarrier) return -Sign(g.Home) * 17 * Cos(1.4f * g.Age);
            if (g.Type is AshReaver or Riveter) return Atan2(g.Dive.x, -g.Dive.y) * Rad2Deg;
            return 5 * Sin(g.Age * 3);
        }

        /// <summary>Offsets measured in the locked Blender camera at gameplay scale, before flight banking.</summary>
        internal static Vector2 Socket(Flight.Guard g, int barrel = 0, int frame = 24)
        {
            Vector2 offset = g.Type switch
            {
                Riveter => frame switch { 21 or 22 => new(.2f, -26), 23 => new(.3f, -31), _ => new(.6f, -37) },
                TongHawk => new(barrel * (frame < 24 ? 3 : 11), -55),
                Bellows => new(0, -12),
                CinderImp => new(-31, frame < 24 ? 16 : 8),
                SlagRay => new(0, frame < 24 ? -22 : -35),
                ChainHarrier => frame switch { 21 => new(-60, 9), 22 => new(-59, 5), 23 => new(-57, -13), _ => new(-43, -35) },
                Leech => new(0, -25),
                QuenchWitch => frame switch { 21 => new(-38, 74), 22 => new(-45, 72), 23 => new(-57, 55), _ => new(-55, 37) },
                SparkWheel => new(0, -2),
                AshReaver => new(0, -46),
                _ => Vector2.zero
            };
            float a = Bank(g) * Deg2Rad;
            return g.Position + offset * Cos(a) + Vector2.Perpendicular(offset) * Sin(a);
        }

        internal static bool Marking(Flight.Guard g) => g.Beat == 0 && g.Age >= .76f && g.Type is Riveter or AshReaver;

        internal static bool Move(Flight f, Flight.Guard g)
        {
            float a = g.Age, side = Sign(g.Home);
            g.Hit -= Flight.Step;
            if (g.Type == AshReaver)
            {
                g.Swoop(f.Saddle);
                if (a >= Flight.Guard.DiveTime && g.Beat == 0)
                {
                    g.Beat++;
                    g.FiredAt = a;
                    f.Fan(Socket(g), Atan2(g.Dive.x, -g.Dive.y), 1, .57f, 228, Ammo.Saw);
                }
            }
            else
            {
                float x = g.Home + side * 66 * Sin(a * 1.4f);
                float y = 870 - a * 145;
                if (g.Type == Riveter)
                {
                    x = g.Home;
                    if (a < .76f) g.Dive = (f.Saddle - new Vector2(x, 715)).normalized;
                    g.Next = Max(g.Next, 1.52f);
                }
                if (g.Type == SlagRay) x = side * (428 - 145 * a);
                if (g.Type == TongHawk) x = g.Home * Cos(a * 1.06f);
                if (g.Type == Leech) x = a <= Flight.Step ? g.Home : MoveTowards(g.Position.x, f.Saddle.x, 95 * Flight.Step);
                if (g.Type is Bellows or ChainHarrier)
                    y = 870 - 270 * Min(a, 1) - 61 * Max(0, a - 1) - 160 * Max(0, a - 4);
                g.Position = g.Type == QuenchWitch ? RiderPath(g.Home, a) : new Vector2(x, y);
                if (g.Position.y > 305 && a >= g.Next) Fire(f, g, side);
            }
            if (g.Position.y < -96 || Abs(g.Position.x) > 726 || a > 9) return false;
            if (f.Touches(g.Position, 27)) f.Damage();
            return true;
        }

        /// <summary>Stagger each weapon on its own clock. The riveter keeps its original bearing for the whole burst.</summary>
        static void Fire(Flight f, Flight.Guard g, float side)
        {
            g.FiredAt = g.Age;
            var p = Socket(g);
            int beat = g.Beat++;
            float aim = Atan2(f.Saddle.x - p.x, p.y - f.Saddle.y);
            g.Next += 1.85f;
            if (g.Type == Riveter)
            {
                f.Fan(p, Atan2(g.Dive.x, -g.Dive.y), 0, 0, 376, Ammo.Lance);
                g.Next = beat < 2 ? g.Age + .16f : 10;
            }
            if (g.Type == TongHawk)
            {
                for (int i = -1; i <= 1; i += 2)
                    BellTowers.Launch(f, new Flight.Bullet(Socket(g, i),
                        new Vector2(i * 162, -207), Ammo.Saw, turn: -i * 1.2f) { TurnDuration = 1.15f });
            }
            if (g.Type == Bellows)
            {
                f.Fan(p, 0, 2, .28f, 136 + beat * 52, Ammo.Flare);
                g.Next = beat < 2 ? g.Age + .48f : 10;
            }
            if (g.Type == CinderImp)
                BellTowers.Launch(f, new Flight.Bullet(p, new Vector2(-side * 96, 35),
                    Ammo.Shell) { Gravity = 248, Fuse = p.y > 420 ? 1.25f : .76f });
            if (g.Type == SlagRay)
            {
                BellTowers.Launch(f, new Flight.Bullet(p, Vector2.down * 14, Ammo.Ember) { Gravity = 152 });
                g.Next = g.Age + .45f;
            }
            if (g.Type == ChainHarrier)
                BellTowers.Launch(f, new Flight.Bullet(p, new Vector2(Sin(aim), -Cos(aim)) * 262,
                    Ammo.Saw) { Recall = 1.43f });
            if (g.Type == Leech)
                BellTowers.Launch(f, new Flight.Bullet(p, Vector2.down * 194, Ammo.Pearl) { Weave = 186 });
            if (g.Type == QuenchWitch)
            {
                // Split while the rider can still see both branches above the starting lane.
                float fuse = Clamp((p.y - 265) / 105, .46f, 1.3f);
                f.Muzzles.Add((p, f.Time, Ammo.Pulse));
                for (int i = -1; i <= 1; i++)
                    f.Bullets.Add(new Flight.Bullet(p, new Vector2(i * 105, -105), Ammo.Pulse) { Fuse = fuse });
            }
            if (g.Type == SparkWheel)
            {
                f.Fan(p, side * (beat * .4f - 1), 0, 0, 206, Ammo.Ember);
                g.Next = beat < 5 ? g.Age + .18f : 10;
            }
        }
    }

    internal sealed class ForgePost : BombRun.Post
    {
        internal Vector2 Mark;
        internal float FiredAt = -10;
        internal Vector2 Aim => (Mark - Position).normalized;
        internal override Vector2 Muzzle => Position + (Type switch
        {
            WinchGuard => Aim * 42,
            RailRam => new Vector2(0, -21),
            Ladle => new Vector2(27, 1),
            NailBattery => new Vector2(.7f, -16.3f),
            Sluice => new Vector2(0, -18),
            _ => Vector2.zero
        });

        internal int Frame(float time, bool travelling) => ChainForge.AttackFrame(time,
            Active && travelling && Type != FuseCart ? Countdown : 10, time - FiredAt);

        internal ForgePost(Machine type, float x, float y) : base(type, x, y) { }
        protected override void Track(Flight f) => Mark = f.Saddle;

        protected override void Fire(Flight f)
        {
            FiredAt = f.Time;
            if (Type == WinchGuard)
                BellTowers.Launch(f, new Flight.Bullet(Muzzle, Aim * 382, Ammo.Harpoon) { Recall = 1.19f });
            if (Type == RailRam)
                f.Fan(Muzzle, 0, 0, 0, 318, Ammo.Pearl);
            if (Type == Ladle)
                BellTowers.Launch(f, new Flight.Bullet(Muzzle, (Mark - Muzzle) * .72f, Ammo.Shell) { Fuse = .74f });
            if (Type == Sluice)
            {
                f.Muzzles.Add((Muzzle, f.Time, Ammo.Pulse));
                for (int i = 1; i <= 3; i++)
                    f.Bullets.Add(new Flight.Bullet(Muzzle, Vector2.down * (105 + 48 * i), Ammo.Pulse) { Weave = -Sign(Position.x) * 268 });
            }
            if (Type == NailBattery)
                for (int i = -1; i <= 1; i++)
                    f.Fan(Muzzle + Vector2.right * (i * 15.65f), i * .24f, 0, 0, 276, Ammo.Lance);
        }
    }
}

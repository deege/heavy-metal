using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Announce the opening, slide the two jaws together, then drop them through the arena.</summary>
    internal abstract class ShutterDuel : Duel
    {
        const float Period = 4.2f;
        protected float ResetAt;
        internal float Phase => Repeat(Age - ResetAt, Period);
        protected int Side => (int)((Age - ResetAt) / Period) % 2 == 0 ? 1 : -1;
        internal abstract float Gap { get; }
        internal abstract float Width { get; }
        internal float Row => 390 - Max(0, Phase - 1.96f) * 268;
        internal float Edge => SmoothStep(930, Width / 2, (Phase - 1) / .96f);
        internal override bool Open => Age > 1;

        protected ShutterDuel(string name, bool final, int health) : base(name, final, health) { }

        protected bool Crossed(float at) => Phase >= at && Phase - Flight.Step < at;

        protected void Crush(Flight f)
        {
            if (Abs(f.Saddle.y - Row) < 37 + Flight.SaddleRadius &&
                Abs(f.Saddle.x - Gap) + Flight.SaddleRadius >= Edge) f.Damage();
        }
    }

    internal sealed class CounterweightDuel : ShutterDuel
    {
        internal CounterweightDuel() : base("COUNTERWEIGHT GUARDIAN", false, 705) { }
        internal override Machine Debris => Machine.Counterweight;
        internal override string Cue => Phase < 1.96f ? "FOLLOW THE GAP" : "HIT THE WINCH";
        internal override float Gap => Side * 143;
        internal override float Width => 284;
        internal Vector2 Center => new(Side * SmoothStep(-143, 143, Phase / 1.87f), SmoothStep(1040, 598, Age));
        internal override Vector2 Target => Center + Vector2.down * 30;
        internal float Until => Repeat(1.85f - Phase, 4.2f);

        protected override void Attack(Flight f)
        {
            Crush(f);
            if (!Crossed(1.85f)) return;
            for (int d = -1; d <= 1; d += 2)
            {
                var port = Center + new Vector2(d * 145, -94);
                // The shutters drive successive ripples away from the open lane.
                for (int row = 0; row < 2; row++)
                    f.Fan(port, d * (.74f + row * .08f), 8, .084f, 114 + 38 * row, Ammo.Barb);
                // Keep the fast crossing lanes fixed while the outer ripples grow denser.
                for (int i = -3; i <= 3; i++)
                    f.Fan(port, -d * .12f + i * .205f, 0, 0, 195, i % 2 == 0 ? Ammo.Saw : Ammo.Rivet);
            }
            f.Fan(Target, 0, 2, .35f, 270, Ammo.Key);
        }
    }

    /// <summary>Each broken lock retracts the iris one stop and uncovers another source of fire.</summary>
    internal sealed class RoostGateDuel : ShutterDuel
    {
        internal const int Armor = 525;
        internal int Broken => (Maximum - Health) / Armor;
        internal override Machine Debris => Machine.RoostGate;
        internal override string Cue => Broken switch { 0 => "BREAK THE LEFT LOCK", 1 => "BREAK THE RIGHT LOCK", _ => "BREAK THE CROWN" };
        internal RoostGateDuel() : base("THE ROOST GATE", true, Armor * 3) { }
        internal Vector2 Center => new(0, SmoothStep(1040, 523, Age));
        internal Vector2 Lock(int index) => Center + (index switch
        {
            0 => new Vector2(-149, -77), 1 => new Vector2(145, -77), _ => new Vector2(-4, 156)
        });
        internal override Vector2 Target => Lock(Min(2, Broken));
        internal override float Gap => Target.x + Side * (Broken == 2 ? 108 : 68);
        internal override float Width => 307 + Broken * 24;
        internal int Iris => RoundToInt(SmoothStep(Broken == 0 ? 31 : 10 * (Broken - 1), Broken * 10, (Age - ResetAt) / 1.56f)
            + 6 * Sin(PI * Clamp01((Phase - .45f) / 1.2f)));
        internal Vector2 Mark { get; private set; }
        internal bool Marking => Broken >= 1 && Phase is >= 1.07f and < 1.86f;

        protected override void Attack(Flight f)
        {
            Crush(f);
            if (Crossed(1.07f)) Mark = f.Saddle;

            // Reverse the spiral every time the shutters swap sides. The gap between
            // spokes advances a fraction of a lane on each beat.
            int spokes = 7 + 2 * Broken;
            int beats = 10 + 2 * Broken;
            for (int i = 0; i < beats; i++)
            {
                if (!Crossed(.96f + i * (3.05f / beats))) continue;
                float turn = Side * (-.43f + (i / 2) * .14f);
                f.Fan(Center, turn, spokes / 2, 2 * PI / spokes, 193, Ammo.Splinter, accent: Ammo.Barb);
            }
            if (Crossed(1.35f) || Crossed(3.51f))
                f.Fan(Center, Side * (Phase < 2 ? .11f : -.07f), 8, 2 * PI / 17, 146, Ammo.Halo, accent: Ammo.Eye);

            // The two banks rake the outer lanes. The inner edge leads toward the shutter opening.
            lastVolley = Broken + 1 + f.Rank;
            for (int row = 0; row <= lastVolley; row++)
            {
                if (!Crossed(FirstVolley + row * SalvoInterval)) continue;
                for (int d = -1; d <= 1; d += 2)
                {
                    var port = Battery(d);
                    for (int j = 0; j < 9; j++)
                    {
                        float landing = Lerp(617 * d, Gap * .51f + d * 275, j / 8f) + 28 * d * (row % 2);
                        var source = port + new Vector2(d * (4 - j) * 11, -46 + 4 * Pow(Abs(j - 4), 1.51f));
                        var velocity = (new Vector2(landing, 124) - source) / (j % 3 == 1 ? 1.24f : 2.53f);
                        f.Launch(new Flight.Bullet(source, velocity, Ammo.Diapason));
                    }
                }
            }
            // Each difficulty adds a follow-up along the same marked lane.
            if (Broken >= 1 && (Crossed(1.86f) || (f.Rank >= 0 && Crossed(2.13f)) || (f.Rank > 0 && Crossed(2.4f))))
            {
                var v = Mark - Lock(0);
                // At starting height the left lock is 322 units downrange. Leave room for
                // the 28-unit combined diameter even on the shortest vertical shot.
                f.Fan(Lock(0), Atan2(v.x, -v.y), 1, .14f - .02f * f.Rank, 284, Ammo.Harpoon);
            }
            if (Broken == 2 && (Crossed(1.58f) || Crossed(2.66f) || Crossed(3.74f)))
            {
                // Curl the scythes against the rotation of the inner wheel.
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + Phase * Side) * (PI / 6);
                    f.Launch(new Flight.Bullet(Lock(1), new Vector2(Sin(a), -Cos(a)) * 173,
                        i % 2 == 0 ? Ammo.Sickle : Ammo.Fang, turn: -Side * .62f) { TurnDuration = .96f });
                }
            }
        }

        const float FirstVolley = 1.14f, SalvoInterval = .67f;

        int lastVolley;

        /// <summary>Wind up and recoil only for rows that actually fire at this difficulty.</summary>
        internal int BatteryFrame
        {
            get
            {
                float salvo = Clamp(Round((Phase - FirstVolley) / SalvoInterval), 0, lastVolley);
                float elapsed = Phase - FirstVolley - salvo * SalvoInterval;
                return Abs(elapsed) < .32f ? ChainForge.AttackFrame(0, elapsed < 0 ? -elapsed : 10,
                    elapsed < 0 ? 10 : elapsed) : 0;
            }
        }

        internal static Vector2 Battery(int side) => new(491 * side, 691);

        internal override bool Intercept(Flight f, Vector2 p)
        {
            if (!Open || (p - Target).sqrMagnitude > 48 * 48) return false;
            var socket = Target;
            TakeHit(f, p);
            if (Health > 0 && Health % Armor == 0)
            {
                ResetAt = Age;
                f.Wrecks.Add((socket, f.Time, Debris));
                f.Bullets.Clear();
            }
            return true;
        }

        /// <summary>Hold the clear panel until the last bats have cleared the gate.</summary>
        protected override void BreakApart(Flight f)
        {
            f.Cleared = false;
            f.Cavern.Released = f.Time;
            for (int i = 0; i < 12; i++)
            {
                float angle = i * PI / 6;
                f.Wrecks.Add((Center + new Vector2(Sin(angle), Cos(angle)) * 189, f.Time + i * .118f, Debris));
            }
        }
    }
}

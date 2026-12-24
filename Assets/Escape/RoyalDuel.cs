using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Each wing engine protects its escort. Breaking one silences that side permanently.</summary>
    internal sealed class Squadron : Duel
    {
        internal readonly int[] Engines = { 17, 17 };
        internal Squadron() : base("MILLWING SQUADRON", false, 1056) { }
        internal override Machine Debris => Millwing;
        internal override string Cue => !Open ? "FORMATION" : Clock < 1 ? "SAILS" : "CROSSFIRE";
        internal override bool Open => Age >= 1.45f;
        internal override Vector2 Target => Center + Vector2.down * 59;
        internal Vector2 Center => new(128 * Sin(Age * .62f), 615 + 365 * (1 - SmoothStep(0, 1, Age / 1.45f)));
        internal Vector2 Rotor(int side) => Center + Vector2.right * (side * 156);
        internal Vector2 Knight(int side) => Center + new Vector2(side * (254 + 68 * Cos(Age * 1.7f)), -113 + 93 * Sin(Age * 1.7f));
        internal static float KnightAngle(int side) => -side * 21 * Deg2Rad;
        float Clock => Repeat(Age - 1.45f, 3.55f);
        float next = 1.5f;
        int pulse;

        internal override bool Intercept(Flight f, Vector2 p)
        {
            if (!Open) return false;
            int side = p.x < Center.x ? -1 : 1, index = (side + 1) / 2;
            if (Engines[index] == 0 || (p - Rotor(side)).sqrMagnitude > 62 * 62) return base.Intercept(f, p);
            f.Sparks.Add((p, f.Time, 34, Ammo.Blade));
            if (--Engines[index] == 0)
            {
                f.Score += 450;
                f.Wrecks.Add((Rotor(side), f.Time, Millwing));
            }
            return true;
        }

        protected override void Attack(Flight f)
        {
            if (Age < next) return;
            int beat = pulse % 6;
            if (beat == 0)
                f.Fan(Target, Sin(Age) * .18f, 7, .16f, 121, Ammo.Flare, accent: Ammo.Shell);
            for (int i = 0; i < Engines.Length; i++)
            {
                if (Engines[i] == 0) continue;
                int side = i * 2 - 1;
                if (beat == 0)
                    for (int j = 0; j < 4; j++)
                        f.Fan(Rotor(side), j * PI / 2 + Age * side, 0, 0, 147, Ammo.Saw);
                if (beat is 2 or 3 or 4 && (pulse / 6) % 2 == i)
                {
                    float angle = KnightAngle(side);
                    Vector2 tip = FarShore.LanceTip(Knight(side), new Vector2(Sin(angle), -Cos(angle)), 130);
                    f.Fan(Knight(side), -side * (.36f + .12f * (beat - 2)), 0, 0, 325, Ammo.Lance, tip);
                }
            }
            next += beat switch { 0 => .56f, 5 => 1.87f, _ => .28f };
            pulse++;
        }
    }

    /// <summary>Read the spiral first, then commit to a dodge when the lance stops tracking.</summary>
    internal sealed class Pursuit : Duel
    {
        internal Pursuit() : base("THE PURSUER", true, 1655) { }
        internal override Machine Debris => Griffin;
        internal override bool Open => Age >= 1.7f;
        internal override Vector2 Target => new(220 * Sin(Age * .56f),
            612 + 347 * (1 - SmoothStep(0, 1, Age / 1.7f)) - Dive * 294);
        internal override string Cue => !Open ? "THE HUNT" : Age < 6 ? "ESCORTS" :
            Diving ? "DIVE" : Tracking ? "LANCE" : Overlap ? "TEMPEST" : "SPIRAL";
        internal bool Overlap => Health <= Maximum / 3;
        float Clock => Repeat(Age - 6, 8);
        internal bool Tracking => Age >= 6 && Clock is >= 3.6f and < 5.08f;
        internal bool Diving => Age >= 6 && Clock >= 5.85f;
        float Dive => Diving ? Pow(Sin((Clock - 5.85f) * PI / 2.15f), 2) : 0;
        internal Vector2 Mark;

        // Pursuer.py projects the lance tip into the 608 × 348 frame for each pose.
        static readonly Vector2[] LanceTips =
        {
            new(-197.3f, -134.1f), new(-196.7f, -134.9f), new(-195.0f, -137.0f), new(-192.2f, -140.0f),
            new(-188.4f, -143.8f), new(-184.1f, -147.8f), new(-179.9f, -151.4f), new(-176.7f, -154.0f),
            new(-175.3f, -155.2f), new(-176.1f, -154.7f), new(-178.8f, -152.5f), new(-183.0f, -148.9f),
            new(-187.6f, -144.6f), new(-191.7f, -140.3f), new(-194.8f, -136.9f), new(-196.7f, -134.7f)
        };
        internal int Frame => (int)(Age * 20) % LanceTips.Length;
        internal Vector2 Lance => Target + LanceTips[Frame];
        float spiral = 6, next = 1.9f;
        int burst, ray;

        protected override void Attack(Flight f)
        {
            if (Age < 6)
            {
                if (Age < next) return;
                int side = burst++ % 2 == 0 ? 1 : -1;
                f.Guards.Add(Flight.Guard.Spawn(Falcon, side * 290));
                next += 1.23f;
                return;
            }
            if (Age >= spiral && (Clock < 3.6f || Overlap && Clock < 5.75f))
            {
                Vector2 tip = Lance;
                int arms = (Overlap ? 7 : 6) + f.Rank;
                for (int j = 0; j < arms; j++)
                    f.Fan(tip, ray * .147f + j * 2 * PI / arms, 0, 0, 177, ray % 4 == 0 ? Ammo.Pulse : Ammo.Ember);
                ray++;
                spiral = Age + .22f;
            }
            if (Clock < 4.36f)
            {
                Mark = f.Saddle;
                burst = 0;
            }
            if (Clock >= 5.08f + .15f * burst && burst < 4)
            {
                f.Fan(Lance, Atan2(Mark.x - Lance.x, Lance.y - Mark.y), 0, 0, 435, Ammo.Harpoon);
                burst++;
            }
            if (Diving && f.Touches(Target, 50)) f.Damage();
        }

        protected override void BreakApart(Flight f)
        {
            // She survives. Hold the clear panel until the prison transport has crossed below.
            f.Cleared = false;
            f.Shore.EscapeAt = f.Time;
            f.Shore.RetreatFrom = Target;
            f.Guards.Clear();
        }
    }
}

using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Show the next crossing before the current row reaches the saddle. The rear battery
    /// leaves that crossing open while the moving gate fires across its flanks.</summary>
    internal sealed class LastWardDuel : Duel
    {
        static readonly int[] Crossings = { -146, 48, 196, 0, -182, 38 };
        const float Period = 3.32f;
        int passed, fired;
        internal LastWardDuel() : base("THE LAST WARD", false, 894) { }
        internal override Machine Debris => Machine.LastWard;
        internal override bool Open => Age >= 1;
        internal override string Cue => Phase < 1.15f ? "REAR VOLLEY" : "FOLLOW THE GAP";
        internal float Phase => Repeat(Age, Period);
        internal float Gap => Crossings[passed % Crossings.Length];
        internal float NextGap => Crossings[(passed + 1) % Crossings.Length];
        internal float Row => 472 - 266 * (Phase - 1.04f);
        internal float Width => Opening(passed);
        internal float NextWidth => Opening(passed + 1);
        // A lock hit during a crossing must never change the advertised lane.
        static float Opening(int row) => row < 3 ? 302 : 248;
        internal float Until => 1.38f + fired * Period - Age;
        float PreviousGap => Crossings[(passed + Crossings.Length - 1) % Crossings.Length];
        internal Vector2 Center => new(Lerp(PreviousGap, Gap, SmoothStep(0, 1, Phase / .72f)) * .39f,
            615 + 402 * (1 - SmoothStep(0, 1, Age)));
        internal override Vector2 Target => Center + new Vector2(129 * Sign(Gap), -52);

        /// <summary>After three teaching rows, cover the lock side. The centre and opposite
        /// half of the announced opening stay clear of rear fire.</summary>
        internal bool RearLane(int i)
        {
            bool inside = passed >= 3 && i == Sign(Gap);
            return (Abs(i) >= 2 || inside) && Abs(Gap + i * 95) <= 620;
        }

        protected override void Attack(Flight f)
        {
            passed = FloorToInt(Age / Period);
            if (Phase >= 1.04f && Abs(f.Saddle.y - Row) <= 23 + Flight.SaddleRadius &&
                Abs(f.Saddle.x - Gap) >= Width / 2 - Flight.SaddleRadius) f.Damage();
            if (Until > 0) return;
            fired++;
            for (int i = -6; i <= 6; i++)
            {
                float x = Gap + i * 95;
                if (!RearLane(i)) continue;
                f.Fan(new Vector2(x, 7), PI, 0, 0, 172, Ammo.Lance);
            }
            for (int d = -1; d <= 1; d += 2)
            {
                var port = Center + new Vector2(129 * d, -144);
                f.Fan(port, .6f * d, 2, .19f, 202, Ammo.Rivet, accent: Ammo.Key);
                f.Fan(port, .86f * d, 7, .06f, 136, Ammo.Barb);
            }
        }
    }

    /// <summary>The bat carries two independently breakable locks. Only the Warden's ironwork takes damage.</summary>
    internal sealed class WardenDuel : Duel
    {
        internal const int Armor = 766;
        internal readonly int[] Locks = { Armor, Armor };
        const float Period = 6.8f;
        int volleys;
        internal float FiredAt { get; private set; } = -10;
        internal WardenDuel() : base("THE CHIEF WARDEN", true, Armor * 2) { }
        internal override Machine Debris => Machine.ChiefWarden;
        internal float Phase => Repeat(Age, Period);
        internal float Lane { get; private set; }
        internal bool Diving => Phase is >= 4.7f and < 5.95f;
        internal bool Marking => Phase is >= 3.5f and < 4.7f;
        internal override bool Open => Age > 1.08f && Phase < 4.7f;
        internal override string Cue => Marking ? "LEAVE THE DIVE" : Diving ? "DIVE" : "BREAK THE LOCKS";
        internal override Vector2 Target => Lock(Locks[0] > 0 ? 0 : 1);
        internal Vector2 Lock(int i) => Center + new Vector2(i == 0 ? -81 : 81, -53);
        internal float Until => 1.39f + Floor(volleys / 2f) * Period + (volleys % 2) * 1.54f - Age;
        internal Vector2 Center
        {
            get
            {
                float x = 114 * Sin(Age * .86f);
                if (Phase > 3.5f && Phase < 5.95f)
                    return new Vector2(Lerp(x, Lane, SmoothStep(0, 1, (Phase - 3.5f) / 1.2f)),
                        603 - 955 * Clamp01((Phase - 4.7f) / 1.25f));
                float entrance = Phase < 5.95f ? Age : Phase - 5.95f;
                return new Vector2(x, 603 + 538 * (1 - SmoothStep(0, 1, entrance / .84f)));
            }
        }

        protected override void Attack(Flight f)
        {
            if (Phase < 3.5f) Lane = Clamp(f.Saddle.x, -407, 407);
            if (Diving && f.Touches(Center + Vector2.down * 88, 73)) f.Damage();
            if (Until > 0) return;
            // The second fan closes toward the saddle. After the first lock breaks both fans tighten.
            FiredAt = Age;
            bool echo = volleys++ % 2 != 0;
            if (echo || Health <= Armor)
            {
                // Punish staying on the same lock through both fans before the dive begins.
                Vector2 to = f.Saddle - Target;
                f.Fan(Target, Atan2(to.x, -to.y), 1, .19f, 267, Ammo.Key);
            }
            float opening = (Health <= Armor ? .24f : .35f) + (echo ? 0 : .17f);
            // Keep the slow ranks outside the dive corridor. Only the fast keys cut inward.
            float inner = opening - .14f - .025f * f.Rank;
            for (int d = -1; d <= 1; d += 2)
            {
                Vector2 fist = Center + new Vector2(d * 38, 28);
                // The Warden brackets the coming dive with two slower ranks from each fist.
                for (int rank = 0; rank < 2; rank++)
                    f.Fan(fist, d * (opening + .62f), 7, .053f, 118 + 33 * rank, Ammo.Barb, accent: Ammo.Splinter);
                for (int i = 0; i < 7; i++)
                    f.Fan(fist, d * (inner + i * .156f), 0, 0, echo ? 241 : 189, i % 2 == 0 ? Ammo.Key : Ammo.Sickle);
            }
        }

        internal override bool Intercept(Flight f, Vector2 p)
        {
            if (!Open) return false;
            for (int i = 0; i < Locks.Length; i++)
            {
                if (Locks[i] == 0 || (p - Lock(i)).sqrMagnitude > 42 * 42) continue;
                if (--Locks[i] == 0) f.Wrecks.Add((Lock(i), f.Time, Machine.CageGun));
                return TakeHit(f, p);
            }
            return false;
        }

        protected override void BreakApart(Flight f)
        {
            f.Cleared = false;
            f.Fortress.Released = f.Time;
            f.Fortress.EscapeFrom = Center;
            f.Wrecks.Add((Center + Vector2.up * 60, f.Time, Debris));
            for (int i = -1; i <= 1; i++)
                f.Wrecks.Add((new Vector2(107 * i, 702), f.Time + 2.15f + Abs(i) * .13f, Machine.LastWard));
        }
    }
}

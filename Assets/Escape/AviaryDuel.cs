using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Two opposing gun carriages cross on separate rails. The muzzle positions at lock
    /// determine the opening at the bottom of the screen, independent of player movement.</summary>
    internal sealed class MarshalDuel : Duel
    {
        internal MarshalDuel() : base("RAIL MARSHAL", false, 969) { }
        internal override Machine Debris => Machine.RailMarshal;
        internal float Phase => Repeat(Age, 3.12f);
        internal float Until => 2.3f - Phase;
        internal override bool Open => Age >= 1;
        internal override string Cue => Until is > 0 and < .8f ? "FIND THE GAP" : "HIT THE LENS";
        internal float RailY => 559 + 370 * (1 - SmoothStep(0, 1, Age));
        internal override Vector2 Target => new(0, RailY + 19);
        internal Vector2 Gun(int side)
        {
            float t = Age - Clamp(Phase - 1.5f, 0, .92f) - Floor(Age / 3.12f) * .92f;
            return new Vector2(side * (307 + 141 * Cos(t * PI / 2.2f)), RailY + side * 49);
        }
        internal float Gap => (Gun(1).x - 307) * 2;
        int volleys;

        protected override void Attack(Flight f)
        {
            if (Age < 2.3f + 3.12f * volleys) return;
            volleys++;
            for (int i = -8; i <= 8; i++)
            {
                float x = i * 76;
                if (Abs(x - Gap) < (volleys == 1 ? 178 : 110)) continue;
                var p = Gun(x < Gap ? -1 : 1) + Vector2.down * 48;
                // Keep the same gap at saddle height while the light slugs arrive first.
                float travel = volleys <= 2 || i % 3 == 0 ? 2.13f : 1.72f;
                // A train of slugs traces each rail, all converging on the marked opening.
                for (int row = 0; row < 3 + (i % 3 == 0 ? f.Rank : 0); row++)
                {
                    var shot = new Vector2(x - p.x, 115 - p.y) / (travel + .44f * row);
                    Aviary.Cast(f, new Flight.Bullet(p, shot, row == 0 && i % 3 == 0 ? Ammo.Shell : Ammo.Rivet));
                }
            }
        }
    }

    /// <summary>Pair the opposing guns after the first three volleys. At half health the key
    /// also marks the rider while the preceding fan is still descending.</summary>
    internal sealed class Jailbreak : Duel
    {
        internal Jailbreak() : base("THE JAILER", true, 2390) { }
        internal override Machine Debris => Machine.Jailer;
        internal override bool Open => Age >= 1.5f;
        internal bool Pursuing => Health <= Maximum / 2;
        internal float Phase => Repeat(Age, 2.6f);
        internal Vector2 Center => new(99 * Sin(.49f * Age), 567 + 438 * (1 - SmoothStep(0, 1, Age / 1.5f)));
        internal override Vector2 Target => Center + new Vector2(12, 60);
        internal Vector2 Key => Center + new Vector2(161, 49);
        internal Vector2 Mark { get; private set; }
        internal bool Tracking => marked && Phase >= 2;
        internal override string Cue => Tracking ? "LEAVE THE MARK" : "BREAK THE LOCK";
        static int Lead(int shot) => (shot * 4 + 4) % 6;
        static int Opposite(int shot) => (Lead(shot) + 3) % 6;
        static bool Fires(int i, int shot) => i == Lead(shot) || shot >= 3 && i == Opposite(shot);
        internal bool Charging(int i) => Fires(i, volley);
        internal bool Recoiling(int i) => volley > 0 && Fires(i, volley - 1);
        internal float Until => 1.71f + volley * 2.6f - Age;
        int volley;
        bool marked;

        internal Vector2 Cage(int i)
        {
            float a = i * PI / 3 + Age * (PI / 7.8f);
            return Center + new Vector2(316 * Cos(a), 129 * Sin(a));
        }

        protected override void Attack(Flight f)
        {
            if (Until <= 0)
            {
                var p = Cage(Lead(volley)) + Vector2.down * 42;
                float a = Atan2(-p.x, p.y - 102);
                // Alternating weights stretch out the cage fan as the key joins the fight.
                for (int i = -5; i <= 5; i++)
                {
                    bool heavy = i % 2 == 0;
                    float speed = Pursuing && !heavy ? 218 : 167;
                    f.Fan(p, a + i * .172f, 0, 0, speed, heavy ? Ammo.Rivet : Ammo.Quill);
                }
                // A slow outer arc rolls with the firing cage behind the fast quills.
                for (int side = -1; side <= 1; side += 2)
                    f.Fan(p, a + side, 5, .08f, 117, Ammo.Pincer, accent: Ammo.Quill);
                // After one circuit, the opposite cage fires across the first fan.
                // Leave its center empty so a rider can follow the opening until the key locks.
                if (volley >= 3)
                {
                    var opposite = Cage(Opposite(volley)) + Vector2.down * 42;
                    float cross = Atan2(-opposite.x, opposite.y - 124);
                    for (int i = -3; i <= 3; i++)
                        if (i != 0) f.Fan(opposite, cross + i * .215f, 0, 0, 192, Ammo.Pincer);
                }
                volley++;
                if (Pursuing)
                {
                    Mark = f.Saddle;
                    marked = true;
                }
            }
            if (!marked) return;
            if (Phase < 2) Mark = f.Saddle;
            if (Phase < 2.54f) return;
            f.Fan(Key, Atan2(Mark.x - Key.x, Key.y - Mark.y), 1, .112f, 279, Ammo.Key);
            marked = false;
        }

        protected override void BreakApart(Flight f)
        {
            base.BreakApart(f);
            f.Aviary.Released = f.Time;
            f.Cleared = false;
            for (int i = 0; i < f.Aviary.Cages.Length; i++)
            {
                f.Aviary.Cages[i] = Cage(i);
                f.Wrecks.Add((Cage(i), f.Time + .24f + i * .17f, Machine.CageGun));
            }
        }
    }
}

using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Encounters that pause route travel and expose a single moving or switching weak point.</summary>
    internal abstract class Duel
    {
        internal readonly string Name;
        internal readonly bool Final;
        internal readonly int Maximum;
        internal int Health;
        internal float Age, Hit;
        internal abstract Vector2 Target { get; }
        internal abstract string Cue { get; }
        internal virtual bool Open => true;
        internal abstract Machine Debris { get; }

        protected Duel(string name, bool final, int health)
        {
            Name = name;
            Final = final;
            Maximum = Health = health;
        }

        internal void Tick(Flight f)
        {
            Age += Flight.Step;
            Hit -= Flight.Step;
            Attack(f);
        }

        protected abstract void Attack(Flight f);

        internal virtual bool Intercept(Flight f, Vector2 p)
        {
            if (!Open || (p - Target).sqrMagnitude > 55 * 55) return false;
            return TakeHit(f, p);
        }

        /// <summary>Resolve a confirmed weak-point hit, including the last plate of a multi-target boss.</summary>
        protected bool TakeHit(Flight f, Vector2 p)
        {
            Hit = .07f;
            f.Sparks.Add((p, f.Time, 38, Ammo.Blade));
            if (--Health > 0) return true;
            f.Score += Final ? 5000 : 2000;
            f.Cleared = Final;
            f.Duel = null;
            f.Bullets.Clear();
            BreakApart(f);
            return true;
        }

        protected virtual void BreakApart(Flight f)
        {
            for (int i = -1; i <= 1; i++)
                f.Wrecks.Add((Target + Vector2.right * (i * 88), f.Time + Abs(i) * .1f, Debris));
        }
    }

    internal sealed class DragonPass : Duel
    {
        const float FirstFan = .82f, SecondFan = 1.73f;
        internal DragonPass(bool final) : base(final ? "BONE WYVERN" : "RIBCAGE RIDER", final, final ? 927 : 470) { }
        internal override Machine Debris => Machine.Whelp;
        internal float Phase => Repeat(Age, 4);
        /// <summary>Open the jaw at both fans. Fit one stroke between them and four through the return.</summary>
        internal int BiteFrame
        {
            get
            {
                float elapsed = Repeat(Phase - FirstFan, 4);
                const float interval = SecondFan - FirstFan;
                float strokes = elapsed < interval ? elapsed / interval : 4 * (elapsed - interval) / (4 - interval);
                return RoundToInt(strokes * 16) % 16;
            }
        }
        internal float Side => (int)(Age / 4) % 2 == 0 ? 1 : -1;
        internal override Vector2 Target => At(Age);
        internal Vector2 At(float time) => new(-(Final ? 254 : 392) * Cos(time * PI / 4),
            (Final ? 649 : 751) - (Final ? 78 : 267) * Abs(Sin(time * PI / 4)));
        internal override string Cue => Sweep ? (Phase < 2.5f ? "TAIL WINDUP" : "SWEEP") : Final ? "FANG FAN" : "DIVE";
        internal bool Sweep { get; private set; }
        internal float TailX => Side * Lerp(435, -138, SmoothStep(0, 1, InverseLerp(2.5f, 3.86f, Phase)));
        internal const int Links = 34;
        int beat;

        internal float Bank => Side * 9 * Sin(Phase * PI / 4);
        internal Vector2 BodyAxis => new(-Sin(Bank * Deg2Rad), Cos(Bank * Deg2Rad));

        /// <summary>Catch shots through the wing roots behind the jaw on a bank. The outer wings stay clear.</summary>
        internal override bool Intercept(Flight f, Vector2 p)
        {
            if (base.Intercept(f, p)) return true;
            float radius = Final ? 75 : 64;
            float height = Final ? 60 : 42;
            var offset = p - Target;
            if (offset.sqrMagnitude > (height + radius) * (height + radius)) return false;
            return (offset - BodyAxis * height).sqrMagnitude <= radius * radius && TakeHit(f, p);
        }

        /// <summary>Both drawing and contact follow the same spine. The lower third crosses the lane last.</summary>
        internal Vector2 Joint(int index)
        {
            float t = index / (Links - 1f);
            float bend = Target.x + Side * 282;
            if (t < .27f)
            {
                float arc = t * PI / .54f;
                return Target + new Vector2(Side * 282 * Sin(arc), 128 * Cos(arc));
            }
            float reach = InverseLerp(.27f, 1, t);
            return new Vector2(Lerp(bend, TailX, SmoothStep(0, 1, Min(1, reach * 1.42f))),
                Lerp(Target.y, -12, reach));
        }

        protected override void Attack(Flight f)
        {
            if (Phase < .1f) { beat = 0; Sweep = false; }
            if (beat == 0 && Phase >= FirstFan)
            {
                f.Fan(Target, Side * .43f, (Final ? 5 : 3) + f.Rank, .205f, 168, Ammo.Ember, accent: Ammo.Shell);
                beat++;
            }
            if (beat == 1 && Phase >= SecondFan)
            {
                Sweep = Final && Health <= Maximum / 2;
                f.Fan(Target, -Side * .18f, (Final ? 4 : 2) + f.Rank, .26f, 178, Ammo.Harpoon);
                beat++;
            }
            if (!Sweep || Phase < 2.5f || Phase > 3.9f) return;
            for (int j = 0; j < Links; j++)
                if (f.Touches(Joint(j), 22)) f.Damage();
        }
    }

    internal sealed class Bells : Duel
    {
        internal Bells(bool final) : base(final ? "CATHEDRAL GUARDIAN" : "TWIN GARGOYLES", final, final ? 2640 : 774) { }
        internal override Machine Debris => Machine.Chorister;
        internal const float Entrance = 2.6f, TollAt = 3.48f, EchoAt = 4.37f;
        internal float Clock => Final ? Max(0, Age - Entrance) : Age;
        internal override bool Open => !Final || Age >= Entrance;
        internal bool Unbound => Final && Health <= Maximum / 2;
        internal float Phase => Repeat(Clock, 5.4f);
        internal int Lead => (int)(Clock / 5.4f) % 2 == 0 ? -1 : 1;
        internal int Active => Final ? 0 : Lead;
        internal override Vector2 Target => Tower(Active);
        internal override string Cue => !Open ? "AWAKEN" : Unbound && Phase > TollAt ? "ECHO" :
            Final && Phase > 2.8f ? "GREAT TOLL" : Phase < 1.62f ? "CALL" : "ANSWER";

        /// <summary>Break the wardens first, then tear through the glass from the wing tips to the rose.</summary>
        protected override void BreakApart(Flight f)
        {
            if (!Final) { base.BreakApart(f); return; }
            f.Toll++;
            f.Wrecks.Add((Target, f.Time, Machine.Sanctum));
            for (int i = 0; i < 4; i++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Vector2 p = i == 0 ? Tower(side) : Target + new Vector2(side * (455 - 111 * i), 46 + 32 * i);
                    f.Wrecks.Add((p, f.Time + .16f * i, Machine.Chorister));
                }
            }
            f.Wrecks.Add((Target + Vector2.up * 45, f.Time + .67f, Machine.Cantor));
        }

        /// <summary>The target and muzzle follow the chest through the dive and recoil.</summary>
        internal Vector2 Tower(int side)
        {
            if (side == 0)
            {
                float sway = 64 + 54 * SmoothStep(0, 1, (float)(Maximum / 2 - Health) / 20);
                float lift = SmoothStep(520, 0, Age / Entrance);
                return new Vector2(sway * Sin(Clock * .94f), 459 + lift + 16 * Cos(Clock * 2.1f));
            }
            float windup = Clamp01(1 - Abs(Phase - Strike(side)) / .86f);
            float dive = SmoothStep(0, 1, windup);
            return new Vector2(side * ((Final ? 496 : 224) + 33 * Sin(Age * 2) - 49 * dive),
                (Final ? 510 : 570) + 23 * Cos(Age * 3 + side) - 103 * dive +
                (Final ? SmoothStep(370, 0, Age / 1.6f) : 0));
        }
        internal float Strike(int side) => side == Lead ? .96f : side == 0 ? 1.79f : Final ? 2.62f : 1.98f;
        int beat;

        protected override void Attack(Flight f)
        {
            if (!Open) return;
            if (Phase < .1f) beat = 0;
            if (beat < (Final ? 3 : 2))
            {
                int side = beat == 0 ? Lead : Final && beat == 1 ? 0 : -Lead;
                if (Phase < Strike(side)) return;
                f.Toll++;
                f.Fan(Tower(side), -side * .48f, Final ? (side != 0 ? 2 : 3) : 5, Final ? .28f : .19f, 168, Ammo.Pulse, accent: Ammo.Ember);
                beat++;
            }
            else if (Final && beat == 3 && Phase >= TollAt)
            {
                f.Toll++;
                for (int i = 0; i < 18; i++)
                    f.Fan(Target, (i + .5f) * PI / 9, 0, 0, 126, i % 4 == 0 ? Ammo.Tempest : Ammo.Pulse);
                beat++;
            }
            else if (Unbound && beat == 4 && Phase >= EchoAt)
            {
                // A second, slower toll leaves the centre open as the first ring crosses the saddle.
                f.Toll++;
                beat++;
                for (int i = -9; i <= 9; i++)
                {
                    if (Abs(i) < 2) continue;
                    f.Fan(Target, i * PI / 10, 0, 0, 104, i % 3 == 0 ? Ammo.Tempest : Ammo.Ember);
                }
            }
        }
    }

    internal sealed class Cloudbreaker : Duel
    {
        internal Cloudbreaker() : base("CLOUDBREAKER", false, 284) { }
        internal override Machine Debris => Machine.Escort;
        internal float Phase => Repeat(Age, 5);
        internal float Side => (int)(Age / 5) % 2 == 0 ? -1 : 1;
        internal override bool Open => Phase >= 1;
        internal override string Cue => Open ? "BURST" : "FLASH";
        internal override Vector2 Target => new(Side * (458 - 446 * Sin(Clamp01((Phase - .86f) / 4.14f) * PI)),
            632 + 51 * Sin(Phase * PI * .4f));
        int burst;
        protected override void Attack(Flight f)
        {
            if (!Open) burst = 0;
            else if (burst < 4 && Phase >= 1.44f + burst * .68f)
            {
                // The leading pass shows the sweep. The return fills in its outer lanes.
                f.Fan(Target, -Side * (.45f - .21f * burst), Age < 5 ? 3 : 4, .29f, 209, Ammo.Flare, accent: Ammo.Shell);
                burst++;
            }
        }
    }
}

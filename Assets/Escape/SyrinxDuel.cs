using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>The lens shuts briefly halfway through each sweep. Collision and rendering
    /// share the same segment, including the dark interval when the rider can cross.</summary>
    internal sealed class TempleBeam
    {
        internal Vector2 Lens, End;
        internal float Phase { get; private set; }
        internal bool Warning => Phase >= .12f && Phase < 1;
        internal bool Live => Phase is >= 1 and < 1.89f or >= 2.51f and < 3.4f;
        internal bool Crossing => Phase is >= 1.89f and < 2.51f;

        internal void Sweep(Flight f, Vector2 lens, float phase, int side)
        {
            Lens = lens;
            Phase = phase;
            float x = side * Lerp(-632, 632, InverseLerp(1, 3.4f, phase));
            End = new Vector2(x, -42);
            if (!Live) return;
            Vector2 ray = End - Lens;
            float t = Clamp01(Vector2.Dot(f.Saddle - Lens, ray) / ray.sqrMagnitude);
            if (!f.Touches(Lens + t * ray, 9)) return;
            if (f.Invulnerable <= 0) f.Sparks.Add((f.Saddle, f.Time, 65, Ammo.Barb));
            f.Damage();
        }
    }

    /// <summary>Set the beat in the courtyard before the three voices separate.</summary>
    internal sealed class Sentinel : Duel
    {
        internal Sentinel() : base("TEMPLE SENTINEL", false, 1120) { }
        internal readonly TempleBeam Beam = new();
        internal override Machine Debris => Machine.TempleSentinel;
        internal override bool Open => Age >= 1.2f;
        internal override Vector2 Target => new(85 * Sin(Age * .73f), 555 + 434 * (1 - SmoothStep(0, 1, Age / 1.2f)));
        internal override string Cue => Beam.Crossing ? "CROSS NOW" : Beam.Live ? "BEAM SWEEP" : "HIT THE DRUM";
        internal float Until => 1.6f + volley * 4.25f - Age;
        int volley;

        protected override void Attack(Flight f)
        {
            float beat = Max(0, Age - 1.16f);
            Beam.Sweep(f, Target + Vector2.up * 111, Repeat(beat, 4.25f), (int)(beat / 4.25f) % 2 == 0 ? 1 : -1);
            if (Until > 0) return;
            float offset = volley % 2 == 0 ? .14f : -.08f;
            f.Toll++;
            f.Fan(Target, offset, 12, 2 * PI / 25, 142, Ammo.Tone);
            f.Fan(Target, -offset, 7, 2 * PI / 15, 106, Ammo.Splinter);
            if (++volley > 1) f.Fan(Target, -offset, 4, .36f, 213, Ammo.SunCross);
        }
    }

    /// <summary>Each organ owns its health and its clock. Breaking one never restarts
    /// another's warning and the rider can target any live mask at any time.</summary>
    internal sealed class ThreeCores : Duel
    {
        internal const int Armor = 578;
        internal readonly int[] Plates = { Armor, Armor, Armor };
        internal readonly TempleBeam Beam = new();
        internal Vector2 Mark { get; private set; }
        internal readonly float[] Fired = { -10, -10, -10 };
        readonly float[] next = { 2.6f, 1.75f, 3.42f };
        float clock;
        int sweeps, rings, bursts;
        internal float Tempo { get; private set; } = 1;
        internal float Until(int i) => (next[i] - clock) / Tempo;
        internal bool Marking => Plates[2] > 0 && Until(2) < .74f;
        internal ThreeCores() : base("THE THREE CORES", true, Armor * 3) { }
        internal override bool Open => Age >= 1.35f;
        internal override Machine Debris => Machine.RingCore;
        internal override Vector2 Target => Center(Plates[1] > 0 ? 1 : Plates[0] > 0 ? 0 : 2);
        internal override string Cue => Marking ? "BREAK AIM" : Plates[0] > 0 && Beam.Crossing ? "CROSS NOW" : "SILENCE A CORE";
        internal Vector2 Center(int i) => new((i - 1) * 312, (i == 1 ? 646 : 572) + 435 * (1 - SmoothStep(0, 1, Age / 1.35f)));
        internal Vector2 Port(int i) => Center(i) + Vector2.down * (i == 2 ? 91 : i == 1 ? 47 : 26);

        protected override void Attack(Flight f)
        {
            clock += Flight.Step * Tempo;
            if (Plates[0] > 0)
            {
                if (Until(0) <= 0)
                {
                    Fired[0] = Age;
                    f.Muzzles.Add((Port(0), f.Time, Ammo.Barb));
                    next[0] += 4.8f;
                    sweeps++;
                }
                float phase = sweeps == 0 ? Max(0, clock - 1.6f) : Repeat(clock - next[0] + 1, 4.8f);
                int pass = phase < 1 ? sweeps : sweeps - 1;
                Beam.Sweep(f, Port(0), phase, pass % 2 == 0 ? 1 : -1);
            }
            if (Plates[1] > 0 && Until(1) <= 0)
            {
                f.Toll++;
                f.Fan(Port(1), .164f * ++rings, 13, 2 * PI / 27, 152, Ammo.Tone);
                f.Fan(Port(1), -.135f * rings, 10, 2 * PI / 21, 112, Ammo.Halo);
                if (Tempo > 1) f.Fan(Port(1), -.13f * rings, 5, .32f, 197, Ammo.SunCross);
                next[1] += 2.63f;
                Fired[1] = Age;
            }
            if (Plates[2] == 0) return;
            if (Until(2) > .44f) Mark = f.Saddle;
            if (Until(2) > 0) return;
            for (int i = -1; i <= 1; i++)
            {
                var p = Port(2) + new Vector2(20 * i, i == 0 ? 27 : 0);
                Vector2 to = Mark - p;
                f.Fan(p, Atan2(to.x, -to.y) + i * .13f, 0, 0, 307 - 42 * Abs(i), Ammo.Splinter);
            }
            // The spread stays on the burst core. Losing it removes this threat in every kill order.
            var muzzle = Port(2);
            float angle = Atan2(Mark.x - muzzle.x, muzzle.y - Mark.y);
            for (int side = -1; side <= 1; side += 2)
                f.Fan(muzzle, angle + side * .94f, 4, .093f, 164, Ammo.Splinter);
            next[2] += ++bursts % 2 == 0 ? 2.41f : .39f;
            Fired[2] = Age;
        }

        internal override bool Intercept(Flight f, Vector2 p)
        {
            if (!Open) return false;
            for (int i = 0; i < Plates.Length; i++)
            {
                if (Plates[i] == 0 || (p - Center(i)).sqrMagnitude > 79 * 79) continue;
                if (--Plates[i] == 0)
                {
                    f.Wrecks.Add((Center(i), f.Time, Machine.BeamCore + i));
                    if (Health > 1) Tempo += .19f;
                    if (i == 0) Beam.Sweep(f, Port(0), 0, 1);
                }
                return TakeHit(f, p);
            }
            return false;
        }

        protected override void BreakApart(Flight f)
        {
            foreach (int side in new[] { -1, 1 })
                f.Wrecks.Add((Center(1) + Vector2.right * (side * 155), f.Time + .18f, Debris));
        }
    }
}

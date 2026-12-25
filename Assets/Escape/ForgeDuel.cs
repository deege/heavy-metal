using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>The ram contacts the anvil on frame eight. Only the raised part of the stroke exposes the governor.</summary>
    internal sealed class Press : Duel
    {
        internal Press() : base("STAMPING PRESS", false, 706) { }
        internal override Machine Debris => Machine.StampingPress;
        internal Vector2 Center => new(0, 556 + 420 * (1 - SmoothStep(0, 1, Age)));
        internal override Vector2 Target => Center + Vector2.up * 131;
        internal Vector2 Anvil => Center + Vector2.down * 96;
        internal float Phase => Repeat(Age, 3.2f);
        internal int Frame => (int)(Phase * 5) % 16;
        internal override bool Open => Age >= 1 && Phase is < .85f or > 2.1f;
        internal override string Cue => Age < 1 ? "THE PRESS" : Open ? "HIT THE LENS" : Phase < 1.6f ? "STAND CLEAR" : "IMPACT";
        int strokes;
        internal float Gap => strokes % 2 == 0 ? -.32f : .32f;

        protected override void Attack(Flight f)
        {
            // A second, slower wave of cinders follows the strike through the same opening.
            if (Phase >= 1.94f && Phase - Flight.Step < 1.94f)
                for (int side = -1; side <= 1; side += 2)
                    f.Fan(Anvil, -Gap + side * .87f, 4, .13f, 155, Ammo.Ember);
            if (Age < 1.6f + strokes * 3.2f) return;
            f.Sparks.Add((Anvil, f.Time, 128, Ammo.Bomb));
            for (int i = -8; i <= 8; i++)
            {
                float a = .16f * i;
                if (Abs(a - Gap) < .18f) continue;
                f.Fan(Anvil, a, 0, 0, strokes < 2 || i % 3 == 0 ? 176 : 216, i % 3 == 0 ? Ammo.Shell : Ammo.Flare);
            }
            strokes++;
        }
    }

    /// <summary>Each hoist locks its direction and furnace positions before release. At low health it brakes and reverses.</summary>
    internal sealed class Smith : Duel
    {
        internal Smith() : base("THE FORGEMASTER", true, 1910) { }
        internal override Machine Debris => Machine.Forgemaster;
        internal override bool Open => Age >= 1.5f;
        internal Vector2 Center => new(168 * Sin(Age * .48f) - 27, 531 + 420 * (1 - SmoothStep(0, 1, Age / 1.5f)));
        // Projected visor and hammer relative to the frame centre and visor respectively at 474 units.
        static readonly Vector4[] Sockets =
        {
            new(25,126,-133,-265), new(33,113,-160,-253), new(40,103,-183,-236), new(45,97,-197,-222),
            new(46,97,-199,-220), new(45,102,-190,-230), new(40,112,-170,-249), new(34,125,-143,-268),
            new(27,138,-115,-278), new(20,150,-93,-278), new(15,159,-81,-269), new(11,164,-76,-259),
            new(10,164,-78,-254), new(10,159,-82,-256), new(13,151,-92,-263), new(18,139,-109,-268)
        };
        /// <summary>Hold the hammer high, then accelerate to the impact pose at the volley.</summary>
        internal int Frame => Open && Phase is >= 4.25f and < 5.25f
            ? 4 + RoundToInt(4 * InverseLerp(4.53f, 4.85f, Phase) + 4 * InverseLerp(4.85f, 5.25f, Phase))
            : (int)(Age * 8 + 6) % 16;
        internal override Vector2 Target => Center + new Vector2(Sockets[Frame].x, Sockets[Frame].y);
        internal Vector2 Hammer => Target + new Vector2(Sockets[Frame].z, Sockets[Frame].w);
        internal float Phase => Repeat(Age - 1.5f, 6);
        internal bool Return { get; private set; }
        internal bool Braking => Return && Phase is >= 2.65f and < 3.46f;
        internal bool Hot => Open && Phase is >= 1.05f and < 5;
        internal int Side { get; private set; } = -1;
        internal override string Cue => !Open ? "CHAIN VAULT" : Braking ? "REVERSAL" :
            Phase < 1.05f ? "DUCK THE CHAIN" : Venting ? "FURNACES" : Hot ? "CHAIN SWEEP" : "HAMMER";
        internal bool Venting => Open && Phase is >= 1.65f and < 2.66f;
        const int VentPitch = 212, VentOffset = VentPitch / 4;
        // Brake between the two centre vents, leaving an equally wide escape on either side.
        const int BrakeX = VentOffset - VentPitch / 2;
        internal int Vent(int index) => (index * VentPitch + VentOffset) * Side;
        int cycle = -1;
        float furnace, hammer;

        /// <summary>The hanging end follows the crane with a slight lag. Rendering and contact use the same segment.</summary>
        internal Vector2 Weight
        {
            get
            {
                float x = SmoothStep(442, -442, InverseLerp(1.05f, 5, Phase));
                if (Return)
                    x = Phase < 2.65f ? SmoothStep(442, BrakeX, InverseLerp(1.05f, 2.65f, Phase))
                        : SmoothStep(BrakeX, 442, InverseLerp(3.46f, 5, Phase));
                // The return stroke lifts clear of the starting lane as the brake releases.
                float low = Return ? SmoothStep(135, 186, InverseLerp(3.46f, 3.84f, Phase)) : 186;
                return new Vector2(x * Side, low + 65 * Pow(x / 442, 2));
            }
        }

        internal Vector2 Hook => new(Weight.x * 1.15f, 759);
        internal bool Strikes(Vector2 point)
        {
            var span = Hook - Weight;
            var near = Weight + span * Clamp01(Vector2.Dot(point - Weight, span) / span.sqrMagnitude);
            return Hot && ((near - point).sqrMagnitude < 21 * 21 || (Weight - point).sqrMagnitude < 38 * 38);
        }

        protected override void Attack(Flight f)
        {
            if (!Open) return;
            int pass = (int)((Age - 1.5f) / 6);
            if (pass != cycle)
            {
                if (cycle >= 0 && !Return) Side = -Side;
                cycle = pass;
                Return = Health <= Maximum / 2;
                furnace = Age + 2.66f;
                hammer = Age + 4.85f;
            }
            if (Strikes(f.Saddle) && f.Invulnerable <= 0)
            {
                f.Sparks.Add((f.Saddle, f.Time, 72, Ammo.Shell));
                f.Damage();
            }
            // Slag rolls off the moving links in three pulses before the hammer drops.
            for (int beat = 0; beat < 3; beat++)
            {
                float at = .44f + 1.68f * beat;
                if (Phase < at || Phase - Flight.Step >= at) continue;
                for (int side = -1; side <= 1; side += 2)
                    f.Fan(Center + new Vector2(132 * side, 23), side * .77f + Side * .12f * (beat - 1),
                        6, .096f, 146 + 20 * beat, Ammo.Ember, accent: Ammo.Flare);
            }
            if (Age >= furnace)
            {
                furnace = float.PositiveInfinity;
                for (int i = -2; i <= 2; i++)
                    f.Fan(new Vector2(Vent(i), 17), PI, 0, 0, 209, Ammo.Shell);
            }
            if (Age < hammer) return;
            hammer = float.PositiveInfinity;
            var p = Hammer;
            f.Sparks.Add((p, f.Time, 115, Ammo.Bomb));
            f.Fan(p, Atan2(f.Saddle.x - p.x, p.y - f.Saddle.y), 3, .28f, 165, Ammo.Flare, accent: Ammo.Shell);
        }
    }
}

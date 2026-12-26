using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        /// <summary>Raised structures catch a smaller offset, sharper shadow than the ravine floor.</summary>
        void FlightWake(Flight f)
        {
            var feel = f.Feel;
            float ground = f.Chapter is 4 or 10 ? .12f : .36f;
            if (f.Chapter == 1)
                foreach (var b in f.Ground.Bridges)
                    ground = Max(ground, 1 - InverseLerp(64, 165, Abs(Vector2.Dot(f.RiderCenter - b.Center, b.Up))));
            if (f.Ground.Target != null)
                ground = Max(ground, .78f * (1 - InverseLerp(45, 225, Vector2.Distance(f.RiderCenter, f.Ground.Target.Position))));
            float stroke = Repeat(f.Time * Flight.RiderFps / Flight.WingbeatFrames, 1);
            float height = 1 - ground + .055f * Sin(stroke * 2 * PI);
            float width = 184 - height * 39;
            Draw(rider[f.Frame], f.RiderCenter + new Vector2(7, -11) + new Vector2(22, -46) * height,
                width, width * 168 / 232, new Color(0, 0, 0, .2f + ground * .43f));

            var tint = f.Chapter switch
            {
                1 or 6 => new Color(1, .46f, .11f),
                7 => new Color(.73f, .88f, .32f),
                2 or 5 => new Color(.9f, .74f, .57f),
                _ => new Color(.58f, .81f, 1)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                var last = f.Wingtip(side);
                for (int i = 0; i < feel.Wake.Length; i++)
                {
                    var point = feel.Wake[(feel.Head + feel.Wake.Length - i) % feel.Wake.Length];
                    float age = f.Time - point.born;
                    if (point.born == 0 || age > .21f) break;
                    var p = (side < 0 ? point.left : point.right) + new Vector2(side * age * 48, -age * 310);
                    float alpha = Max(.26f * Abs(feel.Lean.x), feel.Turn) * (1 - i / 8f);
                    if (alpha > .04f) Stroke(last, p, 3, new Color(.58f,.9f,1,.68f * alpha));
                    last = p;
                }
                // A small curl of condensation rolls off at the bottom of each stroke.
                float curl = Repeat(stroke - .63f, 1);
                if (curl < .53f)
                {
                    var edge = feel.Wake[(feel.Head + 8 - Min(7, (int)(curl * 23))) % 8];
                    Vector2 anchor = side < 0 ? edge.left : edge.right;
                    if (edge.born > 0 && f.Time - edge.born < .22f)
                    {
                        var center = anchor + new Vector2(side * 32, -145) * curl;
                        Vector2 prev = center;
                        for (int j = 1; j <= 8; j++)
                        {
                            float a = j * .86f - curl * 8;
                            var p = center + new Vector2(side * Cos(a), Sin(a)) * (j * (1 + curl * 4));
                            Stroke(prev, p, 2, new Color(.68f,.87f,1,.34f * (1 - curl / .53f)));
                            prev = p;
                        }
                    }
                }
                for (int j = 0; j < 5; j++)
                {
                    float u = Repeat(stroke + j * .196f + side * .07f, 1);
                    var p = f.RiderCenter - feel.Lean * (64 * u) + new Vector2(side * (26 + 96 * u), -135 * u + 13 * Sin(j * 8 + u * 6));
                    tint.a = Sin(PI * u) * .56f;
                    if (f.Chapter is 3 or 4 or 9 or 10) Draw(mist, p, 66, 31, tint, side * u * 60);
                    else Draw(shard, p, f.Chapter == 7 ? 6 : 3, 6 + j, tint, side * (j * 72 + u * 310));
                }
            }
        }

        /// <summary>Secondary locks trail the turn while light rolls across the bracer and boot plates.</summary>
        void RiderMotion(Flight f)
        {
            var lean = f.Feel.Lean;
            if (lean.sqrMagnitude < .001f || f.Invulnerable > 0) return;
            Vector2 root = f.RiderCenter + Vector2.up * 12;
            for (int side = -1; side <= 1; side += 2)
            {
                var last = root;
                for (int i = 1; i <= 6; i++)
                {
                    float t = i / 6f;
                    var p = root + new Vector2(side * 4 + 3 * Sin(f.Time * 14 - i), -i * 4) - lean * (14 * t * t);
                    Stroke(last, p, 5 - t * 3, side < 0 ? new Color(.9f,.14f,.035f) : new Color(1,.39f,.06f));
                    last = p;
                }
                if (!f.Feel.Flashes) continue;
                float glint = Clamp01(f.Feel.Turn + .3f * Abs(lean.y));
                var boot = f.RiderCenter + new Vector2(side * 18 - lean.x * 2, -8 + 4 * lean.y);
                Draw(flash, boot, 12, 8, new Color(.83f,.94f,1, glint), side * 26);
            }
            if (f.Feel.Flashes) Draw(shard, f.Tip - new Vector2(-2, 26 + 3 * lean.y), 4, 9,
                new Color(.86f,.95f,1, Clamp01(lean.magnitude)), lean.x * 25);
        }

        void Stroke(Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude > .25f) Draw(shard, (a + b) * .5f, width, d.magnitude * 1.42f, tint, Atan2(-d.x, d.y) * Rad2Deg);
        }

        /// <summary>Carry a collected gem into the blade and kick light back to the hilt without displacing the muzzle.</summary>
        void SwordEnergy(Flight f)
        {
            Vector2 tip = f.Tip, grip = tip - Vector2.up * 21;
            float age = f.Time - f.PowerChangedAt;
            if (age < .54f && !f.PowerDropped)
            {
                float t = Clamp01(age / .24f);
                var p = Vector2.Lerp(f.CollectedAt, grip, t * t);
                if (t < 1) Draw(gem, p, 36 - 22 * t, 32 - 20 * t);
                p = Vector2.Lerp(p, tip, InverseLerp(.24f, .37f, age));
                float radius = 36 + 138 * SmoothStep(0, 1, age / .54f);
                Draw(halo, p, 68, 68, new Color(.1f, 1, .84f, 1 - age / .54f));
                Draw(ring, f.RiderCenter, radius, radius, new Color(.3f, 1, .76f, .64f * (1 - age / .54f)));
            }
            if (age < .38f && f.PowerDropped)
            {
                for (int i = 0; i < 11; i++)
                {
                    var d = new Vector2(Sin(i * 2.4f), Cos(i * 2.4f));
                    var p = grip + d * (age * (180 + i * 9)) - Vector2.up * (390 * age * age);
                    Draw(shard, p, 5, 16, new Color(.43f, .87f, 1, 1 - age / .38f), i * 137 + age * 480);
                }
            }
            if (f.Flash > 0 && f.Feel.Flashes)
            {
                float t = f.Flash / Flight.FlashDuration;
                Draw(halo, Vector2.Lerp(grip, tip, t), 31, 35, new Color(.08f,.76f,1,.65f*t));
                if (f.ChargedShot) Draw(flash, tip, 117, 88, new Color(.72f,1,1,t), 24);
            }
            if (f.Power != Flight.MaxPower) return;
            for (int side = -1; side <= 1; side += 2)
            {
                var start = f.RiderCenter + new Vector2(side * 22, 0);
                var end = f.Wingtip(side);
                var last = start;
                for (int i = 1; i <= 7; i++)
                {
                    float u = i / 7f;
                    var p = Vector2.Lerp(start, end, u);
                    p.y += Sin(PI * u) * (7 + 4 * Sin(i * 23 + f.Time * 30));
                    Stroke(last, p, 3, new Color(.22f,.87f,1,.75f));
                    last = p;
                }
                Draw(halo, end, 24, 24, new Color(.38f,.92f,1,.77f));
            }
        }
    }
}

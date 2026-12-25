using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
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
                float t = f.Flash / .058f;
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

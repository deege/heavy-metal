using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite screenTone = Paint(384, (x, y, r) =>
        {
            var cell = new Vector2(Repeat(18 * (x + y), 1) - .5f, Repeat(18 * (x - y), 1) - .5f);
            return cell.magnitude < .53f * (1 - r) ? Color.white : Color.clear;
        });

        readonly Sprite tornEdge = Paint(256, (x, y, r) =>
        {
            float depth = Max(Abs(x), Abs(y));
            float tear = Sin(73 * x + 98 * y) * Sin(154 * y - 82 * x);
            return new Color(1,1,1, InverseLerp(.79f, 1, depth + tear * .06f));
        });

        internal Sprite RiderPanel(int pose) => rider[pose];

        /// <summary>Ink beneath the combat layer. Never cover the saddle, an active round or a warning.</summary>
        void ImpactInk(Flight f)
        {
            var fx = f.Feel;
            if (!fx.Flashes) return;
            float hurt = (Flight.Invulnerability - f.Invulnerable) / .28f;
            if (hurt < 1)
            {
                var center = new Vector2(0, 400);
                Draw(tornEdge, center, 1280, 800, new Color(.88f,.02f,.06f,.84f * (1 - hurt)));
                Draw(tornEdge, center, 1350, 850, new Color(.03f,.01f,.05f,1 - hurt));
            }
            float death = f.Time - fx.Victory;
            bool finish = fx.Explodes && death < .84f;
            float age = finish ? Repeat(death, FlightFeedback.Detonation) : fx.ImpactAge(f.Time);
            if (age >= .27f || !finish && fx.Strength < .8f) return;
            var at = finish ? fx.Core : fx.Origin;
            float a = 1 - age / .27f;
            if (finish) Draw(screenTone, at, 1080, 1080, new Color(.03f, .01f, .06f, a), 12);
            float extent = finish ? 228 : 103;
            var ink = new Color(.04f, .02f, .08f, .83f * a);
            var paper = new Color(1, .86f, .59f, .86f * a);
            for (int i = 0; i < 13; i++)
            {
                float angle = i * 2 * PI / 13 + .09f * Sin(i * 4);
                var dir = new Vector2(Cos(angle), Sin(angle));
                float length = extent * (1.2f - .36f * a + .31f * Sin(i * 23));
                Stroke(at, at + dir * length, extent * .27f, ink);
                Stroke(at, at + dir * (length * .9f), extent * .18f, paper);
                if (finish || i % 2 == 0)
                {
                    float start = length + 45 + age * 410;
                    Stroke(at + dir * start, at + dir * (start + length * 2), 8, ink);
                    Stroke(at + dir * start, at + dir * (start + length * 1.7f), 3, paper);
                }
            }
        }
    }
}

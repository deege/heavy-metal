using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightFeedback
    {
        object encounter;
        internal float Arrival = -10, Break = -10, Victory = -10;
        internal float TrailingHealth, Health, LastDamage;
        internal bool Final, Explodes;
        internal Vector2 Core;
        internal bool Fighting => encounter != null;
        internal const float Detonation = .55f;

        /// <summary>Track presentation across all three boss systems without changing their attack clocks.</summary>
        void ObserveBoss(Flight f)
        {
            var sea = f.Coast?.Boss;
            object current = (object)f.Duel ?? (object)sea ?? f.Boss;
            if (current == null)
            {
                if (Fighting)
                {
                    Explodes = encounter is not Pursuit;
                    Victory = f.Time;
                    Stop = Final ? .05f : .038f;
                    encounter = null;
                }
                return;
            }
            Core = f.Duel?.Target ?? sea?.Center ?? f.Boss.Center;
            if (current != encounter)
            {
                encounter = current;
                Final = f.Duel?.Final ?? (sea != null || f.Boss.Gate);
                Arrival = f.Time;
                TrailingHealth = Health = 1;
                Break = Victory = -10;
                Pulse(.36f, .17f);
            }
            float ratio = (float)(f.Duel?.Health ?? sea?.Health ?? f.Boss.Health) /
                (f.Duel?.Maximum ?? sea?.Maximum ?? f.Boss.MaxHealth);
            if (ratio < Health)
            {
                LastDamage = f.Time;
                if (Health > 2f / 3 && ratio <= 2f / 3 || Health > 1f / 3 && ratio <= 1f / 3)
                {
                    Break = f.Time;
                    Pulse(.56f, .095f);
                }
            }
            Health = ratio;
            // Limit the held portion even during continuous fire.
            TrailingHealth = Min(Health + .055f, MoveTowards(TrailingHealth, Health,
                f.Time - LastDamage < .3f ? 0 : (f.Time - through) * .14f));
        }
    }

    internal sealed partial class FlightView
    {
        struct Silhouette
        {
            internal Sprite Image;
            internal Vector2 Point;
            internal float W, H, Angle;
        }

        readonly Silhouette[] fleeing = new Silhouette[8];
        readonly Vector2[] dissolving = new Vector2[96];
        int survivors, dissolved;
        bool recording;
        Silhouette figure;
        internal Sprite Portrait { get; private set; }

        /// <summary>Freeze the last rendered escorts and projectile positions only as harmless afterimages.</summary>
        void EncounterBackdrop(Flight f)
        {
            var fx = f.Feel;
            float entry = f.Time - fx.Arrival;
            if (fx.Fighting)
            {
                dissolved = 0;
                int stride = Max(1, CeilToInt((float)f.Bullets.Count / dissolving.Length));
                for (int i = 0; i < f.Bullets.Count; i += stride)
                    dissolving[dissolved++] = f.Bullets[i].Position;
                if (entry >= .65f) return;
                for (int i = 0; i < survivors; i++)
                {
                    var s = fleeing[i];
                    float side = Sign(s.Point.x);
                    var p = s.Point + new Vector2(side * 1560, 290) * entry;
                    Draw(s.Image, p, s.W, s.H, new Color(.49f,.48f,.56f,.68f * (1 - entry / .65f)), -side * 55);
                }
                return;
            }
            survivors = 0;
            Portrait = null;
            float age = f.Time - fx.Victory;
            if (age >= 1.08f) return;
            for (int i = 0; i < dissolved; i++)
            {
                Vector2 delta = dissolving[i] - fx.Core;
                float t = (age - delta.magnitude / 1650) * 4;
                if (t >= 1) continue;
                var dir = delta.normalized;
                var p = dissolving[i] + dir * (Max(0, t) * 46);
                Stroke(p, p + dir * (t < 0 ? 6 : 21), 4, new Color(.56f, .94f, 1, t < 0 ? .44f : 1 - t));
            }
            if (!fx.Explodes) return;
            for (int i = 0; i <= 6; i++)
            {
                bool peak = i == 6;
                float t = (age - (peak ? FlightFeedback.Detonation : i * .083f)) / (peak ? .51f : .34f);
                if (t < 0 || t >= 1) continue;
                var p = fx.Core + (peak ? Vector2.zero : new Vector2(Cos(i * 2.4f) * 89, Sin(i * 2.4f) * 53));
                float size = (peak ? 368 : 110) * (.56f + t) * (fx.Final ? 1 : .74f);
                Draw(fireball[(int)(t * fireball.Length)], p, size, size, new Color(1,1,1,1 - t*t), i * 71);
                if (peak) Draw(ring, p, size * 1.5f, size * 1.5f, new Color(1,.75f,.38f,1 - t));
            }
        }

        void BossWear(Flight f)
        {
            var fx = f.Feel;
            if (!fx.Fighting) return;
            if (figure.Image != null) Portrait = figure.Image;
            float t = (f.Time - fx.Break) / .58f;
            if (t < 1)
            {
                for (int i = 0; i < 8; i++)
                {
                    var p = fx.Core + new Vector2(Cos(i * 2.4f), Sin(i * 2.4f) - .72f * t) * (30 + 124 * t);
                    Draw(pieces[(int)(i % 2 == 0 ? Part.Vent : Part.Bolt)], p, 36, 36,
                        new Color(1,1,1,1 - t), i * 74 + 392 * t);
                }
                Draw(ring, fx.Core, 190 * t, 190 * t, new Color(1,.63f,.22f,1 - t));
            }
            int cracks = fx.Health > 2f / 3 ? 0 : fx.Health > 1f / 3 ? 1 : 2;
            for (int i = 0; i < cracks; i++)
            {
                var p = fx.Core + new Vector2(i == 0 ? 38 : -32, 25);
                float u = Repeat(f.Time * 1.8f + i * .42f, 1);
                Draw(soot, p + Vector2.up * (54 * u), 42 + u * 38, 52 + u * 42, new Color(1,1,1,.76f * (1-u)));
                Draw(halo, p, 37, 37, new Color(1,.34f,.08f,.7f));
                if (u > .42f) continue;
                Vector2 bend = p + new Vector2(9 * Sin(u * 22), 15);
                Stroke(p, bend, 3, Color.yellow);
                Stroke(bend, p + new Vector2(4, 27 + u * 24), 2, Color.white);
            }
        }
    }
}

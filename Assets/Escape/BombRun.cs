using UnityEngine;

namespace WingRiot
{
    /// <summary>World positions stay fixed to the scrolling floor, including the bomb's impact point.</summary>
    internal sealed class BombRun
    {
        internal sealed class Depot
        {
            internal readonly Vector2 World;
            internal bool Wrecked;
            internal float Ignited;

            internal Depot(float x, float y) => World = new Vector2(x, y);
        }

        internal const float Speed = 50, GateY = Flight.GateAt * Speed;
        internal static readonly string[] Rooms =
        {
            "Cellblock", "Armory", "Spillway", "Intake", "Tribunal", "BrokenSpan", "TimberYard", "Battery",
            "Gorge", "CrystalMine", "Ossuary", "Chapel", "Smelter", "BoilerHall", "CinderRift", "Lift", "Foundry"
        };

        internal readonly Depot[] Depots =
        {
            new(-176, 462), new(198, 648), new(60, 982), new(-240, 1170), new(245, 1350),
            new(-90, 1515), new(206, 1700), new(-210, 1850), new(0, 2020),
            new(-239, 2180), new(135, 2310), new(225, 2630), new(-164, 2900),
            new(30, 3280), new(228, 3510), new(-195, 3800),
            // These positions match the timber, grating and rail decks in PrisonDistricts.blend.
            new(260, 4930), new(-245, 5170), new(105, 5440),
            new(-160, 5690), new(165, 5910), new(-30, 6140),
            new(-210, 7330), new(0, 7530), new(210, 7730), new(-220, 7900),
            new(120, 8160), new(-180, 8410), new(215, 8650),
            new(-210, 8950), new(144, 9210), new(-212, 9490),
            new(170, 9780), new(-170, 10070), new(90, 10290),
            new(-195, 10540), new(25, 10740), new(201, 10940),
            new(175, 12140), new(-195, 12360), new(0, 12530)
        };

        internal const float Duration = .42f;
        internal float Scroll { get; private set; }
        internal float Remaining { get; private set; }
        internal Vector2 Launch { get; private set; }
        internal Vector2 Impact => OnScreen(destination);
        internal Depot Target { get; private set; }
        Vector2 destination;
        float reload;

        internal Vector2 OnScreen(Vector2 point) => point - Vector2.up * Scroll;

        /// <summary>One 800-unit room takes 16 seconds of travel. Bosses stop the route clock.</summary>
        internal void Tick(Flight level, float route, bool bomb)
        {
            Scroll = Mathf.Min(route * Speed, GateY);
            Target = null;
            reload -= Flight.Step;
            if (Remaining > 0)
            {
                Remaining -= Flight.Step;
                if (Remaining <= 0) Detonate(level);
                return;
            }
            if (level.Boss != null || reload > 0) return;

            Vector2 aim = level.Saddle + Vector2.up * 165;
            float closest = float.PositiveInfinity;
            foreach (var depot in Depots)
            {
                Vector2 delta = OnScreen(depot.World) - aim;
                if (depot.Wrecked || Mathf.Abs(delta.x) > 90 || Mathf.Abs(delta.y) > 145 ||
                    delta.sqrMagnitude >= closest) continue;
                Target = depot;
                closest = delta.sqrMagnitude;
            }
            if (!bomb) return;
            Launch = level.RiderCenter;
            level.Muzzles.Add((Launch, level.Time, Ammo.Bomb));
            destination = Target?.World ?? aim + Vector2.up * Scroll;
            Remaining = Duration;
            reload = .72f;
        }

        void Detonate(Flight level)
        {
            bool hit = false;
            foreach (var depot in Depots)
            {
                if (depot.Wrecked || (depot.World - destination).sqrMagnitude > 72 * 72) continue;
                depot.Wrecked = true;
                depot.Ignited = level.Time;
                level.Wrecks.Add((depot.World, level.Time, Machine.Depot));
                level.Score += 250;
                hit = true;
            }
            level.Sparks.Add((Impact, level.Time, hit ? 96 : 40, Ammo.Bomb));
        }
    }
}

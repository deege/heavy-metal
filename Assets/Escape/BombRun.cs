using UnityEngine;

namespace WingRiot
{
    /// <summary>Targeting and blast damage use projected positions so patrols can move above the floor.</summary>
    internal sealed class BombRun
    {
        internal abstract class GroundTarget
        {
            internal Vector2 Position;
            internal bool Wrecked;
            internal float Ignited;
        }

        internal class Depot : GroundTarget
        {
            internal readonly Vector2 World;
            internal Depot(float x, float y) => Position = World = new Vector2(x, y);
        }

        internal static bool IsPowder(Machine type) => type is Machine.Wagon or Machine.FuseCart or Machine.PowderTrain;

        /// <summary>Ground batteries hold fire during duels to keep the arena clear of patrol volleys.</summary>
        internal abstract class Post : Depot
        {
            internal readonly Machine Type;
            internal const float Period = 3.2f, Warning = .8f;
            internal float Countdown = 1.6f;
            internal bool Active => !Wrecked && Position.y <= 668 && Position.y >= 335;
            internal abstract Vector2 Muzzle { get; }

            protected Post(Machine type, float x, float y) : base(x, y) => Type = type;

            internal void Defend(Flight f)
            {
                // The ballista still points at the rider as it enters and leaves firing range.
                if ((Type == Machine.Rampart || this is RailPost) && !Active) Track(f);
                if (!Active || f.Duel != null || IsPowder(Type)) return;
                if (Countdown > Warning) Track(f);
                Countdown -= Flight.Step;
                if (Countdown > 0) return;
                Countdown += Period;
                if (Muzzle.y - f.Saddle.y < 100) return;
                int before = f.Bullets.Count;
                Fire(f);
                if (f.Bullets.Count > before) f.Volley?.Invoke(this);
            }

            /// <summary>Update the aim until the warning begins, then hold it through release.</summary>
            protected virtual void Track(Flight f) { }
            protected abstract void Fire(Flight f);
        }

        internal readonly BridgePatrol[] Bridges =
        {
            new(889, 6), new(5050, -6), new(6950, -4), new(8040, -5), new(8535, 7), new(14480, -7)
        };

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
        internal const float KegRadius = 176;
        internal float Scroll { get; private set; }
        internal float Remaining { get; private set; }
        internal Vector2 Launch { get; private set; }
        internal Vector2 Impact { get; private set; }
        internal GroundTarget Target { get; private set; }
        Vector2 destination;
        float reload;

        internal Vector2 OnScreen(Vector2 point) => point - Vector2.up * Scroll;

        /// <summary>One 800-unit room takes 16 seconds of travel. Bosses stop the route clock.</summary>
        internal void Tick(Flight level, float route, bool bomb)
        {
            if (level.Sites != null)
            {
                Scroll = route * Speed;
                foreach (var site in level.Sites) site.Position = OnScreen(site.World);
            }
            else if (level.Coast != null) Scroll = route * Speed;
            else MovePrison(level, route);
            reload -= Flight.Step;
            if (Remaining > 0)
            {
                Impact = Target?.Position ?? OnScreen(destination);
                Remaining -= Flight.Step;
                if (Remaining <= 0) Detonate(level);
            }
            else
            {
                Target = null;
                if (level.Boss == null && reload <= 0) Acquire(level, bomb);
            }
            if (level.Sites != null)
                foreach (var site in level.Sites)
                    if (site is Post post) post.Defend(level);
            if (level.Chapter == 1)
                foreach (var bridge in Bridges) bridge.ReturnFire(level);
        }

        void MovePrison(Flight level, float route)
        {
            Scroll = Mathf.Min(route * Speed, GateY);
            foreach (var depot in Depots) depot.Position = OnScreen(depot.World);
            foreach (var bridge in Bridges) bridge.Move(level);
        }

        /// <summary>Choose the nearest eligible target in the same window as the original barrel lock.</summary>
        void Acquire(Flight level, bool bomb)
        {
            Vector2 aim = level.Saddle + Vector2.up * 165;
            float closest = float.PositiveInfinity;
            void Consider(GroundTarget candidate)
            {
                Vector2 delta = candidate.Position - aim;
                if (candidate.Wrecked || Mathf.Abs(delta.x) > 90 || Mathf.Abs(delta.y) > 145 ||
                    delta.sqrMagnitude >= closest) return;
                Target = candidate;
                closest = delta.sqrMagnitude;
            }
            if (level.Sites != null)
            {
                foreach (var site in level.Sites) Consider(site);
            }
            else if (level.Coast != null)
            {
                foreach (var guard in level.Guards)
                    if (guard.Surface && !guard.Submerged) Consider(guard);
                if (level.Coast.Boss != null)
                    foreach (var mount in level.Coast.Boss.Mounts) Consider(mount);
            }
            else
            {
                foreach (var depot in Depots) Consider(depot);
                foreach (var bridge in Bridges)
                    foreach (var guard in bridge.Guards) Consider(guard);
            }
            if (!bomb) return;
            Launch = level.RiderCenter;
            level.Muzzles.Add((Launch, level.Time, Ammo.Bomb));
            destination = aim + Vector2.up * Scroll;
            Impact = Target?.Position ?? aim;
            Remaining = Duration;
            reload = .72f;
        }

        void Detonate(Flight level)
        {
            const float radius = 72;
            Target = null;
            bool hit = level.Coast != null ? level.Coast.Bomb(level, Impact, radius) : HitPrison(level, radius);
            level.Sparks.Add((Impact, level.Time, hit ? 96 : 40, Ammo.Bomb));
        }

        bool HitPrison(Flight level, float radius)
        {
            bool hit = false;
            foreach (var depot in level.Sites ?? Depots)
            {
                if (depot.Wrecked || (depot.Position - Impact).sqrMagnitude > radius * radius) continue;
                Wreck(level, depot);
                if (depot is not Post post || IsPowder(post.Type)) IgnitePowder(level, depot.Position);
                hit = true;
            }
            if (level.Sites == null) hit |= HitPatrols(level, Impact, radius);
            return hit;
        }

        static void Wreck(Flight level, Depot depot, float delay = 0)
        {
            depot.Wrecked = true;
            depot.Ignited = level.Time;
            level.Wrecks.Add((depot.World, level.Time + delay, depot is Post post ? post.Type : Machine.Depot));
            level.Score += 250;
        }

        /// <summary>The secondary blast reaches across flight and ground layers from the keg, even on a glancing bomb hit.</summary>
        void IgnitePowder(Flight level, Vector2 center)
        {
            for (int i = level.Guards.Count - 1; i >= 0; i--)
            {
                var guard = level.Guards[i];
                if ((guard.Position - center).sqrMagnitude > KegRadius * KegRadius) continue;
                level.HitGuard(guard, 4, .05f + Vector2.Distance(guard.Position, center) * .00065f);
            }
            if (level.Sites == null) HitPatrols(level, center, KegRadius);
            else
                foreach (var site in level.Sites)
                    if (site is Post && !site.Wrecked && (site.Position - center).sqrMagnitude <= KegRadius * KegRadius)
                        Wreck(level, site, .05f + Vector2.Distance(site.Position, center) * .00065f);
        }

        bool HitPatrols(Flight level, Vector2 center, float radius)
        {
            bool hit = false;
            foreach (var bridge in Bridges)
            foreach (var guard in bridge.Guards)
            {
                if (guard.Wrecked || (guard.Position - center).sqrMagnitude > radius * radius) continue;
                guard.KnockBack(center, level.Time);
                level.Score += 100;
                hit = true;
            }
            return hit;
        }
    }
}

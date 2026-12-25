using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Royal patrols follow the canal. Only the batteries on the quays accept a bomb lock.</summary>
    internal sealed class FarShore
    {
        internal const int Aqueduct = 112, Causeway = 240;
        internal readonly BombRun.Depot[] Sites;
        internal float EscapeAt = float.PositiveInfinity;
        internal Vector2 RetreatFrom;
        internal bool Revealed => !float.IsPositiveInfinity(EscapeAt);

        // New formations after the squadron. The support units arrive just before their charges.
        static readonly (Machine lead, Machine wing, Machine tail)[] Waves =
        {
            (Scout, Falcon, Scout), (Arbalest, Scout, Falcon), (Duelist, Arbalest, Keeper),
            (Keeper, Falcon, Scythe), (Priestess, Duelist, Scout), (Thorn, Scythe, Arbalest),
            (Standard, Falcon, Scout), (Griffin, Keeper, Falcon), (Twin, Scythe, Arbalest),
            (Priestess, Griffin, Duelist), (Standard, Scout, Thorn), (Twin, Falcon, Keeper),
            (Thorn, Arbalest, Griffin), (Priestess, Twin, Scythe), (Standard, Duelist, Griffin)
        };
        static readonly Machine[] Defences =
        {
            Wagon, Rampart, Rampart, Wagon, Alchemist, Lobber, Battery, Wagon, Battery, Alchemist,
            Lobber, Rampart, Wagon, Battery, Rampart, Lobber, Alchemist, Wagon, Lobber, Battery,
            Rampart, Wagon, Alchemist, Battery, Wagon, Lobber, Rampart, Alchemist, Battery, Wagon
        };

        internal FarShore()
        {
            Sites = new BombRun.Depot[Defences.Length];
            for (int i = 0; i < Sites.Length; i++)
            {
                // Stone emplacements sit at ±5.4 metres, six metres either side of the crossing.
                int side = (i % 2 == 0 ? -1 : 1) * (i / 2 % 2 == 0 ? -1 : 1);
                Sites[i] = new RoyalPost(Defences[i], 216 * side, 400 + 800 * (i / 2) + (i % 2 == 0 ? -168 : 168));
            }
        }

        internal void Advance(Flight f, int tick, int rate)
        {
            if (tick % rate != 0) return;
            int second = tick / rate;
            if (second == Aqueduct || second == Causeway)
            {
                f.Guards.Clear();
                f.Bullets.Clear();
                f.Duel = second == Causeway ? new Pursuit() : new Squadron();
                return;
            }
            int row = second / 16, beat = second % 16;
            var group = Waves[row];
            int sign = row % 2 == 0 ? 1 : -1;
            int x = sign * (106 + row * 43 % 175);
            void Add(Machine type, int lane) => f.Deploy(Flight.Guard.Spawn(type, lane));
            if (f.Mode == Difficulty.Hard && beat is 4 or 9) Add(Scout, sign * 349);
            else if (beat == 4 && row % 2 == 0) Add(Scout, sign * 380);
            if (beat is 2 or 8 || beat == 5 && row % 2 == 0) Add(Falcon, -sign * 380);
            if (f.Mode == Difficulty.Hard && beat is 3 or 7 or 11) Add(Arbalest, sign * 410);
            if (beat == 1) Add(group.lead, x);
            if (beat == 2 && row > 1) Add(group.wing, x - 160 * sign);
            if (beat == 3) Add(group.wing, -x);
            if (beat == 4 && row >= 3 && row % 2 != 0) Add(Twin, -sign * 110);
            if (beat == 5) Add(group.tail, sign * 64);
            if (beat == 6 && row < 2) Add(Twin, sign * 206);
            if (beat == 6 && row is 3 or 5 or 8 or 11) Add(Arbalest, -sign * 284);
            if (beat == 7 && row > 0) Add(group.wing, sign * 303);
            if (beat == 8 && row is >= 7 and < 14) Add(row % 2 == 0 ? Scythe : Arbalest, -sign * 163);
            if (beat == 9) Add(group.tail, -sign * 230);
            if (row is 6 or 14) return;
            if (beat == 10 && row >= 7) Add(Griffin, sign * 291);
            if (beat == 11) Add(group.lead, -sign * 192);
            if (beat == 12 && row > 2) Add(group.wing, -sign * 235);
            if (beat == 13 && row > 6) Add(group.tail, sign * 181);
        }

        internal static bool Reflecting(Flight.Guard g) => g.Type == Duelist && g.Position.y > 345 && Repeat(g.Age, 3) is > .9f and < 1.85f;
        internal static Vector2 Double(Flight.Guard g) => new(-g.Position.x, g.Position.y);
        internal static bool Locks(Flight.Guard g) => g.Type is Falcon or Arbalest && g.Age >= 1 && g.Beat == 0;

        /// <summary>The straight lance ends 202 pixels below the centre of the 448-pixel Blender frame.</summary>
        internal static Vector2 LanceTip(Vector2 center, Vector2 forward, float height = 128) =>
            center + forward * (height * 202 / 448);

        const float VolleyPeriod = 1.63f;

        internal static bool InHealingRange(Flight.Guard caster, Flight.Guard ally) =>
            (ally.Position - caster.Muzzle).sqrMagnitude <= 350 * 350;

        /// <summary>Match the raised hands to the heal and alternate the Twin's leading hand.
        /// Counting back from the volley keeps the poses in sync during a Standard's rally.</summary>
        internal static int CourtFrame(Flight.Guard g)
        {
            float phase = (g.Age - g.Next) / VolleyPeriod;
            float frame = g.Type switch
            {
                Priestess => 8 + phase * 16,
                Thorn => phase * 16,
                Twin => 4 + g.Beat * 8 + phase * 24,
                Griffin => 4 + phase * 32,
                Duelist => (Repeat(g.Age, 3) - 1.375f) * (16f / 3),
                Keeper => g.Age * 13,
                _ => g.Age * 20
            };
            return RoundToInt(frame) & 15;
        }

        /// <summary>Each banner hastens the next volley of nearby allies. Multiple banners do not stack.</summary>
        static bool Rally(Flight f, Flight.Guard g)
        {
            foreach (var other in f.Guards)
                if (other.Type == Standard && (other.Position - g.Position).sqrMagnitude < 310 * 310)
                    return true;
            return false;
        }

        internal static bool Move(Flight f, Flight.Guard g)
        {
            float a = g.Age, side = Sign(g.Home);
            g.Hit -= Flight.Step;
            if (g.Type == Falcon && g.Beat > 0)
                g.Position += g.Dive * (478 * Flight.Step);
            else
            {
                float drift = g.Type == Scythe ? 225 : g.Type is Arbalest or Falcon ? 25 : 84;
                float x = g.Home + side * drift * Sin(a * (g.Type == Scythe ? 1.73f : 1.26f));
                float y = 868 - 157 * a;
                if (g.Type is Standard or Priestess or Keeper)
                    y = 868 - 270 * Min(a, 1) - 46 * Max(0, a - 1) - 175 * Max(0, a - 5);
                if (g.Type == Griffin) x = side * (390 - 119 * a);
                if (g.Type == Twin) x = side * (200 + 123 * Sin(a * 2));
                g.Position = new Vector2(x, y);
            }
            if (g.Position.y < -100 || Abs(g.Position.x) > 720 || a > 9) return false;
            if (f.Touches(g.Position, 27)) f.Damage();
            if (g.Type is Falcon or Arbalest && a < 1)
                g.Dive = (f.Saddle - g.Position).normalized;
            if (g.Type == Duelist || g.Type == Standard || g.Position.y < 250) return true;
            if (g.Type is Falcon or Arbalest && g.Beat == 0)
            {
                if (a < 1.85f) return true;
            }
            else
            {
                if (Rally(f, g)) g.Next -= Flight.Step * .5f;
                if (a < g.Next) return true;
            }
            g.Beat++;
            g.Next = a + VolleyPeriod;
            Vector2 p = g.Muzzle;
            float aim = Atan2(f.Saddle.x - p.x, p.y - f.Saddle.y);
            if (g.Type == Falcon)
            {
                f.Fan(p, Atan2(g.Dive.x, -g.Dive.y), 1, .46f, 183, Ammo.Ember, LanceTip(g.Position, g.Dive));
                g.Next = 99;
            }
            else if (g.Type == Arbalest)
            {
                f.Fan(p, Atan2(g.Dive.x, -g.Dive.y), 0, 0, 465, Ammo.Harpoon);
                g.Next = 99;
            }
            else if (g.Type == Priestess)
            {
                foreach (var ally in f.Guards)
                {
                    if (ally == g || ally.Health >= 6 || !InHealingRange(g, ally)) continue;
                    ally.Health = Min(6, ally.Health + 2);
                    f.Sparks.Add((ally.Position, f.Time, 34, Ammo.Blade));
                }
                g.Hit = .3f;
            }
            else if (g.Type == Scout)
            {
                // One missing spoke rotates around the propeller with each discharge.
                for (int i = 1; i < 6; i++) f.Fan(p, g.Beat * .61f + i * PI / 3, 0, 0, 148, Ammo.Ember);
                g.Next = a + .92f;
            }
            else if (g.Type == Keeper)
            {
                f.Muzzles.Add((p, f.Time, Ammo.Shell));
                f.Bullets.Add(new Flight.Bullet(p, Vector2.down * 71, Ammo.Shell) { Fuse = Clamp((p.y - 264) / 71, .55f, 1.8f), Weave = 86 });
            }
            else if (g.Type == Scythe)
            {
                f.Muzzles.Add((p, f.Time, Ammo.Saw));
                f.Bullets.Add(new Flight.Bullet(p, (f.Saddle - p).normalized * 264, Ammo.Saw, turn: side * .72f)
                    { Recall = 1.36f, TurnDuration = 1.36f });
            }
            else if (g.Type == Thorn)
            {
                // The center rose opens 146 pixels below the pivot on frame zero.
                Vector2 bloom = g.Position + Vector2.down * (146f * 128 / 448);
                float gap = f.Ground.Scroll >= Aqueduct * BombRun.Speed && g.Beat % 2 == 0 ? -side : side;
                float angle = Clamp(Atan2(f.Saddle.x - bloom.x, Max(bloom.y - f.Saddle.y, 250)), -.45f, .45f);
                // A tilted row used to descend almost as slowly as the witch (157 units/s).
                // Fix vertical speed so the next wall cannot overtake and fill its gap.
                float speed = 204 / Cos(angle);
                for (int i = -4; i <= 4; i++)
                {
                    if (i == gap * 2 || i == gap) continue;
                    f.Fan(p + Vector2.right * (i * 52), angle, 0, 0, speed, Ammo.Saw, bloom);
                }
            }
            else if (g.Type == Griffin)
            {
                // Wind pushes rounds already in flight, leaving a gap below its wings.
                for (int i = 0; i < f.Bullets.Count; i++)
                {
                    var shot = f.Bullets[i];
                    if (Abs(shot.Position.x - p.x) > 285 || shot.Position.y < 285) continue;
                    shot.Velocity.x += Sign(shot.Position.x - p.x) * 69;
                    f.Bullets[i] = shot;
                }
                g.Hit = .34f;
                f.Fan(p, aim, 2, .32f, 198, Ammo.Tempest, accent: Ammo.Ember);
            }
            else if (g.Type == Twin)
            {
                // The lower palm extends on frames 4 and 12. Mirror the socket as well as the pose.
                var palm = g.Position + (g.Beat % 2 == 1 ? new Vector2(-32, -2) : new Vector2(36, 2));
                f.Fan(p, aim, 1, .196f, 203, Ammo.Pulse, palm);
                // The faster reflection crosses the original fan after the squadron.
                var mirror = Double(g);
                float cross = f.Ground.Scroll < Aqueduct * BombRun.Speed ? -aim :
                    Atan2(f.Saddle.x - mirror.x, mirror.y - f.Saddle.y);
                f.Fan(mirror, cross, 1, .196f, 251, Ammo.Lance, new Vector2(-palm.x, palm.y));
            }
            return true;
        }
    }

    internal sealed class RoyalPost : BombRun.Post
    {
        internal Vector2 Mark;
        internal const float Scale = .27f;
        internal float FiredAt = float.NegativeInfinity;
        float releaseAngle;
        internal Vector2 Aim => (Mark - Position).normalized;
        // The center bolt projects 176 pixels below the pivot in the Blender render.
        internal override Vector2 Muzzle => Position + (Type == Rampart ? Aim * (176 * Scale) : Vector2.down * 16);
        internal RoyalPost(Machine type, float x, float y) : base(type, x, y) { }
        protected override void Track(Flight f) => Mark = f.Saddle;

        /// <summary>Hold the bow on the outgoing bolts through the flash, then turn back to the rider.</summary>
        internal float BowAngle(float time) =>
            LerpAngle(releaseAngle * Rad2Deg, Atan2(Aim.x, -Aim.y) * Rad2Deg, InverseLerp(.09f, .25f, time - FiredAt));

        /// <summary>The bow uses cells 1–7 above its base. Mill and mortar use eight idle and eight attack poses.</summary>
        internal int WeaponFrame(float time, bool travelling)
        {
            float since = time - FiredAt;
            bool drawing = travelling && Active && Countdown < .4f;
            if (Type == Rampart)
            {
                if (since < .18f) return 5 + (int)(since / .06f);
                return drawing ? 4 - (int)(Countdown * 10) : 1;
            }
            if (since < .2f) return 12 + (int)(since * 20);
            if (drawing) return 11 - (int)(Countdown * 10);
            return (int)(Repeat(travelling && Active ? -Countdown : time, .4f) * 20) % 8;
        }

        protected override void Fire(Flight f)
        {
            FiredAt = f.Time;
            if (Type == Rampart)
            {
                releaseAngle = Atan2(Aim.x, -Aim.y);
                f.Fan(Muzzle, releaseAngle, 1, .115f, 334, Ammo.Harpoon);
            }
            if (Type == Battery)
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = i * PI / 2 + PI / 4;
                    f.Fan(Position + new Vector2(Sin(a), -Cos(a)) * 46, a, 1, .22f, 178, Ammo.Flare);
                }
            }
            if (Type is Alchemist or Lobber)
            {
                bool flask = Type == Alchemist;
                var delta = Mark - Muzzle;
                float fuse = Clamp(delta.magnitude / 275, .8f, 1.7f);
                var ammo = flask ? Ammo.Pulse : Ammo.Shell;
                f.Muzzles.Add((Muzzle, f.Time, ammo));
                f.Bullets.Add(new Flight.Bullet(Muzzle, delta / fuse, ammo) { Fuse = fuse });
            }
        }
    }
}

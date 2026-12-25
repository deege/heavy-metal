using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] keepWalls = new Sprite[16];
        static readonly Color Frost = new(.72f, .94f, 1);
        static readonly Color Crimson = new(1, .08f, .22f);

        void LoadKeep()
        {
            for (int i = 0; i < keepWalls.Length; i++) keepWalls[i] = art[$"Keep{i:D2}"];
            foreach (var type in new[] { Shrike, RedKite, Gaoler, Needle, Huntsman, Widow, Switchback, PikeGuard,
                WardHerald, Headsman, RearGuard, Harpoon, Locksmith, IronHound, CoilMine, Redoubt, LastWard, ChiefWarden, Unbound })
                fleet[type] = GridFrames(art[type + "Strip"].texture, 4, type == Unbound ? 4 : 8);
        }

        /// <summary>The lifts travel below the crossing. Keep defenses pinned to the masonry while
        /// the distant peaks, blowing mist, cable cars, overhead chains and snow pass at different depths.</summary>
        void DrawKeep(Flight f)
        {
            System.Array.Clear(casters, 0, casters.Length);
            float t = f.Time, scroll = f.Ground.Scroll;
            scenery.SetFloat(ClockId, t);
            var deep = Project(f, 0, 0, .24f);
            for (int i = 0; i < 2; i++)
            {
                var p = new Vector2(deep.x, 505 + i * 1010 - Repeat(-deep.y, 1010));
                Draw(art["KeepRavine"], p, 1390, 1010, new Color(.51f,.48f,.66f), light: scenery);
            }
            for (int i = 0; i < 8; i++)
            {
                var p = Project(f, 229 * Sin(i + t * .23f), i * 162, .48f);
                p.y = Repeat(p.y + 156 - 21 * t, 1230) - 171;
                Draw(mist, p, 893, 374, new Color(.62f,.53f,.76f,.4f), -22);
            }
            for (int d = -1; d <= 1; d += 2)
            {
                var p = Project(f, d * 123, 337 * d, .73f);
                p.y = Repeat(p.y + d * t * 59, 1250) - 177;
                Draw(beam, new Vector2(p.x, 400), 4, 834, new Color(.19f,.12f,.19f));
                Draw(art[d < 0 ? "KeepLiftWest" : "KeepLift"], p, 128, 158, new Color(.74f,.66f,.75f), light: scenery);
            }
            float since = f.Fortress.Released > 0 ? t - f.Fortress.Released : -1;
            int k = FloorToInt(scroll / 800);
            for (int i = Min(k + 1, keepWalls.Length - 1); i >= Max(0, k - 1); i--)
            {
                var tile = i == 15 && since >= 2.15f ? art["KeepBreach"] : keepWalls[i];
                Draw(tile, new Vector2(0, 500 + i * 800 - scroll), 1280, 1120, light: scenery);
            }
            if (f.Duel == null && k is not (7 or 15))
            {
                var p = Project(f, 0, 0, 1.31f);
                p.y = Repeat(p.y + 691, 1530) - 246;
                Draw(art["KeepChain"], p, 1340, 344, new Color(.63f,.54f,.71f,.77f), light: scenery);
            }
            foreach (KeepPost post in f.Fortress.Sites)
            {
                if (Abs(post.Position.y - 400) > 480) continue;
                if (!post.Wrecked) DrawPost(post, f.Duel == null, t);
                else
                {
                    Draw(art["Crater"], post.Position, 103, 103);
                    BurningDepot(post.Position, t - post.Ignited);
                }
            }
            for (int i = 0; i < 53; i++)
            {
                float a = 2.41f * i + t;
                var p = Project(f, 629 * Sin(i * 7.4f) + 46 * Sin(a * .58f), i * 245, 1.58f);
                p.y = Repeat(p.y - 61 * t, 862) - 31;
                Draw(shard, p, 3, 9, new Color(.94f,.88f,1,.32f + .17f * Cos(a)), 27 * Cos(a));
            }
            if (f.Ground.Target != null) Draw(sight, f.Ground.Target.Position, 130, 130);
            if (since >= 0) EscapeKeep(f.Fortress.EscapeFrom, since);
        }

        void DrawPatrol(Flight.Guard g)
        {
            float until = g.Next - g.Age;
            float rate = g.Type switch { Needle => 41, Shrike or Huntsman => 25, Widow => 13, _ => 19 };
            int frame = Aviary.Pose(g.Age, Aviary.Phase(g.Type, g.Home), rate, until, g.Age - g.FiredAt);
            float size = g.Type switch { Needle => 126, WardHerald or Huntsman => 185, Widow or PikeGuard => 162, _ => 148 };
            float angle = g.Type == Huntsman ? Atan2(g.Dive.x, -g.Dive.y) * Rad2Deg : 0;
            Sprite sprite = fleet[g.Type][frame];
            Draw(sprite, g.Position + new Vector2(16, -32), size, size, new Color(0,0,0,.54f), angle);
            Draw(sprite, g.Position, size, size, angle: angle);
            var p = Keep.Socket(g);
            if (g.Type is Huntsman or RedKite or Needle && until is > 0 and < .57f)
                MarkLane(p, p + g.Dive * 560, until / .57f);
            if (frame is >= 19 and < 24) Draw(halo, p, 82, 82, Alert);
            if (g.Hit > 0) Draw(halo, g.Position, 98, 98);
        }

        void DrawWard(LastWardDuel ward)
        {
            int frame = Aviary.Pose(ward.Age, 0, 14, ward.Until, 3.32f - ward.Until);
            Draw(fleet[LastWard][frame], ward.Center, 432, 432);
            float y = Min(472, ward.Row);
            for (int d = -1; d <= 1; d += 2)
            {
                float edge = ward.Gap + d * ward.Width / 2;
                if (ward.Phase >= 1.04f)
                    Draw(art["WardTeeth"], new Vector2(edge + d * 362, y), 724, 86);
                else
                    Draw(beam, new Vector2(edge + d * 362, y), 724, 5, Alert);
                Draw(halo, new Vector2(edge, y), 65, 65, Crimson);
                Draw(beam, new Vector2(edge, y), 6, 62, Frost);
                // Hollow brackets are the following opening. The current pair follows the physical teeth.
                if (ward.Phase > 1.4f)
                {
                    var preview = new Vector2(ward.NextGap + d * ward.NextWidth / 2, 478);
                    Draw(beam, preview, 5, 38, Frost);
                    Draw(beam, preview - Vector2.right * (d * 14), 31, 5, Frost);
                }
            }
            if (ward.Until is > 0 and < .87f)
                for (int i = -6; i <= 6; i++)
                    if (ward.RearLane(i)) Draw(halo, new Vector2(ward.Gap + i * 95, 7), 72, 86, Alert);
        }

        void DrawWarden(WardenDuel boss)
        {
            if (boss.Marking)
            {
                float progress = (boss.Phase - 3.5f) / 1.2f;
                Draw(beam, new Vector2(boss.Lane, 400), 148, 800, new Color(1,.14f,.25f,.12f + .17f * progress));
                MarkLane(new Vector2(boss.Lane, 620), new Vector2(boss.Lane, 0), 1 - progress);
            }
            int frame = Aviary.Pose(boss.Age, 0, boss.Diving ? 31 : 17, boss.Until, boss.Age - boss.FiredAt);
            var sprite = fleet[ChiefWarden][frame];
            Draw(sprite, boss.Center + new Vector2(27, -42), 821, 821, new Color(0,0,0,.65f));
            Draw(sprite, boss.Center, 810, 810);
            for (int i = 0; i < boss.Locks.Length; i++)
            {
                var p = boss.Lock(i);
                if (boss.Locks[i] == 0)
                {
                    Draw(art["Crater"], p, 69, 69);
                    continue;
                }
                if (!boss.Open) continue;
                Draw(halo, p, 111, 111, Crimson);
                Draw(ring, p, 84, 84, Frost);
                float width = 70f * boss.Locks[i] / WardenDuel.Armor;
                Draw(beam, p + Vector2.down * 49, 74, 9, Color.black);
                Draw(beam, p + new Vector2((width - 70) / 2, -49), width, 5, Frost);
            }
        }

        void EscapeKeep(Vector2 origin, float t)
        {
            float turn = SmoothStep(0, 1, t / 1.42f);
            var p = Vector2.Lerp(origin, new Vector2(0, 687), Clamp01(t / 2.15f));
            p.y -= 315 * Sin(PI * Clamp01(t / 2.15f));
            p.y += 348 * Max(0, t - 2.15f);
            float size = Lerp(810, 366, turn);
            Draw(fleet[Unbound][(int)(t * 26) % 16], p, size, size, angle: 180 * turn);
        }
    }
}

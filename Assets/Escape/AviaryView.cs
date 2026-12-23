using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] crossings = new Sprite[16];

        void LoadAviary()
        {
            for (int i = 0; i < crossings.Length; i++) crossings[i] = art[$"Aviary{i:D2}"];
            foreach (var type in new[] { Kestrel, Emerald, BoltSkiff, Lunary, Falconer, Magpie, Stinger, Balloon,
                RavenLord, Briar, MaskOwl, RailPair, VineBow, RedEngine, Marksman, PowderTrain, RailMarshal,
                Jailer, CageGun, ReleasedBat })
                fleet[type] = GridFrames(art[type + "Strip"].texture, 4, 8);
        }

        /// <summary>Keep both tracks and every bomb target at the same depth. The crowns, drifting
        /// mist and loose leaves pass independently above the bridges and the distant forest.</summary>
        void DrawAviary(Flight f)
        {
            System.Array.Clear(casters, 0, casters.Length);
            float t = f.Time, scroll = f.Ground.Scroll;
            var floor = Project(f, 0, 0, .32f);
            float wrap = Repeat(-floor.y, 1016);
            for (int i = 0; i < 2; i++)
            {
                var p = new Vector2(floor.x, 508 - wrap + i * 1016);
                Draw(art["Understory"], p, 1408, 1056, new Color(.39f,.48f,.48f), light: scenery);
            }
            for (int i = 0; i < 10; i++)
            {
                var p = Project(f, 380 * Sin(i * 7 + t * .25f), i * 149, .64f);
                p.y = Repeat(p.y + 170 + t * 14, 1140) - 170;
                Draw(mist, p, 726, 328, new Color(.61f,.76f,.71f,.32f), 17 * Sin(i));
            }
            int k = FloorToInt(scroll / 800);
            for (int i = Min(k + 1, crossings.Length - 1); i >= Max(0, k - 1); i--)
                Draw(crossings[i], new Vector2(0, 500 + i * 800 - scroll), 1280, 1120, light: scenery);
            for (int i = 0; i < 6; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                var p = Project(f, 718 * side, i * 291, 1.29f);
                p.y = Repeat(p.y + 275, 1746) - 275;
                Draw(art["Overhang"], p, 550, 401, new Color(.64f,.76f,.64f), 90 * side + 4 * Sin(t + i), scenery);
            }
            foreach (RailPost post in f.Aviary.Sites)
            {
                if (Abs(post.Position.y - 400) > 485) continue;
                if (!post.Wrecked) DrawPost(post, f.Duel == null, t);
                else
                {
                    Draw(art["Crater"], post.Position, 95, 95);
                    BurningDepot(post.Position, t - post.Ignited);
                }
            }
            for (int i = 0; i < 34; i++)
            {
                float a = t * 2 + i * 3.6f;
                var p = Project(f, 551 * Sin(i * 9) + 42 * Cos(a * .62f), i * 274, 1.67f);
                p.y = Repeat(p.y - t * 43, 850) - 25;
                Draw(shard, p, 2 + 5 * Abs(Sin(a)), 14, new Color(.69f,.76f,.32f,.61f), 66 * Sin(a));
            }
            if (f.Ground.Target != null) Draw(sight, f.Ground.Target.Position, 122 + 4 * Sin(t * 8), 122);
        }

        void DrawFlock(Flight.Guard g)
        {
            float left = g.Next - g.Age;
            int frame = Aviary.Frame(g);
            var pose = fleet[g.Type][frame];
            var socket = Aviary.Socket(g);
            if (g.Type is Kestrel or BoltSkiff or Falconer && left < .74f)
                MarkLane(socket, socket + g.Dive * 570, left / .74f);
            float size = g.Type switch
            {
                Lunary or RavenLord or Briar => 176, MaskOwl or Falconer or Magpie => 163,
                Stinger => 118, _ => 141
            };
            float a = Aviary.Bank(g);
            Draw(pose, g.Position + new Vector2(18, -29), size, size, new Color(0,0,0,.56f), a);
            Draw(pose, g.Position, size, size, angle: a);
            if (frame is >= 20 and < 24) Draw(halo, socket, 57, 57, Alert);
            if (g.Hit > 0) Draw(halo, g.Position, 91, 91);
        }

        void DrawMarshal(MarshalDuel duel)
        {
            float wait = duel.Until;
            float until = Repeat(wait, 3.12f), since = Repeat(-wait, 3.12f);
            Draw(art["Transfer"], new Vector2(0, duel.RailY), 1280, 216);
            for (int side = -1; side <= 1; side += 2)
            {
                var gun = duel.Gun(side);
                int frame = Aviary.Pose(duel.Age, side < 0 ? .17f : .76f, 15, until, since);
                Draw(fleet[CageGun][frame], gun, 141, 141);
                if (wait is > 0 and < .8f)
                {
                    var muzzle = gun + Vector2.down * 48;
                    Draw(halo, muzzle, 101, 101, Alert);
                    Draw(chevron, new Vector2(duel.Gap + side * 86, 115), 31, 36, new Color(.35f,1,.81f), -side * 90);
                }
            }
            Draw(fleet[RailMarshal][Aviary.Pose(duel.Age, .48f, 19, until, since)], duel.Target + Vector2.up * 16, 268, 268);
        }

        void DrawJailer(Jailbreak duel)
        {
            Draw(art["Roundhouse"], duel.Center, 800, 428);
            for (int layer = 0; layer < 2; layer++)
            {
                if (layer == 1)
                {
                    int pose = Aviary.Pose(duel.Age, .5f, 13,
                        duel.Pursuing ? Repeat(2.54f - duel.Phase, 2.6f) : 10,
                        duel.Pursuing ? Repeat(duel.Phase - 2.54f, 2.6f) : 10);
                    Draw(fleet[Jailer][pose], duel.Center, 435, 435);
                }
                for (int i = 0; i < 6; i++)
                {
                    var p = duel.Cage(i);
                    if ((p.y >= duel.Center.y) != (layer == 0)) continue;
                    float until = duel.Charging(i) ? duel.Until : 10;
                    float since = duel.Recoiling(i) ? 2.6f - duel.Until : 10;
                    int frame = Aviary.Pose(duel.Age, i * .17f, 13, until, since);
                    Draw(fleet[CageGun][frame], p, 122, 122, layer == 0 ? Color.gray : Color.white);
                    if (until < .76f)
                    {
                        var tip = p + Vector2.down * 42;
                        Draw(halo, tip, 105, 105, Alert);
                        Draw(ring, tip, 22 + until * 80, 22 + until * 80, Alert);
                    }
                }
            }
            if (duel.Tracking) MarkLane(duel.Key, duel.Mark, (2.54f - duel.Phase) / .54f);
        }

        /// <summary>Each freed bat starts at the position of its own lock when the ring broke.</summary>
        void ReleaseBats(Flight f)
        {
            for (int i = 0; i < f.Aviary.Cages.Length; i++)
            {
                var from = f.Aviary.Cages[i];
                float t = f.Time - f.Aviary.Released - .24f - .17f * i;
                if (t < 0)
                {
                    Draw(fleet[CageGun][0], from, 122, 122);
                    continue;
                }
                float side = Sign(from.x);
                Vector2 p = from + new Vector2(side * 98 * Sin(2 * t), -182 * t + 125 * t * t);
                float size = 71 + 44 * Sin(Clamp01(t / 3) * PI);
                Draw(fleet[ReleasedBat][(int)(t * 23) % 16], p, size, size, angle: 180 + 31 * side * Cos(2 * t));
            }
        }
    }
}

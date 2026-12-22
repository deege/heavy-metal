using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] wyvern, knight, stonewing, cantor, sanctum, airship;
        readonly Material canal = new(Resources.Load<Shader>("Coast"));
        readonly Material clouds = new(Resources.Load<Shader>("Coast"));
        static readonly string[] Fossils = { "Crag", "Strata", "Burial", "Talons", "Thorax", "Jawbone" };
        static readonly string[] City =
        {
            "Borough", "Procession", "Borough", "Abbey", "Turrets", "Procession", "Abbey", "Basilica",
            "Turrets", "Abbey", "Borough", "Procession", "Turrets", "Basilica", "Abbey", "Basilica"
        };

        readonly Material scenery = new(Resources.Load<Shader>("ChapterInk"));
        readonly Material comic = new(Resources.Load<Shader>("ChapterInk"));
        static readonly int ChapterId = Shader.PropertyToID("_Chapter");

        void ChapterCard(int chapter)
        {
            string card = chapter switch { 2 => "BoneChapter", 3 => "BellsChapter", 4 => "StormChapter", _ => "Chapter" };
            comic.SetFloat(ChapterId, chapter);
            Draw(art[card], new Vector2(0, 400), 1280, 800, light: chapter == 1 ? null : comic);
        }

        /// <summary>Stack the distant floor, canyon walls, bomb sites, high spires and foreground wisps at separate depths.</summary>
        void Districts(Flight f)
        {
            System.Array.Clear(casters, 0, casters.Length);
            var ground = f.Ground;
            bool gorge = f.Land.Gorge;
            if (gorge) GorgeWalls(f, ground);
            else BellCity(f);
            foreach (var site in f.Land.Sites)
            {
                var p = site.Position;
                if (Abs(p.y - 400) > 565) continue;
                if (gorge) Draw(art["Crag"], p, 274, 274, new Color(.53f,.53f,.53f), light: scenery);
                if (site is BombRun.Post post && !post.Wrecked) DrawPost(post, f.Duel == null);
                else Draw(art[site.Wrecked ? "Crater" : "Powder"], p, 98, 84);
                if (site.Wrecked) BurningDepot(p, f.Time - site.Ignited);
            }
            for (int i = 0; i < 12; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                Vector2 p = Project(f, side * (567 + 66 * Cos(i * 2)), i * 396, 1.38f);
                p.y = Repeat(p.y + 519, 2376) - 519;
                if (gorge && i < 6 && Abs(p.y - 400) < 870)
                    Draw(art[Fossils[3 + i % 3]], p, 780, 780, new Color(.68f,.68f,.68f), side * 8, scenery);
                Vector2 wisp = Project(f, side * 367 + 147 * Cos(i + f.Time * .23f), i * 438, 1.8f + .24f * (i % 3));
                wisp.y = Repeat(wisp.y + 200, 1250) - 200;
                Draw(mist, wisp, 686, 246, gorge ? new Color(.83f,.31f,.21f,.27f) : new Color(.26f,.46f,.42f,.23f), -18);
            }
            if (ground.Target != null) Draw(sight, ground.Target.Position, 115 + 6 * Sin(f.Time * 10), 110);
        }

        void GorgeWalls(Flight f, BombRun ground)
        {
            var center = new Vector2(0, 400);
            Draw(beam, center, 1280, 800, new Color(.18f, .075f, .14f));
            for (int layer = 0; layer < 3; layer++)
            {
                float depth = .41f + layer * .27f;
                int step = layer == 0 ? 505 : 382;
                int first = FloorToInt(ground.Scroll * depth / step);
                for (int i = Max(0, first - 1); i <= first + 4; i++)
                {
                    int side = (i + layer) % 2 == 0 ? 1 : -1;
                    float x = side * (layer * 227 + 112 * Sin(i * 1.27f + layer));
                    Vector2 p = Project(f, x, i * step + layer * 141, depth);
                    if (Abs(p.y - 400) > 985) continue;
                    float w = 1220 - layer * 155 + 120 * Sin(i * 4.12f);
                    int index = (i + i / 4 + 3 * layer) % Fossils.Length;
                    var tint = Color.Lerp(new Color(.32f, .33f, .33f), new Color(.80f, .81f, .8f), layer * .45f);
                    float turn = 24 * Sin(i * 2.3f + layer);
                    Draw(art[Fossils[index]], p + new Vector2(21, -47), w, w, new Color(0, 0, .03f, .56f), turn);
                    Draw(art[Fossils[index]], p, w, w, tint, turn, scenery);
                }
            }
            Draw(beam, center, 1280, 800, new Color(.015f, .015f, .015f, .21f));
        }

        /// <summary>Each bank spans two caches. Decks stay at gameplay depth so bomb locks never slide.
        /// Draw upstream first so the near roofs overlap the next street.</summary>
        void BellCity(Flight f)
        {
            float scroll = f.Ground.Scroll;
            canal.SetVector(TideId, new Vector4(f.Time, scroll, f.Parallax.x, 0));
            Draw(beam, new Vector2(0, 400), 1280, 800, light: canal);
            const int span = 790;
            // The camera frames the roofs 120 units above the midpoint of each wharf and crossing.
            float first = f.Land.Sites[0].World.y + span * .25f + 120;
            int nearest = FloorToInt((scroll - first) / span);
            for (int i = nearest + 2; i >= nearest; i--)
            {
                float y = first + i * span - scroll;
                if (y < -560 || y > 1360) continue;
                string plate = City[(i + City.Length) % City.Length];
                Draw(art[plate], new Vector2(0, y), 1280, 1120, new Color(.74f, .78f, .8f));
            }
            // Nearby pinnacles pass outside the decks. The current and mist move independently.
            for (int i = 0; i < 4; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                Vector2 p = Project(f, side * 648, i * 724, 1.32f);
                p.y = Repeat(p.y + 460, 2896) - 460;
                if (Abs(p.y - 400) > 840) continue;
                Draw(art["Spire"], p + new Vector2(18, -32), 369, 738, new Color(0, 0, .06f, .54f));
                Draw(art["Spire"], p, 369, 738, new Color(.65f, .71f, .74f));
            }
        }

        /// <summary>Frame zero is the release pose. The hollow ring contracts during the final windup.</summary>
        void DrawPost(BombRun.Post post, bool travelling)
        {
            int frame = RoundToInt(Repeat(-post.Countdown / BombRun.Post.Period, 1) * 16) % 16;
            Sprite pose = fleet[post.Type][frame];
            var p = post.Position;
            float scale = post is CanalPost ? .43f : .27f;
            float w = pose.rect.width * scale, h = pose.rect.height * scale;
            Draw(pose, p + new Vector2(6, -9), w, h, new Color(0, 0, 0, .66f));
            Draw(pose, p, w, h);
            if (!travelling || !post.Active || post.Countdown >= BombRun.Post.Warning) return;
            float t = post.Countdown / BombRun.Post.Warning;
            if (post is CanalPost { Type: Machine.Watchman } watch)
                MarkLane(post.Muzzle, watch.Mark, t);
            Draw(halo, post.Muzzle, 85, 85, new Color(1, .26f, .12f, 1 - t));
            Draw(ring, post.Muzzle, 21 + t * 46, 21 + t * 46, Alert);
        }

        /// <summary>Each model uses one four-by-four sheet ordered from the top left.</summary>
        static Sprite[] ChoirFrames(Texture2D sheet)
        {
            int w = sheet.width / 4, h = sheet.height / 4;
            var poses = new Sprite[16];
            for (int i = 0; i < poses.Length; i++)
                poses[i] = Sprite.Create(sheet, new Rect(i % 4 * w, (3 - i / 4) * h, w, h),
                    new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
            return poses;
        }

        /// <summary>Broken gold marks and a shrinking hollow sight stay distinct from live rounds.</summary>
        void MarkLane(Vector2 origin, Vector2 mark, float remaining)
        {
            Vector2 delta = mark - origin;
            float angle = Atan2(delta.x, -delta.y) * Rad2Deg;
            Color tint = new(1, .7f, .24f, .85f - remaining * .4f);
            for (float d = 0; d < delta.magnitude; d += 32)
                Draw(beam, origin + delta.normalized * d, 3, 14, tint, angle);
            float size = 39 + 51 * remaining;
            Draw(sight, mark, size, size, tint);
        }

        void DrawChoir(Flight.Guard g)
        {
            var pose = fleet[g.Type][BellTowers.Pose(g)];
            var p = g.Position;
            if (g.Type == Machine.Chimera && g.Age > 1 && g.Age < BellTowers.Rush)
                MarkLane(p, new Vector2(p.x, 86), (BellTowers.Rush - g.Age) / (BellTowers.Rush - 1));
            float w = pose.rect.width * .44f, h = pose.rect.height * .44f;
            Draw(pose, p + new Vector2(9, -15), w, h, new Color(0, 0, 0, .56f));
            Draw(pose, p, w, h);
            if (g.Hit > 0) Draw(halo, p, 91, 91);
        }

        void DrawGorgeFlier(Flight.Guard guard)
        {
            var image = fleet[guard.Type][GorgeFlight.Pose(guard)];
            float scale = guard.Type switch
            {
                Machine.Kite => .31f,
                Machine.Wasp => .265f,
                Machine.Spinner => .29f,
                Machine.Wraith => .34f,
                _ => .36f
            };
            float w = image.rect.width * scale, h = image.rect.height * scale;
            Draw(image, guard.Position + new Vector2(10, -17), w, h, new Color(0, 0, 0, .54f));
            Draw(image, guard.Position, w, h);
            if (guard.Hit > 0) Draw(halo, guard.Position, 95, 95);
        }

        void DrawReinforcement(Flight.Guard guard)
        {
            float a = guard.Age;
            var p = guard.Position;
            if (guard.Type is Machine.Chorister or Machine.Cantor)
                DrawStonewing(guard.Type == Machine.Cantor ? cantor : stonewing, p, 159, guard.Next - a);
            else
            {
                bool dragon = guard.Type == Machine.Whelp;
                var pose = (dragon ? fleet[Machine.Whelp] : airship)[(int)(a * 25) % 16];
                float w = dragon ? 173 : 155, h = dragon ? 115 : 87;
                float angle = dragon ? -Sign(guard.Home) * 22 : 9 * Sin(3 * a);
                Draw(pose, p + new Vector2(9,-16), w, h, new Color(0,0,0,.6f), angle);
                Draw(pose, p, w, h, null, angle);
            }
            if (guard.Hit > 0) Draw(halo, p, 92, 92);
        }

        /// <summary>The gem sits 41 pixels below frame centre. Each downstroke ends on the shot.</summary>
        void DrawStonewing(Sprite[] poses, Vector2 center, float width, float countdown)
        {
            int index = RoundToInt(Repeat(-countdown * 3 / 2.12f, 1) * 16) % 16;
            Vector2 p = center + Vector2.up * (width * 41 / 340 - 17);
            float height = width * 288 / 340;
            Draw(poses[index], p + new Vector2(12, -26), width, height, new Color(0, 0, 0, .51f));
            Draw(poses[index], p, width, height);
            if (countdown > 0 && countdown < .46f)
                Draw(halo, center + Vector2.down * 17, width * .47f, width * .47f, new Color(1, .32f, .1f, 1 - countdown));
        }

        void DrawDuel(Duel duel)
        {
            var p = duel.Target;
            if (duel is DragonPass dragon)
            {
                if (dragon.Sweep)
                {
                    bool live = dragon.Phase >= 2.5f && dragon.Phase <= 3.9f;
                    for (int j = DragonPass.Links - 1; j >= 0; j--)
                    {
                        Vector2 joint = dragon.Joint(j);
                        if (live)
                        {
                            var tangent = dragon.Joint(Min(j + 1, DragonPass.Links - 1)) - dragon.Joint(Max(j - 1, 0));
                            Draw(art["SpineJoint"], joint, 58, 58, null, Atan2(tangent.x, -tangent.y) * Rad2Deg);
                        }
                        else Draw(ring, joint, 46, 46, Alert);
                    }
                }
                float width = dragon.Final ? 575 : 387;
                Draw((dragon.Final ? wyvern : knight)[(int)(dragon.Age * 21) % 16],
                    p + Vector2.up * (width * .095f), width, width * 260 / 480, null, dragon.Side * 9 * Sin(dragon.Phase * PI / 4));
            }
            else if (duel is Bells bells)
            {
                if (bells.Final) DrawGuardian(bells);
                for (int side = -1; side <= 1; side += 2)
                {
                    var tower = bells.Tower(side);
                    float countdown = bells.Strike(side) - bells.Phase;
                    DrawStonewing(side < 0 ? stonewing : cantor, tower + Vector2.up * 17,
                        bells.Final ? 260 : 310, countdown);
                    if (countdown > 0 && countdown < .78f)
                        Draw(halo, tower, 145, 145, new Color(1,.44f,.1f,1 - countdown));
                    if (countdown <= 0 && countdown > -.48f)
                        Draw(ring, tower, 54 - countdown * 453, 54 - countdown * 453, new Color(1,.69f,.33f,1 + countdown * 2));
                }
            }
            else if (duel is Cloudbreaker ship)
            {
                if (!ship.Open)
                {
                    Draw(halo, p, 622, 438, new Color(.73f,.65f,.85f,Sin(PI * ship.Phase)));
                    Draw(airship[0], p, 421, 236, new Color(.04f,.03f,.14f,Sin(PI * ship.Phase)));
                    Draw(mist, p, 593, 351, new Color(.4f,.33f,.5f,.66f));
                    return;
                }
                Draw(airship[(int)(ship.Age * 29) % 16], p, 421, 236);
            }
            if (!duel.Open) return;
            Draw(ring, p, 111, 111, new Color(1,.84f,.42f,.86f));
            if (duel.Hit > 0) Draw(halo, p, 162, 162);
        }

        /// <summary>The rose is 54 pixels below centre in every pose. Keep the target attached as the wings open.</summary>
        void DrawGuardian(Bells boss)
        {
            float entry = SmoothStep(0, 1, boss.Age / Bells.Entrance);
            float phase = boss.Phase;
            float fury = boss.Unbound ? 1 : 0;
            Vector2 heart = boss.Target;
            float strike = phase < 2.26f ? boss.Strike(0) : boss.Unbound && phase > 3.95f ? Bells.EchoAt : Bells.TollAt;
            float remaining = strike - phase;
            float charge = boss.Open ? Clamp01(1 - Abs(remaining) / .8f) : entry;
            float recoil = remaining <= 0 ? Clamp01(1 + remaining / .48f) : 0;
            float width = Lerp(690, 1040, entry) + 46 * recoil;
            float size = width / 1040;
            Vector2 body = heart + Vector2.up * (54 * size);
            // Six complete wingbeats in one call-and-response cycle.
            int pose = RoundToInt(Repeat(boss.Open ? (phase - .8f) / .9f : boss.Age / 1.42f, 1) * 16) % 16;
            Draw(beam, new Vector2(0, 400), 1280, 800, new Color(.02f, .01f, .06f, entry * .34f));
            Draw(halo, body, 1190, 764, new Color(1, .22f, .07f, .42f + .36f * charge));
            Draw(sanctum[pose], body + new Vector2(20, -37), width, 508 * size, new Color(0, 0, 0, .78f));
            Color lit = Color.Lerp(new Color(.16f, .18f, .24f), Color.white, entry);
            Draw(sanctum[pose], body, width, 508 * size, lit);
            if (!boss.Open)
            {
                for (int side = -1; side <= 1; side += 2)
                    Draw(mist, heart + new Vector2(side * 312 * entry, 38), 890, 420,
                        new Color(.51f, .72f, .72f, 1 - entry), side * 12);
            }
            if (boss.Unbound)
            {
                for (int i = 0; i < 22; i++)
                {
                    float a = i * 2.4f + boss.Age * .31f;
                    float u = Repeat(boss.Age * .83f + i * .38f, 1);
                    Vector2 spark = heart + new Vector2(Cos(a) * (80 + 238 * u), 160 * u + 61 * Sin(a));
                    Draw(shard, spark, 5, 18, new Color(1, .52f, .14f, Sin(u * PI)), a * Rad2Deg);
                }
            }
            Draw(halo, heart, 312 + 210 * charge, 284 + 160 * charge, new Color(1, .24f, .04f, .34f * fury + .72f * charge));
            if (remaining > 0 && remaining < .8f)
                Draw(ring, heart, 220 - charge * 132, 220 - charge * 132, new Color(1, .77f, .29f, charge));
            if (recoil > 0)
            {
                float wave = 108 + 457 * (1 - recoil);
                Draw(ring, heart, wave, wave, new Color(1, .65f, .28f, .63f * recoil));
            }
        }

        void Stormline(Flight f)
        {
            float y = f.Ground.Scroll;
            if (y < 3050) return;
            float ascent = InverseLerp(3050, 6550, y);
            float eye = InverseLerp(9740, 11550, y);
            clouds.SetVector(TideId, new Vector4(f.Time, y, ascent, eye));
            Draw(beam, new Vector2(0,400), 1280, 800, light: clouds);
            if (f.Coast.Boss is { Queen: true }) return;
            for (int i = 0; i < 35; i++)
            {
                float v = Repeat(i * 127 + y * 1.53f + f.Time * 315, 960);
                var p = new Vector2(Repeat(i * 157 + f.Time * 136, 1330) - 665, 875 - v);
                Draw(beam, p, 2, 6 + i % 5 * 3, new Color(.73f,.65f,.85f,.36f * ascent), -42);
            }
        }

        void BoltLane(CoastBoss storm)
        {
            Vector2 centre = new(storm.StrikeX, 400);
            Draw(beam, centre, 124, 800, storm.Warning ? new Color(.61f,.39f,1,.24f) : new Color(.64f,.44f,.96f,.59f));
            if (storm.Warning)
            {
                MarkLane(centre + Vector2.up * 430, Vector2.down);
                return;
            }
            Vector2 a = centre + Vector2.up * 410;
            float seed = Floor(storm.Clock * 19);
            void Arc(Vector2 from, Vector2 to, float width)
            {
                Vector2 delta = to - from;
                Draw(beam, (from + to) / 2, width, delta.magnitude + 2, Color.white, Atan2(delta.x, -delta.y) * Rad2Deg);
            }
            for (int i = 1; i <= 39; i++)
            {
                float dx = 71 * (PerlinNoise(i * .64f, seed) - .5f) + 13 * Sin(i * 2.31f + seed);
                var b = new Vector2(centre.x + Clamp(dx, -43, 43), 810 - i * 21 + Sin(i * 4) * 6);
                Arc(a, b, 5 + 2 * Cos(i * 1.27f));
                if (i % 4 == 1)
                {
                    float side = Sign(b.x - a.x);
                    var fork = new Vector2(centre.x + side * 48, b.y - 22);
                    Arc(b, fork, 2.6f);
                    Arc(fork, fork + new Vector2(-side * 8, -32), 1.7f);
                }
                Draw(halo, b, 147, 152, new Color(.72f,.54f,1,.32f));
                a = b;
            }
        }
    }
}

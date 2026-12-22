using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] wyvern, knight, chime, airship;
        readonly Material clouds = new(Resources.Load<Shader>("Coast"));
        static readonly string[] Fossils = { "Crag", "Strata", "Burial", "Talons", "Thorax", "Jawbone" };
        static readonly string[] City = { "Borough", "Abbey", "Turrets", "Procession", "Spire", "Basilica" };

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
            var plates = gorge ? Fossils : City;
            var center = new Vector2(0, 400);
            Draw(beam, center, 1280, 800, gorge ? new Color(.18f, .075f, .14f) : new Color(.063f, .169f, .165f));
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
                    int index = (i + i / 4 + 3 * layer) % plates.Length;
                    var tint = Color.Lerp(new Color(.32f, .33f, .33f), new Color(.80f, .81f, .8f), layer * .45f);
                    float turn = (gorge ? 24 : 7) * Sin(i * 2.3f + layer);
                    Draw(art[plates[index]], p + new Vector2(21, -47), w, w, new Color(0, 0, .03f, .56f), turn);
                    Draw(art[plates[index]], p, w, w, tint, turn, scenery);
                }
            }
            Draw(beam, center, 1280, 800, new Color(.015f, .015f, .015f, .21f));
            foreach (var site in f.Land.Sites)
            {
                var p = site.Position;
                if (Abs(p.y - 400) > 565) continue;
                Draw(art[gorge ? "Crag" : "Borough"], p, 274, 274, new Color(.53f,.53f,.53f), light: scenery);
                if (site is GorgePost post && !post.Wrecked) DrawPost(post, f.Duel == null);
                else Draw(art[site.Wrecked ? "Crater" : "Powder"], p, 98, 84);
                if (site.Wrecked) BurningDepot(p, f.Time - site.Ignited);
            }
            for (int i = 0; i < 12; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                Vector2 p = Project(f, side * (567 + 66 * Cos(i * 2)), i * 396, 1.38f);
                p.y = Repeat(p.y + 519, 2376) - 519;
                if (i < 6 && Abs(p.y - 400) < 870)
                    Draw(art[plates[3 + i % 3]], p, 780, 780, new Color(.68f,.68f,.68f), side * 8, scenery);
                Vector2 wisp = Project(f, side * 367 + 147 * Cos(i + f.Time * .23f), i * 438, 1.8f + .24f * (i % 3));
                wisp.y = Repeat(wisp.y + 200, 1250) - 200;
                Draw(mist, wisp, 686, 246, gorge ? new Color(.83f,.31f,.21f,.27f) : new Color(.26f,.46f,.42f,.46f), -18);
            }
            if (ground.Target != null) Draw(sight, ground.Target.Position, 115 + 6 * Sin(f.Time * 10), 110);
        }

        /// <summary>Frame zero is the release pose. The hollow ring contracts during the final windup.</summary>
        void DrawPost(GorgePost post, bool travelling)
        {
            int frame = RoundToInt(Repeat(-post.Countdown / GorgePost.Period, 1) * 16) % 16;
            Sprite pose = fleet[post.Type][frame];
            var p = post.Position;
            Draw(pose, p + new Vector2(6, -9), pose.rect.width * .27f, pose.rect.height * .27f, new Color(0, 0, 0, .66f));
            Draw(pose, p, pose.rect.width * .27f, pose.rect.height * .27f);
            if (!travelling || !post.Active || post.Countdown >= GorgePost.Warning) return;
            float t = post.Countdown / GorgePost.Warning;
            Draw(halo, post.Muzzle, 85, 85, new Color(1, .26f, .12f, 1 - t));
            Draw(ring, post.Muzzle, 21 + t * 46, 21 + t * 46, Alert);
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
            bool smallBell = guard.Type == Machine.Chorister;
            bool dragon = guard.Type == Machine.Whelp;
            var poses = dragon ? fleet[Machine.Whelp] : smallBell ? chime : airship;
            int index = smallBell ? (int)(Repeat((a - guard.Next) / 2.12f, 1) * 16) % 16 : (int)(a * 25) % 16;
            float w = dragon ? 173 : smallBell ? 92 : 155;
            float h = dragon ? 115 : smallBell ? 130 : 87;
            float angle = dragon ? -Sign(guard.Home) * 22 : smallBell ? 0 : 9 * Sin(3 * a);
            Draw(poses[index], p + new Vector2(9,-16), w, h, new Color(0,0,0,.6f), angle);
            Draw(poses[index], p, w, h, null, angle, smallBell ? scenery : null);
            if (guard.Hit > 0) Draw(halo, p, 92, 92);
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
                for (int side = -1; side <= 1; side++)
                {
                    if (!bells.Final && side == 0) continue;
                    var tower = bells.Tower(side);
                    float countdown = bells.Strike(side) - bells.Phase;
                    if (side == 0 && countdown < -.6f) countdown = 3.48f - bells.Phase;
                    int pose = RoundToInt(Repeat(-countdown * 12, 16)) % 16;
                    float w = side == 0 ? 247 : 177;
                    Draw(art["Spire"], tower + Vector2.down * 82, w * 1.72f, w * 1.72f, new Color(.48f,.52f,.5f), light: scenery);
                    Draw(chime[pose], tower + Vector2.up * (w * .28f), w, w * 328 / 232, light: scenery);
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
            Draw(ring, p, 111, 111, new Color(1,.84f,.42f,.86f));
            if (duel.Hit > 0) Draw(halo, p, 162, 162);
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

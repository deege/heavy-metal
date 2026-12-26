using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] wyvern, knight, stonewing, cantor, sanctum, airship, millWheel;
        readonly Material canal = new(Resources.Load<Shader>("Coast"));
        readonly Material canalClouds = new(Resources.Load<Shader>("Coast"));
        readonly Material clouds = new(Resources.Load<Shader>("Coast"));
        static readonly string[] GorgeRim = { "Strata", "Burial", "Thorax", "Talons", "GorgeWash", "Jawbone", "Strata", "Talons", "Thorax" };
        readonly Material scenery = new(Resources.Load<Shader>("ChapterInk"));
        readonly Material comic = new(Resources.Load<Shader>("ChapterInk"));
        static readonly int ChapterId = Shader.PropertyToID("_Chapter");

        void ChapterCard(int chapter)
        {
            string card = chapter switch { 2 => "BoneChapter", 3 => "BellsChapter", 4 => "StormChapter", 5 => "ShoreChapter", 6 => "ForgeChapter", 7 => "AviaryChapter", 8 => "SyrinxChapter", 9 => "KeepChapter", 10 => "RoostChapter", _ => "Chapter" };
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
                if (gorge)
                {
                    Draw(art["Crag"], p + new Vector2(12, -26), 258, 258, new Color(0, 0, 0, .65f));
                    Draw(art["Crag"], p, 258, 258, new Color(.76f,.76f,.76f), light: scenery);
                }
                if (site is BombRun.Post post && !post.Wrecked) DrawPost(post, f.Duel == null);
                else Draw(art[site.Wrecked ? "Crater" : gorge ? "EscapePowder" : "Powder"], p, 98, 84);
                if (site.Wrecked) BurningDepot(p, f.Time - site.Ignited);
            }
            for (int i = 0; i < 12; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                Vector2 p = Project(f, side * (567 + 66 * Cos(i * 2)), i * 396, 1.38f);
                p.y = Repeat(p.y + 519, 2376) - 519;
                if (gorge && i < 6 && Abs(p.y - 400) < 870)
                    Draw(art[i % 3 == 0 ? "Talons" : i % 3 == 1 ? "Strata" : "Thorax"],
                        p + Vector2.right * side * 67, 719, 719, new Color(.41f,.4f,.4f), side * 8, scenery);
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
            // Overscan the riverbed to cover the outer corners as the cliffs move past.
            float floor = Repeat(ground.Scroll * .22f, 720);
            for (int i = -1; i <= 3; i++)
                Draw(art["GorgeBluff"], new Vector2(0, i * 720 - floor), 3200, 1940,
                    new Color(.047f, .043f, .058f), light: scenery);
            for (int layer = 0; layer < 3; layer++)
            {
                float depth = .41f + layer * .27f;
                int step = layer == 0 ? 505 : 382;
                int first = FloorToInt(ground.Scroll * depth / step);
                for (int i = Max(0, first - 1); i <= first + 4; i++)
                {
                    int side = (i + layer) % 2 == 0 ? 1 : -1;
                    float x = side * (layer * 250 + 86 * Sin(i * 1.27f + layer));
                    Vector2 p = Project(f, x, i * step + layer * 141, depth);
                    if (Abs(p.y - 400) > 985) continue;
                    float w = 1170 - layer * 159 + 120 * Sin(i * 4.12f);
                    string rock = layer == 2 ? GorgeRim[i % GorgeRim.Length] :
                        layer == 0 ? "GorgeWash" : i % 4 == 0 ? "Strata" : "GorgeBluff";
                    var tint = layer == 0 ? new Color(.1f,.09f,.11f) :
                        layer == 1 ? new Color(.19f,.18f,.19f) : new Color(.38f,.37f,.4f);
                    float turn = 24 * Sin(i * 2.3f + layer);
                    Draw(art[rock], p + new Vector2(21, -47), w, w, new Color(0, 0, .03f, .56f), turn);
                    Draw(art[rock], p, w, w, tint, turn, scenery);
                }
            }
            Draw(beam, center, 1280, 800, new Color(.08f, .03f, .05f, f.Duel == null ? .24f : .42f));
        }

        /// <summary>Each bank spans two caches. Decks stay at gameplay depth so bomb locks never slide.
        /// Draw upstream first so the near roofs overlap the next street.</summary>
        void BellCity(Flight f)
        {
            float scroll = f.Ground.Scroll;
            canal.SetVector(TideId, new Vector4(f.Time, scroll, f.Parallax.x, 0));
            Draw(beam, new Vector2(0, 400), 1280, 800, light: canal);
            const int span = Highlands.Span;
            const float first = Highlands.FirstDistrict;
            var city = Highlands.City;
            int nearest = FloorToInt((scroll - first) / span);
            for (int i = nearest + 2; i >= nearest; i--)
            {
                float y = first + i * span - scroll;
                if (y < -560 || y > 1360) continue;
                string plate = city[(i + city.Length) % city.Length].plate;
                Color tint = new(.74f, .78f, .8f);
                Draw(art[plate], new Vector2(0, y), 1280, 1120, tint);
                if (plate == "TideMill")
                {
                    // The 25-frame Blender pass advances three paddles, a quarter turn at 20 fps.
                    var wheel = millWheel[FloorToInt(f.Time * 20) % millWheel.Length];
                    Draw(wheel, new Vector2(176, y - 160), wheel.rect.width, wheel.rect.height, tint);
                }
                BridgeLamps(plate, y, f.Time);
            }
            // The clouds move 32% faster than the grounded city. Draw targets above the haze.
            canalClouds.SetVector(TideId, new Vector4(f.Time, scroll * 1.32f, f.Parallax.x * .32f, f.Parallax.y * .32f));
            Draw(beam, new Vector2(0, 400), 1280, 800, light: canalClouds);
        }

        /// <summary>The four corner lamps sit higher on trusses. Vary their light independently below the clouds.</summary>
        void BridgeLamps(string plate, float y, float time)
        {
            bool truss = plate is "Fishmarket" or "Shipyard" or "TideMill" or "Copperworks" or "Barracks" or "ChainGate";
            for (int bank = -1; bank <= 1; bank += 2)
            for (int rail = -1; rail <= 1; rail += 2)
            {
                float height = y + (truss ? 132 + rail * 69 : 118 + rail * 72);
                if (height < -50 || height > 850) continue;
                float phase = bank * 2.3f + rail * 1.6f;
                float flame = .68f + .19f * Sin(time * 5 + phase) + .13f * Sin(time * 13 - phase);
                float width = 53 + 41 * flame;
                Draw(halo, new Vector2(bank * 280, height), width, width, new Color(1, .52f, .16f, .5f * flame));
            }
        }

        /// <summary>Play the first three recoil frames in 0.2 seconds and use the rest of the cycle to reload.</summary>
        static int RecoilFrame(float countdown)
        {
            float elapsed = Repeat(-countdown, BombRun.Post.Period);
            return RoundToInt(elapsed < .2f ? 15 * elapsed :
                3 + 13 * (elapsed - .2f) / (BombRun.Post.Period - .2f)) % 16;
        }

        /// <summary>Render the post-only routes in site order, replacing wrecks with burning craters.</summary>
        void DrawPosts(Flight f, float time, float range, float width, float height)
        {
            foreach (BombRun.Post post in f.Sites)
            {
                if (Abs(post.Position.y - 400) > range) continue;
                if (!post.Wrecked) DrawPost(post, f.Duel == null, time);
                else
                {
                    Draw(art["Crater"], post.Position, width, height);
                    BurningDepot(post.Position, time - post.Ignited);
                }
            }
        }

        /// <summary>Frame zero is the release pose. The hollow ring contracts during the final windup.</summary>
        void DrawPost(BombRun.Post post, bool travelling, float time = 0)
        {
            int frame = post is GorgePost or CanalPost ? RecoilFrame(post.Countdown) : 0;
            var p = post.Position;
            float angle = 0;
            float scale = post is CanalPost ? .43f : RoyalPost.Scale;
            if (post is RoostPost sentry)
            {
                scale = 134f / 256;
                frame = Aviary.Pose(time, Aviary.Phase(post.Type, post.World.y), 17,
                    post.Active && travelling ? post.Countdown : 10, time - sentry.FiredAt);
                if (sentry.Aimed) angle = Atan2(sentry.Heading.x, -sentry.Heading.y) * Rad2Deg;
            }
            if (post is KeepPost defense)
            {
                scale = 126f / 256;
                frame = Aviary.Pose(time, Aviary.Phase(defense.Type, defense.World.y), 15,
                    post.Active && travelling ? post.Countdown : 10, time - defense.FiredAt);
                if (defense.Aimed) angle = Atan2(defense.Heading.x, -defense.Heading.y) * Rad2Deg;
            }
            if (post is TemplePost temple)
            {
                scale = 126f / 256;
                frame = Aviary.Pose(time, Aviary.Phase(temple.Type, temple.World.y), 12,
                    post.Active && travelling ? post.Countdown : 10, time - temple.FiredAt);
                if (temple.Type == Machine.Deacon) angle = Atan2(temple.Heading.x, -temple.Heading.y) * Rad2Deg;
            }
            if (post is RailPost rail)
            {
                scale = 130f / 256;
                frame = rail.Frame(time, travelling);
                if (rail.Type == Machine.RailPair)
                {
                    Draw(art["RailBed"], p + new Vector2(6, -9), 130, 130, new Color(0,0,0,.66f));
                    Draw(art["RailBed"], p, 130, 130);
                }
                if (rail.Aimed) angle = Atan2(rail.Heading.x, -rail.Heading.y) * Rad2Deg;
            }
            if (post is ForgePost machine)
            {
                scale = .46f;
                frame = machine.Frame(time, travelling);
            }
            if (post is RoyalPost shore && post.Type != Machine.Rampart)
                frame = post.Type is Machine.Battery or Machine.Lobber ? shore.WeaponFrame(time, travelling)
                    : (int)(Repeat(-post.Countdown / BombRun.Post.Period * 4, 1) * 16) % 16;
            if (post is CanalPost { Type: Machine.Sniper } sniper)
            {
                scale = .51f;
                angle = Atan2(sniper.Aim.x, -sniper.Aim.y) * Rad2Deg;
            }
            Sprite pose = fleet[post.Type][frame];
            float w = pose.rect.width * scale, h = pose.rect.height * scale;
            Draw(pose, p + new Vector2(6, -9), w, h, new Color(0, 0, 0, .66f), angle);
            Draw(pose, p, w, h, angle: angle);
            if (post is RoyalPost { Type: Machine.Rampart } tower)
            {
                // The bow tracks the same mark as the warning. Keep the stonework fixed.
                var bow = fleet[Machine.Rampart][tower.WeaponFrame(time, travelling)];
                float bearing = tower.BowAngle(time);
                var aim = new Vector2(Sin(bearing * Deg2Rad), -Cos(bearing * Deg2Rad));
                float recoil = 4 * Sin(PI * Clamp01((time - tower.FiredAt) / .18f));
                var pivot = p - aim * recoil;
                Draw(bow, pivot + new Vector2(3, -4), w, h, new Color(0, 0, 0, .48f), bearing);
                Draw(bow, pivot, w, h, angle: bearing);
            }
            if (post is ForgePost { Type: Machine.WinchGuard } guard) DrawWinchGun(guard, time, frame);
            if (post is ForgePost { Type: Machine.FuseCart })
            {
                var fuse = p + new Vector2(8, 44);
                Draw(halo, fuse, 48, 48, Alert);
                Draw(flash, fuse, 18 + 6 * Sin(time * 28), 13, angle: time * 247);
            }
            if (BombRun.IsPowder(post.Type) || !travelling || !post.Active || post.Countdown >= BombRun.Post.Warning) return;
            float t = post.Countdown / BombRun.Post.Warning;
            if (post is ForgePost { Type: Machine.WinchGuard or Machine.Ladle } forge)
                MarkLane(post.Muzzle, forge.Mark, t);
            if (post is RoostPost { Aimed: true } nozzle) MarkLane(nozzle.Muzzle, nozzle.Muzzle + nozzle.Heading * 535, t);
            if (post is KeepPost { Aimed: true } gun) MarkLane(gun.Muzzle, gun.Muzzle + gun.Heading * 530, t);
            if (post is TemplePost { Type: Machine.Deacon } deacon) MarkLane(deacon.Muzzle, deacon.Muzzle + deacon.Heading * 497, t);
            if (post is RailPost { Aimed: true } aimed) MarkLane(post.Muzzle, aimed.Mark, t);
            if (post is ForgePost { Type: Machine.RailRam })
                MarkLane(post.Muzzle, new Vector2(post.Position.x, 50), t);
            if (post is RoyalPost royal && post.Type != Machine.Battery)
                MarkLane(post.Muzzle, royal.Mark, t);
            if (post is CanalPost { Type: Machine.Watchman or Machine.Sniper } watch)
                MarkLane(post.Muzzle, watch.Mark, t);
            if (post is RailPost { Type: Machine.RailPair } battery)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var tip = battery.Barrel(side);
                    Draw(halo, tip, 54, 54, new Color(1, .26f, .12f, 1 - t));
                    Draw(ring, tip, 11 + t * 17, 11 + t * 17, Alert);
                }
                return;
            }
            Draw(halo, post.Muzzle, 85, 85, new Color(1, .26f, .12f, 1 - t));
            Draw(ring, post.Muzzle, 21 + t * 46, 21 + t * 46, Alert);
        }

        /// <summary>Read a grid of Blender poses in rows starting at the top left.</summary>
        static Sprite[] GridFrames(Texture2D sheet, int side, int rows = 0)
        {
            if (rows == 0) rows = side;
            int w = sheet.width / side, h = sheet.height / rows;
            var poses = new Sprite[side * rows];
            for (int i = 0; i < poses.Length; i++)
                poses[i] = Sprite.Create(sheet, new Rect(i % side * w, (rows - 1 - i / side) * h, w, h),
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
                var pose = fleet[Machine.Whelp][(int)(a * 25) % 16];
                const float w = 173, h = 115;
                float angle = -Sign(guard.Home) * 22;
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
                var image = (dragon.Final ? wyvern : knight)[dragon.BiteFrame];
                float tilt = dragon.Bank;
                // Both dragons bank around the mouth so the fire stays on the volley origin.
                var center = p + dragon.BodyAxis * (width * .095f);
                Draw(image, center + new Vector2(16, -28), width, width * 260 / 480, new Color(0, 0, 0, .58f), tilt);
                Draw(image, center, width, width * 260 / 480, null, tilt);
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
            else if (duel is CounterweightDuel lift) DrawCounterweight(lift);
            else if (duel is RoostGateDuel gate)
            {
                DrawRoostGate(gate);
                return;
            }
            else if (duel is LastWardDuel ward) DrawWard(ward);
            else if (duel is WardenDuel warden)
            {
                DrawWarden(warden);
                return;
            }
            else if (duel is Sentinel sentinel) DrawSentinel(sentinel);
            else if (duel is ThreeCores cores)
            {
                DrawCores(cores);
                return;
            }
            else if (duel is MarshalDuel marshal) DrawMarshal(marshal);
            else if (duel is Jailbreak jail) DrawJailer(jail);
            else if (duel is Press press) DrawPress(press);
            else if (duel is Smith smith) DrawSmith(smith);
            else if (duel is Squadron squadron) DrawMillwing(squadron);
            else if (duel is Pursuit pursuit)
            {
                var tip = pursuit.Lance;
                float glow = (pursuit.Tracking ? 98 : 62) + 6 * Sin(pursuit.Age * 12);
                Draw(halo, tip, glow, glow, new Color(1, .01f, .04f, .95f));
                Draw(fleet[Machine.Pursuer][pursuit.Frame], p, 608, 348);
                if (pursuit.Tracking) MarkLane(tip, pursuit.Mark, .45f);
                Draw(halo, tip, glow * .54f, glow * .54f, new Color(1, .04f, .07f, .82f));
                Draw(flash, tip, glow * .3f, glow * .16f, new Color(1, .8f, .67f));
            }
            else if (duel is Cloudbreaker ship)
            {
                Sprite hull = airship[(int)(ship.Age * 29) % 16];
                if (ship.Phase < 1.5f) CloudEntry(hull, p, 421, 236, ship.Phase);
                if (!ship.Open) return;
                Draw(hull, p, 421, 236);
                if (ship.Phase > 4.34f)
                    Draw(mist, p, 586, 376, new Color(.6f, .49f, .79f, InverseLerp(4.34f, 5, ship.Phase)));
            }
            if (!duel.Open) return;
            Draw(ring, p, 111, 111, new Color(1,.84f,.42f,.86f));
            if (duel.Hit > 0)
            {
                if (duel is Pursuit or Smith) Draw(halo, p, 85, 85, new Color(1, .7f, .45f, .52f));
                else Draw(halo, p, 162, 162);
            }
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

        /// <summary>Backlight a harmless silhouette. The two wisps then part around the live sprite.</summary>
        void CloudEntry(Sprite image, Vector2 p, float width, float height, float phase)
        {
            float strength = SmoothStep(0, 1, phase * 5);
            float flash = Sin(PI * Clamp01(phase));
            float light = strength * (.38f + .62f * flash);
            Draw(halo, p, width * 2.35f, height * 2.1f, new Color(.68f, .53f, 1, light));
            Draw(mist, p, width * 2.7f, height * 1.9f, new Color(.91f, .86f, 1, light));
            // Short, lateral forks stay inside the cloud. Only the full vertical lane deals damage.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 from = p;
                for (int i = 1; i <= 7; i++)
                {
                    float seed = i * 17 + side * 6 + Floor(phase * 4);
                    var to = p + new Vector2(side * width * i * .101f, height * (.18f * Sin(seed) + .028f * i));
                    Vector2 d = to - from;
                    Draw(beam, (to + from) * .5f, 2.6f, d.magnitude + 1,
                        new Color(.84f, .78f, 1, flash * flash), Atan2(d.x, -d.y) * Rad2Deg);
                    from = to;
                }
            }
            if (phase < 1) Draw(image, p, width, height, new Color(.055f, .03f, .13f, strength));
            float split = SmoothStep(0, 1, (phase - .7f) / .78f);
            for (int side = -1; side <= 1; side += 2)
                Draw(mist, p + new Vector2(side * width * (.29f + split * .58f), -height * .16f),
                    width * 1.41f, height * 1.49f, new Color(.58f, .49f, .73f, .83f * (1 - split)), side * 16);
        }

        void DrawStormFlier(Flight.Guard g)
        {
            Sprite pose = Pose(g.Type, g.Age);
            Vector2 p = g.Position;
            float phase = g.Age / StormFlight.Reveal;
            if (phase < 1.5f) CloudEntry(pose, p, 154, 115, phase);
            if (g.InCloud) return;

            float bank = g.Type == Machine.Dragoon ? 0 : 7 * Sin(g.Age * 3.2f);
            Draw(pose, p + new Vector2(8, -19), 154, 115, new Color(.045f, .025f, .12f, .58f), bank);
            Draw(pose, p, 154, 115, null, bank);
            if (g.Hit > 0) Draw(halo, p, 92, 92);
            if (g.Type == Machine.Dragoon && g.Dive != Vector2.zero && g.Beat == 0)
            {
                float left = (StormFlight.LanceFire - g.Age) / (StormFlight.LanceFire - StormFlight.LanceLock);
                MarkLane(g.Muzzle, g.Muzzle + g.Dive, left);
                Draw(halo, g.Muzzle, 86, 86, new Color(1, .5f, .18f, 1 - left));
            }
            if (g.Shield == 0) return;
            Color shield = new(.37f, .95f, 1, .36f + .19f * g.Shield);
            for (int x = -88; x <= 88; x += 8)
            {
                var segment = p + new Vector2(x, -StormFlight.ShieldDepth(x));
                Draw(beam, segment, 8.6f, 3, shield, Atan(.0052f * x) * Rad2Deg);
            }
            for (int i = 0; i < g.Shield; i++)
                Draw(beam, p + new Vector2(12 * (i - 1), -60), 6, 6, shield, 45);
        }

        /// <summary>Wind drives both rain layers to port. Keep storm lighting behind actors and combat cues.</summary>
        void Stormline(Flight f)
        {
            float y = f.Ground.Scroll;
            if (y < 2800 || f.Cleared) return;
            float ascent = InverseLerp(3050, 6350, y);
            float eye = SmoothStep(0, 1, InverseLerp(9740, 11550, y));
            var boss = f.Coast.Boss;
            if (boss is { Queen: true }) ascent *= .39f;
            float t = f.Time;
            clouds.SetVector(TideId, new Vector4(t, y, ascent, eye));
            Draw(beam, new Vector2(0, 400), 1280, 800, light: clouds);

            // Glow blooms only along the bank that is about to release the ambush.
            if (f.Duel is Cloudbreaker { Open: false } ship)
                Draw(halo, ship.Target, 1070, 840, new Color(.71f, .59f, 1, .56f * Sin(PI * ship.Phase)));
            if (boss is { Lightning: true })
                Draw(halo, new Vector2(boss.StrikeX, 400), 680, 1680, new Color(.74f, .61f, 1, .51f));

            float rain = InverseLerp(2800, 4100, y) * (1 - eye * .48f);
            for (int i = 0; i < 96; i++)
            {
                float depth = i < 42 ? .54f : 1;
                float x = Repeat(193 * i - t * 287 * depth, 1360) - 680;
                float v = Repeat(i * 617 + (y * 2.45f + t * 765) * depth, 920);
                Draw(beam, new Vector2(x, 860 - v), 1.7f * depth, (33 + i % 23) * depth,
                    new Color(.73f, .65f, .85f, rain * (.14f + .21f * depth)), -18);
            }
        }

        void BoltLane(CoastBoss storm)
        {
            Vector2 centre = new(storm.StrikeX, 400);
            Draw(beam, centre, 124, 800, storm.Warning ? new Color(.61f,.39f,1,.24f) : new Color(.64f,.44f,.96f,.59f));
            if (storm.Warning)
            {
                float charge = InverseLerp(2, 3.48f, storm.Clock);
                for (int side = -1; side <= 1; side += 2)
                    Draw(beam, centre + Vector2.right * (61 * side), 2, 800,
                        new Color(.84f, .71f, 1, .36f + .52f * charge));
                MarkLane(centre + Vector2.up * (430 - Repeat(charge * 165, 55)), Vector2.down);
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

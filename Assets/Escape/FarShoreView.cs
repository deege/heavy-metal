using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] estates = new Sprite[16];
        readonly Sprite[] currents = new Sprite[16];
        readonly Material spill = new(Resources.Load<Shader>("Coast"));
        static readonly int ShoreViewId = Shader.PropertyToID("_ShoreView");
        readonly Sprite[] canvas, courier, villagers;

        void LoadCourt()
        {
            spill.EnableKeyword("COURT_FLOW");
            var relief = art["ShoreRelief"].texture;
            scenery.SetTexture("_ShoreRelief", relief);
            canal.SetTexture("_ShoreRelief", relief);
            for (int i = 0; i < estates.Length; i++)
            {
                estates[i] = art[$"Estate{i:D2}"];
                art.TryGetValue($"Current{i:D2}", out currents[i]);
            }
            foreach (var type in new[] { Scout, Falcon, Duelist, Arbalest, Priestess, Keeper, Scythe, Standard,
                         Griffin, Thorn, Twin, Wagon, Battery, Alchemist, Lobber, Pursuer })
                fleet[type] = GridFrames(art[type + "Strip"].texture, 4);
            fleet[Rampart] = GridFrames(art["RampartStrip"].texture, 2, 1);
            fleet[Millwing] = GridFrames(art["HullStrip"].texture, 4);
        }

        /// <summary>Decks, mills and townspeople share the Blender projection. The water, airships,
        /// cloud banks and loose petals pass at independent speeds above and below them.</summary>
        void FarBank(Flight f)
        {
            System.Array.Clear(casters, 0, casters.Length);
            float t = f.Time, scroll = f.Ground.Scroll;
            var centre = new Vector2(0, 400);
            float end = t - f.Shore.EscapeAt;
            float visibility = 1 - SmoothStep(0, 1, end * .5f);
            var view = new Vector4(f.Parallax.x, f.Parallax.y, scroll, visibility);
            scenery.SetVector(ShoreViewId, view);
            canal.SetVector(ShoreViewId, view);
            canal.SetVector(TideId, new Vector4(t, scroll, f.Parallax.x, 1));
            spill.SetVector(TideId, new Vector4(t, 0, 0, 0));
            Draw(beam, centre, 1280, 800, light: canal);
            if (end < 2)
            {
                int nearest = FloorToInt(scroll / 800);
                var tint = new Color(.64f, .57f, .64f, visibility);
                for (int i = Min(15, nearest + 1); i >= Max(0, nearest - 1); i--)
                {
                    float y = 400 + i * 800 - scroll;
                    Draw(estates[i], new Vector2(0, y + 140), 1280, 1160, tint, light: scenery);
                    if (currents[i] != null)
                        Draw(currents[i], new Vector2(0, y + 140), 1280, 1160, light: spill);
                    if (i is >= 3 and <= 6)
                    {
                        var mill = new Vector2(i % 2 == 0 ? -360 : 360, y + 87);
                        Draw(canvas[(int)(t * 6 + i * 3) % 16], mill, 266, 191, tint);
                    }
                    if (i == 0) Spray(new Vector2(-478, y - 66), t, .8f);
                    if (i is 7 or 8) Spray(new Vector2(0, y - (i == 7 ? 29 : 100)), t, 1);
                    if (i is 2 or 6 or 8) Spray(new Vector2(0, y + 381), t, .58f);
                    if (i is >= 2 and < 7 or > 8 and < 14)
                        for (int j = 0; j < 4; j++)
                        {
                            float walk = Sin(t * .34f + j * 2.4f);
                            var p = new Vector2((j % 2 == 0 ? -1 : 1) * (182 + j * 9), y + 82 * walk);
                            Draw(villagers[(int)(t * 14 + j) % 16], p, 33, 36, tint);
                        }
                }

                // A courier crosses the route above the roofs. Its shadow falls on the
                // slower quay, separating the two planes even at the aqueduct stop.
                if (scroll < 11800)
                {
                    float pass = (scroll * 1.48f + t * 37 + 520) / 2150;
                    float side = FloorToInt(pass) % 2 == 0 ? -1 : 1;
                    var p = new Vector2(side * (485 + 65 * Sin(t * .48f)), 1150 - Repeat(pass, 1) * 2150);
                    var ship = courier[(int)(t * 14) % 16];
                    Draw(ship, p + new Vector2(39, -92), 207, 181, new Color(0,0,0,.32f), side * 14);
                    Draw(ship, p - f.Parallax * .85f, 252, 221, tint, side * 14);
                }
                canalClouds.SetVector(TideId, new Vector4(t, scroll * 1.68f, f.Parallax.x * 1.4f, f.Parallax.y));
                Draw(beam, centre, 1280, 800, light: canalClouds);
                foreach (RoyalPost site in f.Sites)
                {
                    if (Abs(site.Position.y - 400) > 490) continue;
                    if (!site.Wrecked) DrawPost(site, f.Duel == null, t);
                    else
                    {
                        Draw(art["Crater"], site.Position, 101, 91);
                        BurningDepot(site.Position, t - site.Ignited);
                    }
                }
                if (f.Ground.Target != null) Draw(sight, f.Ground.Target.Position, 119 + 5 * Sin(t * 10), 111);
                for (int j = 0; j < 39; j++)
                {
                    float speed = 1.46f + j % 5 * .14f;
                    float x = Repeat(93 * j - t * 52 + 35 * Sin(t + j) - speed * f.Parallax.x, 1320) - 660;
                    float y = Repeat(227 * j - speed * (scroll + f.Parallax.y) - t * 63, 844) - 22;
                    Draw(beam, new Vector2(x, y), 3 + 3 * Sin(t * 4 + j), 7 * speed, new Color(1, .52f, .61f, .52f * visibility), j * 45 + t * 82);
                }
            }
        }

        /// <summary>Project spray from the lip's landing point. Mist rises while foam drifts downstream.</summary>
        void Spray(Vector2 foot, float t, float scale)
        {
            for (int j = 0; j < 3; j++)
            {
                float age = Repeat(t * .83f + j / 3f, 1);
                float width = (58 + 128 * age) * scale;
                Draw(ring, foot + Vector2.down * (age * 48 * scale), width, width * .32f,
                    new Color(.62f, .91f, .92f, .39f * (1 - age)));
                float lift = Repeat(t * .74f + j / 3f, 1);
                var plume = new Vector2((j - 1) * 45 + 9 * Sin(t * 3 + j), 32 * lift);
                Draw(mist, foot + plume * scale, 95 * scale, (47 + 51 * lift) * scale,
                    new Color(.8f,.92f,1,.71f * (1 - lift)));
            }
            for (int j = 0; j < 16; j++)
            {
                float age = Repeat(t * (1.6f + .18f * (j % 4)) + j * .43f, 1);
                float x = Sin(j * 47) * (39 + 36 * age);
                float h = (90 + j % 5 * 14) * age * (1 - age);
                Draw(beam, foot + new Vector2(x, h - age * 16) * scale, 2, 4 * scale,
                    new Color(.79f,.93f,1,.74f * (1 - age)), x * (.5f - age));
            }
        }

        // Left and right sunstones in the five frames following a heal, in playfield units.
        static readonly (Vector2 left, Vector2 right)[] Sunstones =
        {
            (new(-26, 43), new(24, 40)), (new(-30, 42), new(24, 38)),
            (new(-35, 37), new(27, 33)), (new(-40, 29), new(31, 26)),
            (new(-44, 19), new(35, 16))
        };

        void DrawCourtGuard(Flight.Guard g, Flight level)
        {
            var p = g.Position;
            int frame = FarShore.CourtFrame(g);
            var pose = fleet[g.Type][frame];
            float width = g.Type == Griffin ? 196 : 146;
            float height = g.Type == Griffin ? 129 : 128;
            float tilt = g.Type == Falcon ? Atan2(g.Dive.x, -g.Dive.y) * Rad2Deg : 0;
            if (g.Type == Twin)
                Draw(pose, FarShore.Double(g), -width, height, new Color(.64f,.86f,1,.61f), -tilt);
            bool healing = g.Type == Priestess && g.Beat > 0 && g.Hit > 0 && frame is >= 8 and <= 12;
            if (g.Type == Standard || healing)
                foreach (var ally in level.Guards)
                {
                    if (ally == g) continue;
                    if (healing ? !FarShore.InHealingRange(g, ally) : (p - ally.Position).sqrMagnitude > 310 * 310) continue;
                    var start = p;
                    if (healing)
                    {
                        var hands = Sunstones[frame - 8];
                        start += ally.Position.x < p.x ? hands.left : hands.right;
                    }
                    var delta = ally.Position - start;
                    var color = healing ? Color.cyan : Alert;
                    Draw(beam, start + delta * .5f, 2, delta.magnitude, color, -Atan2(delta.x, delta.y) * Rad2Deg);
                    Draw(halo, ally.Position, 103, 99, color);
                }
            Draw(pose, p + new Vector2(15,-26), width, height, new Color(0,0,0,.38f), tilt);
            Draw(pose, p, width, height, angle: tilt);
            if (FarShore.Reflecting(g))
            {
                Draw(halo, p, 171, 171, new Color(.84f,.46f,.93f,.7f));
                Draw(ring, p, 99, 93, new Color(1,.66f,.84f));
            }
            if (FarShore.Locks(g))
                MarkLane(g.Type == Falcon ? FarShore.LanceTip(p, g.Dive) : p, p + g.Dive * 537, (1.85f - g.Age) / .85f);
            if (g.Hit > 0)
            {
                Draw(halo, p, 103, 103);
                if (g.Type == Griffin) Draw(ring, p, 568 * (1 - g.Hit / .35f), 111, new Color(1,.85f,.74f,g.Hit));
            }
        }

        void DrawMillwing(Squadron ship)
        {
            Draw(Pose(Millwing, ship.Age), ship.Center, 480, 316);
            for (int i = 0; i < ship.Engines.Length; i++)
            {
                int side = i * 2 - 1;
                Vector2 p = ship.Rotor(side);
                if (ship.Engines[i] == 0)
                {
                    Draw(soot, p, 98, 107, angle: ship.Age * 58);
                    continue;
                }
                Draw(canvas[(int)(ship.Age * 13) % 16], p, side * 166, 166);
                Draw(ring, p, 122, 122, new Color(1,.63f,.21f,.55f));
                Draw(Pose(Falcon, ship.Age), ship.Knight(side), 149, 130, angle: Squadron.KnightAngle(side) * Rad2Deg);
            }
        }

        /// <summary>Let the knight escape before the barge arrives. The rider turns back after seeing the cages.</summary>
        void Transport(Flight f)
        {
            float t = f.Time - f.Shore.EscapeAt;
            if (t < 1.7f)
            {
                var escape = Vector2.Lerp(f.Shore.RetreatFrom, new Vector2(510, 1100), SmoothStep(0, 1, t / 1.7f));
                Draw(Pose(Pursuer, f.Time), escape, 584, 334, angle: 164 * SmoothStep(0, 1, t * 2));
            }
            float x = 1340 - 348 * (t - 1.21f);
            if (Abs(x) < 1440)
            {
                Wake(new Vector2(x + 566, 480), t, 294);
                Draw(art["RoyalBarge"], new Vector2(x, 449), 1536, 816);
            }
            float turn = SmoothStep(0, 1, (t - 7.1f) / 1.35f);
            var riderPos = Vector2.Lerp(f.RiderCenter, new Vector2(0, 204), SmoothStep(0, 1, t / 2));
            riderPos += new Vector2(67 * Sin(turn * PI), -350 * SmoothStep(0, 1, t - 8));
            Draw(rider[f.Frame], riderPos, 190, 168 * Flight.RiderScale, angle: turn * 180);
            float inset = SmoothStep(0, 1, (t - 4.75f) * 3) * (1 - SmoothStep(0, 1, (t - 6.97f) * 3));
            if (inset > 0) Draw(art["Cargo"], new Vector2(0,400), 1280, 800, new Color(1,1,1,inset));
        }
    }
}

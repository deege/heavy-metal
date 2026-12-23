using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] works = new Sprite[16];
        readonly Sprite[] rigs = new Sprite[16];

        void LoadForge()
        {
            for (int i = 0; i < works.Length; i++)
            {
                works[i] = art[$"Works{i:D2}"];
                rigs[i] = art[$"Rig{i:D2}"];
            }
            foreach (var type in new[] { Riveter, TongHawk, Bellows, CinderImp, SlagRay, ChainHarrier, Leech,
                         QuenchWitch, SparkWheel, AshReaver, RailRam, Ladle, NailBattery, WinchGuard, Sluice,
                         FuseCart, StampingPress, Forgemaster })
                fleet[type] = GridFrames(art[type + "Strip"].texture, 4,
                    type is StampingPress or Forgemaster or FuseCart ? 4 : 8);
        }

        /// <summary>Raised machinery drifts against its deck as it passes the camera. Keep the
        /// displacement local to each section so it cannot accumulate over the flight.</summary>
        internal static Vector2 RigOffset(float deckY, Vector2 parallax) =>
            new Vector2(0, Clamp((deckY - 400) * .022f, -11, 11)) - parallax * .22f;

        /// <summary>Keep the tracks at depth one. Draw every deck before the machinery above its joints.</summary>
        void ForgeWorks(Flight f)
        {
            System.Array.Clear(casters, 0, casters.Length);
            float t = f.Time, scroll = f.Ground.Scroll;
            scenery.SetFloat(ClockId, t);
            canal.SetVector(TideId, new Vector4(t, scroll, f.Parallax.x, 2));
            Draw(art["ForgeLinks"], new Vector2(0, 400), 1280, 800, light: canal);
            if (scroll < 2200)
            {
                // The prison transport from the Far Shore passes beneath the first crossing.
                float y = 968 - scroll * 1.21f;
                Draw(art["RoyalBarge"], new Vector2(0, y), 753, 376, new Color(.67f,.64f,.65f), 90);
            }
            Atmosphere(f);
            int deck = FloorToInt(scroll / 800);
            int first = Max(0, deck - 1), last = Min(works.Length - 1, deck + 1);
            for (int k = last; k >= first; k--)
            {
                float y = 400 + 800 * k - scroll;
                Draw(works[k], new Vector2(0, y + 100), 1280, 1120, light: scenery);
                for (int side = -1; side <= 1; side += 2)
                    for (int j = -1; j <= 1; j++)
                        LampGlow(new Vector2(side * 296, y + 33 + j * 345), 96, t);
            }
            for (int k = last; k >= first; k--)
            {
                float y = 400 + 800 * k - scroll;
                var shift = RigOffset(y, f.Parallax);
                Draw(rigs[k], new Vector2(0, y + 100) + shift, 1320, 1120, light: scenery);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (k is >= 10 and <= 12)
                    {
                        for (int j = -1; j <= 1; j++)
                            QuenchSpout(new Vector2(111 * side, y - 10 + j * 255) + shift, t + j + 3);
                    }
                    if (k is 3 or 4)
                    {
                        var skip = new Vector2(side * 79, y + 309 * Sin(t * .82f) * side);
                        Draw(art["HoistChain"], new Vector2(skip.x, y), 19, 805, new Color(.65f,.61f,.58f));
                        Draw(art["CoalSkip"], skip + new Vector2(9,-22), 131, 146, new Color(0,0,0,.63f));
                        Draw(art["CoalSkip"], skip, 131, 146);
                    }
                    if (k is 5 or 6)
                    {
                        float drop = y + 120 * side * (k == 5 ? 1 : -1);
                        var foot = new Vector2(side * 334, drop + 24) + shift;
                        Draw(halo, foot, 209, 287, new Color(1,.24f,.04f,.48f));
                        ForgeSpray(foot, t);
                    }
                }
            }
            for (int i = 0; i < 8; i++)
            {
                var p = Project(f, (i % 2 == 0 ? 473 : -473) + 58 * Sin(t + i), i * 161, 1.42f);
                p.y = Repeat(p.y + 125 + t * 26, 1288) - 125;
                Draw(mist, p, 507, 198, new Color(.82f,.60f,.5f,.21f), 17 * Sin(t * .39f + i));
            }
            ForegroundChains(f);
            foreach (ForgePost site in f.Forge.Sites)
            {
                if (Abs(site.Position.y - 400) > 490) continue;
                if (!site.Wrecked) DrawPost(site, f.Duel == null, t);
                else
                {
                    Draw(art["Crater"], site.Position, 112, 96);
                    BurningDepot(site.Position, t - site.Ignited);
                }
            }
            if (f.Ground.Target != null) Draw(sight, f.Ground.Target.Position, 120 + 5 * Sin(t * 10), 115);
        }

        /// <summary>Pin the falling bands to the painted elbow and break them into foam at the waterline.</summary>
        void QuenchSpout(Vector2 lip, float t)
        {
            var foot = lip + Vector2.down * 55;
            Draw(beam, lip + Vector2.down * 27, 24, 56, new Color(.16f,.37f,.49f));
            Draw(beam, lip + new Vector2(-3, -27), 15, 56, new Color(.39f,.67f,.78f));
            for (int i = 0; i < 7; i++)
            {
                float age = Repeat(t * 2.9f + i * .39f, 1);
                float x = 9 * Sin(i * 13);
                Draw(shard, lip + new Vector2(x, -9 - 38 * age), 3, 17, new Color(.71f,.9f,.99f,.78f));
                Draw(mist, foot + new Vector2(x * 2, 8 * Sin(age * PI)), 25, 15, new Color(.66f,.86f,.95f,.86f));
            }
            Spray(foot, t, .74f);
        }

        void ForgeSpray(Vector2 foot, float t)
        {
            for (int i = 0; i < 18; i++)
            {
                float age = Repeat(t * (1.2f + i % 4 * .25f) + .318f * i, 1);
                float x = Sin(i * 71) * (14 + 72 * age);
                var p = foot + new Vector2(x, (140 + 57 * (i % 4)) * age * (1 - age) - 28 * age);
                Draw(shard, p, 4, 11, new Color(1,.63f,.13f,1 - age), x * (.5f - age));
                if (i >= 3) continue;
                float lift = Repeat(t * .54f + i / 3f, 1);
                Draw(mist, foot + new Vector2(23 * Sin(t + i), 114 * lift), 170, 110,
                    new Color(1,.73f,.53f,.59f * (1 - lift)));
            }
        }

        /// <summary>The grip is fixed to the rig. The launcher swivels towards the locked mark and
        /// the loaded bolt leaves the guide on the same tick that its projectile takes over.</summary>
        void DrawWinchGun(ForgePost post, float time, int frame)
        {
            float age = time - post.FiredAt;
            float side = -Sign(post.Position.x);
            float ready = post.Active ? SmoothStep(0, 1, InverseLerp(1.55f, .82f, post.Countdown)) : 0;
            if (age < .6f) ready = 1 - SmoothStep(0, 1, InverseLerp(.24f, .6f, age));
            float angle = LerpAngle(side * 72, Atan2(post.Aim.x, -post.Aim.y) * Rad2Deg, ready);
            var axis = new Vector2(Sin(angle * Deg2Rad), -Cos(angle * Deg2Rad));
            float kick = Clamp01(1 - Abs(age - .072f) / .1f);
            Vector2 hand = post.Position + Vector2.up * (frame == 24 ? 0 : 4 + kick * 5);
            if (frame is >= 19 and <= 22) hand += new Vector2(4, 2);
            Draw(art["WinchGun"], hand + axis * (2 - 10 * kick), 56, 21, angle: angle - 90);
            if (age < .32f) return;
            var tip = hand + axis * SmoothStep(22, 42, InverseLerp(.32f, .58f, age));
            Draw(rounds[Ammo.Harpoon], tip - axis * 12, 18, 26, angle: angle);
        }

        /// <summary>Follow the cloud's earlier turns with expanding, thinning wisps of condensation.</summary>
        void CloudWake(Flight.Guard g)
        {
            float speed = -Sign(g.Home) * Sin(g.Age * 1.85f);
            for (int i = 0; i < 10; i++)
            {
                float t = Repeat(g.Age * 1.5f + i * .1f, 1);
                float age = g.Age - t * .59f;
                if (age < 0) continue;
                float turn = Sin(age * 1.85f) * Sign(g.Home);
                var p = ChainForge.RiderPath(g.Home, age) + new Vector2(28 * turn + 38 * Sin(i * 32), -56 + t * 86);
                float w = 53 + 122 * t;
                Draw(mist, p, w, w * .53f, new Color(.53f,.84f,.97f,.6f * (1 - t)), -22 * speed);
                Draw(shard, p + Vector2.down * t * 130, 3, 12, new Color(.64f,.93f,1,1 - t), -15 * turn);
            }
        }

        /// <summary>Follow the two modeled burners through the bank. Only the fading exhaust drifts away.</summary>
        void HarrierExhaust(Flight.Guard g, float bank)
        {
            var across = new Vector2(Cos(bank * Deg2Rad), Sin(bank * Deg2Rad));
            var up = Vector2.Perpendicular(across);
            for (int side = -1; side <= 1; side += 2)
            {
                var jet = g.Position + across * (13 + side * 44) + up * 15;
                var direction = across * (side * .15f) - up;
                for (int i = 0; i < 4; i++)
                {
                    float t = Repeat(3 * g.Age + .25f * i + side * .08f, 1);
                    var p = jet + direction * (31 + 48 * t);
                    Draw(mist, p, 23 + 32 * t, 38 + 29 * t, new Color(.35f,.26f,.24f,.62f * (1 - t)), bank);
                }
                Draw(halo, jet + direction * 16, 54, 83, new Color(1,.31f,.04f,.8f), bank + side * 9);
            }
        }

        void DrawForgeGuard(Flight.Guard g)
        {
            int frame = ChainForge.Frame(g);
            var image = fleet[g.Type][frame];
            var p = g.Position;
            float size = g.Type switch
            {
                QuenchWitch => 197, SlagRay or Bellows or TongHawk => 172,
                ChainHarrier => 159, _ => 132
            };
            float tilt = ChainForge.Bank(g);
            if (g.Type == QuenchWitch) CloudWake(g);
            if (ChainForge.Marking(g))
            {
                var tip = ChainForge.Socket(g);
                MarkLane(tip, tip + g.Dive * 545, Clamp01((1.65f - g.Age) / .9f));
            }
            Draw(image, p + new Vector2(16, -24), size, size, new Color(0,0,0,.53f), tilt);
            if (g.Type == ChainHarrier) HarrierExhaust(g, tilt);
            Draw(image, p, size, size, angle: tilt);
            if (frame is >= 21 and < 24)
            {
                float power = (frame - 20) / 3f;
                int barrels = g.Type == TongHawk ? 1 : 0;
                for (int side = -barrels; side <= barrels; side += 2)
                {
                    var tip = ChainForge.Socket(g, side, frame);
                    Draw(halo, tip, 68, 68, new Color(1,.26f,.13f,power));
                    Draw(flash, tip, power * 30, power * 19, angle: g.Age * 220);
                }
            }
            if (g.Hit > 0) Draw(halo, p, 95, 95);
        }

        void DrawPress(Press boss)
        {
            Draw(fleet[StampingPress][boss.Frame], boss.Center, 390, 390);
            if (boss.Open) Draw(halo, boss.Target, 117, 117, new Color(.21f,.8f,1,.59f));
            else if (boss.Phase < 1.6f)
            {
                Draw(halo, boss.Anvil, 238, 112, new Color(1,.22f,.04f,boss.Phase * .6f));
                for (int i = -4; i <= 4; i++)
                {
                    float a = i * .32f;
                    if (Abs(a - boss.Gap) < .1f) continue;
                    Draw(shard, boss.Anvil + new Vector2(Sin(a), -Cos(a)) * 103, 8, 46, Alert, a * Rad2Deg);
                }
            }
        }

        /// <summary>Unlit chains warn of the pickup. A row of chevrons points along the return stroke.</summary>
        void DrawSmith(Smith boss)
        {
            var deck = boss.Center + new Vector2(20,-182);
            Draw(art["Gantry"], new Vector2(0, deck.y - 28), 1068, 78);
            Draw(art["ForgeCarriage"], deck, 436, 170);
            Draw(fleet[Forgemaster][boss.Frame], boss.Center, 474, 474);
            if (!boss.Open) return;
            if (boss.Phase > 4)
                Draw(halo, boss.Hammer, 162, 140, new Color(1,.32f,.05f,Clamp01(1 - Abs(boss.Phase - 4.85f))));
            Draw(art["Gantry"], new Vector2(0, boss.Hook.y), 1214, 64);
            Draw(art["Gantry"], new Vector2(0, 9), 1115, 45);
            for (int i = -2; i <= 2; i++)
            {
                var vent = new Vector2(boss.Vent(i), 17);
                Draw(art["ForgeVent"], new Vector2(-vent.x, vent.y), 106, 62, new Color(.34f,.34f,.34f));
                Draw(art["ForgeVent"], vent, 106, 62, boss.Venting ? Color.white : Color.gray);
                if (boss.Phase is >= 2.66f and < 3.25f)
                    ForgeSpray(vent, boss.Age);
                if (boss.Venting)
                {
                    Draw(halo, vent, 139, 159, new Color(1,.27f,.04f,.85f));
                    Draw(chevron, vent + Vector2.up * 32, 31, 23, Alert, 180);
                    Draw(ring, vent, 64, 23, Alert);
                }
            }
            float lowered = SmoothStep(0, 1, boss.Phase * 2) * (1 - SmoothStep(0, 1, (boss.Phase - 5) * 2));
            var end = Vector2.Lerp(boss.Hook, boss.Weight, lowered);
            var delta = boss.Hook - end;
            float angle = -Atan2(delta.x, delta.y) * Rad2Deg;
            var fire = boss.Braking ? new Color(1,.11f,.09f) : Alert;
            if (boss.Hot)
            {
                Draw(beam, end + delta * .5f, 27, delta.magnitude, new Color(1,.22f,.05f,.53f), angle);
                Draw(halo, end, 170, 170, fire);
            }
            if (delta.magnitude > 1)
            {
                Draw(art["HoistChain"], end + delta * .5f, 37, delta.magnitude, boss.Hot ? fire : Color.gray, angle);
                Draw(art["Bearing"], end + Vector2.up * 22, 66, 31);
            }
            Draw(art["Bearing"], boss.Hook, 135, 60);
            Draw(art["Flywheel"], end, 78, 78, null, boss.Age * 228);
            Draw(ring, end, 76, 76, boss.Hot ? fire : Color.gray);
            if (boss.Braking || boss.Phase < 1.05f)
            {
                int dir = boss.Braking ? boss.Side : -boss.Side;
                for (int i = 0; i < 3; i++)
                    Draw(chevron, end + Vector2.right * dir * (65 + 31 * i), 36, 25, fire, dir * 90);
            }
        }
    }
}

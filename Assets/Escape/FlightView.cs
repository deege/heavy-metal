using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Reuses ordered, unlit sprites under one fixed orthographic camera.</summary>
    internal sealed partial class FlightView
    {
        readonly Transform root;
        readonly Dictionary<string, Sprite> art = new();
        readonly List<SpriteRenderer> pool = new();
        readonly Sprite[] rider = new Sprite[Flight.RiderFrames];
        readonly Sprite[] winch, sentry, optics, skiff, drone, tower, bell, gargoyle, harrier;
        readonly Sprite[] maiden, imp, moth;
        readonly Sprite[] iris, portcullis, kegs;
        readonly Dictionary<Machine, Sprite[]> prisonFliers = new();
        readonly Dictionary<Machine, Sprite[]> gorgeFliers = new();
        readonly Sprite chevron;
        readonly Sprite orb, flash, pivot, beam, halo, ring, bomb, sight;
        readonly Material searchlight = new(Resources.Load<Shader>("Searchlight"));
        readonly Material[] projections = new Material[2];
        readonly Material combatLight;
        readonly Dictionary<string, Material> flows = new();
        static readonly int ClockId = Shader.PropertyToID("_Clock");
        static readonly int LampId = Shader.PropertyToID("_Lamp");
        static readonly int CastersId = Shader.PropertyToID("_Casters");
        Material spriteMaterial;
        readonly Material chrome = new(Resources.Load<Shader>("Chrome"));
        static readonly int WaveId = Shader.PropertyToID("_WingImpact");
        Vector2 shake;
        bool striking;
        int used;

        internal FlightView(Transform root)
        {
            this.root = root;
            foreach (var texture in Resources.LoadAll<Texture2D>("Art"))
                art.Add(texture.name, SpriteFor(texture));
            LoadCoast();
            LoadCourt();
            LoadForge();
            LoadAviary();
            LoadTemple();
            LoadKeep();
            LoadRoost();
            canvas = GridFrames(art["CanvasStrip"].texture, 4);
            villagers = GridFrames(art["FarmhandStrip"].texture, 4);
            courier = GridFrames(art["CourierStrip"].texture, 4);
            comic.SetFloat("_Card", 1);
            foreach (var type in new[] { Machine.Ballista, Machine.Mortar, Machine.Scorpion, Machine.Oracle,
                         Machine.Whelp, Machine.Kite, Machine.Wraith, Machine.Spinner, Machine.Wasp, Machine.Herald })
                fleet[type] = Frames(type.ToString(), 16);
            foreach (var type in new[] { Machine.Glasswing, Machine.Rook, Machine.Censer, Machine.Reaper,
                         Machine.Organist, Machine.Seraph, Machine.Prism, Machine.Binder, Machine.Chimera,
                         Machine.Watchman, Machine.Brazier, Machine.Capstan, Machine.Basilisk, Machine.Sniper })
                fleet[type] = GridFrames(art[type + "Strip"].texture, 4);
            wyvern = Frames("Wyvern", 16);
            knight = Frames("BoneKnight", 16);
            stonewing = Frames("Stonewing", 16);
            millWheel = GridFrames(art["MillWheel"].texture, 5);
            cantor = Frames("Cantor", 16);
            sanctum = Frames("Sanctum", 16);
            canal.EnableKeyword("CANAL");
            canalClouds.EnableKeyword("CANAL_CLOUDS");
            airship = Frames("TempestShip", 16);
            clouds.EnableKeyword("CLOUDS");
            pieces = BreakupSheet(art["Wreckage"].texture);
            fireball = BreakupSheet(art["Detonation"].texture);
            for (int i = 0; i < rider.Length; i++) rider[i] = art["Rider" + i];
            winch = Frames("Gatekeeper", 16);
            sentry = Frames("Sentry", 16);
            optics = Frames("Optic", 17);
            iris = GridFrames(art["EscapeIrisStrip"].texture, 5);
            portcullis = GridFrames(art["Portcullis"].texture, 4, 2);
            kegs = GridFrames(art["EscapeFuseStrip"].texture, 4, 2);
            for (int i = 0; i < gateEnds.Length; i++)
                gateEnds[i] = Sprite.Create(winch[0].texture, new Rect(i * 880, 0, 400, 392),
                    new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
            skiff = Frames("Skiff", 16);
            drone = Frames("Drone", 16);
            tower = Frames("Tower", 16);
            bell = Frames("Bell", 16);
            gargoyle = Frames("Gargoyle", 22);
            harrier = Frames("Harrier", 16);
            maiden = Frames("Maiden", 16);
            imp = Frames("Imp", 16);
            moth = Frames("Moth", 16);
            foreach (var type in new[] { Machine.Drone, Machine.Gargoyle, Machine.Harrier, Machine.Imp, Machine.Moth })
            {
                int rows = type == Machine.Gargoyle ? 6 : 4;
                prisonFliers[type] = GridFrames(art[$"Escape{type}Strip"].texture, 4, rows);
                gorgeFliers[type] = GridFrames(art[$"Gorge{type}Strip"].texture, 4, rows);
            }
            for (int i = 0; i < colony.Length; i++) colony[i] = art["Colony" + i];
            for (int i = 0; i < patrol.Length; i++) patrol[i] = art["Patrol" + i];
            for (int i = 0; i < drive.Length; i++) drive[i] = art["Drive" + i];
            chevron = Paint(64, (x, y, r) =>
            {
                float edge = Abs(y + .52f - Abs(x) * 1.2f);
                if (edge > .34f) return Color.clear;
                return edge < .2f ? new Color(.87f, .66f, 1) : Color.black;
            });

            orb = Paint(96, (x, y, r) =>
            {
                if (r > .98f) return Color.clear;
                if (r > .79f) return Color.black;
                if (r < .34f || (x + .36f) * (x + .36f) + (y - .38f) * (y - .38f) < .025f)
                    return Color.white;
                return y < -.43f ? new Color(.76f, 0, .19f) : new Color(1, .04f, .34f);
            });
            PaintRounds();
            for (int i = 0; i < blades.Length; i++)
                blades[i] = Paint(128, (x, y, r) => SwordInk(i, x, y));
            gem = Paint(128, (x, y, r) => SwordInk(-1, x, y));
            bomb = Paint(80, (x, y, r) => r > .97f ? Color.clear : r > .76f ? Color.black :
                r > .58f ? new Color(1, .7f, .12f) : Abs(x + .23f) + Abs(y - .24f) < .27f ? Color.white : Color.black);
            sight = Paint(160, (x, y, r) =>
            {
                float a = Max(Abs(x), Abs(y)), b = Min(Abs(x), Abs(y));
                if (a < .77f || a > .98f || b < .45f) return Color.clear;
                return a > .92f || a < .82f || b < .5f ? Color.black : new Color(1, .83f, .12f);
            });
            pivot = Paint(96, SaddleMark);
            ring = Paint(128, (x, y, r) => r > .91f && r < .98f ? Color.white : Color.clear);
            flash = Paint(64, (x, y, r) => Abs(x * y) < .05f && r < 1 ? Color.white : Color.clear);
            halo = Paint(128, (x, y, r) => new Color(1, 1, 1, Pow(Clamp01(1 - r), 2)));
            beam = SpriteFor(Texture2D.whiteTexture);
            var flowShader = Resources.Load<Shader>("PrisonFlow");
            foreach (var mask in Resources.LoadAll<Texture2D>("Flow"))
            {
                var surface = new Material(flowShader);
                surface.SetTexture("_FlowMap", mask);
                surface.SetFloat("_Spillway", mask.name == "Spillway" ? 1 : 0);
                surface.SetFloat("_Aqueduct", mask.name == "BrokenSpan" ? 1 : 0);
                surface.SetFloat("_Smelter", mask.name == "Smelter" ? 1 : 0);
                surface.SetFloat("_Rift", mask.name == "CinderRift" ? 1 : 0);
                flows.Add(mask.name, surface);
            }
            for (int i = 0; i < projections.Length; i++)
            {
                var material = projections[i] = new Material(searchlight);
                material.SetFloat("_Source", (float)UnityEngine.Rendering.BlendMode.DstColor);
                material.SetTexture("_Bridge", art["Walkway"].texture);
                material.SetTexture("_Chain", art["EscapeHoistChain"].texture);
            }
            combatLight = new Material(projections[0]);
            combatLight.EnableKeyword("COMBAT_LIGHT");
        }

        internal void Release()
        {
            foreach (var blade in blades)
            {
                UnityEngine.Object.Destroy(blade.texture);
                UnityEngine.Object.Destroy(blade);
            }
            UnityEngine.Object.Destroy(gem.texture);
            UnityEngine.Object.Destroy(gem);
            UnityEngine.Object.Destroy(comic);
            Shader.SetGlobalVector(WaveId, Vector4.zero);
            UnityEngine.Object.Destroy(chrome);
            UnityEngine.Object.Destroy(scenery);
            foreach (var material in structures.Values) UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(clouds);
            UnityEngine.Object.Destroy(canal);
            UnityEngine.Object.Destroy(spill);
            UnityEngine.Object.Destroy(canalClouds);
            UnityEngine.Object.Destroy(sea);
            UnityEngine.Object.Destroy(sealRing.texture);
            UnityEngine.Object.Destroy(sealRing);
            UnityEngine.Object.Destroy(sealEye.texture);
            UnityEngine.Object.Destroy(sealEye);
            UnityEngine.Object.Destroy(surf);
            UnityEngine.Object.Destroy(emergence);
            UnityEngine.Object.Destroy(breakers);
            UnityEngine.Object.Destroy(jet.texture);
            UnityEngine.Object.Destroy(jet);
            foreach (var end in gateEnds) UnityEngine.Object.Destroy(end);
            foreach (var frame in iris) UnityEngine.Object.Destroy(frame);
            foreach (var frame in portcullis) UnityEngine.Object.Destroy(frame);
            foreach (var frame in kegs) UnityEngine.Object.Destroy(frame);
            UnityEngine.Object.Destroy(soot.texture);
            UnityEngine.Object.Destroy(soot);
            foreach (var frame in fireball) UnityEngine.Object.Destroy(frame);
            foreach (var piece in pieces) UnityEngine.Object.Destroy(piece);
            UnityEngine.Object.Destroy(combatLight);
            foreach (var surface in flows.Values) UnityEngine.Object.Destroy(surface);
            foreach (var material in projections) UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(searchlight);
            UnityEngine.Object.Destroy(beam);
        }

        /// <summary>Former single sprites keep their original asset names for frame zero.</summary>
        Sprite[] Frames(string name, int count)
        {
            var frames = new Sprite[count];
            frames[0] = art.TryGetValue(name, out var first) ? first : art[name + 0];
            for (int i = 1; i < count; i++) frames[i] = art[name + i];
            return frames;
        }

        static Sprite SpriteFor(Texture2D texture) => Sprite.Create(texture,
            new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);

        /// <summary>Fold around the downward axis into ten half-points of a regular star.</summary>
        static Color SaddleMark(float x, float y, float radius)
        {
            if (radius > .99f) return Color.clear;
            if (radius > .9f) return Color.black;
            if (radius > .76f) return Color.cyan;
            float angle = Abs(Repeat(Atan2(x, -y) + PI / 5, 2 * PI / 5) - PI / 5);
            float edge = radius * Cos(PI * .4f - angle);
            return edge < .23f ? Color.white : Color.black;
        }

        static Sprite Paint(int size, Func<float, float, float, Color> shade)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; ++y)
            for (int x = 0; x < size; ++x)
            {
                float u = (x + .5f) * 2 / size - 1, v = (y + .5f) * 2 / size - 1;
                texture.SetPixel(x, y, shade(u, v, Sqrt(u * u + v * v)));
            }
            texture.Apply(false, true);
            return SpriteFor(texture);
        }

        void Draw(Sprite image, Vector2 p, float w, float h, Color? tint = null, float angle = 0,
            Material light = null)
        {
            if (recording && !tint.HasValue && light == null && image != halo && image != ring &&
                image != flash && image != beam && Abs(w * h) > Abs(figure.W * figure.H))
                figure = new Silhouette { Image = image, Point = p, W = w, H = h, Angle = angle };
            if (used == pool.Count)
            {
                var obj = new GameObject("Ink");
                obj.transform.SetParent(root, false);
                var renderer = obj.AddComponent<SpriteRenderer>();
                spriteMaterial ??= renderer.sharedMaterial;
                renderer.sortingOrder = used;
                pool.Add(renderer);
            }
            if (shake != Vector2.zero)
            {
                // Overscan the whole scenery layer together so tile seams remain closed.
                p += shake + (p - Vector2.up * 400) * .01f;
                w *= 1.01f;
                h *= 1.01f;
            }
            if (striking && !tint.HasValue && light == null && image != halo) light = chrome;
            var sprite = pool[used++];
            sprite.enabled = true;
            if (sprite.sharedMaterial != (light ?? spriteMaterial)) sprite.sharedMaterial = light ?? spriteMaterial;
            sprite.sprite = image;
            sprite.color = tint ?? Color.white;
            sprite.transform.SetLocalPositionAndRotation(new Vector3(p.x, p.y - 400, 10), Quaternion.Euler(0, 0, angle));
            sprite.transform.localScale = new Vector3(w / image.rect.width, h / image.rect.height, 1);
        }

        internal void Render(Run game)
        {
            used = 0;
            shake = Vector2.zero;
            Shader.SetGlobalVector(WaveId, game.Page == Page.Flight ? game.Level.Feel.Wave(game.Level.Time) : Vector4.zero);
            if (game.Page == Page.Cover)
            {
                Draw(art["Cover"], new Vector2(0, 400), 1280, 800);
                var logo = art["Logo"];
                float scale = Min(515 / logo.rect.width, 410 / logo.rect.height);
                Draw(logo, new Vector2(-362, 573), logo.rect.width * scale, logo.rect.height * scale);
            }
            else if (game.Page == Page.Chapter)
                ChapterCard(game.Chapter);
            else RenderFlight(game.Level);
            for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
        }

        void RenderGround(Flight level)
        {
            var ground = level.Ground;
            float offset = Round(ground.Scroll);
            int tile = (int)offset / 800;
            float seam = (tile + 1) * 800 - offset;
            var dim = Color.Lerp(new Color(.75f, .81f, .91f), new Color(.89f, .76f, .83f), offset / BombRun.GateY);
            DrawRoom(BombRun.Rooms[tile], seam - 400, dim, level.Time);
            if (seam < 800) DrawRoom(BombRun.Rooms[tile + 1], seam + 400, dim, level.Time);
            Atmosphere(level);
            Architecture(level);
            Hoists(level);
            foreach (var depot in ground.Depots)
            {
                Vector2 p = depot.Position;
                if (p.y < -62 || p.y > 862) continue;
                if (BombRun.Rooms[(int)depot.World.y / 800] == "Lift" && depot.World.y % 800 < 550) Gantry(p.y, dim);
                if (!depot.Wrecked)
                    Draw(halo, p + new Vector2(4, -29), 145, 38, new Color(0, 0, 0, .9f));
                int fuse = (int)(level.Time * 16 + depot.World.y * .037f) % kegs.Length;
                DrawStructure(depot.Wrecked ? art["Crater"] : kegs[fuse], p, 98, 84);
                if (depot.Wrecked) BurningDepot(p, level.Time - depot.Ignited);
            }
            foreach (var bridge in ground.Bridges) DrawPatrol(bridge, level.Time);
            if (ground.Target == null) return;
            float pulse = 5 * Sin(level.Time * 10);
            bool guard = ground.Target is BridgePatrol.Guard;
            Draw(sight, ground.Target.Position, (guard ? 65 : 120) + pulse, (guard ? 68 : 106) + pulse);
        }

        /// <summary>Use the plate's exact footprint and simulation clock so liquid stays registered and pauses with play.</summary>
        void DrawRoom(string room, float y, Color tint, float time)
        {
            var center = new Vector2(0, y);
            Draw(art[room], center, 1280, 800, tint, light: scenery);
            if (!flows.TryGetValue(room, out var surface)) return;
            surface.SetFloat(ClockId, time);
            Draw(beam, center, 1280, 800, Color.white, 0, surface);
        }

        void Gantry(float y, Color tint)
        {
            for (int x = -480; x <= 480; x += 320)
                Draw(art["EscapeGantry"], new Vector2(x, y), 320, 64, tint);
        }

        /// <summary>Match the prison weapon poses to release without changing the flight cycles in later chapters.</summary>
        internal static int GuardPose(Flight.Guard guard, int chapter = 1)
        {
            float age = guard.Age;
            int offset = guard.Home < 0 ? 5 : 0;
            return guard.Type switch
            {
                Machine.Skiff or Machine.Drone or Machine.Harrier when chapter == 1 =>
                    RoundToInt(Repeat((age - guard.Next) / Flight.Guard.PatrolPeriod, 1) * 16) % 16,
                Machine.Moth when chapter == 1 => RoundToInt(Repeat((age - guard.Next) / Flight.Guard.MothPeriod, 1) * 16) % 16,
                Machine.Imp when chapter == 1 => RoundToInt(Repeat((age - guard.Next) / Flight.Guard.HopPeriod, 1) * 16) % 16,
                Machine.Tower => RoundToInt(Repeat((age - guard.Next) / Flight.Guard.TowerPeriod, 1) * 16) % 16,
                Machine.Maiden => RoundToInt(Repeat(-guard.UntilShell / Flight.Guard.DoorPeriod, 1) * 16) % 16,
                Machine.Imp => RoundToInt(Repeat((age - guard.Next) / Flight.Guard.HopPeriod, 1) * 32) % 16,
                Machine.Moth => ((int)(age * 28) + offset) % 16,
                Machine.Bell => RoundToInt(Repeat((age - guard.Next) / Flight.Guard.BellPeriod, 1) * 16) % 16,
                Machine.Gargoyle => age < Flight.Guard.DiveTime
                    ? FloorToInt(Repeat((age - Flight.Guard.DiveTime) * 24, 16)) % 16
                    : Min(21, 16 + FloorToInt((age - Flight.Guard.DiveTime) * 24)),
                Machine.Drone or Machine.Harrier => ((int)(age * 24) + offset) % 16,
                _ => ((int)(age * 22) + offset) % 16
            };
        }

        void DrawGuard(Flight.Guard guard, int chapter)
        {
            var local = chapter == 1 ? prisonFliers : chapter == 2 ? gorgeFliers : null;
            Sprite[] frames = local != null && local.TryGetValue(guard.Type, out var painted) ? painted : guard.Type switch
            {
                Machine.Tower => tower,
                Machine.Maiden => maiden,
                Machine.Imp => imp,
                Machine.Moth => moth,
                Machine.Drone => drone,
                Machine.Bell => bell,
                Machine.Gargoyle => gargoyle,
                Machine.Harrier => harrier,
                _ => skiff
            };
            Sprite image = frames[GuardPose(guard, chapter)];
            if (guard.Dive != Vector2.zero && guard.Age < Flight.Guard.DiveTime)
            {
                float angle = Atan2(guard.Dive.x, -guard.Dive.y) * Rad2Deg;
                for (float d = 64; d < 720; d += 58)
                    Draw(chevron, guard.Position + guard.Dive * d, 22, 16, null, angle);
            }
            Draw(image, guard.Position + new Vector2(11, -19), image.rect.width * .36f, image.rect.height * .36f,
                new Color(0, 0, 0, .58f), guard.Tilt);
            float scale = guard.Type is Machine.Maiden or Machine.Imp or Machine.Moth ? .45f : .4f;
            Draw(image, guard.Position, image.rect.width * scale, image.rect.height * scale, null, guard.Tilt);
            if (guard.ShellPrimed && guard.Position.y >= 200)
            {
                float charge = InverseLerp(Flight.Guard.ShellDelay, 0, guard.UntilShell);
                Draw(halo, guard.Muzzle, 60 + charge * 76, 60 + charge * 76, Alert);
                Draw(ring, guard.Muzzle, 60 - charge * 35, 60 - charge * 35, Alert);
            }
            if (guard.Hit > 0) Draw(halo, guard.Position, 90, 90);
        }

        void RenderFlight(Flight level)
        {
            shake = level.Feel.Kick(level.Time);
            scenery.SetFloat(ChapterId, level.Chapter);
            canalClouds.SetFloat(ChapterId, level.Chapter);
            if (level.Cavern != null)
            {
                if (level.Cavern.Released > 0)
                {
                    Daybreak(level);
                    return;
                }
                DrawRoost(level);
            }
            else if (level.Fortress != null) DrawKeep(level);
            else if (level.Temple != null) DrawTemple(level);
            else if (level.Aviary != null) DrawAviary(level);
            else if (level.Forge != null) ForgeWorks(level);
            else if (level.Shore != null)
            {
                FarBank(level);
                if (level.Shore.Revealed)
                {
                    Transport(level);
                    return;
                }
            }
            else if (level.Land != null) Districts(level);
            else if (level.Coast != null) Ocean(level);
            else
            {
                RenderGround(level);
                ForegroundChains(level);
            }
            shake = Vector2.zero;
            ImpactInk(level);
            // Light the scenery before drawing combat sprites. Only the faint haze crosses the boss.
            if (level.Boss is { Warning: true } boss)
            {
                ProjectLight(boss, 1, projections[0]);
                if (boss.Gate) ProjectLight(boss, -1, projections[1]);
            }
            LightWeaponFire(level);
            EncounterBackdrop(level);
            DrawWrecks(level);
            if (level.Aviary?.Released > 0) ReleaseBats(level);
            FlightWake(level);
            foreach (var guard in level.Guards)
            {
                figure = default;
                recording = !level.Feel.Fighting && survivors < fleeing.Length && !guard.Surface && guard.Type != Machine.Tower;
                striking = level.Feel.Flashes && guard.Hit is > .028f and <= .06f;
                if (level.Cavern != null) DrawRoostFlier(guard);
                else if (level.Fortress != null) DrawPatrol(guard);
                else if (level.Temple != null) DrawAcolyte(guard);
                else if (level.Aviary != null) DrawFlock(guard);
                else if (level.Forge != null) DrawForgeGuard(guard);
                else if (level.Shore != null) DrawCourtGuard(guard, level);
                else if (guard.Choir) DrawChoir(guard);
                else if (guard.Type is Machine.Kite or Machine.Wraith or Machine.Spinner or Machine.Wasp or Machine.Herald)
                    DrawGorgeFlier(guard);
                else if (guard.StormFlier) DrawStormFlier(guard);
                else if (guard.Type is Machine.Whelp or Machine.Chorister or Machine.Cantor) DrawReinforcement(guard);
                else if (level.Coast == null || guard.SharedFlier) DrawGuard(guard, level.Chapter);
                else if (!guard.Surface) SeaGuard(guard, level.Time);
                if (recording && figure.Image != null) fleeing[survivors++] = figure;
                striking = recording = false;
            }
            figure = default;
            float entry = level.Time - level.Feel.Arrival;
            recording = level.Feel.Fighting && (entry < 1.8f || Portrait == null);
            int first = used;
            if (level.Duel != null) DrawDuel(level.Duel);
            if (level.Coast?.Boss != null) DrawEncounter(level.Coast.Boss);
            if (level.Boss != null) RenderBoss(level.Boss);
            recording = false;
            if (entry < .43f && figure.Image != null)
            {
                // Sweep a silhouette ahead of the painted body, keeping attack cues at full opacity.
                float shade = SmoothStep(1, 0, entry / .43f);
                for (int i = first; i < used; i++)
                    if (pool[i].sprite == figure.Image && pool[i].color == Color.white)
                        pool[i].color = Color.Lerp(Color.white, new Color(.14f,.11f,.18f), shade);
                var p = figure.Point + Vector2.down * (190 * shade);
                Draw(figure.Image, p, figure.W * 1.14f, figure.H * 1.14f, new Color(0,0,0,.41f * shade), figure.Angle);
            }
            BossWear(level);
            Draw(rider[level.Frame], level.RiderCenter, 190, 168 * Flight.RiderScale,
                level.Feel.Flashes && level.Invulnerable > 0 && Sin(level.Time * 34) > 0 ? new Color(1, 1, 1, .45f) : Color.white);
            RiderMotion(level);
            RenderFire(level);
            if (level.Chapter is 1 or 6) Embers(level);
            Draw(pivot, level.Saddle, 26, 26);
        }

        /// <summary>The lens turns independently around the shared lamp and projectile origin.</summary>
        void DrawOptic(Searchlights boss, int side)
        {
            float scale = boss.Gate ? .47f : .45f;
            int frame = boss.IrisFrame(side);
            var image = frame < 0 ? optics[boss.LensPose(side)] : iris[frame];
            Draw(image, boss.Lamp(side), 384 * scale, 328 * scale);
        }

        void RenderBoss(Searchlights boss)
        {
            Sprite[] frames = boss.Gate ? winch : sentry;
            Sprite body = frames[(int)(boss.Clock * 20) % frames.Length];
            Vector2 size = boss.Gate ? new Vector2(640, 196) : new Vector2(190, 170);
            Draw(body, boss.Center + new Vector2(9, -14), size.x, size.y, new Color(0, 0, 0, .67f));
            Draw(body, boss.Center, size.x, size.y);
            DrawOptic(boss, 1);
            if (boss.Gate)
            {
                DrawOptic(boss, -1);
                float lift = boss.GuardLift;
                Draw(portcullis[RoundToInt(lift * 7)], boss.Center + Vector2.up * (71 * lift), 124, 112);
                if (boss.Open)
                {
                    Draw(halo, boss.Center, 184, 184, new Color(1, .48f, .22f, .6f));
                    Draw(ring, boss.Center, 130, 130, new Color(1, .9f, .51f));
                    Draw(ring, boss.Center, 138, 138, new Color(1, .4f, .1f));
                }
                if (boss.Sections)
                {
                    int teeth = RoundToInt(4 * (1 - InverseLerp(Searchlights.Lock, Searchlights.Fire, boss.Clock)));
                    for (int x = -576; x <= 576; x += 144)
                        if (x != boss.Gap) Draw(portcullis[teeth], new Vector2(x, boss.SectionY), 144, 96);
                }
                if (boss.Warning) Warning(boss, -1);
            }
            else if (boss.Open)
            {
                // Introduce the winch's gold weak-point cue on the exposed lens.
                Draw(ring, boss.Center, 144, 144, new Color(1, .9f, .51f));
                Draw(ring, boss.Center, 152, 152, new Color(1, .4f, .1f));
            }
            if (boss.Warning) Warning(boss, 1);
            if (boss.Hit > 0) Draw(halo, boss.Center, 170, 170, new Color(1, 1, 1, .59f));
        }

        void ProjectLight(Searchlights boss, int side, Material material)
        {
            Vector2 origin = boss.Lamp(side);
            material.SetVector(LampId, new Vector4(origin.x, origin.y, boss.Gate ? 0 : 1, 1));
            material.SetVectorArray(CastersId, casters);
            Cone(boss, side, material);
        }

        void Cone(Searchlights boss, int side, Material material)
        {
            float angle = boss.Angle(side);
            Vector2 origin = boss.Lamp(side);
            var direction = new Vector2(Sin(angle), -Cos(angle));
            bool locked = boss.Clock >= Searchlights.Lock;
            // Leave room outside the projectile fan for the soft edge of the light.
            const float reach = 900;
            Draw(beam, origin + direction * (reach / 2), 2 * reach * Tan(boss.Spread) * 1.2f, reach,
                new Color(1, 1, 1, locked ? 1 : .52f), angle * Rad2Deg, material);
        }

        void Warning(Searchlights boss, int side)
        {
            Cone(boss, side, searchlight);
            Vector2 origin = boss.Lamp(side);
            Draw(halo, origin, 155, 155, new Color(1, .54f, .13f));
            if (boss.Clock >= Searchlights.Lock) Draw(flash, origin, 64, 64, Color.white, 45);
        }
    }
}

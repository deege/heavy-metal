using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

[assembly: InternalsVisibleTo("WingRiot.Tests")]

namespace WingRiot
{
    internal enum Difficulty { Easy = -1, Normal = 0, Hard = 1 }
    internal enum Page { Cover, Chapter, Flight, Lost, Clear }
    internal enum Machine { Skiff, Drone, Tower, Gargoyle, Bell, Harrier, Sentry, Gatekeeper, Depot, Lancer, Siren, Thunder, Eel, Corsair, Archer, Arm, Leviathan, Queen, Maiden, Imp, Moth, Razorfin, Crusher, Whelp, Chorister, Escort, Seal,
        Kite, Wraith, Spinner, Wasp, Herald, Ballista, Mortar, Scorpion, Oracle, Cantor, Sanctum,
        Glasswing, Rook, Censer, Reaper, Organist, Seraph, Prism, Binder, Chimera, Watchman, Brazier, Capstan, Basilisk, Sniper, Updraft, StormRay, Squall, Dragoon,
        Scout, Falcon, Duelist, Arbalest, Priestess, Keeper, Scythe, Standard, Griffin, Thorn, Twin,
        Rampart, Wagon, Battery, Alchemist, Lobber, Millwing, Pursuer,
        Riveter, TongHawk, Bellows, CinderImp, SlagRay, ChainHarrier, Leech, QuenchWitch, SparkWheel, AshReaver,
        RailRam, Ladle, NailBattery, WinchGuard, Sluice, FuseCart, StampingPress, Forgemaster,
        Kestrel, Emerald, BoltSkiff, Lunary, Falconer, Magpie, Stinger, Balloon, RavenLord, Briar, MaskOwl,
        RailPair, VineBow, RedEngine, Marksman, PowderTrain, RailMarshal, Jailer, CageGun, ReleasedBat,
        GlassSwift, HighCantor, PrismWasp, VeilRay, ChimeKnight, InkSquid, HaloHound, Seer, PipeViper, ChoirAngel,
        GateRam, Deacon, ForkTower, HymnMortar, MirrorCrab, RelayShrine, TempleSentinel, BeamCore, RingCore, BurstCore,
        Shrike, RedKite, Gaoler, Needle, Huntsman, Widow, Switchback, PikeGuard, WardHerald, Headsman,
        RearGuard, Harpoon, Locksmith, IronHound, CoilMine, Redoubt, LastWard, ChiefWarden, Unbound,
        Blindspot, RivetJack, CrystalWasp, CaveCantor, Ripsaw, Undertow, FuseSisters, NeedleRain, Eclipse, SkyPick,
        Boreworm, Floodgate, Splicer, CrystalBed, ChainDog, PipeOrgan, Counterweight, RoostGate }
    internal enum Ammo { Blade, Bomb, Ember, Saw, Lance, Pulse, Flare, Shell, Harpoon, Tempest, Pearl,
        Quill, Pincer, Fork, Sting, Spinner, Crescent, Seed, Thorn, Mine, Sickle, Rivet, Key,
        Splinter, Tone, Barb, Veil, Diapason, InkNova, Halo, Eye, Fang, SunCross, Censer, Thunder }

    internal sealed class Run
    {
        internal Page Page { get; private set; }
        internal Flight Level { get; private set; }
        internal int Chapter { get; private set; } = 1;
        internal static readonly string[] Titles = { "ESCAPE", "BAD TO THE BONE", "HELL’S BELLS", "RIDIN’ THE STORM OUT", "SELF CONTROL", "SCREAMING FOR VENGEANCE", "HAMMER TO FALL", "THE TEMPLES OF SYRINX", "THE LAST IN LINE", "BAT OUT OF HELL" };
        internal static readonly string[] Endings = { "GATE BROKEN", "WYVERN SLAIN", "ALARM SOUNDED", "STORM BROKEN", "THE FAR SHORE", "CHAINS BROKEN", "BATS FREED", "CHOIR SILENCED", "THE WAY OPENS", "THE SKY IS FREE" };
        internal bool Last => Chapter == Titles.Length;
        internal string Title => $"{Chapter:D2}   {Titles[Chapter - 1]}";
        internal Difficulty Mode { get; private set; }
        float chapterTime;
        int carriedPower;

        internal void SelectDifficulty(int direction)
        {
            if (Page == Page.Cover) Mode = (Difficulty)Mathf.Clamp((int)Mode + direction, -1, 1);
        }

        internal void Select(int direction)
        {
            if (Page == Page.Cover) Chapter = 1 + (Chapter - 1 + direction + Titles.Length) % Titles.Length;
        }

        internal void Update(float dt, bool confirm, bool back)
        {
            if (back || (Page == Page.Clear && Last && confirm))
            {
                Page = Page.Cover;
                Level = null;
            }
            else if ((Page == Page.Cover || Page == Page.Clear) && confirm)
            {
                carriedPower = Page == Page.Clear ? Level.Power : 0;
                if (Page == Page.Clear) Chapter++;
                Level = null;
                Page = Page.Chapter;
                chapterTime = 0;
            }
            else if ((Page == Page.Chapter && (confirm || (chapterTime += dt) >= 9)) ||
                     (Page == Page.Lost && confirm))
            {
                Page = Page.Flight;
                Level = new Flight(Chapter, Mode, carriedPower);
                carriedPower = 0;
            }
            else if (Page == Page.Flight)
            {
                if (Level.Life == 0) Page = Page.Lost;
                else if (Level.Cleared && Level.Wrecks.Count == 0) Page = Page.Clear;
            }
        }
    }

    /// <summary>All coordinates are in 800-high camera units, relative to bottom centre.</summary>
    internal sealed class Flight
    {
        const int TickRate = 120;
        internal const float Step = 1f / TickRate, SaddleRadius = 5, BulletRadius = 7;
        internal const float HalfWidth = 640;
        // Keep the star, rider and sword visible. Decorative wingtips can cross the edge.
        internal const float SideLimit = HalfWidth - 24, SaddleFloor = 60, SaddleCeiling = 516;
        internal const float RiderSpeed = 330, BladeSpeed = 840;
        internal const float FlashDuration = .058f, SparkLifetime = .32f, Invulnerability = 1.55f;
        internal const float RiderScale = 190f / 232;
        internal static readonly Vector2 Blade = new Vector2(8, 72) * RiderScale;
        internal Vector2 Saddle = new(0, 124);
        internal Vector2 Parallax { get; private set; }
        // Anchor the hitbox on the bat's back, clear of the rider and her boots.
        internal Vector2 RiderCenter => Saddle + Vector2.up * 25;
        internal Vector2 Tip => RiderCenter + Blade;
        // Share one phase across the three Blender takes so banking never restarts the stroke.
        internal const int WingbeatFrames = 16, RiderFrames = 3 * WingbeatFrames, RiderFps = 28;
        internal int Frame => bank * WingbeatFrames + (int)(Time * RiderFps) % WingbeatFrames;
        internal int Life = 4, Score;
        internal const float ChainWindow = 2.5f;
        internal int Grazes { get; private set; }
        internal int Chain { get; private set; }
        internal int Multiplier => Min(5, 1 + Chain / 5);
        internal int Milestone { get; private set; }
        internal float MilestoneAt { get; private set; } = -10;
        internal float LastGraze { get; private set; } = -10;
        internal readonly (Vector2 point, Vector2 direction, float born)[] Glints = new (Vector2, Vector2, float)[6];
        int glint;
        internal readonly FlightFeedback Feel = new();
        internal float Time, Invulnerable;
        internal float LastShotAt { get; private set; } = -1;
        internal float Flash => FlashDuration - (Time - LastShotAt);
        internal bool Cleared;
        internal bool CombatEnded => Cleared || Cavern?.Released > 0 || Fortress?.Released > 0 || Aviary?.Released > 0 || Shore?.Revealed == true;
        internal Searchlights Boss;
        internal readonly DrownedCoast Coast;

        internal readonly int Chapter;
        internal readonly Highlands Land;
        internal readonly FarShore Shore;
        internal readonly ChainForge Forge;
        internal readonly Aviary Aviary;
        internal readonly Syrinx Temple;
        internal readonly Keep Fortress;
        internal readonly Roost Cavern;
        internal BombRun.Depot[] Sites => Cavern?.Sites ?? Fortress?.Sites ?? Temple?.Sites ?? Aviary?.Sites ?? Forge?.Sites ?? Shore?.Sites ?? Land?.Sites;
        internal Duel Duel;
        internal int Toll;

        internal readonly Difficulty Mode;
        internal int Rank => (int)Mode;
        int patrol;

        /// <summary>Leave regular breaks in Easy formations without dropping a bomb seal or a boss escort.</summary>
        internal void Deploy(Guard guard)
        {
            if (Mode == Difficulty.Easy && guard.Type != Seal && ++patrol % 4 == 0) return;
            Guards.Add(guard);
        }

        internal Flight(int chapter = 1, Difficulty mode = Difficulty.Normal, int startingPower = 0)
        {
            Chapter = chapter;
            Mode = mode;
            Power = startingPower;
            if (chapter == 10) Cavern = new Roost();
            if (chapter == 9) Fortress = new Keep();
            if (chapter == 8) Temple = new Syrinx();
            if (chapter == 7) Aviary = new Aviary();
            if (chapter == 6) Forge = new ChainForge();
            if (chapter == 5) Shore = new FarShore();
            if (chapter == 4) Coast = new DrownedCoast();
            if (chapter is 2 or 3) Land = new Highlands(chapter == 2);
        }
        internal readonly BombRun Ground = new();
        internal readonly List<Guard> Guards = new();
        internal readonly List<SwordShot> Shots = new();
        internal readonly List<Bullet> Bullets = new();
        internal float MuzzleLifetime => Chapter < 6 ? .13f : .19f;
        internal readonly List<(Vector2 position, float born, Ammo ammo)> Muzzles = new();
        internal readonly List<(Vector2 position, float born, float size, Ammo ammo)> Sparks = new();
        internal const float WreckLifetime = 1.1f;
        internal readonly List<(Vector2 position, float born, Machine type)> Wrecks = new();
        internal const int SentryAt = 128, GateAt = 256;
        int bank, waveIndex, routeTicks;
        internal const int MaxPower = 5;
        internal int Power { get; private set; }
        internal Vector2? Gem { get; private set; }
        // Pixel offsets from the saddle artwork center, measured on each of the three Blender takes.
        static readonly Vector4[] Wings =
        {
            new(201,1,201,-1), new(222,12,221,13), new(220,46,220,45), new(200,89,200,89),
            new(175,125,174,125), new(160,141,159,141), new(165,139,163,140), new(182,127,181,127),
            new(201,103,200,103), new(210,66,209,66), new(199,31,197,31), new(172,9,170,9),
            new(145,2,144,2), new(132,4,131,4), new(140,4,139,4), new(168,-1,168,-2),
            new(180,-16,214,20), new(213,-9,221,34), new(225,24,205,65), new(217,69,174,105),
            new(197,108,143,137), new(184,125,126,152), new(187,122,134,151), new(197,108,158,143),
            new(206,82,186,123), new(202,46,208,88), new(178,16,209,51), new(144,-1,192,24),
            new(114,-3,172,11), new(101,0,160,12), new(109,-1,166,15), new(140,-12,190,14),
            new(214,21,179,-16), new(221,35,212,-9), new(206,66,224,24), new(175,105,216,69),
            new(144,137,197,108), new(127,151,184,125), new(135,151,186,123), new(159,143,197,108),
            new(187,123,205,82), new(209,87,201,46), new(210,51,177,16), new(193,24,143,-1),
            new(173,11,114,-4), new(161,12,100,0), new(167,15,108,-1), new(190,15,139,-12),
        };

        internal Vector2 Wingtip(int side)
        {
            Vector4 pair = Wings[Frame];
            return RiderCenter + (side < 0 ? new Vector2(-pair.x, pair.y) : new Vector2(pair.z, pair.w)) * (.5f * RiderScale);
        }

        internal Vector2 CollectedAt { get; private set; }
        internal bool ChargedShot => swordBeat == 1 && !PowerDropped && PowerChangedAt >= 0;
        internal float PowerChangedAt { get; private set; } = -10;
        internal bool PowerDropped { get; private set; }
        int kills, reload, swordBeat;
        float nextDrop;

        /// <summary>Start the new pattern on its spread and leave shots already in flight untouched.</summary>
        void ChangePower(int delta)
        {
            Power += delta;
            swordBeat = 0;
            PowerChangedAt = Time;
            PowerDropped = delta < 0;
        }

        /// <summary>Only the saddle attracts gems. The last few pixels are forgiving during a dodge.</summary>
        void Collect()
        {
            if (Gem is not Vector2 p) return;
            Vector2 delta = Saddle - p;
            if (delta.sqrMagnitude < 32 * 32)
            {
                CollectedAt = p;
                ChangePower(1);
                Gem = null;
                return;
            }
            if (delta.sqrMagnitude < 105 * 105) p += delta.normalized * (465 * Step);
            else p += new Vector2(Clamp(delta.x, -42, 42), -124) * Step;
            Gem = p.y < -28 ? null : p;
        }

        /// <summary>Ease from the visible emitter onto the original fan so the first 0.6 seconds
        /// of travel absorbs the shorter distance from the clapper or lantern.</summary>
        internal struct Bullet
        {
            internal Vector2 Velocity;
            readonly float turn;
            internal float Fuse, Gravity, Weave, Drift, TurnDuration, Recall;
            internal bool Ricochet, Grazed;
            internal float Age { get; private set; }
            internal readonly Ammo Style;
            internal readonly Vector2 Origin;
            readonly Vector2 offset;
            Vector2 path;
            float launch;
            internal float LaunchProgress => launch;
            // Only the inked core is solid. Sparks, serrations and trails are harmless.
            internal float Radius => Style switch
            {
                Ammo.InkNova or Ammo.Censer => 16,
                Ammo.Halo or Ammo.Eye => 13,
                Ammo.Tone or Ammo.Veil or Ammo.SunCross => 10,
                Ammo.Fang or Ammo.Diapason or Ammo.Thunder => 8,
                Ammo.Seed or Ammo.Mine => 15,
                Ammo.Spinner or Ammo.Sickle or Ammo.Crescent => 10,
                Ammo.Pincer or Ammo.Fork or Ammo.Key => 9,
                Ammo.Rivet => 12,
                Ammo.Shell => 17,
                Ammo.Tempest => 20,
                Ammo.Pearl => 32,
                Ammo.Saw => 11,
                Ammo.Pulse => 10,
                Ammo.Harpoon => 9,
                _ => BulletRadius
            };
            internal Vector2 Position => path + offset * SmoothStep(1, 0, launch);

            internal Bullet(Vector2 origin, Vector2 velocity, Ammo style, Vector2 offset = default, float turn = 0)
            {
                Origin = origin + offset;
                path = origin;
                Velocity = velocity;
                Style = style;
                this.offset = offset;
                this.turn = turn;
                TurnDuration = float.PositiveInfinity;
                launch = Age = Fuse = Gravity = Weave = Drift = Recall = 0;
                Grazed = Ricochet = false;
            }

            internal void Advance()
            {
                Age += Step;
                if (Recall > 0 && Age >= Recall)
                {
                    Velocity = -Velocity;
                    Recall = 0;
                }
                if (Gravity != 0) Velocity.y -= Gravity * Step;
                if (Weave != 0) Velocity.x = Drift + Weave * Cos(4 * Age);
                if (Ricochet && Abs(path.x) >= HalfWidth - Radius && path.x * Velocity.x > 0)
                {
                    Ricochet = false;
                    Velocity.x = -Velocity.x;
                }
                if (turn != 0 && Age < TurnDuration)
                {
                    float angle = turn * Step;
                    Velocity = Velocity * Cos(angle) + Vector2.Perpendicular(Velocity) * Sin(angle);
                }
                path += Velocity * Step;
                launch = Min(1, launch + Step / .6f);
            }
        }

        internal sealed class Guard : BombRun.GroundTarget
        {
            internal Machine Type;
            internal bool Surface => Type is Corsair or Archer or Eel or Crusher or Seal;
            internal int Beat, Shield;
            internal bool Choir => Type is Glasswing or Rook or Censer or Reaper or Organist or Seraph or Prism or Binder or Chimera;
            internal bool StormFlier => Type is Escort or Updraft or StormRay or Squall or Dragoon;
            internal bool InCloud => StormFlier && Age < StormFlight.Reveal;
            internal bool SharedFlier => Type is Harrier or Moth;
            internal bool Submerged => Type == Machine.Eel && (Age < 1.25f || Age > 4.6f);
            internal float Age, Next, Home, Hit;
            internal float FiredAt = -10;
            internal float Facing = 1;
            internal int Health;
            internal bool ShellPrimed;
            internal const float DoorPeriod = 2, ShellDelay = .68f, HopPeriod = 1.2f, ClawPeriod = 2.2f;
            internal const float EelPeriod = 1.73f;
            /// <summary>Two strokes per volley. Frame zero opens the jaws at the shot socket.</summary>
            internal int EelFrame => RoundToInt(Repeat((Age - Next) / EelPeriod, 1) * 32) % 16;
            internal float UntilShell => Next - Age + (ShellPrimed ? 0 : ShellDelay);
            internal Vector2 Dive, Velocity;
            internal const float DiveTime = 1.65f;
            float? diveStart;

            /// <summary>Commit on the first scheduled tick, even when proximity delays the actual shot.</summary>
            internal float DiveDistance(float delay, float speed)
            {
                if (Age >= Next) diveStart ??= Age;
                return Max(0, Age - (diveStart ?? Age) - delay) * speed;
            }

            internal const float TowerPeriod = 1.7f, BellPeriod = 2.4f;
            internal const float PatrolPeriod = 1.32f, MothPeriod = .43f;
            const float FirstShot = .97f;

            /// <summary>Set shared durability and first-shot defaults before chapter-specific adjustments.</summary>
            internal static Guard Spawn(Machine type, int home) => new()
            {
                Type = type, Home = home, Shield = type == Escort ? 3 : 0,
                Health = type switch { SlagRay or ChainHarrier or Griffin or Duelist or Tower or Maiden or Herald or Organist or Seraph => 8, Chimera or Binder => 6, Thunder or Squall => 7, Moth => 6, Skiff => 3, _ => 4 },
                Next = type switch
                {
                    Razorfin => .59f,
                    Herald => 1.12f,
                    Eel => 1.74f,
                    Archer or Corsair or Crusher or Thunder or Siren => 1.36f,
                    _ => FirstShot
                }
            };

            internal float Tilt => Type switch
            {
                Machine.Bell => Sin(Age * 5) * 14,
                Machine.Gargoyle => 30 * Dive.x * SmoothStep(0, 1, InverseLerp(.7f, DiveTime, Age)),
                Machine.Harrier => Sign(Home) * Clamp((Age - 2) * 12, -14, 14),
                _ => 0
            };
            internal Vector2 Muzzle => Position + (Type switch
            {
                Escort => new Vector2(0, -7),
                Updraft => new Vector2(0, 18),
                Dragoon => new Vector2(-22, -45),
                Squall => new Vector2(0, -42),
                StormRay => Vector2.zero,
                Machine.Archer => new Vector2(49 * Facing, -15),
                Machine.Eel => new Vector2(46 * Facing, 28),
                Machine.Tower => new Vector2(0, 13),
                Machine.Drone => new Vector2(0, -13),
                Imp => new Vector2(0, -33),
                Moth => new Vector2(0, -19),
                Maiden => new Vector2(0, -15),
                Machine.Bell => new Vector2(Sin(Tilt * Deg2Rad), -Cos(Tilt * Deg2Rad)) * 42,
                _ => new Vector2(0, -17)
            });

            internal Vector2 Claw(int side) => Position + new Vector2(54 * side, 8);
            internal Vector2 DoorGun(int side) => Position + new Vector2(35 * side, -25);

            /// <summary>Finish the last turn above the rider and leave on a predictable vertical line.</summary>
            internal void Flutter()
            {
                float phase = Min(Age * 2.3f, 2.5f * PI);
                Position = new Vector2(Home + (Home > 0 ? -150 : 150) * Sin(phase),
                    856 - 122 * Age - 90 * Min(1, Age * 1.6f) + 34 * Sin(2 * phase));
            }

            /// <summary>Cross the home lane at the crest of each hop, firing from the crucible.</summary>
            internal void Hop()
            {
                float phase = (Age - FirstShot) * PI / HopPeriod;
                float arc = Sin(phase);
                Position = new Vector2(Home + 129 * arc, 810 - 116 * Age
                    - 106 * arc * arc + Max(0, 120 - Age * 360));
            }

            /// <summary>Bank in from the edge, pass over Home and peel away on the same side.</summary>
            internal void Strafe()
            {
                float turn = Age - 2;
                Position = new Vector2(Home + Sign(Home) * 100 * turn * turn, 864 - Age * (198 - 34 * Age));
            }

            /// <summary>The gun slides return to these points on release, including the bank angle.</summary>
            internal Vector2 WingGun(int side)
            {
                float angle = Tilt * Deg2Rad;
                var right = new Vector2(Cos(angle), Sin(angle));
                return Position + side * 27.2f * right - 31 * Vector2.Perpendicular(right);
            }

            /// <summary>Lock one vector after entry. The player can move off the marked path.</summary>
            internal void Swoop(Vector2 saddle)
            {
                Position = new Vector2(Home, Max(635, 870 - Age * 360));
                if (Age < .7f) return;
                if (Dive == Vector2.zero)
                    Dive = new Vector2(saddle.x - Home, Min(-320, saddle.y - Position.y)).normalized;
                Position += Dive * (Max(0, Age - DiveTime) * 465);
            }
        }

        // Spawn times use travel seconds. The route clock stops during both boss fights.
        static readonly (int at, Machine type, int x)[] Waves =
        {
            // Cellblock. Single lanes, then pairs with a wide opening.
            (0, Skiff, 0), (3, Skiff, -160), (5, Skiff, 160),
            (8, Skiff, -220), (8, Skiff, 220), (11, Drone, 0), (14, Skiff, -105),
            // Armoury. Introduce aimed fire from alternating sides.
            (16, Tower, -260), (18, Skiff, 165), (20, Skiff, 55), (22, Moth, -100),
            (24, Tower, 260), (26, Skiff, -165), (28, Skiff, -55), (30, Drone, 100),
            // Lift. Each bell splits around a clear middle lane.
            (32, Bell, 0), (35, Skiff, -290), (35, Skiff, 290), (38, Moth, 80),
            (41, Maiden, -175), (43, Skiff, 200), (46, Bell, 175),
            // Upper cells. Stagger the first dives so the player can change course.
            (48, Gargoyle, -310), (51, Gargoyle, 310), (54, Moth, 0),
            (56, Drone, -180), (58, Drone, 180), (60, Gargoyle, -240), (62, Harrier, 125),
            // Gun decks. Sweep a line of skiffs across a tower fan.
            (64, Tower, -320), (65, Skiff, 320), (66, Skiff, 160), (67, Skiff, 0),
            (69, Imp, -200), (72, Maiden, 320), (73, Skiff, -320), (74, Skiff, -160),
            (75, Skiff, 0), (78, Moth, 200),
            // First crossing. Winged patrols approach along the bridges.
            (80, Gargoyle, -400), (81, Gargoyle, 225), (83, Bell, 0),
            (84, Harrier, -150), (86, Drone, -230), (86, Drone, 230), (89, Gargoyle, 400),
            (91, Gargoyle, -225), (93, Imp, 95),
            // Freight lift. Split the escort to leave a bombing lane.
            (96, Skiff, -235), (96, Skiff, 65), (98, Maiden, 340),
            (100, Drone, -235), (103, Moth, 60), (104, Harrier, 165), (106, Tower, -300),
            (108, Skiff, -75), (108, Skiff, 275), (110, Imp, 150),
            // Sentry approach. Rehearse crossing between two fans.
            (112, Tower, -310), (113, Tower, 310), (115, Skiff, -110), (115, Skiff, 110),
            (117, Gargoyle, 0), (119, Bell, 0), (121, Drone, -230), (121, Drone, 230),
            (123, Gargoyle, -330),

            // Ravine. Resume with a staggered pursuit after the Sentry.
            (130, Skiff, 0), (131, Skiff, -145), (131, Skiff, 145),
            (133, Gargoyle, 375), (135, Imp, -250), (137, Bell, 130),
            (139, Gargoyle, -375), (141, Moth, 250), (143, Skiff, -70),
            // Lift shafts. Pressure the edges, then switch sides.
            (144, Maiden, 405), (145, Bell, -80), (147, Harrier, -130), (148, Drone, 150),
            (150, Gargoyle, 280), (152, Tower, -405), (153, Imp, 80),
            (155, Harrier, 130), (156, Drone, -150), (158, Gargoyle, -280),
            // Lockup. A flight of skiffs folds inward behind the drones.
            (160, Drone, -210), (160, Drone, 210), (162, Skiff, -380), (162, Skiff, 380),
            (163, Skiff, -225), (163, Skiff, 225), (164, Skiff, -70), (164, Skiff, 70),
            (167, Moth, 0), (169, Gargoyle, -335), (171, Gargoyle, 335),
            (173, Imp, -110), (174, Drone, 110),
            // Battery. Offset the follow-up salvos to move the gap.
            (176, Maiden, -325), (176, Tower, 85), (178, Skiff, 330), (180, Imp, -80),
            (183, Bell, -140), (185, Tower, 325), (185, Tower, -85),
            (187, Gargoyle, -410), (189, Moth, 130), (191, Harrier, -170),
            // Smelter. Alternate a central target with escorts on the flanks.
            (192, Imp, 0), (193, Skiff, -240), (193, Skiff, 240), (196, Gargoyle, 0),
            (198, Imp, -340), (200, Imp, 340), (201, Maiden, 0),
            (203, Skiff, -340), (203, Harrier, 170), (205, Bell, -105),
            // Armoury exit. Two moving columns with a beat between them.
            (208, Tower, 295), (209, Moth, -310), (210, Drone, -135),
            (211, Skiff, 50), (213, Gargoyle, 350), (215, Imp, 130),
            (217, Maiden, -295), (218, Drone, 310), (219, Drone, 135),
            (220, Skiff, -50), (222, Gargoyle, -350),
            // Final crossing. No stationary towers over the open drop.
            (224, Bell, -195), (225, Bell, 195), (227, Gargoyle, -420),
            (229, Gargoyle, 420), (231, Moth, 0), (232, Harrier, -185), (232, Harrier, 185),
            (234, Imp, 280), (235, Drone, -280), (237, Gargoyle, 0),
            // Gate escort. Leave the last few seconds clear for the first sweep.
            (240, Tower, -310), (240, Tower, 310), (242, Maiden, 0),
            (244, Drone, -160), (245, Drone, 160), (247, Skiff, -280), (247, Skiff, 280),
            (249, Gargoyle, -390), (250, Gargoyle, 390), (251, Skiff, 0)
        };

        internal void Tick(Vector2 move, bool fire, bool bomb = false)
        {
            if (Life == 0) return;
            Time += Step;
            Invulnerable -= Step;
            if (Time - LastGraze > ChainWindow) Chain = 0;
            var oldSeat = Saddle;
            // Let the last explosion finish before the clear panel, with combat stopped.
            while (Muzzles.Count > 0 && Time - Muzzles[0].born > MuzzleLifetime) Muzzles.RemoveAt(0);
            while (Sparks.Count > 0 && Time - Sparks[0].born > SparkLifetime) Sparks.RemoveAt(0);
            while (Wrecks.Count > 0 && Time - Wrecks[0].born >= WreckLifetime) Wrecks.RemoveAt(0);
            if (Cleared) return;
            if (Cavern?.Released > 0)
            {
                bank = 0;
                Cleared = Time - Cavern.Released >= Roost.Daybreak;
                return;
            }
            if (Fortress?.Released > 0)
            {
                Cleared = Time - Fortress.Released >= 3.9f;
                return;
            }
            if (Aviary?.Released > 0)
            {
                Cleared = Time - Aviary.Released >= 4.2f;
                return;
            }
            if (Shore?.Revealed == true)
            {
                Cleared = Time - Shore.EscapeAt >= 9;
                return;
            }
            if (reload > 0) reload--;
            Saddle += Vector2.ClampMagnitude(move, 1) * (RiderSpeed * Step);
            Saddle.x = Clamp(Saddle.x, -SideLimit, SideLimit);
            Saddle.y = Clamp(Saddle.y, SaddleFloor, SaddleCeiling);
            Parallax = Vector2.Lerp(Parallax, new Vector2(Saddle.x, Saddle.y - 124) * .075f, Step * 5);
            bank = Abs(move.x) < .25f ? 0 : move.x > 0 ? 2 : 1;
            Feel.SampleFlight(this);
            if (Duel != null) Duel.Tick(this);
            else if (Cavern != null) Cavern.Advance(this, ++routeTicks, TickRate);
            else if (Fortress != null) Fortress.Advance(this, ++routeTicks, TickRate);
            else if (Temple != null) Temple.Advance(this, ++routeTicks, TickRate);
            else if (Aviary != null) Aviary.Advance(this, ++routeTicks, TickRate);
            else if (Forge != null) Forge.Advance(this, ++routeTicks, TickRate);
            else if (Shore != null) Shore.Advance(this, ++routeTicks, TickRate);
            else if (Land != null) Land.Advance(this, ++routeTicks, TickRate);
            else if (Coast != null)
            {
                if (Coast.Boss == null) Coast.Advance(this, ++routeTicks, TickRate);
                else Coast.Boss.Tick(this);
            }
            else if (Boss == null) Advance();
            else Boss.Tick(this);
            Ground.Tick(this, routeTicks * Step, bomb);
            MoveGuards();
            Collect();
            MoveShots();
            if (CombatEnded) return;
            if (fire && reload <= 0)
            {
                FireSword();
                LastShotAt = Time;
                reload = 13 - Power;
            }
            for (int i = Bullets.Count - 1; i >= 0; --i)
            {
                var bullet = Bullets[i];
                var previous = bullet.Position - oldSeat;
                bullet.Advance();
                Vector2 position = bullet.Position;
                if (Touches(position, bullet.Radius))
                {
                    Sparks.Add((position, Time, (Chapter < 6 ? 16 : 32) + bullet.Radius * 1.6f, bullet.Style));
                    Damage();
                    Bullets.RemoveAt(i);
                }
                else if (bullet.Fuse > 0 && (bullet.Fuse -= Step) <= 0)
                {
                    Bullets.RemoveAt(i);
                    if (Cavern != null) Roost.Burst(this, bullet);
                    else if (Fortress != null) Keep.Burst(this, bullet);
                    else if (Temple != null) Syrinx.Burst(this, bullet);
                    else if (Aviary != null) Aviary.Burst(this, bullet);
                    else BellTowers.Burst(this, position, bullet.Style);
                }
                else if (position.y < -Max(15, bullet.Radius) || Abs(position.x) > HalfWidth + Max(15, bullet.Radius) || position.y > 820)
                    Bullets.RemoveAt(i);
                else
                {
                    // Count only a receding core, once even if it returns or ricochets.
                    if (!bullet.Grazed && Invulnerable <= 0 && Touches(position, bullet.Radius + 12)
                        && (position - Saddle).sqrMagnitude > previous.sqrMagnitude)
                    {
                        bullet.Grazed = true;
                        LastGraze = Time;
                        Grazes++;
                        Chain++;
                        if (Chain % 10 == 0)
                        {
                            Milestone = Chain;
                            MilestoneAt = Time;
                        }
                        Score += 25 * Multiplier;
                        var edge = position + (Saddle - position).normalized * bullet.Radius;
                        Glints[glint++ % Glints.Length] = (edge, (position - Saddle - previous).normalized, Time);
                    }
                    Bullets[i] = bullet;
                }
            }
        }

        internal bool Touches(Vector2 point, float radius) =>
            (point - Saddle).sqrMagnitude <= (radius + SaddleRadius) * (radius + SaddleRadius);

        internal void Damage()
        {
            if (Invulnerable > 0 || Cleared) return;
            Life--;
            Chain = 0;
            if (Power > 0) ChangePower(-1);
            Invulnerable = Invulnerability;
            Sparks.Add((Saddle, Time, 56, Ammo.Ember));
        }

        internal const int MidArena = 112, FinalArena = 240;

        /// <summary>Pause the sixteen-second patrol pattern for each arena on the shared routes.</summary>
        internal bool TryPatrolBeat(int tick, int rate, System.Func<bool, Duel> encounter, out int row, out int beat)
        {
            int second = tick / rate;
            row = second / 16;
            beat = second % 16;
            if (tick % rate != 0) return false;
            if (second != MidArena && second != FinalArena) return true;
            Guards.Clear();
            Bullets.Clear();
            Duel = encounter(second == FinalArena);
            return false;
        }

        void Advance()
        {
            routeTicks++;
            if (routeTicks == SentryAt * TickRate || routeTicks == GateAt * TickRate)
            {
                Guards.Clear();
                Bullets.Clear();
                Boss = new Searchlights(routeTicks == GateAt * TickRate);
            }
            while (waveIndex < Waves.Length && Waves[waveIndex].at * TickRate <= routeTicks)
            {
                var (_, type, x) = Waves[waveIndex++];
                Deploy(Guard.Spawn(type, x));
                if (Mode == Difficulty.Hard && waveIndex % 4 == 0)
                    Deploy(Guard.Spawn(Drone, x > 0 ? -316 : 316));
            }
        }

        // The balance probe records a volley once per shooter, even for multi-barrel attacks.
        internal System.Action<BombRun.GroundTarget> Volley;

        void MoveGuards()
        {
            for (int i = Guards.Count - 1; i >= 0; --i)
            {
                var guard = Guards[i];
                int before = Bullets.Count;
                if (!MoveGuard(guard)) Guards.RemoveAt(i);
                if (Bullets.Count > before) Volley?.Invoke(guard);
            }
        }

        bool MoveGuard(Guard guard)
        {
            float age = guard.Age += Step;
            guard.Hit -= Step;
            if (Cavern != null) return Roost.Move(this, guard);
            if (Fortress != null) return Keep.Move(this, guard);
            if (Temple != null) return Syrinx.Move(this, guard);
            if (Aviary != null) return WingRiot.Aviary.Move(this, guard);
            if (Forge != null) return ChainForge.Move(this, guard);
            if (Shore != null) return FarShore.Move(this, guard);
            if (guard.Choir) return BellTowers.Move(this, guard);
            if (guard.Type is Kite or Wraith or Spinner or Wasp or Herald) return GorgeFlight.Move(this, guard);
            if (guard.Type is Whelp or Chorister or Cantor) return Highlands.Move(this, guard);
            if (Coast != null && !guard.SharedFlier) return DrownedCoast.Move(this, guard);
            bool tower = guard.Type == Machine.Tower;
            bool drone = guard.Type == Machine.Drone;
            bool diver = guard.Type == Machine.Gargoyle;
            bool mounted = guard.Type == Machine.Harrier;
            if (diver) guard.Swoop(Saddle);
            else if (mounted) guard.Strafe();
            else if (guard.Type == Imp) guard.Hop();
            else if (guard.Type == Moth) guard.Flutter();
            else if (guard.Type == Maiden) guard.Position = new Vector2(guard.Home,
                Max(628, 876 - age * 298) - Max(0, age - 4) * 228);
            else if (tower) guard.Position = new Vector2(guard.Home, Max(610, 855 - age * 240) - Max(0, age - 4.5f) * 275);
            else guard.Position = new Vector2(guard.Home + Sin(age * (drone ? 2 : 1.35f)) * (drone ? 96 : 50),
                850 - age * (drone ? 158 : 124));
            if (guard.Position.y < -70 || Abs(guard.Position.x) > HalfWidth + (mounted ? 100 : 70))
                return false;
            if (Touches(guard.Position, tower ? 40 : 29)) Damage();
            // End the prison pass before a final drop can appear just above the saddle.
            if (diver || age < guard.Next || guard.Position.y < (Chapter == 1 ? 265 : 200)) return true;
            if (guard.Type == Maiden)
            {
                // Frame a safe slot with the two side guns before filling it with a slower shell.
                if (guard.ShellPrimed)
                {
                    Fan(guard.Muzzle, 0, 0, 0, 154, Ammo.Shell);
                    guard.Next += Guard.DoorPeriod - Guard.ShellDelay;
                }
                else
                {
                    Fan(guard.DoorGun(-1), 0, 0, 0, 230, Ammo.Lance);
                    Fan(guard.DoorGun(1), 0, 0, 0, 230, Ammo.Lance);
                    guard.Next += Guard.ShellDelay;
                }
                guard.ShellPrimed = !guard.ShellPrimed;
                return true;
            }
            if (guard.Type == Imp)
            {
                // Opposite spins peel the blades away from the centre of the hop.
                Muzzles.Add((guard.Muzzle, Time, Ammo.Saw));
                for (int side = -1; side <= 1; side += 2)
                    Bullets.Add(new Bullet(guard.Muzzle, new Vector2(26 * side, -194), Ammo.Saw, turn: side * .39f));
                guard.Next += Guard.HopPeriod;
                return true;
            }
            if (guard.Type == Moth)
            {
                // A slow dotted trail follows the S-curve instead of tracking the saddle.
                Fan(guard.Muzzle, 0, 0, 0, 165, Ammo.Pulse);
                guard.Next += Guard.MothPeriod;
                return true;
            }
            if (guard.Type == Machine.Bell)
            {
                guard.Next += Guard.BellPeriod;
                Fan(guard.Position, -.59f, 1, .29f, 178, Ammo.Pulse, guard.Muzzle);
                Fan(guard.Position, .59f, 1, .29f, 178, Ammo.Pulse, guard.Muzzle);
                return true;
            }
            guard.Next += tower ? Guard.TowerPeriod : Guard.PatrolPeriod;
            if (mounted)
            {
                // Parallel shots leave the aimed line open between the guns.
                Vector2 left = guard.WingGun(-1), right = guard.WingGun(1);
                Vector2 target = Saddle - (left + right) * .5f;
                float heading = Clamp(Atan2(target.x, -target.y), -.6f, .6f);
                Fan(left, heading, 0, 0, 215, Ammo.Lance);
                Fan(right, heading, 0, 0, 215, Ammo.Lance);
                return true;
            }
            float aim = tower ? Clamp(Atan2(Saddle.x - guard.Position.x, Max(120, guard.Position.y - Saddle.y)), -.8f, .8f) : 0;
            // The first battery teaches the aimed line before its flanking lanes fill in.
            int pairs = tower || drone ? 1 : 0;
            if (tower && routeTicks >= SentryAt * TickRate) pairs++;
            Fan(guard.Position, aim, pairs, drone ? .38f : .22f,
                tower ? 183 : 201, tower ? Ammo.Lance : drone ? Ammo.Saw : Ammo.Ember, guard.Muzzle);
            return true;
        }

        /// <summary>Give every curved, banked or timed round the same visible launch as a normal volley.</summary>
        internal void Launch(Bullet shot)
        {
            if (Muzzles.Count == 0 || Muzzles[^1].born != Time || Muzzles[^1].position != shot.Origin)
                Muzzles.Add((shot.Origin, Time, shot.Style));
            Bullets.Add(shot);
        }

        /// <summary>Scale boss fan density inside the marked arc. Dragon and Roost patterns set their own spacing.</summary>
        internal void Fan(Vector2 origin, float angle, int pairs, float spacing, float speed, Ammo ammo, Vector2? muzzle = null, Ammo? accent = null)
        {
            // Keep the painted fan boundaries and complete rings when changing the spacing.
            if (Rank != 0 && pairs >= 2 && Duel is not (RoostGateDuel or DragonPass) && (Boss != null || Duel != null || Coast?.Boss != null))
            {
                int revised = pairs + Rank * Max(1, RoundToInt(pairs * .23f));
                bool ring = Abs(spacing * (2 * pairs + 1) - 2 * PI) < .001f;
                spacing = ring ? 2 * PI / (2 * revised + 1) : spacing * pairs / revised;
                pairs = revised;
            }
            Vector2 emitter = muzzle ?? origin;
            // The bell fires two arcs from the same clapper in one tick.
            if (Muzzles.Count == 0 || Muzzles[^1].born != Time || Muzzles[^1].position != emitter)
                Muzzles.Add((emitter, Time, ammo));
            for (int i = -pairs; i <= pairs; i++)
            {
                float a = angle + i * spacing;
                Ammo style = accent.HasValue && i % 2 == 0 ? accent.Value : ammo;
                Bullets.Add(new Bullet(origin, new Vector2(Sin(a), -Cos(a)) * speed, style, emitter - origin));
            }
        }

        /// <summary>Resolve sword and powder damage through the same hit flash, wreck and kill reward.</summary>
        internal void HitGuard(Guard guard, int damage, float delay = 0)
        {
            guard.Hit = .06f;
            guard.Health -= damage;
            if (guard.Health > 0) return;
            Wrecks.Add((guard.Position, Time + delay, guard.Type));
            Score += 100;
            if (Power < MaxPower && !Gem.HasValue && Time >= nextDrop && guard.Position.y >= 100 && ++kills == 2)
            {
                Gem = new Vector2(Clamp(guard.Position.x, -590, 590), Min(guard.Position.y, 770));
                nextDrop = Time + 18;
                kills = 0;
            }
            Guards.Remove(guard);
        }

        internal struct SwordShot
        {
            internal float ShardRange => 140 + (Power - 1) * 21;
            internal Vector2 Position;
            internal readonly Vector2 Direction;
            internal readonly float Angle;
            internal float Travel;
            internal readonly int Power;
            internal bool IsShard => Angle != 0;

            internal SwordShot(Vector2 origin, int power = 0, float angle = 0)
            {
                Position = origin;
                Power = power;
                Angle = angle;
                Travel = 0;
                Direction = new Vector2(Sin(angle * Deg2Rad), Cos(angle * Deg2Rad));
            }
        }

        /// <summary>Every third pulse adds short-range shards, starting on the first shot after an upgrade.</summary>
        void FireSword()
        {
            Shots.Add(new SwordShot(Tip, Power));
            int index = swordBeat++;
            if (Power == 0 || index % 3 != 0) return;
            int beat = index / 3;
            if (Power == 1)
            {
                Shots.Add(new SwordShot(Tip, Power, beat % 2 == 0 ? -14 : 14));
                return;
            }

            void Pair(float angle)
            {
                Shots.Add(new SwordShot(Tip, Power, -angle));
                Shots.Add(new SwordShot(Tip, Power, angle));
            }

            if (Power == 2) Pair(16);
            else if (Power == 3)
            {
                Pair(12 + 7 * PingPong(beat, 3));
                Shots.Add(new SwordShot(Tip, Power, beat % 2 == 0 ? -46 : 46));
            }
            else if (Power == 4)
            {
                Pair(14);
                Pair(32);
            }
            else
            {
                float turn = beat % 2 == 0 ? 0 : 6;
                Pair(12 + turn);
                Pair(25 + turn);
                Pair(38 + turn);
            }
        }

        void MoveShots()
        {
            for (int i = Shots.Count - 1; i >= 0; --i)
            {
                var shot = Shots[i];
                const float distance = BladeSpeed * Step;
                shot.Position += shot.Direction * distance;
                shot.Travel += distance;
                Shots[i] = shot;
                var p = shot.Position;
                if (p.y > 820 || Abs(p.x) > HalfWidth + 24 || shot.IsShard && shot.Travel > shot.ShardRange)
                    Shots.RemoveAt(i);
                else if (Duel != null && Duel.Intercept(this, p) || Coast?.Boss != null && Coast.Boss.Intercept(this, p))
                {
                    Shots.RemoveAt(i);
                    if (CombatEnded)
                    {
                        Shots.Clear();
                        return;
                    }
                }
                else if (Boss != null && Boss.Intercepts(p))
                {
                    Shots.RemoveAt(i);
                    bool hit = Boss.TargetOpen(p);
                    Sparks.Add((p, Time, hit ? 35 : 18, Ammo.Blade));
                    if (!hit) continue;
                    Boss.Hit = .065f;
                    if (--Boss.Health > 0) continue;
                    Cleared = Boss.Gate;
                    Score += Cleared ? 5000 : 1500;
                    Wrecks.Add((Boss.Center, Time, Cleared ? Machine.Gatekeeper : Machine.Sentry));
                    if (Cleared)
                    {
                        Wrecks.Add((Boss.Lamp(-1), Time + .09f, Machine.Sentry));
                        Wrecks.Add((Boss.Lamp(1), Time + .18f, Machine.Sentry));
                        Shots.Clear();
                    }
                    Bullets.Clear();
                    Boss = null;
                    if (Cleared) return;
                }
                else
                {
                    foreach (Guard guard in Guards)
                    {
                        if (guard.Surface || guard.InCloud) continue;
                        if (guard.Type == Eclipse && Roost.Parry(this, guard, p))
                        {
                            Shots.RemoveAt(i);
                            break;
                        }
                        if (guard.Type == Escort && guard.Shield > 0 && StormFlight.Blocks(guard, p))
                        {
                            Shots.RemoveAt(i);
                            Sparks.Add((p, Time, --guard.Shield == 0 ? 73 : 31, Ammo.Blade));
                            break;
                        }
                        if ((guard.Position - p).sqrMagnitude > (guard.Type == Machine.Tower ? 2116 : 1444)) continue;
                        Shots.RemoveAt(i);
                        Sparks.Add((p, Time, 28, Ammo.Blade));
                        if (FarShore.Reflecting(guard))
                        {
                            Fan(p, 0, 0, 0, 295, Ammo.Pulse);
                            break;
                        }
                        HitGuard(guard, 1);
                        break;
                    }
                }
            }
        }
    }
}

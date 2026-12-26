using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR_OSX
using System.Runtime.InteropServices;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
#endif

namespace WingRiot
{
    internal sealed class EscapeTests : InputTestFixture
    {
        /// <summary>Simulates steering, a second thumb bombing, and pausing on a wide landscape display.</summary>
        [Test]
        public void TouchSteersAndBombsIndependently()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            var run = new Run();
            run.Update(0, true, false);
            run.Update(0, true, false);
            var menu = new ControlsMenu("");
            var touch = new TouchControls();
            var view = new Rect(366, 0, 2064, 1290);
            var safe = new Rect(177, 63, 2442, 1227);
            Vector2 Pixel(Vector2 point) => new(view.x + point.x * view.width / 1280, view.yMax - point.y * view.height / 800);
            void Read() => touch.Read(screen, view, safe, run, menu);

            BeginTouch(1, new Vector2(350, 400));
            Read();
            Assert.That(touch.Fire && touch.Move == Vector2.zero);
            MoveTouch(1, new Vector2(350, 600));
            Read();
            Assert.That(touch.Move, Is.EqualTo(Vector2.up));
            Assert.That(Pixel(touch.BombButton.max).x, Is.LessThan(safe.xMax));
            Assert.That(Pixel(touch.BombButton.min).x, Is.GreaterThanOrEqualTo(view.xMax));
            var bomb = Pixel(touch.BombButton.center);
            BeginTouch(2, bomb);
            Read();
            var input = new Controls(null, null, menu.Map, touch);
            Assert.That(input.Fire && input.Bomb && input.Move == Vector2.up);
            EndTouch(2, bomb);
            Read();
            Assert.That(touch.Fire && !touch.Bomb);
            BeginTouch(3, Pixel(touch.Pause.center));
            Read();
            Assert.That(menu.Open && !touch.Fire);
            EndTouch(3, Pixel(touch.Pause.center));
            BeginTouch(4, Pixel(TouchControls.Resume.center));
            Read();
            Assert.That(!menu.Open && !touch.Fire);
            InputSystem.Update();
            Read();
            Assert.That(!touch.Fire);
        }

        /// <summary>Checks title selection, card skip, retry and return without a keyboard or controller.</summary>
        [Test]
        public void TouchNavigatesCampaignAndRetries()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            var run = new Run();
            var menu = new ControlsMenu("");
            var touch = new TouchControls();
            var area = new Rect(0, 0, 1280, 800);
            void Tap(Vector2 point)
            {
                var pixel = new Vector2(point.x, 800 - point.y);
                BeginTouch(1, pixel);
                touch.Read(screen, area, area, run, menu);
                if (!menu.Open) run.Update(0, touch.Confirm, touch.Back);
                EndTouch(1, pixel);
                touch.Read(screen, area, area, run, menu);
            }

            Tap(TouchControls.Settings.center);
            Assert.That(menu.Open, Is.True);
            Assert.That(run.Page, Is.EqualTo(Page.Cover));
            Assert.That(menu.EffectLabel(0), Does.StartWith("SCREEN SHAKE"));
            const string effects = "WingRiot.Effects";
            bool saved = PlayerPrefs.HasKey(effects);
            int previous = PlayerPrefs.GetInt(effects);
            try
            {
                Assert.That(ControlsMenu.EffectCount, Is.EqualTo(3));
                for (int i = 0; i < ControlsMenu.EffectCount; i++)
                {
                    var before = new FlightFeedback();
                    menu.Apply(before);
                    Tap(TouchControls.Option(i).center);
                    var after = new FlightFeedback();
                    new ControlsMenu("").Apply(after);
                    Assert.That(after.Shake, Is.EqualTo(before.Shake ^ (i == 0)));
                    Assert.That(after.Flashes, Is.EqualTo(before.Flashes ^ (i == 1)));
                    Assert.That(after.Vibration, Is.EqualTo(before.Vibration ^ (i == 2)));
                }
            }
            finally
            {
                if (saved) PlayerPrefs.SetInt(effects, previous);
                else PlayerPrefs.DeleteKey(effects);
                PlayerPrefs.Save();
            }
            Tap(TouchControls.Resume.center);
            Assert.That(menu.Open, Is.False);
            Tap(TouchControls.Chapter.center + Vector2.right * 80);
            Tap(TouchControls.Mode.center - Vector2.right * 80);
            Assert.That(run.Chapter, Is.EqualTo(2));
            Assert.That(run.Mode, Is.EqualTo(Difficulty.Easy));
            Tap(TouchControls.Start.center);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            Tap(new Vector2(500, 300));
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            run.Level.Life = 0;
            run.Update(0, false, false);
            Tap(TouchControls.Continue.center);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            Tap(touch.Pause.center);
            Tap(TouchControls.Exit.center);
            Assert.That(run.Page, Is.EqualTo(Page.Cover));
        }

        /// <summary>Exercises keyboard bindings through the Input System.</summary>
        [Test]
        public void KeyboardMovesFiresAndNavigates()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.dKey);
            Press(keyboard.xKey);
            Press(keyboard.spaceKey);
            var input = new Controls(keyboard, null);
            Assert.That(input.Move, Is.EqualTo(Vector2.right));
            Assert.That(input.Fire && input.Bomb && input.Confirm, Is.True);
            Press(keyboard.escapeKey);
            Assert.That(new Controls(keyboard, null).Back, Is.True);
        }

        /// <summary>Checks analog, digital and menu bindings with a virtual pad.</summary>
        [Test]
        public void GamepadMovesFiresAndNavigates()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            Set(pad.leftStick, Vector2.up);
            Press(pad.buttonEast);
            Press(pad.buttonSouth);
            var input = new Controls(null, pad);
            Assert.That(input.Move.y, Is.GreaterThan(.95f));
            Assert.That(input.Fire && input.Bomb && input.Confirm, Is.True);
            Release(pad.buttonSouth);
            Press(pad.dpad.left);
            Press(pad.rightTrigger);
            Press(pad.startButton);
            input = new Controls(null, pad);
            Assert.That(input.Move.x, Is.EqualTo(-1));
            Assert.That(input.Fire && input.Confirm, Is.True);
            Assert.That(input.Bomb && !input.Back, Is.True);
        }

        /// <summary>Neither face button can route a live run back to the cover.</summary>
        [Test]
        public void WestIsUnassignedAndEastOnlyBombs()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var run = new Run();
            run.Update(0, true, false);
            run.Update(0, true, false);
            var menu = new ControlsMenu(null);
            foreach (var button in new[] { pad.buttonWest, pad.buttonEast })
            {
                Press(button);
                Assert.That(menu.Handle(run, null, pad), Is.False);
                var input = new Controls(null, pad, menu.Map);
                Assert.That(input.Fire || input.Confirm || input.Back, Is.False);
                run.Update(0, input.Confirm, input.Back);
                Assert.That(run.Page, Is.EqualTo(Page.Flight));
                run.Level.Tick(input.Move, input.Fire, input.Bomb);
                Assert.That(run.Level.Ground.Remaining > 0, Is.EqualTo(button == pad.buttonEast));
                Release(button);
            }
        }

        /// <summary>Device-specific swaps survive a save and reload without changing menu commands.</summary>
        [Test]
        public void RemappingSwapsAndPersists()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var keys = InputSystem.AddDevice<Keyboard>();
            var map = new FlightBindings();
            Press(pad.buttonSouth);
            Assert.That(map.Capture(FlightBindings.Bomb, null, pad), Is.True);
            Press(keys.cKey);
            Assert.That(map.Capture(FlightBindings.Up, keys, null), Is.True);
            var saved = FlightBindings.Read(JsonUtility.ToJson(map));
            var input = new Controls(keys, pad, saved);
            Assert.That(input.Move, Is.EqualTo(Vector2.up));
            Assert.That(input.Bomb && !input.Fire, Is.True);
            Release(pad.buttonSouth);
            Press(pad.buttonEast);
            input = new Controls(null, pad, saved);
            Assert.That(input.Fire && !input.Bomb && !input.Back, Is.True);
            Assert.That(FlightBindings.Read("{}").Name(FlightBindings.Bomb, true), Is.EqualTo("B"));
        }

        /// <summary>Start pauses and closes without dropping the flight or capturing a held trigger.</summary>
        [Test]
        public void ControllerCanCancelCaptureAndResume()
        {
            var run = new Run();
            run.Update(0, true, false);
            run.Update(0, true, false);
            var level = run.Level;
            var menu = new ControlsMenu(null);
            var pad = InputSystem.AddDevice<Gamepad>();
            Press(pad.rightTrigger);
            Press(pad.startButton);
            Assert.That(menu.Handle(run, null, pad) && menu.Open, Is.True);
            Release(pad.startButton);
            Press(pad.dpad.down);
            menu.Handle(run, null, pad);
            Assert.That(menu.Row, Is.EqualTo(1));
            Release(pad.dpad.down);
            const string key = FlightBindings.Preference;
            bool saved = PlayerPrefs.HasKey(key);
            string previous = PlayerPrefs.GetString(key);
            try
            {
                Press(pad.buttonSouth);
                menu.Handle(run, null, pad);
                Release(pad.buttonSouth);
                menu.Handle(run, null, pad);
                Assert.That(menu.Listening, Is.True);
                Press(pad.startButton);
                menu.Handle(run, null, pad);
                Assert.That(menu.Open && !menu.Listening, Is.True);
                Release(pad.startButton);
                Press(pad.startButton);
                Assert.That(menu.Handle(run, null, pad) && !menu.Open, Is.True);
                Assert.That(run.Level, Is.SameAs(level));
            }
            finally
            {
                if (saved) PlayerPrefs.SetString(key, previous);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

#if UNITY_EDITOR_OSX
        // The Bluetooth report received on macOS is 17 bytes, including its report ID.
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct XboxReport : IInputStateTypeInfo
        {
            internal byte id;
            internal ushort x, y, rx, ry, lt, rt;
            internal byte hat;
            internal ushort buttons;
            internal byte share;
            /// <summary>Unity uses this format for raw HID events.</summary>
            public FourCC format => new FourCC('H', 'I', 'D');
        }

        /// <summary>Exercise device discovery and raw reports instead of bypassing matching with a virtual pad.</summary>
        [Test]
        public void RenamedXboxPadUsesWirelessLayoutOnMac()
        {
            Controls.RegisterWirelessXbox();
            var device = InputSystem.AddDevice(new InputDeviceDescription
            {
                interfaceName = "HID", manufacturer = "Microsoft", product = "Lime Xbox Controller",
                capabilities = @"{""vendorId"":1118,""productId"":2835,""usage"":5,""usagePage"":1,""inputReportSize"":17}"
            });
            Assert.That(device, Is.SameAs(Gamepad.current));
            var report = new XboxReport { id = 1, x = 65535, y = 32767, rx = 32767, ry = 32767, buttons = 9 };
            InputSystem.QueueStateEvent(device, report);
            InputSystem.Update();
            var input = new Controls(null, Gamepad.current);
            Assert.That(input.Move.x, Is.GreaterThan(.95f));
            Assert.That(input.Fire && !input.Bomb && input.Confirm && !input.Back, Is.True);
            report.x = 32767;
            report.hat = 7;
            report.rt = 1023;
            report.buttons = 2;
            InputSystem.QueueStateEvent(device, report);
            InputSystem.Update();
            input = new Controls(null, Gamepad.current);
            Assert.That(input.Move.x, Is.LessThan(-.95f));
            Assert.That(input.Fire && !input.Back && input.Bomb, Is.True);
        }
#endif

        /// <summary>Both outer lanes remain playable and hostile rounds stay live there.</summary>
        [TestCase(-1)]
        [TestCase(1)]
        public void CanFlyAndTakeHitsAtScreenEdge(int side)
        {
            var level = new Flight();
            for (int i = 0; i < 300; i++) level.Tick(Vector2.right * side, false);
            Assert.That(level.Saddle.x * side, Is.InRange(610f, 627f));
            Assert.That(Mathf.Abs(level.Tip.x), Is.LessThan(Flight.HalfWidth));
            level.Bullets.Add(new Flight.Bullet(level.Saddle + Vector2.up * 20, Vector2.down * 240, Ammo.Ember));
            for (int i = 0; i < 10; i++) level.Tick(Vector2.zero, false);
            Assert.That(level.Life, Is.EqualTo(3));
        }

        /// <summary>The farthest upper corner has enough warning to reach the gate opening.</summary>
        [Test]
        public void GateCanBeReachedFromOppositeEdge()
        {
            var gate = new Searchlights(true);
            var level = new Flight { Boss = gate, Saddle = new Vector2(-616, 516) };
            for (int i = 0; i < 360; i++)
            {
                bool steer = gate.Sections && gate.Clock > .25f && level.Saddle.x < gate.Gap;
                level.Tick(steer ? Vector2.right : Vector2.zero, false);
            }
            Assert.That(gate.SectionY, Is.LessThan(level.Saddle.y - 48));
            Assert.That(level.Life, Is.EqualTo(4));
        }

        /// <summary>Bombs follow moving ground, leaving flight and sword fire independent.</summary>
        [Test]
        public void BombHitsMarkedDepotOnceAndLeavesACrater()
        {
            var level = new Flight { Saddle = new Vector2(-176, 215) };
            var depot = level.Ground.Depots[0];
            level.Tick(Vector2.zero, true);
            Assert.That(level.Ground.Target, Is.SameAs(depot));
            Assert.That(depot.Wrecked, Is.False);
            level.Tick(Vector2.zero, true, true);
            Assert.That(level.Ground.Remaining, Is.Positive);
            Assert.That(level.Muzzles[0].ammo, Is.EqualTo(Ammo.Bomb));
            while (level.Ground.Remaining > 0)
            {
                Assert.That(level.Ground.Impact, Is.EqualTo(level.Ground.OnScreen(depot.World)));
                level.Tick(Vector2.right, true);
            }
            Assert.That(level.Shots.Count, Is.GreaterThan(1));
            Assert.That(depot.Wrecked, Is.True);
            Assert.That(level.Sparks.Exists(s => s.ammo == Ammo.Bomb), Is.True);
            Assert.That(level.Score, Is.EqualTo(250));
            level.Tick(Vector2.zero, false);
            Assert.That(level.Ground.Target, Is.Null);
        }

        /// <summary>One bomb follows a moving patrol across a sloped deck and scores each guard just once.</summary>
        [Test]
        public void BridgeBlastTracksItsLockAndHitsBothNearbyGuards()
        {
            var level = new Flight { Saddle = new Vector2(220, 245) };
            var ground = level.Ground;
            var bridge = ground.Bridges[0] = new BridgePatrol(360, 6);
            var first = bridge.Guards[0];
            var second = bridge.Guards[1];
            first.Stride = 690;
            second.Stride = 720;
            level.Tick(Vector2.zero, false, true);
            Assert.That(ground.Target, Is.SameAs(first));
            Vector2 launchTarget = first.Position;
            while (ground.Remaining > 0)
            {
                Assert.That(ground.Target, Is.SameAs(first));
                level.Tick(Vector2.right, false);
                Assert.That(ground.Impact, Is.EqualTo(first.Position));
            }
            Assert.That(ground.Target, Is.Null);
            Assert.That(Vector2.Distance(launchTarget, ground.Impact), Is.GreaterThan(20));
            Assert.That(first.Wrecked && second.Wrecked, Is.True);
            Assert.That(first.Kick, Is.Negative);
            Assert.That(second.Kick, Is.Positive);
            Assert.That(level.Score, Is.EqualTo(200));
            level.Saddle = first.Position - Vector2.up * 165;
            for (int i = 0; i < 120; i++) level.Tick(Vector2.zero, false, true);
            Assert.That(ground.Target, Is.Null);
            Assert.That(level.Score, Is.EqualTo(200));
        }

        /// <summary>A sidestep evades the announced shot. A bomb during the tell cancels it entirely.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void BridgeGuardCommitsBeforeFiring(bool interrupt)
        {
            var level = new Flight { Saddle = new Vector2(92, 460) };
            var ground = level.Ground;
            var bridge = ground.Bridges[0] = new BridgePatrol(600, 0);
            var guard = bridge.Guards[0];
            guard.Stride = 525;
            for (int i = 0; i < 75; i++) ground.Tick(level, 0, false);
            Assert.That(guard.Aim, Is.EqualTo(level.Saddle));
            Assert.That(guard.Pose, Is.InRange(16, 22));
            Assert.That(ground.Target, Is.SameAs(guard));
            Assert.That(level.Bullets, Is.Empty);
            Vector2 direction = (level.Saddle - guard.Lantern).normalized;
            ground.Tick(level, 0, interrupt);
            level.Saddle = new Vector2(-300, 124);
            for (int i = 0; i < 80; i++) ground.Tick(level, 0, false);
            Assert.That(guard.Wrecked, Is.EqualTo(interrupt));
            Assert.That(bridge.Guards[1].Wrecked, Is.False);
            Assert.That(level.Bullets.Count, Is.EqualTo(interrupt ? 0 : 1));
            if (interrupt)
            {
                Assert.That(level.Score, Is.EqualTo(100));
                Assert.That(guard.Aim, Is.Null);
                return;
            }
            Assert.That(level.Bullets[0].Style, Is.EqualTo(Ammo.Lance));
            Assert.That(guard.Pose, Is.EqualTo(23));
            Assert.That(level.Bullets[0].Position, Is.EqualTo(level.Muzzles[0].position));
            Assert.That(Vector2.Dot(direction, level.Bullets[0].Velocity.normalized), Is.GreaterThan(.999f));
        }

        /// <summary>Patrols cannot add stray bullets or offer targets during either boss fight.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void BossSuppressesBridgeFireAndBombLocks(bool gate)
        {
            var level = new Flight();
            var ground = level.Ground;
            ground.Bridges[0] = new BridgePatrol(400, 0);
            var guard = ground.Bridges[0].Guards[0];
            for (int i = 0; i < 140; i++) ground.Tick(level, 0, false);
            Assert.That(guard.Aim.HasValue, Is.True);
            level.Boss = new Searchlights(gate);
            for (int i = 0; i < 600; i++) ground.Tick(level, 0, true);
            Assert.That(guard.Aim, Is.Null);
            Assert.That(ground.Target, Is.Null);
            Assert.That(ground.Remaining, Is.Zero);
            level.Boss = null;
            for (int i = 0; i < 60; i++) ground.Tick(level, 0, false);
            Assert.That(guard.Aim.HasValue, Is.True);
            Assert.That(level.Bullets, Is.Empty);
        }

        /// <summary>The dive stays on its announced line even if the rider dodges.</summary>
        [Test]
        public void GargoyleCommitsBeforeDiving()
        {
            var guard = new Flight.Guard { Type = Machine.Gargoyle, Home = 225, Age = 1 };
            guard.Swoop(new Vector2(-100, 124));
            Vector2 heading = guard.Dive;
            Assert.That(heading.x, Is.Negative);
            guard.Age = Flight.Guard.DiveTime - Flight.Step;
            Assert.That(FlightView.GuardPose(guard), Is.EqualTo(15));
            guard.Age = Flight.Guard.DiveTime;
            Assert.That(FlightView.GuardPose(guard), Is.EqualTo(16));
            guard.Age = 2;
            guard.Swoop(new Vector2(350, 124));
            Assert.That(FlightView.GuardPose(guard), Is.EqualTo(21));
            Assert.That(guard.Dive, Is.EqualTo(heading));
            Assert.That(guard.Position.y, Is.LessThan(635));
        }

        /// <summary>Both the first shot and the next volley must leave the weapon on its release pose.</summary>
        [TestCase(Machine.Tower)]
        [TestCase(Machine.Bell)]
        [TestCase(Machine.Skiff)]
        [TestCase(Machine.Drone)]
        [TestCase(Machine.Harrier)]
        [TestCase(Machine.Imp)]
        [TestCase(Machine.Moth)]
        public void MechanismMeetsMuzzleAtRelease(Machine type)
        {
            var level = new Flight();
            var guard = Flight.Guard.Spawn(type, 120);
            level.Guards.Add(guard);
            for (int shot = 0; shot < 2; shot++)
            {
                guard.Age = guard.Next - .25f;
                Assert.That(FlightView.GuardPose(guard), Is.Not.Zero);
                guard.Age = guard.Next - Flight.Step / 2;
                level.Bullets.Clear();
                level.Tick(Vector2.zero, false);
                Assert.That(level.Bullets, Is.Not.Empty, $"Missing volley {shot + 1}");
                Assert.That(guard.Next, Is.GreaterThan(guard.Age));
                Assert.That(FlightView.GuardPose(guard), Is.Zero);
            }
        }

        /// <summary>The two side lances leave a centre lane until the cage opens to fire its shell.</summary>
        [Test]
        public void MaidenWarnsBeforeClosingTheGap()
        {
            var level = new Flight();
            var guard = new Flight.Guard { Type = Machine.Maiden, Age = .969f, Next = .97f };
            level.Guards.Add(guard);
            level.Tick(Vector2.zero, false);
            Assert.That(guard.ShellPrimed, Is.True);
            Assert.That(level.Bullets.Count, Is.EqualTo(2));
            foreach (var shot in level.Bullets)
            {
                Assert.That(shot.Style, Is.EqualTo(Ammo.Lance));
                Assert.That(Mathf.Abs(shot.Position.x), Is.GreaterThan(Flight.SaddleRadius + shot.Radius));
            }
            for (int i = 0; i < 90 && guard.ShellPrimed; i++) level.Tick(Vector2.zero, false);
            Assert.That(level.Time, Is.GreaterThan(.6f));
            Assert.That(level.Bullets.Count, Is.EqualTo(3));
            Assert.That(level.Bullets[2].Style, Is.EqualTo(Ammo.Shell));
            Assert.That(level.Muzzles[0].position, Is.EqualTo(guard.Muzzle));
            Assert.That(FlightView.GuardPose(guard), Is.Zero);
        }

        /// <summary>The paired blades start together and spin away from the central lane.</summary>
        [Test]
        public void ImpOpensASymmetricGap()
        {
            var level = new Flight();
            var guard = new Flight.Guard { Type = Machine.Imp, Age = .969f, Next = .97f };
            level.Guards.Add(guard);
            level.Tick(Vector2.zero, false);
            Assert.That(level.Muzzles[0].position, Is.EqualTo(guard.Muzzle));
            for (int i = 0; i < 60; i++) level.Tick(Vector2.zero, false);
            Assert.That(level.Bullets.Count, Is.EqualTo(2));
            Assert.That(level.Bullets[0].Velocity.x, Is.LessThan(-50));
            Assert.That(level.Bullets[1].Velocity.x, Is.GreaterThan(50));
        }

        /// <summary>Routes that deploy the moth share its S-curve and falling pulse trail.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void MothDropsVerticalTrail(int chapter)
        {
            var level = new Flight(chapter);
            var guard = new Flight.Guard { Type = Machine.Moth, Age = 1.36f, Next = 1.36f };
            level.Guards.Add(guard);
            for (int i = 0; i < 60; i++) level.Tick(Vector2.zero, false);
            Assert.That(level.Bullets.Count, Is.EqualTo(2));
            Assert.That(level.Bullets[0].Velocity.x, Is.Zero);
            Assert.That(level.Bullets[1].Style, Is.EqualTo(Ammo.Pulse));
            Assert.That(Mathf.Abs(level.Bullets[0].Position.x - level.Bullets[1].Position.x), Is.GreaterThan(80));
        }

        /// <summary>At either bank the muzzle flashes and parallel shots originate on the rotating gun mounts.</summary>
        [TestCase(-1, .97f)]
        [TestCase(1, 3.61f)]
        public void HarrierLeavesASaddleWidthBetweenItsShots(int side, float age)
        {
            var level = new Flight();
            var guard = new Flight.Guard { Type = Machine.Harrier, Home = side * 150, Age = age };
            level.Guards.Add(guard);
            level.Tick(Vector2.zero, false);
            Assert.That(guard.Position.y, Is.LessThan(730), "The rider's face must be visible before firing.");
            Assert.That(level.Muzzles.Count, Is.EqualTo(2));
            Assert.That(level.Bullets.Count, Is.EqualTo(2));
            Vector2 velocity = level.Bullets[0].Velocity;
            Assert.That(level.Bullets[1].Velocity, Is.EqualTo(velocity));
            Assert.That(velocity.y, Is.Negative);
            Vector2 across = Vector2.Perpendicular(velocity.normalized);
            // Aim is limited on steep approaches. Measure the lane between the actual trajectories.
            Vector2 midpoint = (level.Muzzles[0].position + level.Muzzles[1].position) * .5f;
            for (int i = 0; i < 2; i++)
            {
                int wing = i == 0 ? -1 : 1;
                Vector2 gun = guard.Position + (Vector2)(Quaternion.Euler(0, 0, guard.Tilt) * new Vector3(wing * 27.2f, -31));
                Assert.That(Vector2.Distance(level.Muzzles[i].position, gun), Is.LessThan(.01f));
                Vector2 start = level.Bullets[i].Position - velocity * Flight.Step;
                Assert.That(Vector2.Distance(start, gun), Is.LessThan(.01f));
                Assert.That(wing * Vector2.Dot(start - midpoint, across),
                    Is.GreaterThan(Flight.SaddleRadius + Flight.BulletRadius));
            }
        }

        /// <summary>Three shots peel off to either side of a clear central lane.</summary>
        [Test]
        public void BellLeavesAnOpening()
        {
            var level = new Flight();
            level.Guards.Add(new Flight.Guard { Type = Machine.Bell, Age = 1 });
            level.Tick(Vector2.zero, false);
            Assert.That(level.Bullets.Count, Is.EqualTo(6));
            Assert.That(level.Muzzles.Count, Is.EqualTo(1));
            Assert.That(level.Muzzles[0].position, Is.EqualTo(level.Guards[0].Muzzle));
            foreach (var bullet in level.Bullets)
                Assert.That(Mathf.Abs(bullet.Velocity.x), Is.GreaterThan(50));
        }

        /// <summary>Emissions begin on the artwork, keep the original dodge timing and carry their hit colour.</summary>
        [TestCase(Ammo.Ember)]
        [TestCase(Ammo.Saw)]
        [TestCase(Ammo.Lance)]
        [TestCase(Ammo.Pulse)]
        [TestCase(Ammo.Flare)]
        public void ProjectileKeepsItsStyleAndRejoinsFan(Ammo style)
        {
            var level = new Flight();
            Vector2 origin = new(0, 276);
            Vector2 emitter = origin + new Vector2(10, -42);
            level.Fan(origin, 0, 0, 0, 200, style, emitter);
            Assert.That(level.Muzzles[0].position, Is.EqualTo(emitter));
            Assert.That(level.Bullets[0].Position, Is.EqualTo(emitter));
            for (int i = 0; i < 75; i++) level.Tick(Vector2.zero, false);
            Assert.That(level.Muzzles, Is.Empty);
            Assert.That(Vector2.Distance(level.Bullets[0].Position, new Vector2(0, 151)), Is.LessThan(.01f));
            for (int i = 0; i < 15; i++) level.Tick(Vector2.zero, false);
            Assert.That(level.Bullets, Is.Empty);
            Assert.That(level.Sparks[0].ammo, Is.EqualTo(style));
            Assert.That(level.Life, Is.EqualTo(3));
        }

        /// <summary>Checks the centre of collision and muzzle in every bank and flap pose.</summary>
        [Test]
        public void OnlySaddleTakesHitsAcrossAllFrames()
        {
            var frames = new bool[Flight.RiderFrames];
            foreach (var direction in new[] { Vector2.zero, Vector2.left, Vector2.right })
            {
                for (int i = 0; i < Flight.WingbeatFrames; i++)
                {
                    var level = new Flight { Time = (float)i / Flight.RiderFps };
                    level.Tick(direction, true);
                    Assert.That(level.Frame % Flight.WingbeatFrames, Is.EqualTo(i));
                    frames[level.Frame] = true;
                    Assert.That(level.Saddle, Is.EqualTo(level.RiderCenter + Vector2.down * 25));
                    Assert.That(level.Shots[0].Position, Is.EqualTo(level.RiderCenter + new Vector2(8, 72) * (190f / 232)));
                    level.Bullets.Add(new Flight.Bullet(level.RiderCenter, Vector2.zero, Ammo.Ember));
                    level.Bullets.Add(new Flight.Bullet(level.Saddle + Vector2.right * 50, Vector2.zero, Ammo.Ember));
                    level.Tick(Vector2.zero, false);
                    Assert.That(level.Life, Is.EqualTo(4));
                    level.Bullets.Add(new Flight.Bullet(level.Saddle, Vector2.zero, Ammo.Ember));
                    level.Tick(Vector2.zero, false);
                    Assert.That(level.Life, Is.EqualTo(3));
                }
            }
            Assert.That(frames, Is.All.True);
        }

        /// <summary>Checks the Blender renders against the sword-tip marker in source pixels.</summary>
        [Test]
        public void BladeEndsAtTheSamePixelInEveryRender()
        {
            var image = new Texture2D(2, 2);
            try
            {
                for (int i = 0; i < Flight.RiderFrames; ++i)
                {
                    string path = Path.Combine(Application.dataPath, $"Resources/Art/Rider{i}.png");
                    Assert.That(image.LoadImage(File.ReadAllBytes(path)), Is.True);
                    Assert.That((image.width, image.height), Is.EqualTo((464, 336)), path);
                    var tip = new Vector2(image.width, image.height) / 2 + Flight.Blade * 2 / Flight.RiderScale;
                    int x = Mathf.RoundToInt(tip.x);
                    int y = Mathf.RoundToInt(tip.y);
                    Assert.That(image.GetPixel(x, y - 5).a + image.GetPixel(x - 1, y - 5).a,
                        Is.GreaterThan(.4f), path);
                    Assert.That(image.GetPixel(x, y + 2).a, Is.Zero, path);
                }
            }
            finally
            {
                Object.DestroyImmediate(image);
            }
        }

        /// <summary>Check both sweeps and all three gate gaps, including the second shot of each double burst.</summary>
        [TestCase(false, 2)]
        [TestCase(true, 3)]
        public void ShuttersStayOnTheLockedBearing(bool gate, int cycles)
        {
            var level = new Flight();
            var boss = new Searchlights(gate);
            int[] bearings = { 5, 6, 8, 10, 11 };
            int count = 0;
            for (int pass = 0; pass < cycles; pass++)
            {
                Assert.That(boss.IrisFrame(1), Is.EqualTo(-1));
                int budget = Mathf.RoundToInt(10 / Flight.Step);
                do
                {
                    if (budget-- == 0) Assert.Fail("Shutter cycle did not finish");
                    level.Muzzles.Clear();
                    boss.Tick(level);
                    if (gate && boss.Open) Assert.That(boss.GuardLift, Is.EqualTo(1));
                    bool fired = level.Muzzles.Count > 0;
                    if (fired) count++;
                    for (int side = 1; side >= (gate ? -1 : 1); side -= 2)
                    {
                        int frame = boss.IrisFrame(side);
                        if (fired) Assert.That(frame, Is.InRange(15, 19));
                        if (frame < 0) continue;
                        Assert.That(frame, Is.LessThan(25));
                        Assert.That(bearings[frame % 5], Is.EqualTo(boss.LensPose(side)));
                    }
                } while (boss.Clock > 0);
            }
            Assert.That(count, Is.EqualTo(cycles * (gate ? 2 : 1)));
        }

        /// <summary>Each packed frame keeps the original camera and pivot dimensions.</summary>
        [TestCase("EscapeIrisStrip", 1920, 1640)]
        [TestCase("EscapeFuseStrip", 992, 424)]
        [TestCase("Portcullis", 1152, 384)]
        public void PrisonMechanismSheetsKeepTheirFrameSize(string name, int width, int height)
        {
            var sheet = Resources.Load<Texture2D>("Art/" + name);
            Assert.That((sheet.width, sheet.height), Is.EqualTo((width, height)));
        }

        /// <summary>Checks lock timing, projectile direction and the gate path.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void LampsStopBeforeFanAndGateHasReachableOpening(bool gate)
        {
            var level = new Flight();
            var boss = new Searchlights(gate);
            int start = boss.LensPose(1);
            Pilot.AdvanceWhile(() => boss.Clock < Searchlights.Lock, () => boss.Tick(level));
            float aim = boss.Angle(1);
            int locked = boss.LensPose(1);
            Assert.That(locked, Is.Not.EqualTo(start));
            Assert.That(level.Bullets, Is.Empty);
            Pilot.AdvanceWhile(() => boss.Clock < Searchlights.Fire, () => boss.Tick(level));
            Assert.That(level.Muzzles.Count, Is.EqualTo(gate ? 2 : 1));
            Assert.That(boss.Angle(1), Is.EqualTo(aim));
            Assert.That(boss.LensPose(1), Is.EqualTo(locked));
            Assert.That(boss.Recoil, Is.GreaterThan(.85f));
            int perLamp = gate ? 7 : 9;
            Assert.That(level.Bullets.Count, Is.EqualTo(perLamp * level.Muzzles.Count));
            Vector2 center = level.Bullets[level.Bullets.Count - 1 - perLamp / 2].Velocity.normalized;
            Assert.That(Vector2.Distance(center, new Vector2(Mathf.Sin(aim), -Mathf.Cos(aim))), Is.LessThan(.001f));
            if (!gate) return;
            Assert.That(boss.Open, Is.False);
            Assert.That(330 * (Searchlights.Fire - Searchlights.Lock), Is.GreaterThan(boss.Gap));
            level.Saddle.x = boss.Gap;
            Pilot.AdvanceWhile(() => boss.Sections, () => boss.Tick(level));
            Assert.That(level.Life, Is.EqualTo(4));
            Assert.That(boss.Open && boss.TargetOpen(boss.Center), Is.True);
        }

        /// <summary>Only a lethal hit should eject parts. They expire without damaging the rider.</summary>
        [Test]
        public void DestructionIsSeparateFromDamage()
        {
            var level = new Flight();
            level.Guards.Add(new Flight.Guard { Type = Machine.Skiff, Age = 3, Health = 2, Next = 10 });
            level.Tick(Vector2.zero, false);
            level.Shots.Add(new Flight.SwordShot(level.Guards[0].Position));
            level.Tick(Vector2.zero, false);
            Assert.That(level.Wrecks, Is.Empty);
            var center = level.Guards[0].Position;
            level.Shots.Add(new Flight.SwordShot(center));
            level.Tick(Vector2.zero, false);
            Assert.That(level.Wrecks.Count, Is.EqualTo(1));
            Assert.That(level.Wrecks[0].type, Is.EqualTo(Machine.Skiff));
            Assert.That(Vector2.Distance(level.Wrecks[0].position, center), Is.LessThan(2));
            level.Saddle = level.Wrecks[0].position;
            level.Tick(Vector2.zero, false);
            Assert.That(level.Saddle, Is.EqualTo(level.Wrecks[0].position));
            while (level.Time < Flight.WreckLifetime + .1f) level.Tick(Vector2.zero, false);
            Assert.That(level.Wrecks, Is.Empty);
            Assert.That(level.Life, Is.EqualTo(4));
        }

        /// <summary>Destroy the winch and let both lamps fall apart with combat stopped.</summary>
        [Test]
        public void GateBreaksApartBeforeClear()
        {
            var run = new Run();
            run.Update(0, true, false);
            run.Update(0, true, false);
            var level = run.Level;
            level.Boss = new Searchlights(true) { Clock = 3.25f, Health = 1 };
            level.Shots.Add(new Flight.SwordShot(level.Boss.Center));
            level.Tick(Vector2.zero, true);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            Assert.That(level.Wrecks.Count, Is.EqualTo(3));
            Assert.That(level.Wrecks[1].born, Is.LessThan(level.Wrecks[2].born));
            var saddle = level.Saddle;
            while (level.Time < 1.4f) level.Tick(Vector2.right, true, true);
            run.Update(0, false, false);
            Assert.That(level.Saddle, Is.EqualTo(saddle));
            Assert.That(level.Shots, Is.Empty);
            Assert.That(run.Page, Is.EqualTo(Page.Clear));
        }

        /// <summary>Loses without firing and confirms directly into a fresh flight.</summary>
        [Test]
        public void LossAndRetryWithoutChapter()
        {
            var run = new Run();
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            run.Update(10, false, false);
            var level = run.Level;
            for (int i = 0; i < 120 * 90 && level.Life > 0; i++) level.Tick(Vector2.zero, false);
            run.Update(0, false, false);
            Assert.That(run.Page, Is.EqualTo(Page.Lost));
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            Assert.That(run.Level.Life, Is.EqualTo(4));
            Assert.That(run.Level.Time, Is.Zero);
        }

        static System.Collections.Generic.IEnumerable<TestCaseData> FlierSheets()
        {
            foreach (string chapter in new[] { "Escape", "Gorge" })
            {
                yield return new TestCaseData(chapter, "Drone", 4);
                yield return new TestCaseData(chapter, "Gargoyle", 6);
                yield return new TestCaseData(chapter, "Harrier", 4);
                yield return new TestCaseData(chapter, "Imp", 4);
                yield return new TestCaseData(chapter, "Moth", 4);
            }
        }

        /// <summary>Both sets of chapter skins preserve the dimensions of the original flier frames.</summary>
        [TestCaseSource(nameof(FlierSheets))]
        public void FlierSheetsPreserveFrameSize(string chapter, string name, int rows)
        {
            var frame = Resources.Load<Texture2D>("Art/" + name + (name == "Drone" ? "" : "0"));
            var sheet = Resources.Load<Texture2D>($"Art/{chapter}{name}Strip");
            Assert.That(frame, Is.Not.Null);
            Assert.That(sheet, Is.Not.Null);
            Assert.That((sheet.width, sheet.height), Is.EqualTo((frame.width * 4, frame.height * rows)));
        }

        /// <summary>Catch repeated plates, missing rooms and liquid masks without the mip levels used for glow.</summary>
        [Test]
        public void PrisonRouteHasDistinctSceneryAndFlowMaps()
        {
            CollectionAssert.AllItemsAreUnique(BombRun.Rooms);
            foreach (var room in BombRun.Rooms)
            {
                var image = Resources.Load<Texture2D>("Art/" + room);
                Assert.That(image, Is.Not.Null, room);
                Assert.That((image.width, image.height), Is.EqualTo((1280, 800)), room);
            }
            Assert.That(Resources.Load<Shader>("PrisonFlow").isSupported, Is.True);
            foreach (var room in new[] { "Spillway", "BrokenSpan", "Smelter", "CinderRift", "Foundry" })
            {
                CollectionAssert.Contains(BombRun.Rooms, room);
                var mask = Resources.Load<Texture2D>("Flow/" + room);
                Assert.That(mask, Is.Not.Null, room);
                Assert.That(mask.mipmapCount, Is.GreaterThan(6), room);
            }
        }

        /// <summary>Both aggressive and cautious Sentry routes should finish with both extended encounters.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void ClearThroughNormalMovementAndFire(bool pursueSentry)
        {
            var run = new Run();
            run.Update(0, true, false);
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            var level = run.Level;
            bool sentry = false, gate = false;
            for (int i = 0; i < 60 * 585 && run.Page == Page.Flight; i++)
            {
                var boss = level.Boss;
                sentry |= boss != null && !boss.Gate;
                gate |= boss != null && boss.Gate;
                float target = Pilot.Target(level, pursueSentry);
                var move = Mathf.Abs(target - level.Saddle.x) > 3 ? Vector2.right * Mathf.Sign(target - level.Saddle.x) : Vector2.zero;
                level.Tick(move, true);
                level.Tick(move, true);
                if (level.Invulnerable > 1.54f) Debug.Log($"Hit at {level.Time} x={level.Saddle.x}");
                run.Update(Flight.Step, false, false);
            }
            Debug.Log($"Finished {run.Page} at {level.Time}, life {level.Life}, score {level.Score}");
            Assert.That(sentry && gate, Is.True);
            Assert.That(run.Page, Is.EqualTo(Page.Clear));
            Assert.That(level.Time, Is.InRange(450f, 585f));
            Assert.That(level.Ground.Scroll, Is.EqualTo((BombRun.Rooms.Length - 1) * 800));
        }
    }
}

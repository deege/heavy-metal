using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Compare the mandatory route with identical controls, without triggering the optional Queen.</summary>
    internal sealed class CampaignBalanceTests
    {
        /// <summary>Sample visible rounds at 10 Hz and collect the union of blocked lanes every half second.
        /// Flight time to y=160 excludes prior warnings. Gaps exclude bodies and environmental hazards.</summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCase(10)]
        public void MeasureRoute(int chapter)
        {
            var f = new Flight(chapter);
            var density = new List<float>();
            var travel = new List<float>();
            var gaps = new List<float>();
            var blocked = new List<(float left, float right)>();
            int mixed = 0, routeTick = -1;
            float left = 0, right = 0;
            var move = Vector2.zero;
            for (int tick = 0; tick < 585 * 120 && !f.Cleared && f.Life > 0; tick++)
            {
                if (tick % 2 == 0) move = Pilot.Move(f);
                bool route = !f.CombatEnded && f.Boss == null && f.Coast?.Boss == null && f.Duel == null;
                f.Tick(move, true);
                if (!route) continue;
                routeTick++;
                if (routeTick % 60 == 0)
                {
                    // At 330 units/s the rider can cover 165 units on either side.
                    left = Max(-Flight.SideLimit, f.Saddle.x - 165);
                    right = Min(Flight.SideLimit, f.Saddle.x + 165);
                    blocked.Clear();
                }
                int count = 0;
                Ammo? first = null;
                bool overlap = false;
                foreach (var b in f.Bullets)
                {
                    var p = b.Position;
                    if (Abs(p.x) > Flight.HalfWidth || p.y is < 0 or > 800) continue;
                    count++;
                    if (p.y < 400)
                    {
                        first ??= b.Style;
                        overlap |= b.Style != first;
                    }
                    if (p.y <= 160 && p.y - b.Velocity.y * Flight.Step > 160) travel.Add(b.Age);
                    float radius = b.Radius + Flight.SaddleRadius;
                    if (Abs(p.y - f.Saddle.y) < radius && p.x + radius > left && p.x - radius < right)
                        blocked.Add((p.x - radius, p.x + radius));
                }
                if (routeTick % 12 == 0)
                {
                    density.Add(count);
                    if (overlap) mixed++;
                }
                if (routeTick % 60 != 59) continue;
                blocked.Sort();
                float gap = 0, x = left;
                foreach (var span in blocked)
                {
                    gap = Max(gap, span.left - x);
                    x = Max(x, span.right);
                }
                gaps.Add(Max(gap, right - x));
            }
            Assert.That(f.Cleared, Is.True, $"Chapter {chapter} stopped at {f.Time:F1}s");
            Assert.That(f.Time, Is.InRange(450f, 585f));
            Assert.That(travel, Is.Not.Empty);
            float lead = Percentile(travel, .10f), opening = Percentile(gaps, .10f);
            TestContext.WriteLine($"Chapter {chapter} in {f.Time:F1}s, hits {4 - f.Life}, " +
                $"visible P95 {Percentile(density, .95f)}, mixed {100f * mixed / density.Count:F1}%, " +
                $"travel P10 {lead:F2}s, gap P10 {opening:F0}, narrowest {gaps[0]:F0}");
            // Keep time to react in the opening chapters and sustained crossfire in the raid.
            if (chapter >= 6)
            {
                Assert.That(mixed, Is.GreaterThan(density.Count / 2));
                Assert.That(lead, Is.LessThan(1.3f));
            }
            Assert.That(travel[0], Is.GreaterThanOrEqualTo(.35f), "Check low launches and fuse fragments");
            Assert.That(gaps[0], Is.GreaterThan(0), "A half-second window closed every nearby lane");
            Assert.That(lead, Is.GreaterThanOrEqualTo(chapter < 3 ? 1.3f : .9f));
            Assert.That(opening, Is.GreaterThanOrEqualTo(chapter < 3 ? 155f : 115f));
        }

        /// <summary>Difficulty persists through retries and chapter changes.</summary>
        [Test]
        public void DifficultyFollowsTheRun()
        {
            var run = new Run();
            Assert.That(run.Mode, Is.EqualTo(Difficulty.Normal));
            run.SelectDifficulty(-1);
            run.SelectDifficulty(-1);
            Assert.That(run.Mode, Is.EqualTo(Difficulty.Easy));
            run.SelectDifficulty(1);
            run.SelectDifficulty(1);
            run.SelectDifficulty(1);
            run.Update(0, true, false);
            run.Update(0, true, false);
            run.SelectDifficulty(-1);
            var f = run.Level;
            Assert.That(f.Mode, Is.EqualTo(Difficulty.Hard));
            DefeatPair(f, f.Saddle);
            f.Tick(Vector2.zero, false);
            Assert.That(f.Power, Is.EqualTo(1));
            f.Life = 0;
            run.Update(0, false, false);
            run.Update(0, true, false);
            Assert.That(run.Level.Mode, Is.EqualTo(Difficulty.Hard));
            Assert.That(run.Level.Power, Is.Zero);
            run.Level.Cleared = true;
            run.Update(0, false, false);
            run.Update(0, true, false);
            run.Update(0, true, false);
            Assert.That(run.Level.Chapter, Is.EqualTo(2));
            Assert.That(run.Level.Mode, Is.EqualTo(Difficulty.Hard));
        }

        static void DefeatPair(Flight f, Vector2 at)
        {
            for (int i = 0; i < 2; i++)
            {
                var enemy = Flight.Guard.Spawn(Machine.Skiff, 0);
                enemy.Position = at;
                f.Guards.Add(enemy);
                f.HitGuard(enemy, enemy.Health);
            }
        }

        /// <summary>Each pickup improves sustained fire while keeping a single origin on the blade.</summary>
        [Test]
        public void SixSwordStages()
        {
            var f = new Flight();
            for (int stage = 1; stage <= 6; stage++)
            {
                Assert.That(f.Power, Is.EqualTo(stage - 1));
                f.Tick(Vector2.right, true);
                int count = stage == 6 ? 7 : stage;
                Assert.That(f.Shots.Count, Is.EqualTo(count));
                Assert.That(f.Shots[0].Direction, Is.EqualTo(Vector2.up));
                var lanes = new HashSet<float>();
                foreach (var shot in f.Shots)
                {
                    Assert.That(shot.Position, Is.EqualTo(f.Tip));
                    Assert.That(shot.Power, Is.EqualTo(f.Power));
                    Assert.That(shot.Direction.y, Is.Positive);
                    Assert.That(lanes.Add(shot.Angle), Is.True, "Overlapping lanes");
                }
                for (int i = 1; i < 14 - stage; i++) f.Tick(Vector2.zero, true);
                Assert.That(f.Shots.Count, Is.EqualTo(count));
                f.Tick(Vector2.left, true);
                Assert.That(f.Shots.Count, Is.EqualTo(count + 1));
                Assert.That(f.Shots[count].Position, Is.EqualTo(f.Tip));
                f.Shots.Clear();
                for (int i = 0; i < 13; i++) f.Tick(Vector2.zero, false);
                f.Time += 19;
                DefeatPair(f, f.Saddle);
                Assert.That(f.Gem.HasValue, Is.EqualTo(stage < 6));
                f.Tick(Vector2.zero, false);
                DefeatPair(f, f.Saddle);
                Assert.That(f.Gem, Is.Null);
            }
            Assert.That(f.Power, Is.EqualTo(5));
        }

        /// <summary>Only a hit that costs a life can remove a stage. A later gem restores it.</summary>
        [Test]
        public void DamageDropsOneStageAndRespectsInvulnerability()
        {
            var f = PoweredFlight(6);
            f.Damage();
            f.Damage();
            Assert.That(f.Life, Is.EqualTo(3));
            Assert.That(f.Power, Is.EqualTo(4));
            Assert.That(f.PowerDropped, Is.True);
            f.Tick(Vector2.zero, true);
            Assert.That(f.Shots.Count, Is.EqualTo(5));
            f.Time += 19;
            DefeatPair(f, f.Saddle);
            f.Tick(Vector2.zero, false);
            Assert.That(f.Power, Is.EqualTo(5));
            Assert.That(f.PowerDropped, Is.False);

            var blade = new Flight();
            blade.Damage();
            Assert.That(blade.Power, Is.Zero);
            Assert.That(blade.PowerDropped, Is.False);
        }

        /// <summary>Only a direct continuation carries the surviving stage through the chapter card.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void RemainingPowerCarriesOnce(bool skipCard)
        {
            var run = new Run();
            run.Update(0, true, false);
            run.Update(0, true, false);
            var f = run.Level;
            for (int i = 0; i < 2; i++)
            {
                f.Time += 19;
                DefeatPair(f, f.Saddle);
                f.Tick(Vector2.zero, false);
            }
            f.Damage();
            f.Wrecks.Clear();
            f.Cleared = true;
            run.Update(0, false, false);
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Chapter));
            run.Update(skipCard ? 0 : 9, skipCard, false);
            Assert.That(run.Level.Chapter, Is.EqualTo(2));
            Assert.That(run.Level.Life, Is.EqualTo(4));
            Assert.That(run.Level.Power, Is.EqualTo(1));

            if (skipCard)
            {
                run.Level.Life = 0;
                run.Update(0, false, false);
            }
            else
            {
                run.Level.Cleared = true;
                run.Update(0, false, false);
                run.Update(0, true, false);
                run.Update(0, false, true);
                run.Update(0, true, false);
            }
            run.Update(0, true, false);
            Assert.That(run.Page, Is.EqualTo(Page.Flight));
            Assert.That(run.Level.Power, Is.Zero);
        }

        static Flight PoweredFlight(int stage)
        {
            var f = new Flight();
            for (int i = 1; i < stage; i++)
            {
                f.Time += 19;
                DefeatPair(f, f.Saddle);
                f.Tick(Vector2.zero, false);
            }
            return f;
        }

        /// <summary>Track two volleys across a bank, including the two single shots in between.</summary>
        [TestCase(2, -14, 14)]
        [TestCase(3, -16, -16)]
        [TestCase(4, -12, -19)]
        [TestCase(5, -14, -14)]
        [TestCase(6, -12, -18)]
        public void SwordPatternRepeatsOnThirdPulse(int stage, int first, int next)
        {
            var f = PoweredFlight(stage);
            f.Tick(Vector2.zero, true);
            var shard = f.Shots[1];
            Assert.That(shard.Angle, Is.EqualTo(first));
            f.Tick(Vector2.right, true);
            Assert.That(f.Shots[1].Position, Is.EqualTo(shard.Position + shard.Direction * 7));
            for (int i = 2; i < 3 * (14 - stage); i++) f.Tick(Vector2.zero, true);
            Assert.That(f.Shots.FindAll(s => !s.IsShard).Count, Is.EqualTo(3));
            f.Tick(Vector2.left, true);
            int start = f.Shots.FindLastIndex(s => !s.IsShard);
            Assert.That(f.Shots[start + 1].Angle, Is.EqualTo(next));
            Assert.That(f.Shots[start + 1].Position, Is.EqualTo(f.Tip));
            if (stage == 4) Assert.That(f.Shots[^1].Angle, Is.EqualTo(46));
        }

        /// <summary>Only the outer ray of Wing reaches this flanking tower. A straight shot keeps flying.</summary>
        [Test]
        public void ShardsDamageTargetsAndExpire()
        {
            var f = PoweredFlight(4);
            f.Saddle = new Vector2(0, 385);
            var tower = new Flight.Guard { Type = Machine.Tower, Age = 2, Next = 10, Health = 3, Home = -131 };
            f.Guards.Add(tower);
            f.Tick(Vector2.zero, true);
            for (int i = 0; i < 40; i++) f.Tick(Vector2.right, false);
            Assert.That(tower.Health, Is.EqualTo(2));
            Assert.That(f.Shots.Count, Is.EqualTo(1));
            Assert.That(f.Shots[0].IsShard, Is.False);
        }

        /// <summary>A missed gem leaves room for a later drop and grants no upgrade.</summary>
        [Test]
        public void MissedGemFallsAway()
        {
            var f = new Flight();
            DefeatPair(f, new Vector2(540, 160));
            Assert.That(f.Gem.HasValue, Is.True);
            for (int i = 0; i < 240; i++) f.Tick(Vector2.zero, false);
            Assert.That(f.Gem, Is.Null);
            Assert.That(f.Power, Is.Zero);
            f.Time += 19;
            DefeatPair(f, f.Saddle + Vector2.right * 90);
            for (int i = 0; i < 24; i++) f.Tick(Vector2.zero, false);
            Assert.That(f.Power, Is.EqualTo(1));
        }

        /// <summary>The Sentry exposes its lens exactly between the shot and the next sweep.</summary>
        [Test]
        public void SentryTeachesTheOpenWindow()
        {
            var light = new Searchlights(false);
            var f = new Flight { Boss = light };
            Assert.That(light.TargetOpen(light.Center), Is.False);
            for (int tick = 0; tick < 360 && light.Warning; tick++) light.Tick(f);
            Assert.That(f.Bullets, Is.Not.Empty);
            Assert.That(light.TargetOpen(light.Center), Is.True);
            for (int tick = 0; tick < 360 && !light.Warning; tick++) light.Tick(f);
            Assert.That(light.TargetOpen(light.Center), Is.False);
        }

        /// <summary>Both banks expose the armoured body without making wingtips vulnerable.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void DragonBodyBanksWithTheJaw(bool final)
        {
            var dragon = new DragonPass(final);
            var f = new Flight(2) { Duel = dragon };
            foreach (int time in new[] { 2, 6 })
            {
                dragon.Age = time;
                var body = dragon.Target + dragon.BodyAxis * (final ? 105 : 79);
                Assert.That(dragon.Intercept(f, body), Is.True);
                Assert.That(dragon.Intercept(f, body + Vector2.right * 130), Is.False);
            }
            Assert.That(dragon.Health, Is.EqualTo(dragon.Maximum - 2));
        }

        /// <summary>A second escort covers a disarmed flagship without restoring either broadside.</summary>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void FlagshipCallsReliefOnlyAfterLosingBothGuns(int destroyed)
        {
            var f = new Flight(4);
            var ship = new CoastBoss(false);
            ship.Health = ship.Maximum / 2;
            for (int i = 0; i < destroyed; i++) ship.BreakMount(f, ship.Mounts[i]);
            for (int tick = 0; tick < 380; tick++) ship.Tick(f);
            Assert.That(ship.Warning, Is.True);
            Assert.That(f.Guards.Count, Is.EqualTo(destroyed == 2 ? 2 : 1));
            Assert.That(f.Bullets.Count == 0, Is.EqualTo(destroyed == 2));
            if (destroyed != 2) return;
            Assert.That(f.Guards[1].Type, Is.EqualTo(Machine.StormRay));
            Assert.That(f.Guards[1].Home * f.Guards[0].Home, Is.LessThan(0));
        }

        /// <summary>Every rear shot starts on an advertised lane, leaving the centre clear.</summary>
        [Test]
        public void WardTelegraphsItsInnerRearGun()
        {
            var ward = new LastWardDuel();
            var f = new Flight(9) { Duel = ward };
            for (int row = 0; row < 6; row++)
            {
                for (int tick = 0; tick < 480 && ward.Until > .4f; tick++) ward.Tick(f);
                Assert.That(ward.Until, Is.InRange(0f, .4f));
                var announced = new HashSet<float>();
                for (int i = -6; i <= 6; i++)
                    if (ward.RearLane(i)) announced.Add(ward.Gap + 95 * i);
                Assert.That(announced.Contains(ward.Gap), Is.False);
                Assert.That(announced.Contains(ward.Gap + 95 * Sign(ward.Gap)), Is.EqualTo(row >= 3));
                f.Bullets.Clear();
                for (int tick = 0; tick < 60 && ward.Until < 1; tick++) ward.Tick(f);
                foreach (var b in f.Bullets)
                    if (b.Velocity.y > 0) Assert.That(announced.Remove(b.Origin.x), Is.True);
                Assert.That(announced, Is.Empty);
            }
        }

        /// <summary>Verify rank-specific battery poses, follow-ups and usable spacing at starting height.</summary>
        [TestCase(Difficulty.Easy, 1)]
        [TestCase(Difficulty.Normal, 2)]
        [TestCase(Difficulty.Hard, 3)]
        public void GateTelegraphsEveryBankAndLeavesHarpoonRoom(Difficulty mode, int salvos)
        {
            var gate = new RoostGateDuel();
            var f = new Flight(10, mode) { Duel = gate };
            int banks = 0, windups = 0;
            for (int tick = 0; tick < 420; tick++)
            {
                int before = f.Bullets.Count;
                bool idle = gate.BatteryFrame == 0;
                gate.Tick(f);
                if (idle && gate.BatteryFrame != 0) windups++;
                if (f.Bullets.Count <= before || f.Bullets[^1].Style != Ammo.Diapason) continue;
                Assert.That(gate.BatteryFrame, Is.GreaterThanOrEqualTo(24));
                banks++;
            }
            Assert.That(banks, Is.EqualTo(salvos));
            Assert.That(windups, Is.EqualTo(banks));
            for (int i = 0; i < RoostGateDuel.Armor; i++) gate.Intercept(f, gate.Target);
            for (int tick = 0; tick < 360; tick++) gate.Tick(f);
            var shots = f.Bullets.FindAll(b => b.Style == Ammo.Harpoon);
            Assert.That(shots.Count, Is.EqualTo(3 * salvos));
            float range = shots[0].Origin.y - f.Saddle.y;
            float step = (shots[1].Velocity.normalized - shots[0].Velocity.normalized).magnitude;
            Assert.That(step * range, Is.GreaterThan(2 * (shots[0].Radius + Flight.SaddleRadius)));
        }

        /// <summary>Run every chapter with four lives, normal pickups and no optional encounters.</summary>
        [Test]
        public void CampaignPressureAndBossPacing()
        {
            var modes = new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard };
            var previous = new (float route, float mini, float final)[modes.Length];
            float miniTotal = 0, finalTotal = 0;
            for (int chapter = 1; chapter <= Run.Titles.Length; chapter++)
            {
                var lower = (route: 0f, mini: 0f, final: 0f);
                float miniTime = 0, finalTime = 0;
                foreach (var mode in modes)
                {
                    var f = new Flight(chapter, mode);
                    var route = new Sample();
                    var mini = new Sample();
                    var final = new Sample();
                    var current = route;
                    f.Volley = g => current.Attack(f, g);
                    var move = Vector2.zero;
                    for (int tick = 0; tick < 585 * 120 && !f.Cleared && f.Life > 0; tick++)
                    {
                        if (tick % 2 == 0) move = Pilot.Move(f);
                        if (f.CombatEnded)
                        {
                            f.Tick(move, true);
                            continue;
                        }
                        current = f.Duel?.Final == true || f.Boss?.Gate == true || f.Coast?.Boss != null ? final :
                            f.Duel != null || f.Boss != null ? mini : route;
                        current.Start(f);
                        f.Tick(move, true);
                        current.End(f);
                    }
                    string label = $"{chapter} {mode}";
                    Assert.That(f.Cleared, Is.True, $"{label} stopped at {f.Time:F1}s");
                    if (chapter is 5 or 7 or 9 or 10)
                        Assert.That(route.Seconds, Is.EqualTo(240).Within(Flight.Step), label + " patrol time");
                    var pressure = (route: route.Pressure, mini: mini.Average, final: final.Average);
                    TestContext.WriteLine($"{label} hits {4 - f.Life} route {route.Pressure:F2} {route} " +
                        $"mini {mini.Seconds:F1}s {mini} final {final.Seconds:F1}s {final}");
                    int index = f.Rank + 1;
                    Assert.That(pressure.route, Is.GreaterThan(Max(lower.route, previous[index].route)), label + " route");
                    Assert.That(pressure.mini, Is.GreaterThan(Max(lower.mini, previous[index].mini)), label + " mid-boss");
                    Assert.That(pressure.final, Is.GreaterThan(Max(lower.final, previous[index].final, pressure.mini)), label + " final");
                    previous[index] = lower = pressure;
                    miniTime += mini.Seconds;
                    finalTime += final.Seconds;
                }
                Assert.That(miniTime / modes.Length, Is.InRange(78f, 102f), $"Chapter {chapter} mid-boss");
                Assert.That(finalTime / modes.Length, Is.InRange(165f, 195f), $"Chapter {chapter} final");
                miniTotal += miniTime;
                finalTotal += finalTime;
            }
            int runs = modes.Length * Run.Titles.Length;
            Assert.That(miniTotal / runs, Is.EqualTo(90).Within(5));
            Assert.That(finalTotal / runs, Is.EqualTo(180).Within(5));
        }

        /// <summary>At 10 Hz, ask whether staying at the current saddle for one second would be unsafe.</summary>
        internal sealed class Sample
        {
            readonly Dictionary<BombRun.GroundTarget, (float time, int group)> firing = new();
            readonly HashSet<int> groups = new();
            readonly List<int> counts = new();
            int ticks, attackers, overlap, total, dodges;
            readonly Vector2[] holds = new Vector2[10];
            readonly bool[] threats = new bool[10];
            int windows;

            /// <summary>Count a firing source once per two-second window, including multi-shot fans.</summary>
            internal void Attack(Flight f, BombRun.GroundTarget source)
            {
                // Group staggered launches by three-second entry beat. Ground guns share a battery.
                int group = source is Flight.Guard g ? 1 + RoundToInt(f.Ground.Scroll / BombRun.Speed - g.Age) / 3 : 0;
                firing[source] = (f.Time, group);
            }

            /// <summary>Resolve the oldest stationary sample before recording a new saddle position.</summary>
            internal void Start(Flight f)
            {
                if (ticks % 12 != 0) return;
                int slot = ticks / 12 % holds.Length;
                if (ticks >= 120)
                {
                    windows++;
                    if (threats[slot]) dodges++;
                }
                holds[slot] = f.Saddle;
                threats[slot] = false;
            }

            /// <summary>Test every physics step for crossings and sample density every twelfth step.</summary>
            internal void End(Flight f)
            {
                int visible = 0;
                foreach (var b in f.Bullets)
                {
                    var p = b.Position;
                    if (Abs(p.x) > Flight.HalfWidth || p.y is < 0 or > 800) continue;
                    visible++;
                    float r = Flight.SaddleRadius + b.Radius;
                    if (p.y > 124 + r) continue; // Pilot only moves horizontally or down from y=124.
                    for (int i = 0; i < holds.Length; i++)
                        if ((p - holds[i]).sqrMagnitude <= r * r) threats[i] = true;
                }
                if (ticks % 12 == 0)
                {
                    counts.Add(visible);
                    total += visible;
                    groups.Clear();
                    foreach (var entry in firing.Values)
                    {
                        if (f.Time - entry.time >= 2) continue;
                        attackers++;
                        groups.Add(entry.group);
                    }
                    if (groups.Count >= 2) overlap++;
                }
                ticks++;
            }

            internal float Average => (float)total / counts.Count;
            internal float Attackers => (float)attackers / counts.Count;
            internal float Overlap => 100f * overlap / counts.Count;
            internal float Moves => 100f * dodges / windows;
            internal float Seconds => ticks * Flight.Step;
            // Equal weight at 20% threatened holds, three shooters, 75% overlap and 25 visible shots.
            internal float Pressure => 25 * (Moves / 20 + Attackers / 3 + Overlap / 75 + Average / 25);
            internal int P95 { get { counts.Sort(); return counts[(counts.Count - 1) * 95 / 100]; } }
            /// <summary>Threatened holds, attackers, overlap and visible rounds (mean/P95).</summary>
            public override string ToString() => $"m{Moves:F1} a{Attackers:F2} o{Overlap:F1} b{Average:F1}/{P95}";
        }

        static float Percentile(List<float> values, float fraction)
        {
            values.Sort();
            return values[(int)((values.Count - 1) * fraction)];
        }
    }
}

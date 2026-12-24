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
            int mixed = 0;
            float left = 0, right = 0;
            var move = Vector2.zero;
            for (int tick = 0; tick < 330 * 120 && !f.Cleared && f.Life > 0; tick++)
            {
                if (tick % 2 == 0)
                {
                    float dx = Pilot.Target(f) - f.Saddle.x;
                    move = Abs(dx) > 3 ? Vector2.right * Sign(dx) : Vector2.zero;
                }
                f.Tick(move, true);
                if (tick % 60 == 0)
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
                if (tick % 12 == 0)
                {
                    density.Add(count);
                    if (overlap) mixed++;
                }
                if (tick % 60 != 59) continue;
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
            Assert.That(f.Time, Is.InRange(270f, 330f));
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

        static float Percentile(List<float> values, float fraction)
        {
            values.Sort();
            return values[(int)((values.Count - 1) * fraction)];
        }
    }
}

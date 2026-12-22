using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class CoastNavigationTests
    {
        /// <summary>Leave every patrol alive and check each leg, including the approach to both bosses.</summary>
        [Test]
        public void SurfacePatrolsClearBanksAndOtherVessels()
        {
            var banks = ReadBanks();
            var level = new Flight(4) { Invulnerable = 500 };
            var traffic = new List<(Machine type, Rect hull)>();
            int ticks = Mathf.RoundToInt(DrownedCoast.Abyss / Flight.Step);
            for (int tick = 0; tick < ticks; tick++)
            {
                level.Tick(Vector2.zero, false);
                level.Duel = null;
                if (level.Coast.Boss != null)
                {
                    // Account for the Leviathan's entire 120-unit sweep before resuming the route.
                    if (!level.Coast.Boss.Queen)
                        CheckBanks(banks, Machine.Leviathan, new Rect(-360, 482, 720, 272), level.Ground.Scroll);
                    level.Coast.Boss = null;
                }
                traffic.Clear();
                foreach (var g in level.Guards)
                {
                    if (!g.Surface) continue;
                    // Max half-extents across all poses, including bank and mirrored weapons.
                    Vector2 reach = g.Type switch
                    {
                        Machine.Seal => new Vector2(55, 55),
                        Machine.Crusher => new Vector2(94, 85),
                        Machine.Corsair => new Vector2(76, 63),
                        Machine.Archer => new Vector2(72, 78),
                        Machine.Eel => new Vector2(76, 77),
                        _ => throw new System.ArgumentOutOfRangeException()
                    };
                    var hull = new Rect(g.Position - reach, reach * 2);
                    CheckBanks(banks, g.Type, hull, level.Ground.Scroll);
                    foreach (var other in traffic)
                        if (hull.Overlaps(other.hull))
                            Assert.Fail($"{g.Type} crossed {other.type} at {level.Time:F2}s");
                    traffic.Add((g.Type, hull));
                }
            }
            Assert.That(level.Ground.Scroll, Is.EqualTo(DrownedCoast.Abyss * BombRun.Speed).Within(.01f));
        }

        static void CheckBanks(Vector2[] banks, Machine type, Rect hull, float scroll)
        {
            for (int y = Mathf.FloorToInt(scroll + hull.yMin); y <= scroll + hull.yMax; y++)
                if (hull.xMin < banks[y].x || hull.xMax > banks[y].y)
                    Assert.Fail($"{type} crossed the shoreline at scroll {scroll:F1}, row {y}");
        }

        /// <summary>Project the same full-depth PNGs as Ocean into route space. Submerged ruins are navigable.</summary>
        static Vector2[] ReadBanks()
        {
            var banks = new Vector2[Mathf.CeilToInt(DrownedCoast.Abyss * BombRun.Speed) + 1000];
            System.Array.Fill(banks, new Vector2(-Flight.HalfWidth, Flight.HalfWidth));
            var silhouettes = new Dictionary<string, List<Vector2>>();
            foreach (var (name, x, anchor, width, depth, rotation) in FlightView.Coastline)
            {
                if (depth != 1) continue;
                if (!silhouettes.TryGetValue(name, out var points))
                    silhouettes.Add(name, points = ReadSilhouette(name));
                var turn = Quaternion.Euler(0, 0, rotation);
                foreach (var point in points)
                {
                    var p = turn * (point * width);
                    int y = Mathf.RoundToInt(anchor + 400 + p.y);
                    // Allow for the foam fringe and the space between sampled pixels.
                    for (int row = Mathf.Max(0, y - 12); row <= y + 12; row++)
                    {
                        if (x < 0) banks[row].x = Mathf.Max(banks[row].x, x + p.x + 12);
                        else banks[row].y = Mathf.Min(banks[row].y, x + p.x - 12);
                    }
                }
            }
            return banks;
        }

        /// <summary>Read source alpha in the editor without requiring readable textures in the player.</summary>
        static List<Vector2> ReadSilhouette(string name)
        {
            var image = new Texture2D(2, 2);
            try
            {
                Assert.That(image.LoadImage(File.ReadAllBytes($"Assets/Resources/Art/{name}.png")), Is.True);
                var points = new List<Vector2>();
                var pixels = image.GetPixels32();
                for (int y = 0; y < image.height; y += 4)
                    for (int x = 0; x < image.width; x += 4)
                        if (pixels[y * image.width + x].a > 8)
                            points.Add(new Vector2(x - image.width / 2, y - image.height / 2) / image.width);
                return points;
            }
            finally { Object.DestroyImmediate(image); }
        }
    }
}

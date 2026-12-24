using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Sixteen-second districts. Additional flankers enter after the opening lesson.</summary>
    internal sealed class Highlands
    {
        internal readonly bool Gorge;
        internal readonly BombRun.Depot[] Sites;

        // The Blender camera frames each crossing 120 pixels above its midpoint. Roof offsets
        // are measured from the rendered centre, with 240 pixels between paired firing decks.
        internal const int Span = 790;
        internal const float FirstDistrict = 650 + Span * .25f + 120;
        internal static readonly (string plate, int? left, int? right)[] City =
        {
            ("Borough", null, null), ("Fishmarket", null, -96), ("Shipyard", 96, null),
            ("Procession", null, null), ("TideMill", null, null), ("Turrets", null, null),
            ("ClockQuay", -96, null), ("ChainGate", -96, 144), ("Abbey", null, null),
            ("Copperworks", null, 96), ("Observatory", -96, null), ("Gardens", null, null),
            ("Barracks", 144, -96), ("Citadel", null, 96), ("Basilica", null, null),
            ("WardSquare", null, null)
        };

        // Each row describes the lead, flanks and rear of a formation. The route pauses between districts.
        static readonly Machine[][] GorgeWaves =
        {
            new[] { Whelp, Moth, Kite }, new[] { Gargoyle, Kite, Drone }, new[] { Wasp, Harrier, Whelp },
            new[] { Imp, Wraith, Wasp }, new[] { Spinner, Whelp, Harrier }, new[] { Kite, Gargoyle, Imp },
            new[] { Whelp, Herald, Moth }, new[] { Wraith, Drone, Whelp }, new[] { Imp, Wasp, Gargoyle },
            new[] { Moth, Harrier, Spinner }, new[] { Herald, Drone, Wraith }, new[] { Kite, Moth, Gargoyle },
            new[] { Spinner, Whelp, Harrier }, new[] { Imp, Gargoyle, Wasp }, new[] { Whelp, Herald, Kite }
        };
        static readonly Machine[][] TowerWaves =
        {
            new[] { Chorister, Glasswing, Rook }, new[] { Glasswing, Cantor, Censer }, new[] { Rook, Reaper, Chorister },
            new[] { Organist, Glasswing, Chimera }, new[] { Censer, Rook, Binder }, new[] { Prism, Reaper, Cantor },
            new[] { Chimera, Seraph, Rook }, new[] { Binder, Glasswing, Censer }, new[] { Reaper, Organist, Prism },
            new[] { Seraph, Chimera, Glasswing }, new[] { Cantor, Binder, Reaper }, new[] { Rook, Prism, Censer },
            new[] { Organist, Chimera, Chorister }, new[] { Glasswing, Seraph, Binder }, new[] { Prism, Rook, Cantor }
        };

        static readonly Machine[] CanalSites =
        {
            Watchman, Depot, Brazier, Watchman, Capstan, Depot, Basilisk, Brazier, Watchman, Capstan,
            Basilisk, Depot, Brazier, Watchman, Depot, Capstan, Basilisk, Watchman, Brazier, Depot,
            Capstan, Basilisk, Brazier, Capstan, Watchman, Depot, Basilisk, Capstan, Watchman, Depot
        };

        // Two ledges per district. Leave powder caches between overlapping waves.
        static readonly Machine[] GorgeSites =
        {
            Ballista, Depot, Mortar, Ballista, Scorpion, Depot, Mortar, Oracle, Ballista, Scorpion,
            Oracle, Mortar, Depot, Ballista, Scorpion, Oracle, Depot, Mortar, Ballista, Oracle,
            Scorpion, Depot, Ballista, Mortar, Oracle, Scorpion, Mortar, Ballista, Oracle, Depot
        };

        internal Highlands(bool gorge)
        {
            Gorge = gorge;
            var layout = gorge ? GorgeSites : CanalSites;
            var sites = new List<BombRun.Depot>(layout.Length);
            for (int i = 0; i < layout.Length; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (190 + 115 * Sin(i * 1.7f));
                // Keep the city caches between the pier posts and clear of the riverside lamps.
                if (!gorge) x = Sign(x) * Clamp(Abs(x), 90, 218);
                float y = 650 + i * 395;
                // A scorpion and an oracle keep powder on the next ledge, just inside blast range.
                if (gorge && (i == 5 || i == 16))
                {
                    Vector2 post = sites[i - 1].World;
                    x = post.x - Sign(post.x) * 156;
                    y = post.y - 60;
                }
                Machine type = layout[i];
                sites.Add(type == Depot ? new BombRun.Depot(x, y) :
                    gorge ? new GorgePost(type, x, y) : new CanalPost(type, x, y));
            }
            if (!gorge)
            {
                for (int i = 0; i < City.Length; i++)
                {
                    float centre = FirstDistrict + i * Span;
                    if (City[i].left is int left) sites.Add(new CanalPost(Sniper, -472, centre + left));
                    if (City[i].right is int right) sites.Add(new CanalPost(Sniper, 472, centre + right));
                }
            }
            Sites = sites.ToArray();
        }

        internal void Advance(Flight f, int tick, int rate)
        {
            if (tick % rate != 0) return;
            int second = tick / rate;
            if (second == 112 || second == 240)
            {
                f.Guards.Clear();
                f.Bullets.Clear();
                f.Duel = Gorge ? new DragonPass(second == 240) : new Bells(second == 240);
                return;
            }
            int row = second / 16, beat = second % 16;
            var group = (Gorge ? GorgeWaves : TowerWaves)[row];
            int side = row % 2 == 0 ? 1 : -1;
            int x = side * (112 + row * 47 % 215);
            void Send(int index, int lane) => f.Deploy(Flight.Guard.Spawn(group[index], lane));
            if (!Gorge && beat == 4) Send(0, side * 250);
            if (f.Mode == Difficulty.Hard && (beat == 2 || beat == 9 && row is not (6 or 14))) Send(1, -side * 310);
            if (beat == 1 || beat == 3) Send(0, beat == 1 ? x : -x);
            if (beat == 5) Send(1, -side * 170);
            // Let the first call finish before its answer. In the gorge the wings fire in pairs.
            if (beat == 6 && (Gorge ? row > 0 : row >= 7 && row % 2 == 0)) Send(1, side * 230);
            if (beat == 8) Send(2, side * 54);
            if (beat == 10 && (Gorge ? row > 1 : row > 3 && row % 2 == 0)) Send(0, -side * 365);
            if (row == 6 || row == 14) return;
            if (beat == 12) Send(2, side * 292);
            if (beat == 13 && row >= 7 && (Gorge || row % 2 == 1)) Send(1, -x);
            if (Gorge && row is >= 8 and < 13 && beat == 14) Send(2, -side * 195);
        }

        /// <summary>Small dragons strafe through a shallow dive. Stone gargoyles stoop to fire.</summary>
        internal static bool Move(Flight f, Flight.Guard g)
        {
            float a = g.Age, side = Sign(g.Home);
            g.Hit -= Flight.Step;
            if (g.Type == Whelp)
                g.Position = new Vector2(side * (656 - 270 * a), 845 - 380 * Sin(a * .62f));
            else
            {
                float stoop = Max(0, 1 - Abs(Repeat(g.Next - a + .6f, 2.12f) - .6f) / .6f);
                g.Position = new Vector2(g.Home + (g.Type == Cantor ? 104 : 65) * Sin(a * 1.6f),
                    Max(590, 892 - a * 264) - Max(0, a - 3.8f) * 233 - 54 * stoop * stoop);
            }
            if (a > 7 || g.Position.y < -100 || g.Position.y > 920 || Abs(g.Position.x) > 758) return false;
            if (f.Touches(g.Position, 29)) f.Damage();
            if (a < g.Next || g.Position.y < 270 || g.Position.y > 720 || Abs(g.Position.x) > 590) return true;
            if (g.Type == Cantor)
            {
                f.Fan(g.Muzzle, -.59f, 1, .29f, 178, Ammo.Pulse);
                f.Fan(g.Muzzle, .59f, 1, .29f, 178, Ammo.Pulse);
                g.Next += 2.12f;
            }
            else if (g.Type == Chorister)
            {
                f.Fan(g.Muzzle, -side * .33f, 2, .31f, 174, Ammo.Pulse, accent: Ammo.Ember);
                g.Next += 2.12f;
            }
            else
            {
                f.Fan(g.Muzzle, -side * .27f, 1, .34f, 195, Ammo.Harpoon);
                g.Next += 1.92f;
            }
            return true;
        }
    }
}

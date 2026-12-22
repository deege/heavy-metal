using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    /// <summary>Sixteen-second districts. Additional flankers enter after the opening lesson.</summary>
    internal sealed class Highlands
    {
        internal readonly bool Gorge;
        internal readonly BombRun.Depot[] Sites = new BombRun.Depot[30];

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
            new[] { Chorister, Gargoyle, Bell }, new[] { Bell, Moth, Chorister }, new[] { Harrier, Bell, Skiff },
            new[] { Maiden, Gargoyle, Chorister }, new[] { Chorister, Drone, Bell }, new[] { Bell, Harrier, Moth },
            new[] { Maiden, Chorister, Gargoyle }, new[] { Chorister, Bell, Harrier }, new[] { Moth, Maiden, Bell },
            new[] { Bell, Skiff, Chorister }, new[] { Gargoyle, Chorister, Maiden }, new[] { Harrier, Bell, Drone },
            new[] { Maiden, Harrier, Bell }, new[] { Chorister, Moth, Gargoyle }, new[] { Bell, Chorister, Bell }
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
            for (int i = 0; i < Sites.Length; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (190 + 115 * Sin(i * 1.7f));
                float y = 650 + i * 395;
                // A scorpion and an oracle keep powder on the next ledge, just inside blast range.
                if (gorge && (i == 5 || i == 16))
                {
                    Vector2 post = Sites[i - 1].World;
                    x = post.x - Sign(post.x) * 156;
                    y = post.y - 60;
                }
                Sites[i] = gorge && GorgeSites[i] != Depot ? new GorgePost(GorgeSites[i], x, y) : new BombRun.Depot(x, y);
            }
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
            void Send(int index, int lane) => f.Guards.Add(Flight.Guard.Spawn(group[index], lane));
            if (beat == 1 || beat == 3) Send(0, beat == 1 ? x : -x);
            if (beat == 5) Send(1, -side * 170);
            if (beat == 6 && row > 0) Send(1, side * 230);
            if (beat == 8) Send(2, side * 54);
            if (beat == 10 && row > 1) Send(0, -side * 365);
            if (row == 6 || row == 14) return;
            if (beat == 12) Send(2, side * 292);
            if (beat == 13 && row >= 7) Send(1, -x);
        }

        /// <summary>Small dragons strafe through a shallow dive. Bell carriers stop to toll.
        /// Escorts with a narrow home lane enter the flagship arena from below.</summary>
        internal static bool Move(Flight f, Flight.Guard g)
        {
            float a = g.Age, side = Sign(g.Home);
            g.Hit -= Flight.Step;
            if (g.Type == Whelp)
                g.Position = new Vector2(side * (656 - 270 * a), 845 - 380 * Sin(a * .62f));
            else if (g.Type == Chorister)
                g.Position = new Vector2(g.Home + 65 * Sin(a * 1.6f), Max(590, 892 - a * 264) - Max(0, a - 3.8f) * 233);
            else if (Abs(g.Home) < 100)
                g.Position = new Vector2(side * 480, -80 + a * 197);
            else
                g.Position = new Vector2(side * (730 - 210 * a), 530 + 72 * Sin(a * 2));
            if (a > 7 || g.Position.y < -100 || g.Position.y > 920 || Abs(g.Position.x) > 758) return false;
            if (f.Touches(g.Position, 29)) f.Damage();
            if (a < g.Next || g.Position.y < 270 || g.Position.y > 720 || Abs(g.Position.x) > 590) return true;
            if (g.Type == Chorister)
            {
                f.Fan(g.Muzzle, -side * .33f, 2, .31f, 174, Ammo.Pulse, accent: Ammo.Ember);
                g.Next += 2.12f;
            }
            else
            {
                f.Fan(g.Muzzle, -side * .27f, 1, .34f, 195, g.Type == Whelp ? Ammo.Harpoon : Ammo.Flare);
                g.Next += 1.92f;
            }
            return true;
        }
    }
}

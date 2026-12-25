using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot;

/// <summary>One life pool, including the authored exit sequence. Observations never feed back into the player.</summary>
internal sealed class Attempt
{
    internal readonly string Key;
    internal readonly List<Segment> Parts = new();
    internal readonly List<string> Events = new();
    internal readonly int StartPower;
    internal int Ticks, EndPower, Lives, Score, Seals;
    internal bool Clear, Queen;
    internal string Failure;
    internal int Stream { get; }
    readonly bool optional;
    readonly List<(int tick, int stage)> losses = new();
    Segment current;
    int lastBossHit, lastSpawn;
    bool mid, final;
    int broken;
    static readonly int Hz = RoundToInt(1 / Flight.Step);

    internal Attempt(Scenario s, Flight f, int retry)
    {
        Key = $"{s.Kind},{s.Profile.Name},{f.Mode},{s.Seed},{f.Chapter},{retry}";
        StartPower = f.Power;
        optional = s.Kind == "queen";
        Stream = s.Stream(f.Chapter, retry);
        profile = s.Profile;
    }

    readonly Profile profile;

    internal static string Encounter(Flight f) =>
        f.Coast?.Boss is CoastBoss sea ? (sea.Queen ? "queen" : "final") :
        f.Boss is Searchlights tower ? (tower.Gate ? "final" : "mini") :
        f.Duel is Duel duel ? (duel.Final ? "final" : "mini") : null;

    /// <summary>Destroying a flank is progress even when the heart is still shielded.</summary>
    internal static int Health(Flight f)
    {
        if (f.Coast?.Boss is not CoastBoss sea) return f.Boss?.Health ?? f.Duel?.Health ?? 0;
        int hp = sea.Health;
        foreach (var arm in sea.Mounts)
            if (!arm.Wrecked) hp += arm.Health;
        return hp;
    }

    /// <summary>Measure from the first controllable tick. End on actual Run transitions, including delayed clears.</summary>
    internal void Fly(Run run)
    {
        var f = run.Level;
        var player = new Player(profile, Stream, optional);
        f.Volley = source => current.Attack(f, source, Ticks);
        while (run.Page == Page.Flight && Ticks < 1200 * Hz)
        {
            string boss = Encounter(f);
            string name = boss ?? (final ? "exit" : mid ? "route2" : Queen ? "climb" : "route1");
            if (current?.Name != name) Begin(f, name, boss != null);
            if (Failure != null) break;
            int life = f.Life, power = f.Power, points = f.Score, chain = f.Chain, health = Health(f);
            bool armed = f.Ground.Remaining > 0;
            var cores = profile.CoreOrder == null ? null : f.Duel as ThreeCores;
            var input = player.Read(f);
            f.Tick(input.Move, input.Fire, input.Bomb);
            run.Update(0, false, false);
            Ticks++;
            current.Tick(f, Ticks);
            if (name != "exit" && current.Ticks % 4 == 1 && current.Probe.Sample(f, Ticks))
            {
                string result = current.Probe.Verify(f, Ticks, StartPower, new Player(profile, Stream, optional));
                Event(f, "blocked", result, f.Saddle, f.Power, f.Power);
            }
            current.Points += f.Score - points;
            if (life == f.Life) current.Grazes += f.Chain - chain;
            else
                foreach (var glint in f.Glints)
                    if (glint.born == f.Time) current.Grazes++;
            if (!armed && f.Ground.Remaining > 0) current.Bombs++;
            if (f.Life < life)
            {
                current.Hits++;
                // A gem and damage may resolve on the same tick, in either order.
                if (power > f.Power || power == f.Power && f.PowerChangedAt == f.Time)
                {
                    losses.Add((Ticks, power));
                    current.Lost++;
                }
                Event(f, "hit", Source(f), f.Saddle, power, f.Power);
            }
            if (f.Power > power || power == f.Power && f.PowerChangedAt == f.Time)
            {
                current.Gems++;
                for (int i = losses.Count - 1; i >= 0; i--)
                {
                    var loss = losses[i];
                    if (f.Power < loss.stage) continue;
                    current.Recovery.Add((Ticks - loss.tick) * Flight.Step);
                    losses.RemoveAt(i);
                }
            }
            if (cores != null)
            {
                for (int i = 0; i < cores.Plates.Length; i++)
                {
                    if (cores.Plates[i] > 0 || (broken & (1 << i)) != 0) continue;
                    broken |= 1 << i;
                    Event(f, "core", "LCR"[i].ToString(), cores.Center(i), power, f.Power);
                }
            }
            if (boss != null)
            {
                if (Health(f) < health) lastBossHit = Ticks;
                if (Encounter(f) == null)
                {
                    current.Completed = true;
                    final |= boss == "final";
                    mid |= boss == "mini";
                    Queen |= boss == "queen";
                }
                if (Ticks - lastBossHit > 60 * Hz) Failure = "no-boss-progress";
            }
            else if (name != "exit")
            {
                if (current.NewPatrol) lastSpawn = Ticks;
                if (Ticks - lastSpawn > 16 * Hz) Failure = "missing-patrol";
            }
            else if (current.Ticks > 20 * Hz) Failure = "stuck-exit";
            if (!float.IsFinite(f.Saddle.sqrMagnitude) || Abs(f.Saddle.x) > Flight.SideLimit || f.Saddle.y is < 60 or > 516)
                Failure = "invalid-position";
            if (Failure != null) break;
        }
        f.Volley = null;
        Clear = run.Page == Page.Clear;
        if (Clear && current.Name == "exit") current.Completed = true;
        if (Clear && (!mid || !final)) Failure = "missing-boss";
        if (run.Page is not (Page.Lost or Page.Clear)) Failure ??= "timeout";
        EndPower = f.Power;
        Lives = f.Life;
        Score = f.Score;
        Seals = f.Coast?.Seals ?? 0;
        if (f.Chapter == 4 && Seals == DrownedCoast.RequiredSeals && mid && !Queen) Failure = "missing-queen";
        if (!optional && Queen) Failure = "unexpected-queen";
    }

    // Observed patrol entries on each side of the mid-boss, excluding boss escorts.
    // Column order is Easy / Normal / Hard. Review authored wave edits before changing these.
    static readonly int[,] ExpectedPatrols =
    {
        { 51, 67, 83 }, { 62, 83, 104 },
        { 34, 45, 58 }, { 50, 67, 82 },
        { 33, 43, 56 }, { 44, 59, 74 },
        { 59, 77, 94 }, { 57, 76, 95 },
        { 57, 76, 107 }, { 85, 113, 149 },
        { 46, 61, 82 }, { 80, 106, 130 },
        { 63, 83, 104 }, { 91, 122, 146 },
        { 59, 78, 99 }, { 80, 107, 131 },
        { 61, 81, 102 }, { 92, 122, 146 },
        { 104, 138, 173 }, { 126, 168, 208 }
    };

    void Begin(Flight f, string name, bool boss)
    {
        if (current != null && !current.Boss) current.Completed = true;
        if (name is "mini" or "final")
        {
            int actual = current.Spawned;
            if (current.Name == "climb") actual += Parts[0].Spawned;
            if (actual != ExpectedPatrols[(f.Chapter - 1) * 2 + (name == "mini" ? 0 : 1), f.Rank + 1])
                Failure = "patrol-count";
        }
        lastBossHit = lastSpawn = Ticks;
        if (boss)
        {
            int expected = name == "queen" ? DrownedCoast.SummonAt :
                name == "mini" ? f.Chapter switch { 1 => Flight.SentryAt, 4 => DrownedCoast.Blockade, _ => 112 } :
                f.Chapter switch { 1 => Flight.GateAt, 4 => DrownedCoast.Abyss, _ => 240 };
            if (Abs(f.Ground.Scroll / BombRun.Speed - expected) > Flight.Step || name == "final" && !mid ||
                name == "mini" && mid || name == "queen" && (Queen || mid || f.Coast.Seals != DrownedCoast.RequiredSeals))
                Failure = "boss-sequence";
        }
        current = new Segment(name, boss, Ticks, f.Power, Event);
        Parts.Add(current);
    }

    void Event(Flight f, string kind, string detail, Vector2 point, int from, int to)
    {
        Events.Add($"{current.Name},{Ticks * Flight.Step:F3},{f.Ground.Scroll / BombRun.Speed:F2},{kind},{detail}," +
            $"{point.x:F1},{point.y:F1},{from+1},{to+1},{f.Bullets.Count}");
    }

    /// <summary>Use the spark immediately preceding life loss. Body contacts have no projectile spark.</summary>
    static string Source(Flight f)
    {
        for (int i = f.Sparks.Count - 1; i > 0 && f.Sparks[i].born == f.Time; i--)
        {
            var hit = f.Sparks[i];
            if (hit.ammo != Ammo.Ember || hit.size != 56 || hit.position != f.Saddle) continue;
            var before = f.Sparks[i - 1];
            if (before.born == f.Time && before.ammo is not (Ammo.Blade or Ammo.Bomb))
            {
                if (f.Duel is Smith && before.size == 72) return "chain";
                if (before.size == 65 && f.Duel is Sentinel or ThreeCores) return "beam";
                return before.ammo.ToString();
            }
        }
        foreach (var g in f.Guards)
            if (!g.Surface && f.Touches(g.Position, 40)) return "body-" + g.Type;
        if (f.Coast?.Boss is CoastBoss sea) return sea.Queen ? "surge" : "lightning";
        return f.Duel?.Name ?? (f.Boss != null ? "gate" : "contact");
    }
}

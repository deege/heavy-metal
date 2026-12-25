using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot;

/// <summary>One contiguous patrol, encounter or exit. Counts use production ticks, independent of wall clock.</summary>
internal sealed class Segment(string name, bool boss, int start, int power,
    Action<Flight, string, string, Vector2, int, int> record)
{
    internal readonly string Name = name;
    internal readonly bool Boss = boss;
    internal readonly int Start = start, Power = power;
    internal readonly List<float> Recovery = new();
    internal int Ticks, Hits, Lost, Gems, Bombs, Points, Grazes, Spawned, HiddenShots;
    internal bool Completed, NewPatrol;
    readonly List<int> density = new();
    readonly List<float> travel = new();
    readonly Dictionary<BombRun.GroundTarget, (int tick, int group)> firing = new();
    readonly Dictionary<Flight.Guard, int> unseen = new();
    readonly HashSet<int> groups = new();
    readonly Dictionary<string, int> cueStarts = new();
    internal readonly Dictionary<string, List<float>> Warnings = new();
    readonly Vector2[] holds = new Vector2[10];
    readonly bool[] hit = new bool[10];
    internal readonly EscapeProbe Probe = new();
    int enemies, mostEnemies, attackers, overlap, threatened, windows, quiet, longestQuiet, quietAt;
    int peakTick, peakShots, noSpawns, gap, gapTick, slow, longestDry, volleys, lull, longestLull;

    /// <summary>Patrol entries within a three-second beat form a group, as in CampaignBalanceTests.</summary>
    internal void Attack(Flight f, BombRun.GroundTarget source, int tick)
    {
        int group = 0;
        if (source is Flight.Guard g)
        {
            group = 1 + RoundToInt(f.Ground.Scroll / BombRun.Speed - g.Age) / 3;
        }
        if (!Player.Visible(source.Position) || source is Flight.Guard { InCloud: true } or Flight.Guard { Submerged: true })
        {
            HiddenShots++;
            string type = source is Flight.Guard guard ? guard.Type.ToString() : source.GetType().Name;
            record(f, "hidden-fire", type, source.Position, f.Power, f.Power);
        }
        firing[source] = (tick, group);
    }

    internal void Tick(Flight f, int tick)
    {
        Ticks++;
        if (Name == "exit") return;
        NewPatrol = false;
        foreach (var g in f.Guards)
        {
            if (g.Age > Flight.Step) continue;
            Spawned++;
            NewPatrol = true;
        }
        if (NewPatrol) noSpawns = 0;
        if (!Boss && ++noSpawns > gap) { gap = noSpawns; gapTick = tick; }
        // Count distinct firing ticks, including boss weapons outside the patrol observer.
        bool fired = false;
        for (int i = f.Muzzles.Count - 1; i >= 0 && f.Muzzles[i].born == f.Time; i--)
            if (f.Muzzles[i].ammo != Ammo.Bomb) { fired = true; break; }
        if (fired) volleys++;
        lull = fired ? 0 : lull + 1;
        longestLull = Max(longestLull, lull);
        if (Boss)
        {
            ObserveWarning(f);
            if (Attempt.Health(f) != remaining) { slow = 0; remaining = Attempt.Health(f); }
            longestDry = Max(longestDry, ++slow);
        }
        if (Ticks % 12 == 1) Sample(f, tick);
        foreach (var b in f.Bullets)
        {
            var p = b.Position;
            if (p.y <= 160 && p.y - b.Velocity.y * Flight.Step > 160 && Player.Visible(p))
                travel.Add(b.Age);
            if (p.y > 555 || !Player.Visible(p)) continue;
            float r = b.Radius + Flight.SaddleRadius;
            for (int i = 0; i < holds.Length; i++)
                if (Abs(p.y - holds[i].y) <= r && (p - holds[i]).sqrMagnitude <= r * r) hit[i] = true;
        }
    }

    int remaining;
    void Sample(Flight f, int tick)
    {
        int index = (Ticks / 12) % holds.Length;
        if (Ticks > 120)
        {
            windows++;
            if (hit[index]) threatened++;
        }
        holds[index] = f.Saddle;
        hit[index] = false;
        int visible = 0, count = 0;
        foreach (var g in f.Guards)
        {
            if (!Player.Visible(g.Position))
            {
                int missing = unseen.GetValueOrDefault(g) + 1;
                unseen[g] = missing;
                if (missing == 30) record(f, "offscreen-3s", g.Type.ToString(), g.Position, f.Power, f.Power);
            }
            else
            {
                unseen.Remove(g);
                if (!g.InCloud && !g.Submerged && !g.Wrecked && g.Type != Machine.Seal) visible++;
            }
        }
        if (!Boss && f.Sites != null)
            foreach (var site in f.Sites)
                if (site is BombRun.Post { Active: true } post && post.Type is not (Machine.Wagon or Machine.FuseCart or Machine.PowderTrain))
                    visible++;
        if (!Boss && f.Chapter == 1)
            foreach (var bridge in f.Ground.Bridges)
                foreach (var guard in bridge.Guards)
                    if (!guard.Wrecked && Player.Visible(guard.Position)) visible++;
        enemies += visible;
        mostEnemies = Max(mostEnemies, visible);
        foreach (var b in f.Bullets)
            if (Player.Visible(b.Position)) count++;
        density.Add(count);
        if (count > peakShots) { peakTick = tick; peakShots = count; }
        groups.Clear();
        int active = 0;
        foreach (var source in firing.Values)
        {
            if (tick - source.tick >= 240) continue;
            active++;
            groups.Add(source.group);
        }
        attackers += active;
        if (groups.Count > 1) overlap++;
        quiet = active == 0 && count == 0 && visible == 0 ? quiet + 1 : 0;
        if (quiet > longestQuiet) { longestQuiet = quiet; quietAt = tick; }
    }

    /// <summary>Time actually observed warnings until activation, ignoring cancelled cues.</summary>
    void Cue(string tag, bool marking, bool live)
    {
        if (marking) cueStarts.TryAdd(tag, Ticks);
        else if (cueStarts.Remove(tag, out int first) && live)
        {
            if (!Warnings.TryGetValue(tag, out var samples)) Warnings.Add(tag, samples = new());
            samples.Add((Ticks - first) * Flight.Step);
        }
    }

    void ObserveWarning(Flight f)
    {
        if (f.Boss is Searchlights light)
        {
            Cue("sweep", light.Warning, !light.Warning);
            Cue("locked", light.Warning && light.Clock >= Searchlights.Lock, !light.Warning);
        }
        if (f.Duel is DragonPass dragon) Cue("tail", dragon.Sweep && dragon.Phase < 2.5f, dragon.Sweep);
        if (f.Duel is Cloudbreaker ship) Cue("cloud", !ship.Open, ship.Open);
        if (f.Coast?.Boss is CoastBoss sea)
        {
            if (sea.Queen) Cue("surge-lock", !sea.Rising && sea.Clock is >= .72f and < 1.6f, sea.Clock >= 1.6f);
            else Cue("lightning", sea.Warning, sea.Lightning);
        }
        if (f.Duel is Bells bells)
        {
            if (bells.Final) Cue("bell", bells.Phase >= Bells.TollAt - .8f && bells.Phase < Bells.TollAt, bells.Phase >= Bells.TollAt);
            Cue("first-dive", bells.Open && bells.Phase is >= .18f and < .96f, bells.Phase >= .96f);
        }
        if (f.Duel is Press press) Cue("press", !press.Open && press.Phase < 1.6f, press.Phase >= 1.6f);
        if (f.Duel is Smith smith)
        {
            Cue("reversal", smith.Braking, smith.Hot);
            Cue("vent", smith.Venting, smith.Phase >= 2.66f);
        }
        if (f.Duel is Pursuit rider) Cue("lance", rider.Tracking, !rider.Tracking);
        if (f.Duel is Jailbreak jailer) Cue("key", jailer.Tracking, !jailer.Tracking);
        if (f.Duel is RoostGateDuel roost) Cue("harpoon", roost.Marking, roost.Phase >= 1.86f);
        if (f.Duel is MarshalDuel rail) Cue("rail", rail.Until is > 0 and < .8f, rail.Until <= 0);
        var beam = (f.Duel as ThreeCores)?.Beam ?? (f.Duel as Sentinel)?.Beam;
        if (beam != null) Cue("beam", beam.Warning, beam.Live);
        if (f.Duel is ThreeCores cores)
        {
            bool fired = cores.Fired[2] == cores.Age;
            Cue("burst", cores.Marking && !fired, fired);
        }
        if (f.Duel is LastWardDuel ward)
        {
            Cue("teeth", ward.Phase < 1.04f, ward.Phase >= 1.04f);
            Cue("rear", ward.Until is > 0 and < .87f, ward.Until >= .87f);
        }
        if (f.Duel is WardenDuel warden) Cue("dive", warden.Marking, warden.Diving);
        if (f.Duel is ShutterDuel gate) Cue("shutter-drop", gate.Phase < 1.96f, gate.Phase >= 1.96f);
    }

    internal const string Columns = "part,start_s,seconds,finished,start_stage,hits,gems,lost,bombs,score,grazes,spawns," +
        "avg_foes,max_foes,shooters,overlap_pct,hold_pct,avg_shots,p95_shots,max_shots,peak_s,p10_travel_s," +
        "quiet_s,quiet_until_s,spawn_gap_s,spawn_gap_until_s,hidden_fire,dry_s,probes,tight,blocked,worst_s,firing_ticks,lull_s";

    internal string Row()
    {
        density.Sort();
        travel.Sort();
        int n = Max(1, density.Count);
        float p10 = travel.Count == 0 ? 0 : travel[(travel.Count - 1) / 10];
        int p95 = density.Count == 0 ? 0 : density[(n - 1) * 95 / 100];
        return $"{Name},{Start * Flight.Step:F2},{Ticks * Flight.Step:F3},{(Completed ? 1 : 0)},{Power+1}," +
            $"{Hits},{Gems},{Lost},{Bombs},{Points},{Grazes},{Spawned},{(float)enemies/n:F2},{mostEnemies}," +
            $"{(float)attackers/n:F2},{100f*overlap/n:F2},{100f*threatened/Max(1,windows):F2},{(float)density.Sum()/n:F2}," +
            $"{p95},{peakShots},{peakTick*Flight.Step:F2},{p10:F3},{longestQuiet/10f:F1},{quietAt*Flight.Step:F2}," +
            $"{gap*Flight.Step:F2},{gapTick*Flight.Step:F2},{HiddenShots},{longestDry*Flight.Step:F2}," +
            $"{Probe.Total},{Probe.Tight},{Probe.Blocked},{Probe.Worst*Flight.Step:F2},{volleys},{longestLull*Flight.Step:F2}";
    }
}

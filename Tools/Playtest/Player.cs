using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot;

/// <summary>Decision interval in 120 Hz ticks, aim error in world units and a probability per decision.</summary>
internal record Profile(string Name, int Interval, float Error, float Lapse, float Lead, float Horizon,
    float Buffer, float BombChance, bool Graze, string CoreOrder = null);

internal readonly record struct PilotInput(Vector2 Move, bool Fire, bool Bomb);

/// <summary>Sample the live playfield at human-scale intervals and hold the chosen control between decisions.</summary>
internal sealed class Player(Profile skill, int seed, bool huntSeals)
{
    readonly System.Random noise = new(seed);
    readonly List<(Vector2 offset, Vector2 speed, float radius, bool round)> hazards = new();
    readonly Dictionary<Flight.Guard, Vector2> seen = new();
    Vector2 move;
    float lastAim, tailExit, lane, width, wallY;
    object focus;
    int wait, elapsed;
    float error;
    bool fire = true;

    float Roll() => (float)noise.NextDouble();

    internal PilotInput Read(Flight f)
    {
        elapsed++;
        if (--wait > 0) return new(move, fire, false);
        wait = Max(2, RoundToInt(skill.Interval * (.75f + Roll() * .5f)));
        if (Roll() < skill.Lapse)
        {
            wait += skill.Interval;
            fire = Roll() > .4f;
            return new(move, fire, false);
        }

        fire = true;
        error = .65f * error + (Roll() * 2 - 1) * skill.Error;
        var aim = Observe(f);
        move = Steer(f, aim);
        elapsed = 0;
        bool bomb = f.Ground.Target != null && f.Ground.Remaining <= 0 &&
            (huntSeals || f.Ground.Target is not Flight.Guard { Type: Machine.Seal }) && Roll() < skill.BombChance;
        return new(move, fire, bomb);
    }

    internal static bool Visible(Vector2 p) => Abs(p.x) <= Flight.HalfWidth && p.y is >= 0 and <= 800;

    /// <summary>Use the drawn target and two observed positions for lead. No future poses, fuses or wave tables.</summary>
    Vector2 Observe(Flight f)
    {
        hazards.Clear();
        var seat = f.Saddle;
        var destination = new Vector2(0, 124);
        float closest = float.MaxValue;
        object target = null;
        Vector2? seal = null;
        float dt = elapsed * Flight.Step;
        foreach (var g in f.Guards)
        {
            var p = g.Position;
            if (!Visible(p) || g.Wrecked || g.InCloud || g.Submerged) continue;
            if (g.Surface)
            {
                if (huntSeals && g.Type == Machine.Seal) seal = p;
                continue;
            }
            Vector2 v = seen.TryGetValue(g, out var old) ? (p - old) / dt : Vector2.zero;
            seen[g] = p;
            if (p.y < 505) hazards.Add((p - seat, v, g.Type == Machine.Tower ? 45 : 34, false));
            float cost = p.y + Abs(p.x - seat.x) * .37f - (focus == g ? 80 : 0);
            if (p.y < f.Tip.y || cost >= closest) continue;
            closest = cost;
            destination.x = p.x;
            target = g;
        }

        foreach (var b in f.Bullets)
        {
            var p = b.Position;
            if (!Visible(p)) continue;
            var delta = p - seat;
            float reach = (Flight.RiderSpeed + b.Velocity.magnitude) * skill.Horizon + 64;
            if (delta.sqrMagnitude < reach * reach && Vector2.Dot(delta, b.Velocity) < 22000)
                hazards.Add((delta, b.Velocity, b.Radius + Flight.SaddleRadius, true));
        }
        object boss = (object)f.Duel ?? (object)f.Boss ?? f.Coast?.Boss;
        var weak = f.Duel?.Target ?? f.Boss?.Center ?? f.Coast?.Boss?.Target;
        if (boss is ThreeCores cores && skill.CoreOrder != null)
        {
            // The view shows a crater in place of each defeated core.
            foreach (char side in skill.CoreOrder)
            {
                int index = "LCR".IndexOf(side);
                if (cores.Plates[index] == 0) continue;
                weak = cores.Center(index);
                break;
            }
        }
        if (weak is Vector2 point && Visible(point) && f.Coast?.Boss?.Rising != true)
        {
            target = boss;
            destination.x = point.x;
        }
        float x = destination.x;
        if (target != null)
        {
            float vx = target == focus ? Clamp((x - lastAim) / dt, -330, 330) : 0;
            float height = target is Flight.Guard guard ? guard.Position.y : weak.Value.y;
            float travel = Clamp((height - f.Tip.y) / Flight.BladeSpeed, 0, .49f);
            destination.x += vx * skill.Lead * travel - Flight.Blade.x + error;
        }
        lastAim = x;
        focus = target;
        if (f.Gem is Vector2 gem && Visible(gem) && gem.y < seat.y + 212 && gem.y > 32)
            destination.x = gem.x;
        if (seal.HasValue && seal.Value.y < 620) destination.x = seal.Value.x;
        return ReadCues(f, destination);
    }

    /// <summary>Respect only the active indicators painted by the encounter views.</summary>
    Vector2 ReadCues(Flight f, Vector2 goal)
    {
        var p = f.Saddle;
        width = 0;
        wallY = 800;
        if (f.Boss is { Gate: true, Sections: true } gate && gate.SectionY > p.y - 54)
        {
            lane = goal.x = gate.Gap;
            width = 60;
            wallY = gate.SectionY;
        }
        if (f.Duel is DragonPass { Sweep: true } dragon)
        {
            if (dragon.Cue == "TAIL WINDUP") tailExit = -Sign(dragon.TailX) * 274;
            goal.x = tailExit;
        }
        if (f.Duel is Smith smith && smith.Open) goal.y = 84;
        if (f.Duel is LastWardDuel ward)
        {
            bool passed = ward.Row < p.y - 40 && ward.Phase > 1.4f;
            float edge = ward.Width / 2 - 40;
            lane = passed ? ward.NextGap : ward.Gap;
            width = edge + 16;
            if (!passed) wallY = ward.Row;
            goal.x = passed ? lane : Clamp(goal.x, lane - edge, lane + edge);
        }
        if (f.Duel is ShutterDuel shutter && shutter.Row > p.y - 48)
        {
            // Follow the winch until a closing edge enters view. Crossing too soon
            // can put the saddle inside the previous volley.
            if (shutter.Edge - Abs(shutter.Gap) > Flight.HalfWidth && Visible(shutter.Target))
            {
                goal.x = shutter.Target.x - Flight.Blade.x;
                return goal;
            }
            float edge = shutter.Width / 2 - 60;
            lane = shutter.Gap;
            width = edge + 34;
            wallY = shutter.Row;
            goal.x = Clamp(goal.x, lane - edge, lane + edge);
        }
        if (f.Duel is WardenDuel warden && (warden.Marking || warden.Diving))
            goal.x = warden.Lane - Sign(warden.Lane) * 170;
        if (f.Coast?.Boss is CoastBoss sea)
        {
            if (sea.Warning || sea.Lightning)
                goal.x = sea.StrikeX > 0 ? -126 : 126;
            if (sea.Queen && !sea.Rising && sea.Clock is > .72f and < 2.1f)
            {
                if (Abs(goal.x - sea.Mark.x) < 112) goal.x = sea.Mark.x - Sign(sea.Mark.x) * 120;
                // While standing inside the warning, take the exit first. Treating it as
                // solid immediately rewards standing still over crossing the mark.
                if ((sea.Mark - p).sqrMagnitude > 53 * 53)
                    hazards.Add((sea.Mark - p, Vector2.zero, 53, false));
            }
        }
        // To focus the right core while the left lens survives, approach on the high
        // flank. The usual centre crossing pulls the sword onto the ring core instead.
        if (skill.CoreOrder != null && f.Duel is ThreeCores group && group.Plates[0] > 0 &&
            focus == group && lastAim > 200)
        {
            goal.y = 310;
            return goal;
        }
        var beam = f.Duel is Sentinel drum ? drum.Beam :
            f.Duel is ThreeCores trio && trio.Plates[0] > 0 ? trio.Beam : null;
        if (beam != null && (beam.Warning || beam.Crossing || beam.Live))
        {
            float center = Lerp(beam.Lens.x, 0, (beam.Lens.y - p.y) / (beam.Lens.y + 42));
            goal.x = Clamp(goal.x, center - 28, center + 28);
        }
        return goal;
    }

    /// <summary>Compare a hold, a tap toward the aim point and directional dodges using visible trajectories.</summary>
    Vector2 Steer(Flight f, Vector2 goal)
    {
        var seat = f.Saddle;
        float step = Flight.RiderSpeed * wait * Flight.Step;
        var desired = Vector2.ClampMagnitude((goal - seat) / step, 1);
        Vector2 choice = desired;
        float best = float.PositiveInfinity;
        for (int i = -1; i < 9; i++)
        {
            Vector2 stick = i < 0 ? desired : new Vector2(i % 3 - 1, i / 3 - 1).normalized;
            var end = seat + stick * step;
            if (Abs(end.x) > Flight.SideLimit || end.y < Flight.SaddleFloor || end.y > Flight.SaddleCeiling) continue;
            float cost = (goal - end).magnitude + Abs(end.y - goal.y) * .26f + (move - stick).magnitude;
            if (width > 0)
            {
                // Give the closing edge priority as it approaches. A clipped wing is safe.
                float outside = Max(0, Abs(end.x - lane) - width);
                cost += outside * Lerp(6, 90, InverseLerp(320, 65, wallY - end.y));
            }
            float bonus = 0;
            foreach (var h in hazards)
            {
                var relative = h.speed - stick * Flight.RiderSpeed;
                float t = Clamp(-Vector2.Dot(h.offset, relative) / Max(1, relative.sqrMagnitude), 0, skill.Horizon);
                float clearance = (h.offset + relative * t).magnitude - h.radius;
                float urgency = 1 - t / skill.Horizon;
                if (clearance < skill.Buffer)
                    cost += (skill.Buffer - clearance) * (5 + 31 * urgency);
                if (skill.Graze && h.round && t < .21f && clearance is >= 8 and <= 12)
                    bonus = Max(bonus, 9 * urgency);
            }
            if (cost - bonus >= best) continue;
            best = cost - bonus;
            choice = stick;
        }
        return choice;
    }
}

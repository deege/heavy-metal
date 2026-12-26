using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot;

/// <summary>Retrospective check only. No measurements are passed to the controller.</summary>
internal sealed class EscapeProbe
{
    const int Duration = 48;
    static readonly Vector2[] sticks = Directions();
    readonly Vector2[] paths = new Vector2[sticks.Length];
    readonly bool[] unsafePath = new bool[sticks.Length];
    Vector2 at;
    int elapsed, safe, lives, least = sticks.Length;
    internal int Total, Tight, Blocked, Worst;

    static Vector2[] Directions()
    {
        var values = new Vector2[17]; // Hold, then eight headings at half and full speed.
        for (int i = 1; i <= 8; i++)
        {
            float angle = (i - 1) * PI / 4;
            values[i + 8] = new Vector2(Cos(angle), Sin(angle));
            values[i] = values[i + 8] * .5f;
        }
        return values;
    }

    /// <summary>Screen 400 ms of observed bullet paths at 30 Hz. Follow up every zero-path flag in Flight.</summary>
    internal bool Sample(Flight f, int tick)
    {
        if (elapsed == 0)
        {
            if (f.Invulnerable > 0) return false;
            at = f.Saddle;
            lives = f.Life;
            safe = paths.Length;
            System.Array.Clear(unsafePath);
            elapsed = 4;
            return false;
        }

        float distance = elapsed * Flight.Step * Flight.RiderSpeed;
        for (int i = 0; i < paths.Length; i++)
        {
            if (unsafePath[i]) continue;
            var p = at + sticks[i] * distance;
            paths[i] = new Vector2(Clamp(p.x, -Flight.SideLimit, Flight.SideLimit), Clamp(p.y, Flight.SaddleFloor, Flight.SaddleCeiling));
        }
        foreach (var shot in f.Bullets)
        {
            var p = shot.Position;
            float r = Flight.SaddleRadius + shot.Radius;
            if (Abs(p.y - at.y) > distance + r || Abs(p.x - at.x) > distance + r) continue;
            for (int i = 0; i < paths.Length; i++)
                if (!unsafePath[i] && (p - paths[i]).sqrMagnitude <= r * r)
                {
                    unsafePath[i] = true;
                    safe--;
                }
        }
        if (elapsed < Duration) { elapsed += 4; return false; }
        Total++;
        if (safe <= 2) Tight++;
        if (safe == 0) Blocked++;
        if (safe < least) { least = safe; Worst = tick; }
        elapsed = 0;
        return safe == 0;
    }

    /// <summary>After a flagged hit replay the original controls from chapter entry. Change only the
    /// stick for the last 0.4 or 0.8 seconds. A surviving branch proves an exit, failure is inconclusive.</summary>
    internal string Verify(Flight f, int tick, int startPower, Player replay)
    {
        if (f.Life == lives) return "survived";
        var tape = new PilotInput[tick];
        var original = new Flight(f.Chapter, f.Mode, startPower);
        for (int t = 0; t < tick; t++)
        {
            var input = tape[t] = replay.Read(original);
            original.Tick(input.Move, input.Fire, input.Bomb);
        }
        if (original.Life != f.Life || original.Score != f.Score || original.Saddle != f.Saddle)
            throw new System.InvalidOperationException("Non-deterministic input replay");

        bool Escapes(int window, Vector2 stick, bool release = false)
        {
            var branch = new Flight(f.Chapter, f.Mode, startPower);
            for (int t = 0; t < tick; t++)
            {
                var input = tape[t];
                var move = t < tick - window ? input.Move : stick;
                if (release && t >= tick - Duration) move = Vector2.zero;
                branch.Tick(move, input.Fire, input.Bomb);
            }
            return branch.Life == lives;
        }

        foreach (var stick in sticks)
            if (Escapes(Duration, stick)) return "exit-400ms";
        if (tick >= Duration * 2)
        {
            foreach (var stick in sticks)
                if (Escapes(Duration * 2, stick)) return "exit-800ms";
            for (int i = 1; i < sticks.Length; i++) // Releasing a stationary stick repeats the hold above.
                if (Escapes(Duration * 2, sticks[i], release: true)) return "move-release";
        }
        return "review";
    }
}

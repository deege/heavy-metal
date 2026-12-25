using System;
using System.IO;
using System.Linq;

namespace WingRiot;

internal sealed class Reports : IDisposable
{
    readonly StreamWriter runs, segments, events, warnings;
    internal int Count, Clears, Errors;
    const string Key = "mode,profile,difficulty,seed,chapter,retry,";

    internal Reports(string dir)
    {
        Directory.CreateDirectory(dir);
        StreamWriter Open(string name, string columns)
        {
            var writer = new StreamWriter(Path.Combine(dir, name + ".csv"));
            writer.WriteLine(Key + columns);
            return writer;
        }
        runs = Open("attempts", "stream,result,seconds,active_s,lives,start_stage,end_stage,hits,gems,lost,recovered,recovery_s,bombs,score,grazes,seals,queen");
        segments = Open("encounters", Segment.Columns);
        events = Open("events", "part,time_s,route_s,event,source,x,y,from_stage,to_stage,shots");
        warnings = Open("warnings", "part,cue,count,min_s,mean_s");
    }

    internal void Write(Attempt a)
    {
        Count++;
        if (a.Clear) Clears++;
        if (a.Failure != null) Errors++;
        string result = a.Failure ?? (a.Clear ? "clear" : "loss");
        var parts = a.Parts;
        var recovered = parts.SelectMany(p => p.Recovery).ToList();
        int active = parts.Where(p => p.Name != "exit").Sum(p => p.Ticks);
        runs.WriteLine($"{a.Key},{a.Stream},{result},{a.Ticks*Flight.Step:F3},{active*Flight.Step:F3},{a.Lives},{a.StartPower+1},{a.EndPower+1}," +
            $"{parts.Sum(p => p.Hits)},{parts.Sum(p => p.Gems)},{parts.Sum(p => p.Lost)},{recovered.Count}," +
            $"{recovered.DefaultIfEmpty().Average():F2},{parts.Sum(p => p.Bombs)},{a.Score},{parts.Sum(p => p.Grazes)}," +
            $"{a.Seals},{(a.Queen ? 1 : 0)}");
        foreach (var p in parts)
        {
            segments.WriteLine($"{a.Key},{p.Row()}");
            foreach (var (name, times) in p.Warnings)
                warnings.WriteLine($"{a.Key},{p.Name},{name},{times.Count},{times.Min():F3},{times.Average():F3}");
        }
        foreach (var item in a.Events) events.WriteLine($"{a.Key},{item}");
    }

    /// <summary>Flush all four CSV streams, including partial diagnostics after a failed check.</summary>
    public void Dispose()
    {
        runs.Dispose();
        segments.Dispose();
        events.Dispose();
        warnings.Dispose();
    }
}

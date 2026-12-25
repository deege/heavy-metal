using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace WingRiot;

internal record Scenario(string Kind, int Chapter, Difficulty Mode, Profile Profile, int Seed)
{
    // Keep these streams paired when changing filters, worker count, retry budget or production tuning.
    internal int Stream(int chapter, int retry) => unchecked((Seed * 104729 + chapter * 7919) * 31 + retry);
}

internal static class Program
{
    const string Usage = """
        Tools/playtest.sh [--chapters 1-10] [--difficulties Easy,Normal,Hard]
            [--profiles beginner,intermediate,expert] [--modes chapter,campaign,queen]
            [--config Tools/Playtest/profiles.json] [--seed 101] [--seeds 3] [--retries 1] [--workers 4] [--out Logs/Playtest]
        --chapters alone selects independent starts. Campaign always starts at 1 and Queen at 4.
        Each seed is consecutive. Retries apply to campaigns only. Existing report files are replaced.
        """;

    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        if (args.Contains("--help")) { Console.WriteLine(Usage); return 0; }
        try
        {
            var options = new Dictionary<string, string>();
            for (int i = 0; i < args.Length; i += 2)
            {
                if (!args[i].StartsWith("--") || i + 1 == args.Length || !options.TryAdd(args[i], args[i + 1]))
                    throw new ArgumentException("Invalid or duplicate option " + args[i]);
            }

            string Get(string key, string fallback) => options.Remove("--" + key, out var value) ? value : fallback;
            int Number(string key, int fallback, int min, int max)
            {
                if (!int.TryParse(Get(key, fallback.ToString()), out int v) || v < min || v > max)
                    throw new ArgumentException($"--{key} requires {min} to {max}.");
                return v;
            }
            T[] Select<T>(string key, T[] choices, Func<T, string> name)
            {
                var values = Get(key, string.Join(',', choices.Select(name))).Split(',');
                if (values.Any(v => !choices.Any(c => name(c).Equals(v, StringComparison.OrdinalIgnoreCase))))
                    throw new ArgumentException($"Invalid --{key} selection.");
                return choices.Where(c => values.Contains(name(c), StringComparer.OrdinalIgnoreCase)).ToArray();
            }
            var settings = File.ReadAllText(Get("config", "Tools/Playtest/profiles.json"));
            var profileList = JsonSerializer.Deserialize<Profile[]>(settings,
                new JsonSerializerOptions { RespectRequiredConstructorParameters = true });
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (profileList == null || profileList.Length == 0 || profileList.Any(p => p == null ||
                string.IsNullOrEmpty(p.Name) || !p.Name.All(char.IsAsciiLetterOrDigit) || !names.Add(p.Name) ||
                p.CoreOrder is not (null or "LCR" or "LRC" or "CLR" or "CRL" or "RCL" or "RLC") ||
                p.Interval is < 2 or > 120 || p.Horizon is <= 0 or > 2 || p.Error is < 0 or > 640 ||
                p.Lapse is < 0 or > 1 || p.Lead is < 0 or > 1 || p.BombChance is < 0 or > 1 || p.Buffer is < 0 or > 100))
                throw new ArgumentException("Invalid player settings");
            var profiles = Select("profiles", profileList, p => p.Name);
            var levels = Select("difficulties", new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard }, d => d.ToString());
            if (options.ContainsKey("--chapters")) options.TryAdd("--modes", "chapter");
            var modes = Select("modes", new[] { "chapter", "campaign", "queen" }, m => m);
            var chapters = Get("chapters", "1-10").Split(',').SelectMany(Range).Distinct().Order().ToArray();
            int start = Number("seed", 101, 0, 100000000);
            int count = Number("seeds", 3, 1, 10000);
            int retries = Number("retries", 1, 0, 20);
            int workers = Number("workers", 4, 1, 32);
            string dir = Get("out", "Logs/Playtest");
            if (options.Count > 0) throw new ArgumentException("Unknown option " + options.Keys.First());
            var scenarios = from seed in Enumerable.Range(start, count)
                            from mode in modes
                            from profile in profiles
                            from level in levels
                            from chapter in (mode == "chapter" ? chapters : new[] { mode == "queen" ? 4 : 1 })
                            select new Scenario(mode, chapter, level, profile, seed);

            using var reports = new Reports(dir);
            var parallel = new ParallelOptions { MaxDegreeOfParallelism = workers };
            foreach (var batch in scenarios.Chunk(64))
            {
                var completed = new List<Attempt>[batch.Length];
                Parallel.For(0, batch.Length, parallel, i => completed[i] = Play(batch[i], retries));
                foreach (var series in completed)
                    foreach (var attempt in series) reports.Write(attempt);
            }
            Console.WriteLine($"{reports.Count} chapter attempts, {reports.Clears} chapter clears, {reports.Errors} validation failures. {dir}");
            return reports.Errors > 0 ? 1 : 0;
        }
        catch (Exception error) when (error is ArgumentException or JsonException or IOException)
        {
            Console.Error.WriteLine(error.Message + "\n" + Usage);
            return 2;
        }
    }

    static IEnumerable<int> Range(string option)
    {
        var edges = option.Split('-');
        if (edges.Length > 2 || !int.TryParse(edges[0], out int a) || !int.TryParse(edges[^1], out int b)
            || a < 1 || a > b || b > Run.Titles.Length) throw new ArgumentException("Invalid chapter range " + option);
        return Enumerable.Range(a, b - a + 1);
    }

    /// <summary>Advance the real menu, chapter, retry and continue flow. Never recreate a failed campaign mid-route.</summary>
    internal static List<Attempt> Play(Scenario s, int retries)
    {
        var attempts = new List<Attempt>();
        var run = new Run();
        run.Select(s.Chapter - 1);
        run.SelectDifficulty((int)s.Mode);
        int expected = s.Chapter, power = 0, retry = 0;
        while (true)
        {
            run.Update(0, true, false);
            if (run.Page != (retry == 0 ? Page.Chapter : Page.Flight))
                throw new InvalidOperationException($"Unexpected page {run.Page} for {s} chapter {expected} retry {retry}");
            if (run.Page == Page.Chapter) run.Update(0, true, false);
            if (run.Page != Page.Flight || run.Level == null || run.Chapter != expected || run.Level.Chapter != expected
                || run.Level.Mode != s.Mode || run.Level.Power != power || run.Level.Life != 4)
                throw new InvalidOperationException($"Unexpected entry for {s} chapter {expected} retry {retry}");

            var attempt = new Attempt(s, run.Level, retry);
            attempts.Add(attempt);
            attempt.Fly(run);
            if (attempt.Failure != null) break;
            if (run.Page == Page.Lost)
            {
                if (s.Kind != "campaign" || retry >= retries) break;
                retry++;
                power = 0;
                continue;
            }
            if (run.Last)
            {
                run.Update(0, true, false);
                if (run.Page != Page.Cover || run.Level != null) attempt.Failure = "ending";
                break;
            }
            if (s.Kind != "campaign") break;
            power = run.Level.Power;
            expected++;
            retry = 0;
        }
        return attempts;
    }
}

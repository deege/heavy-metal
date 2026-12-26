"""Black-box playtester checks. With arguments, audit existing full reports instead."""
import csv
import filecmp
import json
import shutil
import subprocess
import sys
import tempfile
from collections import Counter, defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
from summary import rows, summarize
from compare import compare


def key(row):
    return tuple(row[k] for k in ("mode", "profile", "difficulty", "seed", "chapter", "retry"))


def verify(folder):
    parts = defaultdict(list)
    for row in rows(folder, "encounters"):
        parts[key(row)].append(row)
        assert int(row["grazes"]) >= 0, row
        assert int(row["blocked"]) <= int(row["tight"]) <= int(row["probes"]), row
        assert int(row["p95_shots"]) <= int(row["max_shots"]), row
    events = Counter((key(row), row["event"]) for row in rows(folder, "events"))
    for warning in rows(folder, "warnings"):
        assert any(p["part"] == warning["part"] for p in parts.get(key(warning), ())), warning
        assert int(warning["count"]) > 0, warning
        assert 0 < float(warning["min_s"]) <= float(warning["mean_s"]), warning

    attempts = {}
    prior = {}
    for row in rows(folder, "attempts"):
        ident = key(row)
        assert ident not in attempts and ident in parts, ident
        attempts[ident] = row
        segments = parts[ident]
        for field in ("hits", "gems", "bombs", "score", "lost", "grazes"):
            assert sum(int(p[field]) for p in segments) == int(row[field]), (ident, field)
        assert events[ident, "hit"] == int(row["hits"]) == 4 - int(row["lives"]), ident
        assert events[ident, "blocked"] == sum(int(p["blocked"]) for p in segments), ident
        assert int(row["start_stage"]) + int(row["gems"]) - int(row["lost"]) == int(row["end_stage"]), ident
        assert 0 <= int(row["recovered"]) <= int(row["lost"]), ident
        assert abs(sum(float(p["seconds"]) for p in segments) - float(row["seconds"])) < .005, ident
        active = sum(float(p["seconds"]) for p in segments if p["part"] != "exit")
        assert abs(active - float(row["active_s"])) < .005, ident
        order = [p["part"] for p in segments]
        expected = ["route1", "mini", "route2", "final", "exit"]
        if "queen" in order:
            assert row["mode"] == "queen" and row["chapter"] == "4" and row["seals"] == "3", ident
            expected[1:1] = ["queen", "climb"]
        queen = any(p["part"] == "queen" and p["finished"] == "1" for p in segments)
        assert queen == (row["queen"] == "1"), ident
        assert all(p["finished"] == "1" for p in segments[:-1]), ident
        if row["result"] == "clear":
            assert order == expected and segments[-1]["finished"] == "1" and int(row["lives"]) > 0, ident
        else:
            assert row["result"] == "loss" and row["lives"] == "0", ident
            assert order == expected[:len(order)] and "exit" not in order, ident

        if row["mode"] != "campaign":
            assert row["start_stage"] == "1" and row["retry"] == "0", ident
            continue
        old = prior.get(ident[:4])
        if not old:
            assert ident[4:] == ("1", "0") and row["start_stage"] == "1", ident
        elif old["result"] == "loss":
            assert old["chapter"] == row["chapter"] and row["start_stage"] == "1", ident
            assert int(row["retry"]) == int(old["retry"]) + 1, ident
        else:
            assert int(row["chapter"]) == int(old["chapter"]) + 1 and row["retry"] == "0", ident
            assert old["end_stage"] == row["start_stage"], ident
        prior[ident[:4]] = row
    assert attempts and set(parts) == set(attempts)
    assert all(p["chapter"] == "10" or p["result"] == "loss" for p in prior.values())
    assert all(k in attempts for k, _ in events)
    print(f"Verified {len(attempts)} attempts in {folder}")
    return attempts


def smoke():
    temp = Path(tempfile.mkdtemp(prefix="wing-playtest-"))
    common = ["Tools/playtest.sh", "--difficulties", "Normal", "--seeds", "2", "--seed", "101"]
    serial, parallel = temp / "serial", temp / "parallel"
    for threads, out in [(1, serial), (4, parallel)]:
        subprocess.run(common + ["--workers", str(threads), "--out", str(out)], check=True)
    for name in ("attempts", "events", "encounters", "warnings"):
        path = name + ".csv"
        assert filecmp.cmp(serial / path, parallel / path, shallow=False), name
    attempts = verify(serial)
    assert any(w["chapter"] == "1" and w["part"] == "mini" and w["cue"] == "sweep"
               for w in rows(serial, "warnings"))
    assert len([k for k in attempts if k[0] == "chapter"]) == 60
    assert any(k[0] == "campaign" and k[5] == "1" for k in attempts)
    assert any(k[0] == "campaign" and k[4] == "10" and a["result"] == "clear" for k, a in attempts.items())
    assert any(a["queen"] == "1" for a in attempts.values())
    assert any(int(a["grazes"]) and int(a["bombs"]) and int(a["gems"]) for a in attempts.values())
    assert any(r[4] == "campaign" and r[5] == 2 for r in summarize(serial))

    comparison = list(compare(serial, parallel))
    assert len(comparison) == 1 + 3 * 12
    assert all(row[7:9] == (0, 0) and row[10] in ("", 0) for row in comparison[1:])

    dll = ["dotnet", "Tools/Playtest/bin/Release/net10.0/WingRiot.Playtest.dll"]
    subset = temp / "subset"
    subprocess.run(dll + ["--chapters", "2,9-10", "--profiles", "expert", "--difficulties", "Normal",
                          "--seed", "102", "--seeds", "1", "--out", str(subset)], check=True)
    filtered = verify(subset)
    assert len(filtered) == 3 and all(attempts[k] == a for k, a in filtered.items())
    try:
        list(compare(serial, subset))
        raise AssertionError("Mismatched runs should not be compared")
    except ValueError:
        pass
    changed = list(rows(parallel, "attempts"))
    retry = next(r for r in changed if r["mode"] == "campaign" and r["retry"] == "1")
    retry["stream"] = str(int(retry["stream"]) + 1)
    with (parallel / "attempts.csv").open("w", newline="") as output:
        writer = csv.DictWriter(output, fieldnames=changed[0].keys())
        writer.writeheader()
        writer.writerows(changed)
    try:
        list(compare(serial, parallel))
        raise AssertionError("Changed retry stream should not be compared")
    except ValueError as error:
        assert "Different input streams" in str(error), error
    # A target preference must be honoured through real shots and the last destruction tick.
    config = temp / "orders.json"
    base = json.loads(Path("Tools/Playtest/profiles.json").read_text())[1]
    config.write_text(json.dumps([dict(base, Name=s, CoreOrder=s) for s in ("LCR", "RLC")]))
    command = dll + ["--chapters", "8", "--config", str(config), "--difficulties", "Easy",
                     "--seeds", "1", "--seed", "101", "--out", str(temp / "cores")]
    subprocess.run(command, check=True)
    destroyed = defaultdict(list)
    for event in rows(temp / "cores", "events"):
        if event["event"] == "core":
            destroyed[event["profile"]].append(event["source"])
    for order in ("LCR", "RLC"):
        assert destroyed[order] == list(order), destroyed
    config.write_text(json.dumps([dict(base, CoreOrder="LLR")]))
    assert subprocess.run(command, capture_output=True).returncode == 2
    for option, value in [("--chapters", "0"), ("--profiles", "missing"), ("--seeds", "0"), ("--modes", "fake")]:
        status = subprocess.run(dll + [option, value, "--out", str(temp / "invalid")], capture_output=True)
        assert status.returncode == 2, (option, status.stderr)
    shutil.rmtree(temp)
    print("Passed repeatability, campaign flow, filters and invalid arguments")


if __name__ == "__main__":
    if not __debug__:
        sys.exit("Run checks without Python optimization")
    if len(sys.argv) == 1:
        smoke()
    for directory in sys.argv[1:]:
        verify(Path(directory))

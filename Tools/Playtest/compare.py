"""Compare matched starts. Campaign outcomes include retries and optional wins require a Queen kill."""
import csv
import sys
from collections import defaultdict
from pathlib import Path
from statistics import mean

sys.dont_write_bytecode = True
from summary import rows


def outcomes(directory):
    starts = defaultdict(dict)
    for row in rows(directory, "attempts"):
        if row["result"] not in ("loss", "clear"):
            raise ValueError(f"Resolve validation failures before comparing {directory}")
        mode = row["mode"]
        campaign = mode == "campaign"
        chapter = 0 if campaign else int(row["chapter"])
        key = mode, chapter, row["profile"], row["difficulty"]
        seed = row["seed"]
        group = starts[key]
        if not campaign or (row["chapter"], row["retry"]) == ("1", "0"):
            if seed in group:
                raise ValueError(f"Duplicate start {key} seed {seed}")
            group[seed] = dict(streams={}, time=0, hits=0, retries=0)
        if seed not in group:
            raise ValueError(f"Missing campaign start {key} seed {seed}")
        case = group[seed]
        attempt = row["chapter"], row["retry"]
        if attempt in case["streams"]:
            raise ValueError(f"Duplicate attempt {attempt} for {key} seed {seed}")
        case["streams"][attempt] = row["stream"]
        case["time"] += float(row["active_s"])
        case["hits"] += int(row["hits"])
        case["retries"] += int(row["retry"] != "0")
        case["clear"] = (row["result"] == "clear" and (not campaign or row["chapter"] == "10")
                         and (mode != "queen" or row["queen"] == "1"))
    return starts


def compare(before, after):
    left, right = outcomes(before), outcomes(after)
    if not left or left.keys() != right.keys():
        raise ValueError("Choose the same modes, chapters, profiles and difficulties")
    for key, group in left.items():
        if group.keys() != right[key].keys():
            raise ValueError(f"Different seeds for {key}")
        for seed, case in group.items():
            a, b = case["streams"], right[key][seed]["streams"]
            for attempt in a.keys() & b.keys():
                if a[attempt] != b[attempt]:
                    raise ValueError(f"Different input streams for {key} seed {seed} attempt {attempt}")

    yield ("mode", "chapter", "profile", "difficulty", "starts", "before", "after", "gained", "lost",
           "both_clear", "paired_active_delta_s", "before_hits", "after_hits", "before_retries", "after_retries")
    for key, group in sorted(left.items()):
        pairs = [(a, right[key][seed]) for seed, a in group.items()]
        times = [b["time"] - a["time"] for a, b in pairs if a["clear"] and b["clear"]]
        gained = sum(not a["clear"] and b["clear"] for a, b in pairs)
        lost = sum(a["clear"] and not b["clear"] for a, b in pairs)
        yield (*key, len(group), len(times) + lost, len(times) + gained, gained, lost, len(times),
               round(mean(times), 2) if times else "",
               *(sum(pair[i][field] for pair in pairs) for field in ("hits", "retries") for i in (0, 1)))


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit("Usage: python3 Tools/Playtest/compare.py BEFORE AFTER")
    csv.writer(sys.stdout, lineterminator="\n").writerows(compare(Path(sys.argv[1]), Path(sys.argv[2])))

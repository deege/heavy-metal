"""Summarize completed playtest CSVs without loading ticks or merging retries with first starts."""

import csv
import sys
from collections import Counter, defaultdict
from pathlib import Path


def rows(directory, name):
    with (directory / (name + ".csv")).open(newline="") as stream:
        yield from csv.DictReader(stream)


# A campaign has one outcome per seed. A chapter or encounter has one per attempt,
# including retries. Leave measurements that don't apply to a row empty.
def summarize(directory):
    groups = defaultdict(Counter)
    totals = "seconds hits lost gems bombs grazes score active_s".split()
    fields = totals + "avg_foes shooters overlap_pct hold_pct avg_shots".split()

    def accumulate(group, row, complete):
        group["starts"] += 1
        group["retries"] += int(int(row["retry"]) > 0)
        group["finished"] += complete
        if complete:
            group["win_time"] += float(row["seconds"])
        for field in fields:
            if field in row:
                group[field] += float(row[field])
        for field in ("tight", "blocked", "probes", "recovered"):
            if field in row:
                group[field] += int(row[field])

    for row in rows(directory, "attempts"):
        key = row["mode"], row["profile"], row["difficulty"]
        chapter = int(row["chapter"])
        won = row["result"] == "clear"
        accumulate(groups[key + (chapter, "chapter")], row, won)
        if row["mode"] == "queen":
            accumulate(groups[key + (chapter, "optional-route")], row, won and row["queen"] == "1")
        if row["mode"] == "campaign":
            # Rows for a seed are contiguous, even with parallel execution.
            total = groups[key + (0, "campaign")]
            if chapter == 1 and row["retry"] == "0":
                total["starts"] += 1
                elapsed = 0
            elapsed += float(row["seconds"])
            total["retries"] += int(int(row["retry"]) > 0)
            if chapter == 10 and won:
                total["finished"] += 1
                total["win_time"] += elapsed
            for field in totals:
                total[field] += float(row[field])
            total["recovered"] += int(row["recovered"])

    for row in rows(directory, "encounters"):
        key = row["mode"], row["profile"], row["difficulty"], int(row["chapter"]), row["part"]
        accumulate(groups[key], row, row["finished"] == "1")

    yield ("mode", "profile", "difficulty", "chapter", "part", "starts", "retries", "finished",
           "completion_pct", "avg_clear_s", *(f if f.startswith("avg_") else "mean_" + f for f in fields), "recovered", "tight", "blocked", "probes")
    for key, group in sorted(groups.items()):
        count, won = group["starts"], group["finished"]
        yield (*key, count, group["retries"], won, round(100 * won / count, 2),
               round(group["win_time"] / won, 2) if won else "",
               *(round(group[f] / count, 2) if f in group else "" for f in fields),
               *(group.get(f, "") for f in ("recovered", "tight", "blocked", "probes")))


if __name__ == "__main__":
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("Logs/Playtest")
    csv.writer(sys.stdout, lineterminator="\n").writerows(summarize(folder))

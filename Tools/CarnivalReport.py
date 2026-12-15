"""Summarize local Unity results using standard Python, no PICO user data."""
import csv
from pathlib import Path
import statistics
import sys

def show(file):
    with file.open(encoding="utf-8") as source:
        table = csv.DictReader(source)
        if not table.fieldnames or 'active' not in table.fieldnames:
            if len(sys.argv) > 1:
                raise ValueError(f'Expected a match table, got {file}')
            return
        rows = [r for r in table if r.get('active')]
    if not rows:
        raise ValueError(f"No completed matches at {file}")
    def series(field):
        return [float(row[field]) for row in rows]
    def total(field):
        return sum(series(field))
    def quantile(field, p):
        values = sorted(series(field))
        return values[round(p * (len(values) - 1))]
    by_form = {}
    for row in rows:
        value = float(row["score"])
        for slot, result in (("one", value), ("two", 1-value)):
            by_form.setdefault(row[slot], []).append(result)
    print(file.name, len(rows), "matches, seat A", round(100*total("score")/len(rows), 1),
          "%, time p10/median/p90", *(quantile("time", q) for q in (.10, .5, .90)),
          "timeout", sum(t>=31.99 for t in series("time")))
    print("Melee %", round(100*total("melee")/max(1, total("total")), 1),
          "exchanges", round(statistics.mean(series("total")), 1),
          "no-hit gap p95", quantile("dry", .95), "lead changes",
          round(statistics.mean(series("reversals")), 1))
    print(" ".join(f"{name}={100*statistics.mean(scores):.1f}%" for name, scores in sorted(by_form.items())))
    if total("depth")>0:
        print("Longitudinal separation median", quantile("depth", .5),
              "dense overlap", round(total("behind"), 2),
              "without readable inset", round(total("missed"), 2),
              "longest", max(series("peak")), "visible meshes", max(series("active")))
        print("Check", ", ".join(f'{r["one"]}/{r["two"]} {r["peak"]}s' for r in
              sorted(rows,key=lambda r: -float(r["peak"]))[:4]))

if __name__=="__main__":
    folder=Path(__file__).resolve().parents[1]/"Logs"/"League"
    for file in (list(map(Path, sys.argv[1:])) or sorted(folder.glob("*.csv"))):
        show(file)

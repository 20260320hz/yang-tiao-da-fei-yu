"""Report actual campaign outcomes. Inputs are Unity logs, not headset telemetry."""
import argparse
import csv
from pathlib import Path
import re
import statistics

ROOT = Path(__file__).resolve().parents[1]


def summary(log):
    src = log.read_text(encoding="utf-8", errors="replace")
    opening = re.search(r"^FryCampaign (Logs/FryCampaign/[0-9-]+/) hz=(\d+) realtime=(True|False)", src, re.M)
    if not opening:
        raise ValueError(f"No campaign report in {log}")
    directory = ROOT / opening[1]
    with (directory / "matches.tsv").open(encoding="utf-8-sig") as f:
        data = list(csv.DictReader(f, delimiter="\t"))
    status = re.search(r"^FryCampaign PASS seeds=(\d+) cycles=(\d+) hz=(\d+) (\S+)", src, re.M)
    final = "Exiting batchmode successfully now!" in src
    problems = []
    if (directory / "failures.txt").exists():
        problems.append(f"see {directory / 'failures.txt'}")
    wins = 0
    progress = {}
    groups = {}
    for row in data:
        if not row.get("action"):
            problems.append("incomplete row")
            break
        key = (row["seed"], row.get("snack")), int(row["cycle"]), int(row["stage"])
        attempts = groups.setdefault(key, [])
        if (attempts and attempts[-1]["result"] == "win") or int(row["attempt"]) != len(attempts) + 1:
            problems.append(f"out of order attempts {key}")
        attempts.append(row)
        if row["bagExpected"] != row["bagActual"]:
            problems.append(f"lost or unexpected trophy {key}")
        if row["result"] == "win":
            wins += 1
            progress.setdefault(key[:2], set()).add(key[2])
    if status:
        seeds = {k[0] for k in progress}
        if "FryCampaign paired meals" in src and any(
                (seed, str(meal)) not in seeds for seed, _ in seeds for meal in range(6)):
            problems.append("incomplete paired meal coverage")
        expected = {(seed, turn) for seed in seeds for turn in range(1, int(status[2])+1)}
        if len(seeds) != int(status[1]) or set(progress) != expected or any(
                stages != {1, 2, 3} for stages in progress.values()):
            problems.append("inconsistent seed, cycle or stage coverage")
        if status[3] != opening[2] or any(rows[-1]["result"] != "win" for rows in groups.values()):
            problems.append("mismatched sampling frequency or unfinished match")
        count = int(status[1]) * int(status[2])
        if len(progress) != count or wins != 3 * count or status[4] != opening[1]:
            problems.append("missing campaigns or inconsistent source")
    complete = bool(status) and final and not problems
    print(f"{log.stem} · {opening[2]} Hz · {'实时' if opening[3]=='True' else '加速'}模拟 · "
          f"{len(data)} 战 · {wins} 胜 · {'已完成' if complete else '未通过或未结束'}")
    for cycle, stage in sorted(set(k[1:] for k in groups)):
        matches = [a for k, a in groups.items() if k[1:] == (cycle, stage)]
        passed = [a for a in matches if a[-1]["result"] == "win"]
        if not passed:
            continue
        rows = [r for attempt in matches for r in attempt]
        melee = sum(int(r["meleeCasts"]) for r in rows)
        casts = sum(int(r["casts0"])+int(r["casts1"]) for r in rows)
        seconds = statistics.mean(float(r["seconds"]) for r in rows)
        first = sum(len(a) == 1 for a in passed)
        two = sum(len(a) <= 2 for a in passed)
        print(f"第 {cycle} 轮 · 第 {stage} 关 · 首战过 {first}/{len(matches)} · "
              f"两战内 {two}/{len(matches)} · 最多 {max(map(len,passed))} 战过 · "
              f"场均 {seconds:.1f} 秒 · 近战 {100*melee/max(1,casts):.1f}%")
    if data and "snack" in data[0]:
        if "parries" in data[0] and not problems:
            active = [row for row in data if int(row["parries"]) > 0]
            total = sum(int(row["parries"]) for row in active)
            print(f"同关拆招 · {len(active)} 场出现 · 共接住 {total} 次")
        # Only -pairMeals holds the initial seed constant across the six snacks.
        for food in sorted({row.get("snack") or "?" for row in data}):
            bosses = [rows for key, rows in groups.items() if key[1:] == (1, 3) and rows[0].get("snack") == food]
            if not bosses:
                continue
            first = sum(len(rows) == 1 and rows[-1]["result"] == "win" for rows in bosses)
            print(f"首餐 {food} · 第一轮末关首胜 {first}/{len(bosses)} · "
                  f"平均 {statistics.mean(map(len, bosses)):.2f} 战 · 最多 {max(map(len, bosses))} 战")
    for issue in problems[:5]:
        print(issue)
    return complete


def compare_comfort(charged_log, direct_log):
    """Compare only the first rematch, before either strategy can affect later rivals."""
    def runs(log, encouraged):
        raw = log.read_text(encoding="utf-8", errors="replace")
        if ("-comfort" in raw.splitlines()) != encouraged:
            raise ValueError("Expected a -comfort run followed by a direct-retry run")
        if "-visitRetry" in raw.splitlines():
            raise ValueError("A home visit changes the retry path")
        path = re.search(r"^FryCampaign (Logs/FryCampaign/[0-9-]+/) hz=", raw, re.M)[1]
        games = {}
        with (ROOT / path / "matches.tsv").open(encoding="utf-8-sig") as f:
            for row in csv.DictReader(f, delimiter="\t"):
                key = row["seed"], row["gene"], row["snack"]
                games.setdefault(key, []).append(row)
        return games

    charged = runs(charged_log, True)
    direct = runs(direct_log, False)
    if charged.keys() != direct.keys():
        raise ValueError("Different starting fish or meals")
    count = a = b = 0
    for key, plain in direct.items():
        tried = charged[key]
        loss = next((i for i, row in enumerate(plain) if row["result"] != "win"), None)
        if loss is None or plain[:loss+1] != tried[:loss+1]:
            continue
        count += 1
        a += tried[loss+1]["result"] == "win"
        b += plain[loss+1]["result"] == "win"
    print(f"共 {len(charged)} 组 · 首次未胜前记录一致 {count} 组 · 下一战胜出 · 安慰 {a} · 直接重试 {b}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("logs", type=Path, nargs="+")
    parser.add_argument("--compare-comfort", action="store_true", help="Supply -comfort log then direct-retry log")
    cli = parser.parse_args()
    if cli.compare_comfort and len(cli.logs) != 2:
        parser.error("--compare-comfort requires two logs")
    results = [summary(log) for log in cli.logs]
    if cli.compare_comfort and all(results):
        compare_comfort(*cli.logs)
    raise SystemExit(0 if all(results) else 1)

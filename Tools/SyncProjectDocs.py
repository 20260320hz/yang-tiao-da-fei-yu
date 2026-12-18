"""Sync only this game's selected design documents into the portable GitHub docs.

The three repository onboarding steps are maintained here and never overwritten.
This uses the standard library and does not read credentials or other projects.
"""
from __future__ import annotations

import argparse
import os
from pathlib import Path
import re
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
REFERENCES = (
    "fry-companion-v4.md",
    "fry-app-icon.md",
    "ai-pet-companion-play-research.md",
    "companion-diversity.md",
    "companion-body-unity.md",
    "companion-showcase.md",
    "companion-incubation-v2.md",
    "companion-experience-v3.md",
    "pet-leaderboard-v1.md",
)
LINK = re.compile(r"(!?)\[([^\]]+)\]\(([^)]+)\)")
REMOTE = re.compile(r"^(?:https?|mailto|data):", re.I)


def relative(target: Path, page: Path) -> str:
    return Path(os.path.relpath(target, page.parent)).as_posix()


def sync(source: Path) -> None:
    source = source.resolve(strict=True)
    copies = {source / "TODO.md": DOCS / "TODO.md"}
    copies.update({source / "reference" / name: DOCS / "reference" / name for name in REFERENCES})
    for original in copies:
        if not original.is_file():
            raise FileNotFoundError(f"Required game document is missing: {original.name}")

    # These source-workspace entrances refer to the local repository equivalents.
    # They do not cause a recursive copy of Flower, PinchDrop or Christmas docs.
    redirects = dict(copies)
    redirects.update({
        source / "README.md": DOCS / "README.md",
        source / "step-7-mr-companion.md": DOCS / "step-3-test.md",
        source.parent / "README.md": ROOT / "README.md",
        source.parent / "AGENTS.md": ROOT / "AGENTS.md",
    })
    omitted = 0
    for original, target in copies.items():
        def rewrite(match: re.Match[str]) -> str:
            nonlocal omitted
            image, label, raw = match.groups()
            href = raw.strip().strip("<>")
            if REMOTE.match(href) or href.startswith("#"):
                return match.group(0)
            pathname, sep, anchor = href.partition("#")
            path = Path(unquote(pathname))
            actual = (path if path.is_absolute() else original.parent / path).resolve()
            if actual in redirects:
                destination = redirects[actual]
                # Step 7 was intentionally replaced by a compact portable guide;
                # historical heading anchors do not exist in that new guide.
                fragment = sep + anchor if actual in copies else ""
                return f"{image}[{label}]({relative(destination, target)}{fragment})"
            if actual.is_relative_to(ROOT) and actual.is_file():
                first = actual.relative_to(ROOT).parts[0]
                if first not in {"Logs", "Builds", "Library", "Temp", "UserSettings"}:
                    return f"{image}[{label}]({relative(actual, target)}{sep}{anchor})"
            # Historical local evidence stays described, but is not presented as
            # a downloadable artifact that a clean GitHub clone would contain.
            omitted += 1
            return f"{label}（原工作区资料 `{pathname}`，未随源码分发）"

        body = LINK.sub(rewrite, original.read_text(encoding="utf-8-sig"))
        note = (
            "> 本页由本游戏主文档库同步，仅包含《养条大肥鱼》的选定资料。"
            "历史测试和计划保留原状态；当前构建与设备验收看"
            f"[仓库 Step 3]({relative(DOCS / 'step-3-test.md', target)})。"
            "无需访问原开发机路径即可阅读本文。\n\n"
        )
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(note + body, encoding="utf-8", newline="\n")
    print(f"Synced {len(copies)} selected game docs; {omitted} local-only links described as unavailable.")


def check_links() -> None:
    missing: list[str] = []
    count = 0
    for page in sorted(DOCS.rglob("*.md")):
        for match in LINK.finditer(page.read_text(encoding="utf-8")):
            href = match.group(3).strip().strip("<>")
            if REMOTE.match(href) or href.startswith("#"):
                continue
            name = unquote(href.partition("#")[0])
            destination = (page.parent / name).resolve()
            if not destination.is_relative_to(ROOT) or not destination.exists():
                missing.append(f"{page.relative_to(ROOT)} -> {name}")
            count += 1
    if missing:
        raise SystemExit("Unresolved repository links:\n" + "\n".join(missing))
    print(f"Portable docs links PASS: {count} local links.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source-docs", type=Path, help="Explicit original docs directory; optional for checks")
    parser.add_argument("--check", action="store_true", help="Check existing docs without needing the source workspace")
    args = parser.parse_args()
    if not args.source_docs and not args.check:
        parser.error("provide --source-docs to sync, or --check to validate the committed copy")
    if args.source_docs:
        sync(args.source_docs)
    check_links()

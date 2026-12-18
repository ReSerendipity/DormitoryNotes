#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""S18 防回归护栏：src/ 里除白名单外，不许新增 `GeometryKit.Box(` 代码几何。

口径
----
76 个视觉几何批次（S00–S17）已经把"能 Blender 的都 Blender 化"落到资产侧，
但仍有存量代码盒（校门细节、看台/跑道、停车道闸、教室吊顶……）。这批存量按
**每文件计数基线**冻结：只许降不许升。新写一个盒子顶场面 → 直接非 0 退出。

用法
----
    python art\\tools\\check_no_code_geom.py           # 校验（CI / 提交前）
    python art\\tools\\check_no_code_geom.py --list    # 打印存量清单（按文件名前缀聚簇）
    python art\\tools\\check_no_code_geom.py --update  # 重写基线（涨了要在 PR 里写理由）

白名单文件（纯碰撞/自检/截图工具，允许任意数量）：见 ALLOW_FILES。
2026-12-18 起自检/截图/审计等工具已拆到 `devtools/` 独立工程（不在本脚本扫描的 `src/` 内），
`ALLOW_FILES` 仍登记其路径以保持名册一致。
"""

from __future__ import annotations

import argparse
import json
import re
import sys
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "src"
BASELINE = ROOT / "art" / "tools" / "code_geom_baseline.json"

PATTERN = re.compile(r"GeometryKit\.Box\(")
NAME_PATTERN = re.compile(r'GeometryKit\.Box\(\s*\$?"([^"]*)"')

# 纯碰撞 / 自检 / 取证工具：不产出可见几何，或只在测试树里产出，允许任意数量。
ALLOW_FILES = {
    "devtools/P1aSelfTest.cs",
    "devtools/P22GateShot.cs",
    "src/World/PropColliders.cs",
}

# 就算不在允许清单里，也先按下不表的目录（脚本资源，不是场景视觉）。
SKIP_DIRS = {"bin", "obj"}


def iter_cs() -> list[Path]:
    out: list[Path] = []
    for p in SRC.rglob("*.cs"):
        if any(part in SKIP_DIRS for part in p.parts):
            continue
        out.append(p)
    return sorted(out)


def scan() -> tuple[dict[str, int], dict[str, Counter], dict[str, list[tuple[int, str]]]]:
    counts: dict[str, int] = {}
    clusters: dict[str, Counter] = {}
    lines: dict[str, list[tuple[int, str]]] = {}
    for p in iter_cs():
        rel = p.relative_to(ROOT).as_posix()
        if rel in ALLOW_FILES:
            continue
        text = p.read_text(encoding="utf-8", errors="replace")
        hits = list(PATTERN.finditer(text))
        if not hits:
            continue
        counts[rel] = len(hits)
        bucket: Counter = Counter()
        detail: list[tuple[int, str]] = []
        for m in hits:
            lineno = text.count("\n", 0, m.start()) + 1
            line = text.splitlines()[lineno - 1].strip()
            detail.append((lineno, line))
            nm = NAME_PATTERN.search(line)
            if nm:
                head = re.split(r"[_$]", nm.group(1))[0]
            else:
                head = "(无名)"
            bucket[head] += 1
        clusters[rel] = bucket
        lines[rel] = detail
    return counts, clusters, lines


def load_baseline() -> dict[str, int]:
    if not BASELINE.exists():
        return {}
    data = json.loads(BASELINE.read_text(encoding="utf-8"))
    return {k: int(v) for k, v in data.get("files", {}).items()}


def save_baseline(counts: dict[str, int]) -> None:
    data = {
        "_comment": "S18 代码几何基线：每文件 GeometryKit.Box( 命中数，只许降不许升。涨了请在 PR 说明原因。",
        "files": dict(sorted(counts.items())),
    }
    BASELINE.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--update", action="store_true", help="重写基线")
    ap.add_argument("--list", action="store_true", help="打印存量清单")
    args = ap.parse_args()

    counts, clusters, lines = scan()
    total = sum(counts.values())

    if args.update:
        save_baseline(counts)
        print(f"BASELINE_WRITTEN files={len(counts)} hits={total} -> {BASELINE.relative_to(ROOT)}")
        return 0

    if args.list:
        print(f"代码几何存量：{total} 处 / {len(counts)} 个文件（白名单外）")
        for rel, n in sorted(counts.items(), key=lambda kv: -kv[1]):
            tops = ", ".join(f"{k}×{v}" for k, v in clusters[rel].most_common(8))
            print(f"\n{rel}  {n} 处")
            print(f"  聚簇：{tops}")
        return 0

    base = load_baseline()
    if not base:
        print("CHECK_NO_CODE_GEOM_FAIL 缺少基线文件，先跑 --update")
        return 2

    problems: list[str] = []
    for rel, n in sorted(counts.items()):
        allowed = base.get(rel)
        if allowed is None:
            problems.append(f"新文件引入代码几何：{rel}  {n} 处（基线里没有这个文件）")
        elif n > allowed:
            problems.append(f"{rel}  基线 {allowed} → 现在 {n}（+{n - allowed}）")
    for rel, allowed in sorted(base.items()):
        now = counts.get(rel, 0)
        if now < allowed:
            print(f"NOTE 可下调基线：{rel} {allowed} → {now}（跑 --update 收口）")

    if problems:
        print("CHECK_NO_CODE_GEOM_FAIL")
        for p in problems:
            print("  " + p)
        print(f"  合计：{total} 处（基线 {sum(base.values())} 处）")
        return 1

    print(f"CHECK_NO_CODE_GEOM_PASS files={len(counts)} hits={total} baseline={sum(base.values())}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

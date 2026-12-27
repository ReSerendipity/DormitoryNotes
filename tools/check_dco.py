#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""DCO 门控：检查指定提交（或提交区间）是否都带 Signed-off-by 尾行。

只约束新提交/PR 提交，不回溯改写历史。本地/CI 共用：
    python tools/check_dco.py --commit HEAD
    python tools/check_dco.py --range origin/main..HEAD
GitHub Actions 按事件类型先算出区间/单提交再调用本脚本（合并提交自动跳过，
避免 GitHub UI 生成的 merge commit 误报）。
"""
from __future__ import annotations

import argparse
import re
import subprocess
import sys

SIGNOFF_RE = re.compile(r"^Signed-off-by: .+ <[^<>]+>\s*$")


def git(*args: str) -> str:
    return subprocess.check_output(["git", *args], text=True, encoding="utf-8", errors="replace")


def is_merge_commit(sha: str) -> bool:
    """父提交数 ≥2 即合并提交（--commit 单提交模式用；--range 模式走 rev-list --no-merges）。"""
    return len(git("rev-list", "--parents", "-n", "1", sha).split()) > 2


def check_commit(sha: str) -> bool:
    if is_merge_commit(sha):
        print(f"DCO_SKIP merge commit {sha[:7]}（合并提交不要求 Signed-off-by）")
        return True
    body = git("log", "-1", "--format=%B", sha)
    for line in body.splitlines():
        if SIGNOFF_RE.match(line.rstrip("\r")):
            return True
    print(f"DCO_FAIL commit {sha}: 缺少 Signed-off-by（请用 git commit -s 重新提交）")
    subject = git("log", "-1", "--format=  %h %s", sha).strip()
    print(subject)
    return False


def main() -> int:
    ap = argparse.ArgumentParser(description="Verify DCO Signed-off-by trailers on new commits.")
    group = ap.add_mutually_exclusive_group(required=True)
    group.add_argument("--commit", help="只检查这一个提交（如 HEAD）")
    group.add_argument("--range", dest="rev_range", help="git rev-list 区间（如 base..head）")
    args = ap.parse_args()

    if args.commit:
        commits = [git("rev-parse", "--verify", f"{args.commit}^{{commit}}").strip()]
    else:
        rev_range = args.rev_range
        left, right = rev_range.split("..", 1)
        left = left or "HEAD"
        found = subprocess.run(
            ["git", "rev-parse", "--verify", "--quiet", f"{left}^{{commit}}"],
            capture_output=True,
        )
        if found.returncode != 0:
            # force-push 后旧 tip 在新克隆里不可达（GitHub push 事件的 before 仍是旧 sha），
            # rev-list 会直接 128 崩溃：回退为只检查本次推送的末尾提交。
            print(f"DCO_NOTE 起始提交 {left[:12]} 不在当前克隆历史（疑似 force-push），回退只检查末尾提交")
            commits = [git("rev-parse", "--verify", f"{right}^{{commit}}").strip()]
        else:
            out = git("rev-list", "--reverse", "--no-merges", rev_range)
            commits = [line.strip() for line in out.splitlines() if line.strip()]

    failures = 0
    for sha in commits:
        if not check_commit(sha):
            failures += 1

    if failures:
        print(f"DCO_FAIL checked={len(commits)} failures={failures}")
        return 1
    print(f"DCO_PASS checked={len(commits)} failures=0")
    return 0


if __name__ == "__main__":
    sys.exit(main())

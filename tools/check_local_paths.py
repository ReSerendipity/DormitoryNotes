#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""门控：已跟踪文本文件不得出现本机用户目录绝对路径（C:\\Users\\<真实用户名>）。

历史 `reports/` 已于 2026-12-19 对当前树脱敏为占位符 `C:\\Users\\<user>`；
该占位符放行，其它真实用户名一律报红。二进制文件（含 NUL 字节）跳过。

用法：python tools/check_local_paths.py
"""
from __future__ import annotations

import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PATTERN = re.compile(r'(?i)[A-Z]:[\\/]+Users[\\/]+(?!<user>)([^\\/\s"\'<>|]+)')


def iter_files() -> list[str]:
    out = subprocess.check_output(
        ["git", "ls-files", "-z"], cwd=ROOT
    )
    return [p.decode("utf-8") for p in out.split(b"\x00") if p]


def main() -> int:
    failures: list[tuple[str, str]] = []
    checked = 0
    for rel in iter_files():
        path = ROOT / rel
        if not path.is_file():
            continue
        data = path.read_bytes()
        if b"\x00" in data[:4096]:
            continue
        if data.startswith((b"\xff\xfe", b"\xfe\xff")):
            text = data.decode("utf-16", errors="replace")
        else:
            try:
                text = data.decode("utf-8")
            except UnicodeDecodeError:
                continue
        checked += 1
        for match in PATTERN.finditer(text):
            lineno = text.count("\n", 0, match.start()) + 1
            failures.append((rel, f"L{lineno}: {match.group(0)}"))
            if len(failures) >= 50:
                break
        if len(failures) >= 50:
            break

    if failures:
        for rel, detail in failures:
            print(f"LOCAL_PATH_HIT {rel} {detail}")
        print(f"CHECK_LOCAL_PATHS_FAIL hits={len(failures)} checked={checked}")
        return 1
    print(f"CHECK_LOCAL_PATHS_PASS files={checked}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

"""教室 kit（cls）导出入口（PIPELINE §6）。

用法：

    blender -b art/src/cls/cls.blend -P art/tools/export_cls.py -- \
        [--out assets/art/models/cls] [--only cls_desk_student_a,...]

默认 --out = assets/art/models/cls。其余逻辑复用 export_kit.py：
每个 collection 一个 glb + 同名 colliders.json；COL_ 盒不进 glb。
"""
from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import export_kit  # noqa: E402


def main() -> int:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--out" not in argv:
        argv = ["--out", os.path.join("assets", "art", "models", "cls")] + argv
    sys.argv = [sys.argv[0], "--"] + argv
    return export_kit.main()


if __name__ == "__main__":
    raise SystemExit(main())

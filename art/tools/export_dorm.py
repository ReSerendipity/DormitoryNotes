"""S05 宿舍 kit 导出器：把 dorm.blend 的 6 个 collection 各导一个 glb + colliders.json。

用法（无头）：

    blender -b art/src/dorm/dorm.blend -P art/tools/export_dorm.py -- \
        --out assets/art/models/dorm [--only dorm_bed_single,...]

复用通用 export_kit.py（单 collection 单 glb / Apply Modifiers / +Y Up / Tangents /
无相机灯 / COL_ -> colliders.json）。默认导出 S05 家具 A 全部 6 件；
床垫与被褥是独立 collection，故独立 glb，便于换季换色。
"""
from __future__ import annotations

import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import export_kit  # noqa: E402

KIT = [
    "dorm_bed_single",
    "dorm_bed_mattress",
    "dorm_bed_quilt",
    "dorm_desk_student",
    "dorm_chair",
    "dorm_nightstand",
    "dorm_wardrobe",
    "dorm_shelf",
    "dorm_props_set",
    "dorm_door_leaf",
    "dorm_door_frame",
]


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Export S05 dorm kit collections.")
    ap.add_argument("--out", required=True, help="输出目录")
    ap.add_argument("--only", default="", help="逗号分隔的 collection 名；留空 = 全部 6 件")
    ap.add_argument("--tex-max", type=int, default=0, help="贴图边长上限（px）；0 = 原图")
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    only = [s.strip() for s in args.only.split(",") if s.strip()] or KIT
    sys.argv = [sys.argv[0], "--", "--out", args.out, "--only", ",".join(only), "--tex-max", str(args.tex_max)]
    return export_kit.main()


if __name__ == "__main__":
    sys.exit(main())

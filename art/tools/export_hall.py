"""S07 水房 + 门厅走廊 kit 导出器：把 hall.blend 的 7 个 collection 各导一个 glb + colliders.json。

用法（无头）：

    blender -b art/src/hall/hall.blend -P art/tools/export_hall.py -- \
        --out assets/art/models/hall [--only hall_faucet,...] [--tex-max 1024]

复用通用 export_kit.py（单 collection 单 glb / Apply Modifiers / +Y Up / Tangents /
无相机灯 / COL_ -> colliders.json）。贴图边长按 PIPELINE §5：
最大边 >1.5 m 的件（水槽/管路/扶手）用 2048，其余 1024。
"""
from __future__ import annotations

import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import export_kit  # noqa: E402

KIT = [
    "hall_sink_trough",
    "hall_faucet",
    "hall_pipe_set",
    "hall_notice_board",
    "hall_mailboxes",
    "hall_fire_hydrant",
    "hall_stair_rail",
]


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Export S07 hall kit collections.")
    ap.add_argument("--out", required=True, help="输出目录")
    ap.add_argument("--only", default="", help="逗号分隔的 collection 名；留空 = 全部 7 件")
    ap.add_argument("--tex-max", type=int, default=0, help="贴图边长上限（px）；0 = 原图")
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    only = [s.strip() for s in args.only.split(",") if s.strip()] or KIT
    sys.argv = [sys.argv[0], "--", "--out", args.out, "--only", ",".join(only), "--tex-max", str(args.tex_max)]
    return export_kit.main()


if __name__ == "__main__":
    sys.exit(main())

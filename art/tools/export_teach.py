"""S09 教学楼外壳 kit 导出器：把 teach.blend 的 6 个 collection 各导一个 glb + colliders.json。

用法（无头）：

    blender -b art/src/teach/teach.blend -P art/tools/export_teach.py -- \
        --out assets/art/models/teach [--only teach_shell_south,...] [--tex-max 2048]

复用通用 export_kit.py（单 collection 单 glb / Apply Modifiers / +Y Up / Tangents /
无相机灯 / COL_ -> colliders.json）。外壳不参与碰撞，collection 内没有 COL_ 盒，
故 colliders.json 的 boxes 为空数组（PIPELINE §7 允许，供 S10 对账）。
"""
from __future__ import annotations

import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import export_kit  # noqa: E402

KIT = [
    "teach_shell_south",
    "teach_shell_east",
    "teach_shell_west",
    "teach_shell_north",
    "teach_slab_edges",
    "teach_canopy",
    "teach_partition",
    "teach_stairs",
    "teach_hall_ceiling",
    "teach_window_module",
    "teach_window_module_open",
    "teach_window_backdrop",
    "teach_window_surround",
    "teach_trim_lintel",
    "teach_trim_belt",
    "teach_pilaster",
    "teach_clock",
    "teach_ac_unit",
    "teach_roof_equip",
]


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Export S09 teaching-shell kit collections.")
    ap.add_argument("--out", required=True, help="输出目录")
    ap.add_argument("--only", default="", help="逗号分隔的 collection 名；留空 = 全部 6 件")
    ap.add_argument("--tex-max", type=int, default=0, help="贴图边长上限（px）；0 = 原图")
    ap.add_argument("--no-tex", action="store_true",
                    help="不把图集烘进 glb：运行期用共享 teach 图集材质覆盖（S24）")
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    only = [s.strip() for s in args.only.split(",") if s.strip()] or KIT
    extra = ["--no-tex"] if args.no_tex else []
    sys.argv = [sys.argv[0], "--", "--out", args.out, "--only", ",".join(only),
                "--tex-max", str(args.tex_max)] + extra
    return export_kit.main()


if __name__ == "__main__":
    raise SystemExit(main())

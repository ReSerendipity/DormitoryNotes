"""S12 图书馆 kit 导出器：把 lib.blend 的 collection 各导一个 glb + colliders.json。

用法（无头）：

    blender -b art/src/lib/lib.blend -P art/tools/export_lib.py -- \
        --out assets/art/models/lib [--only lib_shelf_double,...]

复用通用 export_kit.py（单 collection 单 glb / Apply Modifiers / +Y Up / Tangents /
无相机灯 / COL_ -> colliders.json），本脚本只按 PIPELINE §5 逐件给 --tex-max：
贴图最大边 ≤1.5 m 的件 1024²，>1.5 m 的件 2048²。
"""
from __future__ import annotations

import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
import export_kit  # noqa: E402

# 件名 -> （设计最大边 m, 面数上限 tris）（S12a 七件口径见 prompts/S12-library.md；
# S12b 追加件：椅/台灯 1.2k、门套 1.2k、窗套 1.5k、单面架 1.6k、转角架 2.0k（双拼）、
# 外壳按 PIPELINE §4 建筑单体 40k 内分件：东 8k / 西 6k / 南北各 2k / 板 4k / 雨篷 2k）
KIT = {
    "lib_shelf_double": (2.20, 2200),
    "lib_shelf_wall": (2.00, 1600),
    "lib_counter": (1.84, 1400),
    "lib_table_read": (1.40, 1200),
    "lib_window": (2.40, 1500),
    "lib_door": (4.02, 1400),
    "lib_lamp_pendant": (1.305, 2000),
    "lib_chair_read": (1.07, 1200),
    "lib_shelf_single": (2.00, 1600),
    "lib_shelf_corner": (1.80, 2000),
    "lib_door_frame": (3.90, 1200),
    "lib_window_frame": (2.40, 1500),
    "lib_lamp_desk": (0.49, 1200),
    "lib_shell_east": (14.0, 8000),
    "lib_shell_west": (14.0, 6000),
    "lib_shell_north": (14.0, 2000),
    "lib_shell_south": (14.0, 2000),
    "lib_shell_slab": (15.8, 4000),
    "lib_shell_canopy": (11.2, 2000),
}

TEX_SMALL = 1024
TEX_LARGE = 2048
TEX_THRESHOLD = 1.5


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Export S12 library kit collections.")
    ap.add_argument("--out", required=True, help="输出目录")
    ap.add_argument("--only", default="", help="逗号分隔的 collection 名；留空 = 全部 7 件")
    ap.add_argument("--tex-max", type=int, default=0,
                    help="强制贴图边长上限（覆盖按件自动选择）；0 = 自动")
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    out_dir = os.path.abspath(args.out)
    only = [s.strip() for s in args.only.split(",") if s.strip()]
    names = only or list(KIT)

    by_name = {c.name: c for c in bpy.data.collections}
    missing = [n for n in names if n not in by_name]
    if missing:
        print(f"[error] 没有匹配的 collection：{missing}", file=sys.stderr)
        return 2

    for name in names:
        max_edge, _budget = KIT.get(name, (1.5, 1500))
        tex_max = args.tex_max or (TEX_LARGE if max_edge > TEX_THRESHOLD else TEX_SMALL)
        glb = export_kit.export_one(by_name[name], out_dir, name, tex_max)
        print(f"LIB_EXPORT {name} max_edge={max_edge:.3f} tex_max={tex_max} -> {glb}")
    print(f"DONE exported={len(names)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

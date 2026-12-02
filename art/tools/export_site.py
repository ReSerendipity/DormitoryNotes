"""S13 食堂/门卫 kit 导出器：把 cant.blend / gate.blend 各 collection 导 glb + colliders。

用法（无头）：

    blender -b art/src/cant/cant.blend -P art/tools/export_site.py -- \
        --kit cant --out assets/art/models/cant [--only cant_shell,...]

复用 `export_kit.py`（单 collection 单 glb / Apply Modifiers / +Y Up / Tangents /
无相机灯 / COL_ -> colliders.json），按 PIPELINE §5 逐件给 --tex-max：
贴图最大边 ≤1.5 m 的件 1024²，>1.5 m 的件 2048²。
"""
from __future__ import annotations

import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
import export_kit  # noqa: E402

KIT = {
    # S13 口径：外壳/门卫室/地坪按建筑单体（≤12k / 10k / 3k）；家具按 PIPELINE §4
    "cant_shell": (14.74, 6000),
    "cant_counter": (2.30, 2400),
    "cant_table": (1.20, 1200),
    "cant_bench": (1.20, 900),
    "gate_house": (4.72, 10000),
    "gate_apron": (28.0, 3000),
    "gate_lamp": (0.44, 1000),
    # S15 场地 kit：模块最大边 4m/6m 一律 2048²（PIPELINE §5：>1.5m 用 2048）
    "site_ground_tile": (4.0, 600),
    "site_road_straight": (6.0, 1600),
    "site_road_corner": (9.0, 1200),
    "site_pave_walk": (2.5, 900),
    "site_plaza_slab": (2.0, 600),
    "site_curb": (1.0, 400),
    "site_drain_grate": (0.6, 600),
    # S16 场地小件（props atlas）：纯装饰/标线，预算按 PIPELINE §4 小件档
    "site_wall_seg": (3.0, 1200),
    "site_wall_pillar": (3.0, 800),
    "site_wall_breach": (1.6, 1500),
    "site_hoop": (3.6, 1800),
    "site_goal": (7.44, 1200),
    "site_track_line": (3.0, 300),
    "site_parking_stall": (5.2, 400),
    # S17 市政/湖岸（civic atlas）。三元组第三位是「贴图边长覆盖」：按 PIPELINE §5
    # 默认 >1.5m 用 2048²，但电线的可见截面只有 3.5cm、标线是纯漆面单元，
    # 2048² 纯属浪费（单件 glb 会因此多背 2MB），这三件按 512² 出。
    "site_lake_bank_a": (4.07, 1200),
    "site_lake_bank_b": (4.07, 1200),
    "site_lake_bank_c": (4.07, 1200),
    "site_lake_bed": (29.2, 800),
    # 线索木牌 1.56m 高，最大边压线过 1.5m；牌面细节很少，按 1024² 出就够。
    "site_clue_stake": (1.56, 800, 1024),
    # 散石三变体：最大边 1.12/0.92/0.76m，按 ≤1.5m 口径出 1024²。
    "site_boulder_a": (1.12, 800, 1024),
    "site_boulder_b": (0.92, 800, 1024),
    "site_boulder_c": (0.76, 800, 1024),
    "site_street_lamp": (4.53, 1500),
    "site_utility_pole": (7.0, 1200),
    "site_wire": (18.0, 200, 512),
    "site_road_mark": (0.7, 300, 512),
    "site_road_line": (1.0, 300, 512),
    "site_road_patch": (2.0, 300),
    "site_manhole": (0.84, 400, 1024),
}

TEX_SMALL = 1024
TEX_LARGE = 2048
TEX_THRESHOLD = 1.5


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Export S13 canteen / gatehouse kit.")
    ap.add_argument("--kit", required=True, choices=("cant", "gate", "ground"))
    ap.add_argument("--out", required=True, help="输出目录")
    ap.add_argument("--only", default="", help="逗号分隔的 collection 名")
    ap.add_argument("--tex-max", type=int, default=0, help="强制贴图边长（0 = 按件自动）")
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    out_dir = os.path.abspath(args.out)
    prefix = "site_" if args.kit == "ground" else args.kit + "_"
    names = ([s.strip() for s in args.only.split(",") if s.strip()]
             or [n for n in KIT if n.startswith(prefix)])

    by_name = {c.name: c for c in bpy.data.collections}
    missing = [n for n in names if n not in by_name]
    if missing:
        print(f"[error] 没有匹配的 collection：{missing}", file=sys.stderr)
        return 2

    for name in names:
        spec = KIT[name]
        max_edge, _budget = spec[0], spec[1]
        fixed_tex = spec[2] if len(spec) > 2 else 0
        tex_max = args.tex_max or fixed_tex or (
            TEX_LARGE if max_edge > TEX_THRESHOLD else TEX_SMALL)
        glb = export_kit.export_one(by_name[name], out_dir, name, tex_max)
        print(f"SITE_EXPORT {name} max_edge={max_edge:.2f} tex_max={tex_max} -> {glb}")
    print(f"DONE exported={len(names)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

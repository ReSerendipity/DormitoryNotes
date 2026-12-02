"""S14 植被 kit 导出器：把 veg.blend 各 collection 导 glb。

用法（无头）：

    blender -b art/src/veg/veg.blend -P art/tools/export_veg.py -- --out assets/art/models/veg

复用 `export_kit.py`。贴图一律压到 512²：**glb 里的材质只作占位**，集成时 C# 会把
每个 surface 换成 `GeometryKit.Cc0Nature` 的共享实例（AUD-719/721/722 口径），
真正的 2K 贴图从 `assets/art/models/nature/` 走 res:// 加载。
"""
from __future__ import annotations

import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
import export_kit  # noqa: E402

KIT = {
    "veg_tree_campus_a": 6.4,
    "veg_tree_campus_b": 7.2,
    "veg_tree_pine": 8.0,
    "veg_tree_dead": 5.4,
    "veg_tree_bush": 1.1,
    "veg_rock_a": 1.0,
    "veg_rock_b": 0.8,
    "veg_rock_c": 0.6,
    "veg_flower_card": 0.5,
    "veg_grass_tuft": 0.4,
}


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Export S14 vegetation kit.")
    ap.add_argument("--out", required=True)
    ap.add_argument("--only", default="")
    ap.add_argument("--tex-max", type=int, default=512)
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    out_dir = os.path.abspath(args.out)
    names = ([s.strip() for s in args.only.split(",") if s.strip()] or list(KIT))
    by_name = {c.name: c for c in bpy.data.collections}
    missing = [n for n in names if n not in by_name]
    if missing:
        print(f"[error] 没有匹配的 collection：{missing}", file=sys.stderr)
        return 2

    for name in names:
        glb = export_kit.export_one(by_name[name], out_dir, name, args.tex_max)
        print(f"VEG_EXPORT {name} max_edge={KIT[name]:.2f} -> {glb}")
    print(f"DONE exported={len(names)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

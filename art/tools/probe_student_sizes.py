"""Kenney 学生 FBX 逐件 world 尺寸对比（S08 贴壳适配性）。

    blender -b --factory-startup -P art/tools/probe_student_sizes.py -- <fbx> [...]
"""
from __future__ import annotations

import sys


def main() -> None:
    import bpy  # noqa: PLC0415

    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not argv:
        raise SystemExit("用法: blender -b -P probe_student_sizes.py -- <fbx> [...]")

    for path in argv:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=path)
        print(f"\n=== {path}")
        for obj in sorted(bpy.context.scene.objects, key=lambda o: o.name):
            if obj.type != "MESH":
                continue
            mw = obj.matrix_world
            pts = [mw @ v.co for v in obj.data.vertices]
            xs = [p.x for p in pts]
            ys = [p.y for p in pts]
            zs = [p.z for p in pts]
            tris = sum(max(len(p.vertices) - 2, 0) for p in obj.data.polygons)
            print(f"  {obj.name:10s} tris={tris:4d} "
                  f"size=({max(xs)-min(xs):.4f},{max(ys)-min(ys):.4f},{max(zs)-min(zs):.4f}) "
                  f"center=({(max(xs)+min(xs))/2:.4f},{(max(ys)+min(ys))/2:.4f},"
                  f"{(max(zs)+min(zs))/2:.4f})")


if __name__ == "__main__":
    main()

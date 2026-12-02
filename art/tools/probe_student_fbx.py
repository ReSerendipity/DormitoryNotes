"""Kenney 学生 FBX 骨架/单位/网格勘察（S08）。

无头用法：

    blender -b --factory-startup -P art/tools/probe_student_fbx.py -- <fbx 路径> [...]

打印：场景单位、对象树、Armature 名与骨骼（名/head/tail/parent）、网格件
（名/顶点数/三角数/局部包围盒/材质槽）、动画清单。用于校服贴壳前的口径确认。
"""
from __future__ import annotations

import sys


def main() -> None:
    import bpy  # noqa: PLC0415（仅 Blender 内可用）

    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not argv:
        raise SystemExit("用法: blender -b -P probe_student_fbx.py -- <fbx> [<fbx> ...]")

    for path in argv:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=path)

        scene = bpy.context.scene
        print(f"\n=== {path}")
        print(f"unit_system={scene.unit_settings.system} "
              f"scale_length={scene.unit_settings.scale_length}")

        for obj in scene.objects:
            print(f"OBJ {obj.name!r} type={obj.type} parent={obj.parent.name if obj.parent else None} "
                  f"loc={tuple(round(v, 5) for v in obj.location)} "
                  f"rot={tuple(round(v, 5) for v in obj.rotation_euler)} "
                  f"scale={tuple(round(v, 5) for v in obj.scale)}")
            if obj.type == "ARMATURE":
                arm = obj.data
                print(f"  ARMATURE blades={len(arm.bones)}")
                for bone in arm.bones:
                    head = bone.head_local
                    tail = bone.tail_local
                    print(f"    BONE {bone.name!r} parent={bone.parent.name if bone.parent else None} "
                          f"head=({head.x:.5f},{head.y:.5f},{head.z:.5f}) "
                          f"tail=({tail.x:.5f},{tail.y:.5f},{tail.z:.5f}) "
                          f"roll={bone.roll:.5f}")
            elif obj.type == "MESH":
                mesh = obj.data
                tris = sum(max(len(p.vertices) - 2, 0) for p in mesh.polygons)
                xs = [v.co.x for v in mesh.vertices]
                ys = [v.co.y for v in mesh.vertices]
                zs = [v.co.z for v in mesh.vertices]
                mats = [m.name if m else None for m in mesh.materials]
                groups = sorted({g.name for v in mesh.vertices for g in v.groups}) if obj.vertex_groups else []
                mods = [(m.name, m.type) for m in obj.modifiers]
                print(f"  MESH verts={len(mesh.vertices)} tris={tris} "
                      f"bbox_local=({min(xs):.5f},{min(ys):.5f},{min(zs):.5f})"
                      f"..({max(xs):.5f},{max(ys):.5f},{max(zs):.5f})")
                print(f"       materials={mats} vertex_groups={groups[:20]} modifiers={mods}")
                if mesh.uv_layers:
                    print(f"       uv_layers={[l.name for l in mesh.uv_layers]}")

        for anim in bpy.data.actions:
            print(f"ACTION {anim.name!r} frames={anim.frame_range[0]:.0f}"
                  f"..{anim.frame_range[1]:.0f} fcurves={len(anim.fcurves)}")


if __name__ == "__main__":
    main()

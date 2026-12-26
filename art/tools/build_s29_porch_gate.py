"""S29：南门石作 + 教学楼二/三号门廊（纯视觉固定件）。

把 `CampusSpike` 里两组无审计/路径依赖的盒体收成两件 GLB：

- `site_south_gate_stone.glb`：左门柱柱帽/柱础 + 右侧名碑压顶/碑座，共 4 个 mesh。
  局部坐标相对南门原点 (0, 0, 0)，运行时整组落到 campus；节点名保持
  `SouthGate_PostL_Cap` / `SouthGate_PostL_Base` / `SouthGate_NameCap` /
  `SouthGate_NameBase`（layer 32 冷天光隔离按这些节点设置）。
- `teach_porch_trim.glb`：二/三号教学楼门廊的柱础 6 + 柱帽 6 + 门廊屋顶 2 +
  楼名匾背板 2，共 16 个 mesh。坐标为 campus 世界坐标（与 S26 立面件一致），
  运行时整组落到原点；节点名保持 `ColBase_<index>_<p>` /
  `ColCap_<index>_<p>` / `PorchRoof_<index>` / `NamePlaque_TB<index>`。

坐标：Godot (X, Y, Z) → Blender (X, -Z, Y)。两件都只带一个占位材质，
导出走 `--no-tex`，运行期按 mesh 名换回原有共享 Solid / 贴图材质。

用法：
    blender -b --factory-startup -P art/tools/build_s29_porch_gate.py -- \
        --out art/src/site/site_s29_porch_gate.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy
from mathutils import Vector


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S29 gate stone + porch trim kit.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    return mat


def add_box(name: str, size, center, mat, coll, bevel: float = 0.0,
            segments: int = 1) -> bpy.types.Object:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if bevel > 0.0005:
        mod = ob.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = "ANGLE"
        mod.angle_limit = 0.7853981634
        bpy.ops.object.select_all(action="DESELECT")
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def new_collection(scene: bpy.types.Scene, name: str) -> bpy.types.Collection:
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


def join_boxes(parts, name: str, mesh_data_name: str,
               coll: bpy.types.Collection) -> bpy.types.Object:
    """把同一件的若干盒体合并成单 mesh，并保持原 GLB 的 mesh 数据名（Cube*）。"""
    bpy.ops.object.select_all(action="DESELECT")
    for ob in parts:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = name
    ob.data.name = mesh_data_name
    return ob


def build_gate_stone(scene: bpy.types.Scene) -> None:
    """V5b：4 件扁盒柱础/柱帽 → 叠级 plinth + 柱帽下沿线脚 + 上口滴水线。

    各件最大外沿逐值不变（2.02 / 2.18 / 1.05 / 1.10），高度区间不变；
    节点名与 mesh 数据名（Cube / Cube.001 / Cube.002 / Cube.003）保持旧值。
    """
    coll = new_collection(scene, "site_south_gate_stone")
    cap = make_material("SouthGateCapStone", (0.43, 0.44, 0.45))
    granite = make_material("SouthGateGranite", (0.47, 0.48, 0.49))

    def tier(name, size, center, mat, bevel=0.010, segments=2):
        return add_box(name, size, center, mat, coll, bevel=bevel,
                       segments=segments)

    # 左柱柱帽 1.10×0.22×1.10 @ y 3.30..3.52：下沿 -> 内收 -> 上口滴水线
    join_boxes([
        tier("cap_low", (1.10, 0.07, 1.10), (-8.0, 3.335, 1.5), cap),
        tier("cap_inset", (0.98, 0.08, 0.98), (-8.0, 3.410, 1.5), cap),
        tier("cap_drip", (1.10, 0.07, 1.10), (-8.0, 3.485, 1.5), cap),
    ], "SouthGate_PostL_Cap", "Cube", coll)

    # 左柱柱础 1.05×0.34×1.05 @ y 0..0.34：三级叠级
    join_boxes([
        tier("base_low", (1.05, 0.10, 1.05), (-8.0, 0.05, 1.5), cap),
        tier("base_mid", (0.95, 0.14, 0.95), (-8.0, 0.17, 1.5), cap),
        tier("base_top", (1.05, 0.10, 1.05), (-8.0, 0.29, 1.5), cap),
    ], "SouthGate_PostL_Base", "Cube.001", coll)

    # 名碑压顶 2.18×0.24×2.18 @ y 4.90..5.14：下沿线脚 -> 内收 -> 上口滴水线
    join_boxes([
        tier("namecap_low", (2.18, 0.08, 2.18), (6.20, 4.94, 0.0), granite),
        tier("namecap_inset", (2.04, 0.10, 2.04), (6.20, 5.03, 0.0), granite),
        tier("namecap_drip", (2.18, 0.06, 2.18), (6.20, 5.11, 0.0), granite),
    ], "SouthGate_NameCap", "Cube.002", coll)

    # 名碑底座 2.02×0.42×2.02 @ y 0..0.42：三级叠级
    join_boxes([
        tier("namebase_low", (2.02, 0.12, 2.02), (6.20, 0.06, 0.0), granite),
        tier("namebase_mid", (1.90, 0.16, 1.90), (6.20, 0.20, 0.0), granite),
        tier("namebase_top", (2.02, 0.14, 2.02), (6.20, 0.35, 0.0), granite),
    ], "SouthGate_NameBase", "Cube.003", coll)

def build_porch(scene: bpy.types.Scene, index: int, size_x: float,
                base_x: float, base_z: float) -> None:
    coll = bpy.data.collections.get("teach_porch_trim")
    if coll is None:
        coll = new_collection(scene, "teach_porch_trim")
    dark = bpy.data.materials.get("DoorDark") or make_material("DoorDark", (0.03, 0.03, 0.04))
    roof = bpy.data.materials.get(f"TBRoof{index}") or make_material(
        f"TBRoof{index}", (0.34, 0.17, 0.12))
    board = bpy.data.materials.get("BoardFrame") or make_material("BoardFrame", (0.30, 0.25, 0.18))

    # BuildingWithDoor 正面 z = base_z + size.Z/2 = -68.5；门廊中心再 +1.4。
    porch_z = base_z + 11.0 / 2.0 + 1.4  # -67.1
    for p in (-1, 0, 1):
        px = base_x + p * (size_x / 4.0)
        add_box(f"ColBase_{index}_{p}", (0.72, 0.34, 0.72),
                (px, 0.17, porch_z), dark, coll)
        add_box(f"ColCap_{index}_{p}", (0.65, 0.18, 0.65),
                (px, 4.13, porch_z), dark, coll)
    add_box(f"PorchRoof_{index}", (size_x * 0.72, 0.35, 3.0),
            (base_x, 4.4, porch_z), roof, coll)
    add_box(f"NamePlaque_TB{index}", (2.1, 0.85, 0.06),
            (base_x, 5.6, base_z + 11.0 / 2.0 + 0.40), board, coll)


def print_stats(scene: bpy.types.Scene, name: str) -> None:
    coll = bpy.data.collections[name]
    total_v = sum(len(o.data.vertices) for o in coll.objects)
    total_t = sum(len(o.data.loop_triangles) for o in coll.objects)
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for ob in coll.objects:
        for corner in ob.bound_box:
            w = ob.matrix_world @ Vector(corner)
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    print(f"S29_PROP {name} meshes={len(coll.objects)} verts={total_v} tris={total_t} "
          f"aabb_min=({lo.x:.3f},{lo.y:.3f},{lo.z:.3f}) "
          f"aabb_max=({hi.x:.3f},{hi.y:.3f},{hi.z:.3f})")


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    build_gate_stone(scene)
    build_porch(scene, 2, 13.0, -14.0, -74.0)
    build_porch(scene, 3, 16.0, -40.0, -74.0)
    for name in ("site_south_gate_stone", "teach_porch_trim"):
        print_stats(scene, name)

    # V5b：把南门石作的 mesh 数据名钉回旧值（Cube / Cube.001 / .002 / .003）。
    # 先给全文件网格换唯一占位名腾位，再赋值，最后还原其余网格旧名。
    old_names = {me: me.name for me in bpy.data.meshes}
    for i, me in enumerate(bpy.data.meshes):
        me.name = f"__v5b_free_{i}"
    stone_targets = {"SouthGate_PostL_Cap": "Cube",
                     "SouthGate_PostL_Base": "Cube.001",
                     "SouthGate_NameCap": "Cube.002",
                     "SouthGate_NameBase": "Cube.003"}
    for ob in bpy.data.collections["site_south_gate_stone"].objects:
        ob.data.name = stone_targets[ob.name]
    for me, nm in old_names.items():
        if me.name.startswith("__v5b_free_"):
            me.name = nm

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S29_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

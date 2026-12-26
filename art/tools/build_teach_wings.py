"""S26：教学楼两翼静态立面（墙体/线脚/窗框/窗台/空调/连桥）单件 kit。

`CampusSpike.BuildTeachingFacadeProps` 里两翼的静态不透明盒体收进一件 GLB；窗玻璃
（依赖 `WindowGlass` shader 的 BoxMesh 面 UV）与夜景亮窗 `WGlowT_W*` 仍留代码。

- 全部轴对齐、无旋转，尺寸/中心逐值照抄代码；
- 按 8 种既有共享材质分组合并，mesh 名 = 材质名，运行期按名换回同一 `Material` 实例
  （AUD-541：墙/框/铁件都必须是 GeometryKit 共享实例）；
- pivot = 世界原点，glb 内坐标即校园世界坐标（Godot X/Y/Z ↔ Blender X/-Z/Y）。

用法：
    blender -b --factory-startup -P art/tools/build_teach_wings.py -- \
        --out art/src/teach/teach_wings.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy
from mathutils import Vector

MATS = {
    "Vis_WingWall": (0.560, 0.590, 0.600),
    "Vis_WingBand": (0.800, 0.780, 0.720),
    "Vis_WingFrame": (0.820, 0.810, 0.770),
    "Vis_WingAc": (0.660, 0.670, 0.660),
    "Vis_WingSeam": (0.455, 0.445, 0.425),
    "Vis_WingSill": (0.790, 0.780, 0.745),
    "Vis_WingPier": (0.700, 0.706, 0.696),
    "Vis_TeachLinkDeck": (0.640, 0.620, 0.585),
}

WING_Y = [2.35, 5.55, 8.75, 11.70]
BAND_Y = [3.40, 6.60, 9.80]
LEFT_X = [-40.6, -38.3, -36.0, -33.7, -31.4, -29.1, -26.8]
RIGHT_X = [0.8, 3.1, 5.4, 7.7, 10.0, 12.3, 14.6]


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build S26 teach wing facade kit.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 1.0
    bsdf.inputs["Metallic"].default_value = 0.0
    return mat


def add_box(name: str, size, center, mat) -> bpy.types.Object:
    # Godot (X, Y, Z) -> Blender (X, -Z, Y)
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=True)
    ob.data.materials.append(mat)
    return ob


def specs():
    """按 CampusSpike.BuildTeachingFacadeProps 的 wing 循环逐值展开。"""
    out = []

    def box(mat, size, center):
        out.append((mat, tuple(size), tuple(center)))

    def wing(tag, center, width, height, front_z, window_x):
        cx, cy, cz = center
        # 墙体
        box("Vis_WingWall", (width, height, 12.0), (cx, cy, cz))
        # 女儿墙压顶
        box("Vis_WingBand", (width + 0.36, 0.34, 0.46), (cx, height + 0.15, front_z - 0.04))
        # 三道腰线
        for by in BAND_Y:
            box("Vis_WingBand", (width, 0.16, 0.18), (cx, by, front_z + 0.03))
        # 窗间壁柱
        for i in range(1, len(window_x)):
            sx = (window_x[i - 1] + window_x[i]) * 0.5
            box("Vis_WingPier", (0.36, height, 0.16), (sx, cy, front_z + 0.03))
        # 窗：四根框条 + 玻璃
        for wy in WING_Y:
            for wx in window_x:
                box("Vis_WingFrame", (0.10, 1.62, 0.05), (wx - 0.71, wy, front_z + 0.06))
                box("Vis_WingFrame", (0.10, 1.62, 0.05), (wx + 0.71, wy, front_z + 0.06))
                box("Vis_WingFrame", (1.52, 0.10, 0.05), (wx, wy + 0.76, front_z + 0.06))
                box("Vis_WingFrame", (1.52, 0.10, 0.05), (wx, wy - 0.76, front_z + 0.06))
        # 窗台条 + 窗下暗缝
        for wy in WING_Y:
            for wx in window_x:
                box("Vis_WingSill", (1.66, 0.07, 0.16), (wx, wy - 0.845, front_z + 0.10))
                box("Vis_WingSeam", (1.34, 0.09, 0.05), (wx, wy - 0.925, front_z + 0.045))
        # 外端壁柱
        outer_x = cx - width * 0.5 + 0.30 if cx < 0 else cx + width * 0.5 - 0.30
        box("Vis_WingPier", (0.60, height, 0.24), (outer_x, cy, front_z + 0.04))
        # 空调外机（每隔一樘）
        for i in range(0, len(window_x), 2):
            box("Vis_WingAc", (0.78, 0.52, 0.30), (window_x[i], WING_Y[0] - 1.06, front_z + 0.12))

    wing("L", (-34.0, 6.5, -66.0), 16.0, 13.0, -60.0, LEFT_X)
    wing("R", (7.8, 6.5, -60.4), 16.0, 13.0, -54.4, RIGHT_X)

    # 左翼东侧山墙：三道侧向线脚 + 3 列×4 层侧窗
    for by in BAND_Y:
        box("Vis_WingBand", (0.20, 0.16, 12.0), (-25.96, by, -66.0))
    for wy in WING_Y:
        for wz in (-69.0, -65.5, -62.0):
            box("Vis_WingFrame", (0.05, 1.62, 1.52), (-25.972, wy, wz))

    # 右翼 2F 连桥
    box("Vis_TeachLinkDeck", (2.60, 0.26, 2.80), (-1.10, 3.07, -55.40))
    box("Vis_WingSeam", (2.56, 0.05, 2.76), (-1.10, 2.925, -55.40))
    for lx in (-2.28, 0.08):
        box("Vis_TeachLinkDeck", (0.16, 1.26, 2.70), (lx, 3.83, -55.35))
    box("Vis_WingFrame", (2.36, 0.08, 0.05), (-1.10, 4.40, -53.895))
    box("Vis_WingFrame", (2.36, 0.08, 0.05), (-1.10, 3.26, -53.895))
    for lx in (-2.20, -1.10, 0.00):
        box("Vis_WingFrame", (0.08, 1.06, 0.05), (lx, 3.83, -53.895))
    box("Vis_TeachLinkDeck", (2.90, 0.22, 3.00), (-1.10, 4.55, -55.40))
    box("Vis_WingSeam", (2.90, 0.035, 3.00), (-1.10, 4.425, -55.40))

    # ------------------------------------------------------------------
    # V2a: right-wing east gable blank-wall treatment.
    # East face plane of the right wing wall box is x = 15.80. The kit has
    # windows on the south face and a treated gable on the left wing, but the
    # right wing east gable (facing the dorm plaza, camera 09) was a bare slab.
    # Add building / function / life layers using only the 8 existing kit
    # materials, so mesh names, surface count, images=0 and colliders stay
    # unchanged (no new draw call).
    # ------------------------------------------------------------------
    E = 15.80

    def face_box(mat, thick, protrude, sy, sz, cy, cz):
        # Box embedded 0.05 into the wall, protruding `protrude` past x=E.
        cx = E + protrude - thick * 0.5
        box(mat, (thick, sy, sz), (cx, cy, cz))

    # Building layer: plinth, belt courses, parapet cap, corner pilasters,
    # vertical reveal seams between the new window bays.
    face_box("Vis_WingBand", 0.24, 0.14, 0.70, 12.20, 0.35, -60.4)
    for by in BAND_Y:
        face_box("Vis_WingBand", 0.18, 0.10, 0.16, 12.16, by, -60.4)
    face_box("Vis_WingBand", 0.34, 0.20, 0.34, 12.36, 13.17, -60.4)
    for pz in (-66.15, -54.65):
        face_box("Vis_WingPier", 0.26, 0.16, 12.98, 0.40, 6.49, pz)
    for rz in (-63.5, -60.0):
        face_box("Vis_WingSeam", 0.08, 0.04, 10.80, 0.10, 7.60, rz)

    # Function layer: two window columns (4 floors each) with jambs, head/sill
    # bars, lintel, sill, dark pane and under-sill seam.
    for wz in (-64.9, -62.1):
        for wy in WING_Y:
            face_box("Vis_WingFrame", 0.16, 0.10, 1.62, 0.10, wy, wz - 0.71)
            face_box("Vis_WingFrame", 0.16, 0.10, 1.62, 0.10, wy, wz + 0.71)
            face_box("Vis_WingFrame", 0.16, 0.10, 0.10, 1.52, wy + 0.76, wz)
            face_box("Vis_WingFrame", 0.16, 0.10, 0.10, 1.52, wy - 0.76, wz)
            face_box("Vis_WingFrame", 0.20, 0.14, 0.14, 1.72, wy + 0.86, wz)
            face_box("Vis_WingSill", 0.22, 0.16, 0.07, 1.68, wy - 0.845, wz)
            face_box("Vis_WingSeam", 0.06, 0.04, 1.40, 1.30, wy, wz)
            face_box("Vis_WingSeam", 0.10, 0.05, 0.09, 1.34, wy - 0.935, wz)

    # Rain downpipe near the north corner: pipe, hopper, outlet, 3 clamps.
    face_box("Vis_WingAc", 0.14, 0.12, 12.60, 0.14, 6.50, -65.80)
    face_box("Vis_WingAc", 0.24, 0.20, 0.24, 0.24, 12.95, -65.80)
    face_box("Vis_WingAc", 0.20, 0.16, 0.20, 0.30, 0.10, -65.80)
    for cy in (2.80, 6.50, 10.20):
        face_box("Vis_WingAc", 0.22, 0.14, 0.08, 0.22, cy, -65.80)

    # Louver near the south end of the visible band.
    face_box("Vis_WingFrame", 0.16, 0.10, 1.00, 1.00, 1.25, -60.70)
    for k in range(6):
        face_box("Vis_WingAc", 0.10, 0.06, 0.08, 0.84, 0.85 + k * 0.16, -60.70)

    # AC unit under the second window column.
    face_box("Vis_WingPier", 0.30, 0.14, 0.10, 0.90, 1.62, -62.10)
    face_box("Vis_WingAc", 0.34, 0.20, 0.52, 0.78, 1.29, -62.10)

    # Distribution box + conduit on the south half.
    face_box("Vis_WingAc", 0.30, 0.16, 0.70, 0.50, 1.40, -58.00)
    face_box("Vis_WingAc", 0.10, 0.08, 2.00, 0.10, 2.90, -58.00)

    # Life layer: poster board (frame/panel/header/legs) + wall sign.
    face_box("Vis_WingFrame", 0.10, 0.06, 1.10, 1.10, 0.95, -63.50)
    face_box("Vis_WingSeam", 0.10, 0.075, 0.94, 0.94, 0.95, -63.50)
    face_box("Vis_WingBand", 0.12, 0.08, 0.12, 1.20, 1.58, -63.50)
    for lz in (-63.90, -63.10):
        face_box("Vis_WingPier", 0.10, 0.05, 0.42, 0.10, 0.21, lz)
    face_box("Vis_WingFrame", 0.10, 0.06, 0.60, 1.00, 2.20, -60.70)
    face_box("Vis_WingSeam", 0.10, 0.08, 0.48, 0.88, 2.20, -60.70)
    return out


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("teach_wing_facade")
    scene.collection.children.link(coll)

    mats = {name: make_material(name, rgb) for name, rgb in MATS.items()}
    by_mat: dict[str, list[bpy.types.Object]] = {name: [] for name in MATS}
    all_specs = specs()
    for i, (mat_name, size, center) in enumerate(all_specs):
        ob = add_box(f"Wing_{i:03d}", size, center, mats[mat_name])
        for c in list(ob.users_collection):
            c.objects.unlink(ob)
        coll.objects.link(ob)
        by_mat[mat_name].append(ob)

    # 同材质合并成一个 mesh，mesh 名 = 材质名（运行期按名换共享材质）
    for mat_name, obs in by_mat.items():
        if not obs:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for ob in obs:
            ob.select_set(True)
        bpy.context.view_layer.objects.active = obs[0]
        bpy.ops.object.join()
        joined = bpy.context.object
        joined.name = mat_name
        joined.data.name = mat_name + "_mesh"

    total_v = sum(len(o.data.vertices) for o in coll.objects)
    total_t = sum(len(o.data.loop_triangles) for o in coll.objects)
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for ob in coll.objects:
        for corner in ob.bound_box:
            w = ob.matrix_world @ Vector(corner)
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    # Blender (x, -z, y) -> Godot (x, y, z)
    print(f"S26_WING boxes={len(all_specs)} meshes={len(coll.objects)} verts={total_v} tris={total_t} "
          f"aabb_min=({lo.x:.3f},{lo.z:.3f},{-hi.y:.3f}) "
          f"aabb_max=({hi.x:.3f},{hi.z:.3f},{-lo.y:.3f})")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S26_WING_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

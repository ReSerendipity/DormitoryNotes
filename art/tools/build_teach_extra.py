"""S24/V2b：教学楼南立面「中央竖向体块 + 底层入口层次」套件。

V2b（2026-12-25）在 S24 原 16 处盒体基础上重做：
- 原「中央白块」= Vis_TeachTowerStone 的 8 个平白板（4 条 1.46m 高通长横带 +
  顶部两条短带 + 基座/顶带/压顶），从 06 机位看像补丁。V2b 把它改成有层次的
  竖向钟塔构图：通高壁柱（与既有浅石壁柱对位）+ 4 道双层阶挑檐（层间线脚）+
  时钟两侧「窗间带」边框 + 钟体上下压带；白色退成线脚/边框，不再整块死板。
- 底层入口补层次：门洞壁柱、校名牌底板/边框/支架、门厅导视牌、雨棚下壁灯、
  挂墙电缆槽+电箱、通高落水管+雨水斗（纯造型，无碰撞/无灯光/无贴图）。

硬约束（本批实测得出）：dc 预算贴顶（红线 699、V2a 697–698），而 Godot 会把
「mesh AABB 胀出旧边界」的实例多画一次（阴影/视锥重纳入）。因此 V2b 所有新增件
**必须落在所并入 mesh 的旧 AABB 内**——本文件把全部新件并入 Vis_TeachTowerStone
（旧盒 x[-18.45,-9.55]·y[1.13,16.55]·z[-54.2,-53.66]），其余 5 个 mesh 保持 S24
原样；门洞壁柱下段（y<1.15）并入 Vis_TeachBrickBase（旧盒含 y[0,1.15]·z[-54,-53.7]）。
这样 6 个 mesh 的 AABB 全部不膨胀，dc 净增 0（实测 --p22-perf 与改造前同档）。
代价（如实）：新增件无法再用深灰/混凝土色（那会撑大 ParapetShadow/Concrete 的
AABB），只能与宿主同色（浅石/砖红），靠凹凸投影出层次。

坐标：glb 内坐标即校园世界坐标（pivot=世界原点，Godot X/Y/Z ↔ Blender X/-Z/Y）。
用法：
    blender -b --factory-startup -P art/tools/build_teach_extra.py -- \
        --out art/src/teach/teach_extra.blend
"""
from __future__ import annotations

import argparse
import os
import sys

import bpy
from mathutils import Vector

MATS = {
    "Vis_TeachParapet": (0.80, 0.78, 0.72),
    "Vis_TeachParapetShadow": (0.30, 0.29, 0.275),
    "Vis_TeachBrickBase": (0.405, 0.235, 0.185),
    "Vis_TeachTowerStone": (0.800, 0.785, 0.745),
    "Vis_TeachConcrete": (0.62, 0.60, 0.565),
    "Vis_TeachAntennaIron": (0.12, 0.115, 0.105),
}

# ── 平面常量（世界坐标 m，取自 CampusSpike.cs / build_teach.py）────────────
XC = -14.0                      # 中央体块中心（门洞/钟面中心）
ZX0, ZX1 = -18.45, -9.55        # 中央 3 开间范围（8.9m）
ROWS_BOTTOM = (1.6, 4.7, 7.8, 10.9, 14.0)   # 各层窗洞下沿


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build V2b teach facade center kit.")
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


def add_box(by_mat, mats, name, center, size, mat_name):
    cx, cy, cz = center
    sx, sy, sz = size
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(cx, -cz, cy))
    ob = bpy.context.object
    ob.name = name
    ob.scale = (sx, sz, sy)
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=True)
    ob.data.materials.append(mats[mat_name])
    by_mat[mat_name].append(ob)
    return ob


def add_cyl(by_mat, mats, name, center, radius, height, mat_name, verts=12):
    cx, cy, cz = center
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=height,
                                        location=(cx, -cz, cy))
    ob = bpy.context.object
    ob.name = name
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=True)
    ob.data.materials.append(mats[mat_name])
    by_mat[mat_name].append(ob)
    return ob


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("teach_facade_extra")
    scene.collection.children.link(coll)

    mats = {name: make_material(name, rgb) for name, rgb in MATS.items()}
    by_mat: dict[str, list[bpy.types.Object]] = {name: [] for name in MATS}
    seq = [0]

    def box(mat_name, center, size):
        seq[0] += 1
        ob = add_box(by_mat, mats, f"V2b_{seq[0]:03d}", center, size, mat_name)
        for c in list(ob.users_collection):
            c.objects.unlink(ob)
        coll.objects.link(ob)

    def cyl(mat_name, center, radius, height):
        seq[0] += 1
        ob = add_cyl(by_mat, mats, f"V2b_{seq[0]:03d}", center, radius, height, mat_name)
        for c in list(ob.users_collection):
            c.objects.unlink(ob)
        coll.objects.link(ob)

    zw = ZX1 - ZX0  # 8.9

    # ── 0) S24 原有件（逐值保留；除 BrickBase 追加门洞壁柱下段）────────────
    box("Vis_TeachParapet", (-14.0, 16.37, -53.95), (24.4, 0.34, 0.50))
    box("Vis_TeachParapetShadow", (-14.0, 16.185, -53.95), (24.4, 0.035, 0.50))
    box("Vis_TeachBrickBase", (-20.5, 0.575, -53.85), (11.0, 1.15, 0.30))
    box("Vis_TeachBrickBase", (-7.5, 0.575, -53.85), (11.0, 1.15, 0.30))
    box("Vis_TeachConcrete", (-14.0, 2.80, -51.92), (8.6, 0.30, 0.16))
    box("Vis_TeachAntennaIron", (-14.0, 22.0, -54.0), (0.07, 3.6, 0.07))
    box("Vis_TeachAntennaIron", (-14.0, 22.6, -54.0), (1.30, 0.05, 0.05))
    box("Vis_TeachAntennaIron", (-14.0, 23.8, -54.0), (0.10, 0.10, 0.10))

    # ── 1) Vis_TeachTowerStone：竖向钟塔构图（取代原 8 块平板）─────────────
    # 基座带（压在砖勒脚顶 1.15 上）
    box("Vis_TeachTowerStone", (XC, 1.32, -53.92), (zw, 0.34, 0.16))
    # 4 道双层阶挑檐（层间线脚，贴窗洞上沿；主挑檐 + 次级线脚）
    for L in ROWS_BOTTOM[1:]:
        box("Vis_TeachTowerStone", (XC, L - 0.08, -53.92), (zw, 0.16, 0.16))
        box("Vis_TeachTowerStone", (XC, L - 0.24, -53.96), (zw, 0.12, 0.08))
    # 顶层窗上带 + 压顶
    box("Vis_TeachTowerStone", (XC, 15.72, -53.92), (zw, 0.24, 0.16))
    box("Vis_TeachTowerStone", (XC, 15.98, -53.90), (zw, 0.20, 0.20))
    # 通高壁柱（左右收边，与既有浅石壁柱对位但不共面）
    box("Vis_TeachTowerStone", (-18.30, 8.515, -53.90), (0.30, 14.73, 0.20))
    box("Vis_TeachTowerStone", (-9.70, 8.515, -53.90), (0.30, 14.73, 0.20))
    # 外侧竖向韵律条（壁柱与窗缘之间的墙垛，通高；避开窗洞）
    box("Vis_TeachTowerStone", (-17.97, 8.515, -53.91), (0.24, 14.73, 0.18))
    box("Vis_TeachTowerStone", (-10.15, 8.515, -53.91), (0.24, 14.73, 0.18))
    # 时钟两侧「窗间带」边框（位于 4/5 层窗洞之间，不遮窗；中空见墙）
    for bx in (-17.075, -10.925):
        box("Vis_TeachTowerStone", (bx - 0.995, 13.25, -53.90), (0.16, 1.46, 0.20))
        box("Vis_TeachTowerStone", (bx + 0.995, 13.25, -53.90), (0.16, 1.46, 0.20))
        box("Vis_TeachTowerStone", (bx, 13.90, -53.90), (1.83, 0.16, 0.20))
        box("Vis_TeachTowerStone", (bx, 12.60, -53.90), (1.83, 0.16, 0.20))
    # 钟体上/下压带（与侧带合成时钟围框）
    box("Vis_TeachTowerStone", (XC, 11.70, -53.90), (4.00, 0.20, 0.20))
    box("Vis_TeachTowerStone", (XC, 15.55, -53.90), (4.00, 0.10, 0.20))

    # ── 2) Vis_TeachTowerStone：底层入口层次（全部收在旧 AABB 内）──────────
    # 门洞壁柱上段（下段见 BrickBase）
    box("Vis_TeachTowerStone", (-14.675, 1.80, -53.93), (0.15, 1.30, 0.14))
    box("Vis_TeachTowerStone", (-13.325, 1.80, -53.93), (0.15, 1.30, 0.14))
    # 校名牌底板 + 边框 + 支架
    box("Vis_TeachTowerStone", (XC, 3.575, -53.985), (2.84, 1.25, 0.03))
    box("Vis_TeachTowerStone", (XC, 4.11, -53.965), (2.80, 0.10, 0.05))
    box("Vis_TeachTowerStone", (XC, 3.04, -53.965), (2.80, 0.10, 0.05))
    box("Vis_TeachTowerStone", (-15.33, 3.575, -53.965), (0.10, 1.17, 0.05))
    box("Vis_TeachTowerStone", (-12.67, 3.575, -53.965), (0.10, 1.17, 0.05))
    box("Vis_TeachTowerStone", (-14.6, 2.83, -53.92), (0.12, 0.30, 0.10))
    box("Vis_TeachTowerStone", (-13.4, 2.83, -53.92), (0.12, 0.30, 0.10))
    # 门厅导视牌（贴墙，门楣上方）
    box("Vis_TeachTowerStone", (XC, 2.54, -53.94), (2.40, 0.24, 0.12))
    box("Vis_TeachTowerStone", (XC, 2.665, -53.90), (2.48, 0.07, 0.08))
    box("Vis_TeachTowerStone", (XC, 2.415, -53.90), (2.48, 0.07, 0.08))
    box("Vis_TeachTowerStone", (-15.205, 2.54, -53.90), (0.07, 0.32, 0.08))
    box("Vis_TeachTowerStone", (-12.795, 2.54, -53.90), (0.07, 0.32, 0.08))
    # 雨棚下壁灯 ×2
    for lx in (-16.6, -11.4):
        box("Vis_TeachTowerStone", (lx, 2.72, -53.85), (0.24, 0.14, 0.30))
        box("Vis_TeachTowerStone", (lx, 2.645, -53.71), (0.18, 0.03, 0.24))
    # 挂墙电缆槽 + 电箱
    box("Vis_TeachTowerStone", (-15.10, 1.74, -53.91), (0.16, 1.12, 0.10))
    box("Vis_TeachTowerStone", (-15.10, 1.32, -53.90), (0.22, 0.30, 0.12))
    # 通高落水管 + 雨水斗（左右壁柱面，纯造型；下端截到 y=1.15 不落地）
    for px in (-18.34, -9.66):
        cyl("Vis_TeachTowerStone", (px, 8.425, -53.85), 0.05, 14.55)
        box("Vis_TeachTowerStone", (px, 15.72, -53.85), (0.18, 0.26, 0.18))
        box("Vis_TeachTowerStone", (px, 1.20, -53.85), (0.12, 0.10, 0.12))

    # ── 3) Vis_TeachBrickBase：门洞壁柱下段（砖石基座，旧盒内）────────────
    box("Vis_TeachBrickBase", (-14.675, 0.575, -53.93), (0.15, 1.15, 0.14))
    box("Vis_TeachBrickBase", (-13.325, 0.575, -53.93), (0.15, 1.15, 0.14))

    # 同材质合并成一个 mesh，mesh 名 = 材质名（运行期按名换共享 Solid）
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
    per_mesh = {o.name: len(o.data.loop_triangles) for o in coll.objects}
    print("V2B_EXTRA meshes=%d verts=%d tris=%d "
          "aabb_min=(%.3f,%.3f,%.3f) aabb_max=(%.3f,%.3f,%.3f)"
          % (len(coll.objects), total_v, total_t, lo.x, lo.y, lo.z, hi.x, hi.y, hi.z))
    print("V2B_EXTRA_PER_MESH " + " ".join(f"{k}={v}" for k, v in sorted(per_mesh.items())))

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("V2B_EXTRA_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

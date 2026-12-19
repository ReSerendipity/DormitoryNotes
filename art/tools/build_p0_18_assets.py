"""P0-18 / T7 场景资产：把 2026-12-15/16 新增的 85 处 GeometryKit.Box 收进 GLB。

来源：`src/CampusSpike.cs` 的下列方法（数值逐项照抄，节点名逐字保留，
碰撞 `*_Body` / `StaticBox` 仍由运行期代码提供）：
- BuildGatehouseFurniture  -> site_gatehouse_furniture (12 mesh)
- Build404Door            -> dorm_404_door (5 mesh)
- BuildDormSuppliesStation-> dorm_supplies_station (11 mesh；被褥卷/绳箍仍为代码圆柱/环)
- BuildDormUpperFloors    -> dorm_upper_floors (10 mesh：3F/4F 楼板 + 梯顶平台)
- BuildDorm4FCorridorDetails -> dorm_4f_corridor_details (11 mesh)
- BuildDormFlight         -> dorm_stair_flight (13 mesh：11 踏步 + 2 栏板，局部 y 相对层底)
- BuildClinic             -> site_clinic (21 mesh)
- BuildBroadcastRoom      -> site_broadcast_room (22 mesh)
- BuildTeachersOffice     -> site_teachers_office (21 mesh)
- BuildComfortItems       -> prop_comfort_{photo,letter,ticket,amulet} (4 单 mesh)

坐标/朝向：Godot (x, y, z) -> Blender (x, -z, y)；只应用旋转/缩放，**保留 location**
（P1a 读 Dorm3F_Slab_N.Position.Y / Dorm404_DoorPanel.Position.Y /
DormSupplies_Desk_0_Top 等局部坐标，必须落在 glTF 节点 translation 上）。
旋转换算：
- Godot 绕 +Y 的 yaw 角 -> Blender 绕 +Z 同角；
- Godot 绕 +Z 的 roll 角 -> Blender 绕 -Y 同角（rotation_euler.y = -rad）。
材质：导出 `--no-tex`；运行期按 mesh 名覆写回 GeometryKit 共享材质（AUD-541）。

用法：
    blender -b --factory-startup -P art/tools/build_p0_18_assets.py -- ^
        --group dorm --out art/src/dorm/dorm_p0_18_assets.blend
    blender -b --factory-startup -P art/tools/build_p0_18_assets.py -- ^
        --group site --out art/src/site/site_p0_18_assets.blend
    blender -b --factory-startup -P art/tools/build_p0_18_assets.py -- ^
        --group prop --out art/src/prop/prop_comfort_items.blend
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bpy


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser(description="Build P0-18 / T7 GLB source kit.")
    ap.add_argument("--group", required=True, choices=["dorm", "site", "prop"])
    ap.add_argument("--out", required=True, help="output .blend")
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


def new_collection(scene: bpy.types.Scene, name: str) -> bpy.types.Collection:
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


def add_box(name: str, size, center, mat, coll, *,
            yaw_godot: float = 0.0, roll_godot_z: float = 0.0) -> bpy.types.Object:
    """Godot box -> Blender; location stays on node, rotation/scale baked into mesh."""
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.data.name = name
    ob.scale = (size[0], size[2], size[1])
    # Godot +Y yaw -> Blender +Z; Godot +Z roll -> Blender -Y.
    ob.rotation_euler = (0.0, -math.radians(roll_godot_z), math.radians(yaw_godot))
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)
    return ob


def add_band(prefix, mat, coll, *, cx, cz, w, d, x0, x1, z0, z1, y0, y1, prot, thick,
             door_side, door_l, door_r):
    """2026-12-19 细作：沿外墙外侧贴一圈水平带（勒脚/墙裙压顶）——带门洞的墙面在门洞两侧断开。"""
    yc, hh = (y0 + y1) / 2.0, (y1 - y0)
    add_box(prefix + "_N", (w + 2 * prot, hh, thick), (cx, yc, z0 - prot + thick / 2.0), mat, coll)
    add_box(prefix + "_S", (w + 2 * prot, hh, thick), (cx, yc, z1 + prot - thick / 2.0), mat, coll)
    seg_a, seg_b = door_l - z0, z1 - door_r
    if door_side == "E":
        add_box(prefix + "_W", (thick, hh, d + 2 * prot),
                (x0 - prot + thick / 2.0, yc, cz), mat, coll)
        add_box(prefix + "_E_N", (thick, hh, seg_a),
                (x1 + prot - thick / 2.0, yc, z0 + seg_a / 2.0), mat, coll)
        add_box(prefix + "_E_S", (thick, hh, seg_b),
                (x1 + prot - thick / 2.0, yc, door_r + seg_b / 2.0), mat, coll)
    else:
        add_box(prefix + "_E", (thick, hh, d + 2 * prot),
                (x1 + prot - thick / 2.0, yc, cz), mat, coll)
        add_box(prefix + "_W_N", (thick, hh, seg_a),
                (x0 - prot + thick / 2.0, yc, z0 + seg_a / 2.0), mat, coll)
        add_box(prefix + "_W_S", (thick, hh, seg_b),
                (x0 - prot + thick / 2.0, yc, door_r + seg_b / 2.0), mat, coll)


def build_gatehouse(scene, mat):
    coll = new_collection(scene, "site_gatehouse_furniture")
    add_box("Gatehouse_Counter", (3.2, 0.9, 0.5), (12.0, 0.45, -4.2), mat, coll)
    for i in range(3):
        for j in range(3):
            add_box(f"Gatehouse_Mailbox_{i}_{j}", (0.12, 0.32, 0.34),
                    (13.84, 1.1 + i * 0.36, -3.3 + j * 0.4), mat, coll)
    add_box("Gatehouse_Sill", (0.46, 0.05, 0.34), (12.4, 0.98, -4.9), mat, coll)
    add_box("Gatehouse_Bulb", (0.08, 0.1, 0.08), (12.0, 2.45, -3.0), mat, coll)


def build_clinic(scene, mat):
    coll = new_collection(scene, "site_clinic")
    cx, cz = -33.0, -62.0
    w, d, h, t = 6.0, 4.2, 3.0, 0.18
    x0, x1 = cx - w / 2.0, cx + w / 2.0
    z0, z1 = cz - d / 2.0, cz + d / 2.0

    add_box("Clinic_Floor", (w, 0.12, d), (cx, -0.05, cz), mat, coll)
    add_box("Clinic_Roof", (w + 0.4, 0.16, d + 0.4), (cx, h + 0.08, cz), mat, coll)
    for z in (z0 + t / 2.0, z1 - t / 2.0):
        tag = "N" if z < cz else "S"
        add_box(f"Clinic_Wall_{tag}", (w, h, t), (cx, h / 2.0, z), mat, coll)
    add_box("Clinic_Wall_W", (t, h, d), (x0 + t / 2.0, h / 2.0, cz), mat, coll)

    door_l, door_r, door_h = cz - 0.5, cz + 0.5, 2.1
    seg_n = door_l - z0
    seg_s = z1 - door_r
    add_box("Clinic_Wall_E_N", (t, h, seg_n),
            (x1 - t / 2.0, h / 2.0, z0 + seg_n / 2.0), mat, coll)
    add_box("Clinic_Wall_E_S", (t, h, seg_s),
            (x1 - t / 2.0, h / 2.0, door_r + seg_s / 2.0), mat, coll)
    add_box("Clinic_Lintel", (t, h - door_h, 1.0),
            (x1 - t / 2.0, door_h + (h - door_h) / 2.0, cz), mat, coll)

    add_box("Clinic_WindowSill", (1.6, 0.06, 0.3),
            (cx + 1.2, 1.0, z1 - 0.18), mat, coll)
    add_box("Clinic_WindowGlass", (1.5, 1.0, 0.04),
            (cx + 1.2, 1.55, z1 - 0.12), mat, coll)

    add_box("Clinic_BedFrame", (1.9, 0.45, 0.62),
            (cx - 1.7, 0.28, cz + 1.0), mat, coll)
    add_box("Clinic_BedSheet", (1.86, 0.08, 0.58),
            (cx - 1.7, 0.54, cz + 1.0), mat, coll)

    add_box("Clinic_Cabinet", (0.42, 1.85, 1.3),
            (x0 + 0.3, 0.93, cz - 0.6), mat, coll)
    add_box("Clinic_CabinetGlass", (0.04, 1.3, 1.1),
            (x0 + 0.53, 1.25, cz - 0.6), mat, coll)

    add_box("Clinic_Desk", (1.2, 0.75, 0.6),
            (cx + 1.3, 0.38, cz - 1.2), mat, coll)
    add_box("Clinic_Chair", (0.4, 0.45, 0.4),
            (cx + 1.3, 0.23, cz - 0.4), mat, coll)
    add_box("Clinic_ChairBack", (0.4, 0.5, 0.06),
            (cx + 1.3, 0.68, cz - 0.2), mat, coll)

    add_box("Clinic_ScaleBase", (0.4, 0.08, 0.5),
            (cx - 0.2, 0.04, cz - 1.4), mat, coll)
    add_box("Clinic_ScalePost", (0.12, 1.1, 0.12),
            (cx - 0.2, 0.6, cz - 1.6), mat, coll)
    add_box("Clinic_Coat", (0.06, 0.95, 0.5),
            (x1 - 0.35, 1.55, cz - 0.9), mat, coll)
    add_box("Clinic_Bulb", (0.08, 0.1, 0.08),
            (cx, h - 0.35, cz), mat, coll)

    # ── 2026-12-19 外观审查「P0-18 单色灰模细作」：勒脚/墙裙 + 压顶线 + 门套 + 窗框/窗棂（全线脚盒）
    add_band("Clinic_Skirt", mat, coll, cx=cx, cz=cz, w=w, d=d, x0=x0, x1=x1, z0=z0, z1=z1,
             y0=0.0, y1=1.05, prot=0.05, thick=0.07, door_side="E", door_l=door_l, door_r=door_r)
    add_band("Clinic_Dado", mat, coll, cx=cx, cz=cz, w=w, d=d, x0=x0, x1=x1, z0=z0, z1=z1,
             y0=1.05, y1=1.12, prot=0.08, thick=0.06, door_side="E", door_l=door_l, door_r=door_r)
    fdx = x1 + 0.01
    add_box("Clinic_DoorFrame_N", (0.12, door_h + 0.10, 0.10),
            (fdx, (door_h + 0.10) / 2.0, door_l - 0.05), mat, coll)
    add_box("Clinic_DoorFrame_S", (0.12, door_h + 0.10, 0.10),
            (fdx, (door_h + 0.10) / 2.0, door_r + 0.05), mat, coll)
    add_box("Clinic_DoorFrame_Top", (0.12, 0.10, 1.20), (fdx, door_h + 0.05, cz), mat, coll)
    xw, fz = cx + 1.2, z1 - 0.01
    add_box("Clinic_WindowFrame_Top", (1.62, 0.07, 0.10), (xw, 2.085, fz), mat, coll)
    add_box("Clinic_WindowFrame_L", (0.07, 1.07, 0.10), (xw - 0.785, 1.55, fz), mat, coll)
    add_box("Clinic_WindowFrame_R", (0.07, 1.07, 0.10), (xw + 0.785, 1.55, fz), mat, coll)
    add_box("Clinic_WindowMullion_V", (0.05, 1.0, 0.06), (xw, 1.55, fz - 0.03), mat, coll)
    add_box("Clinic_WindowMullion_H", (1.5, 0.05, 0.06), (xw, 1.55, fz - 0.03), mat, coll)


def build_broadcast(scene, mat):
    coll = new_collection(scene, "site_broadcast_room")
    cx, cz = 7.0, -24.0
    w, d, h, t = 3.6, 3.2, 2.8, 0.16
    x0, x1 = cx - w / 2.0, cx + w / 2.0
    z0, z1 = cz - d / 2.0, cz + d / 2.0

    add_box("Broadcast_Floor", (w, 0.12, d), (cx, -0.05, cz), mat, coll)
    add_box("Broadcast_Roof", (w + 0.3, 0.14, d + 0.3), (cx, h + 0.07, cz), mat, coll)
    for tag, size, pos in (
        ("N", (w, h, t), (cx, h / 2.0, z0 + t / 2.0)),
        ("S", (w, h, t), (cx, h / 2.0, z1 - t / 2.0)),
        ("E", (t, h, d), (x1 - t / 2.0, h / 2.0, cz)),
    ):
        add_box(f"Broadcast_Wall_{tag}", size, pos, mat, coll)

    door_l, door_r, door_h = cz - 0.5, cz + 0.5, 2.0
    seg_n = door_l - z0
    seg_s = z1 - door_r
    add_box("Broadcast_Wall_W_N", (t, h, seg_n),
            (x0 + t / 2.0, h / 2.0, z0 + seg_n / 2.0), mat, coll)
    add_box("Broadcast_Wall_W_S", (t, h, seg_s),
            (x0 + t / 2.0, h / 2.0, door_r + seg_s / 2.0), mat, coll)
    add_box("Broadcast_Lintel", (t, h - door_h, 1.0),
            (x0 + t / 2.0, door_h + (h - door_h) / 2.0, cz), mat, coll)

    add_box("Broadcast_WindowGlass", (0.04, 1.0, 1.4),
            (x1 - 0.10, 1.55, cz), mat, coll)
    add_box("Broadcast_WindowSill", (0.26, 0.06, 1.5),
            (x1 - 0.20, 1.0, cz), mat, coll)

    add_box("Broadcast_Desk", (1.6, 0.75, 0.7),
            (cx, 0.38, cz + 0.5), mat, coll)
    add_box("Broadcast_MicBase", (0.16, 0.04, 0.16),
            (cx - 0.3, 0.77, cz + 0.4), mat, coll)
    add_box("Broadcast_MicArm", (0.03, 0.5, 0.03),
            (cx - 0.3, 1.0, cz + 0.4), mat, coll)
    add_box("Broadcast_MicHead", (0.09, 0.12, 0.09),
            (cx - 0.3, 1.28, cz + 0.4), mat, coll)
    add_box("Broadcast_AmpRack", (0.5, 1.0, 0.5),
            (x1 - 0.5, 0.5, z0 + 0.6), mat, coll)
    add_box("Broadcast_Turntable", (0.5, 0.18, 0.42),
            (cx + 0.5, 0.84, cz + 0.5), mat, coll)
    add_box("Broadcast_Record", (0.34, 0.02, 0.34),
            (cx + 0.5, 0.95, cz + 0.5), mat, coll)

    # 旧代码节点名是 "Broadcast_Horn_" + dz（dz=±0.7，带小数点）；Godot 节点名会清洗
    # 掉 '.'，这里用 m07/p07 后缀保持合法且稳定（无任何断言按旧名查找）。
    for suffix, dz in (("m07", -0.7), ("p07", 0.7)):
        add_box(f"Broadcast_Horn_{suffix}", (0.5, 0.32, 0.32),
                (x1 + 0.15, h + 0.55, cz + dz), mat, coll)
        add_box(f"Broadcast_HornPole_{suffix}", (0.06, 0.5, 0.06),
                (x1 + 0.15, h + 0.25, cz + dz), mat, coll)

    add_box("Broadcast_Bulb", (0.08, 0.1, 0.08),
            (cx, h - 0.35, cz), mat, coll)

    # ── 2026-12-19 细作：勒脚/墙裙 + 压顶线 + 门套 + 窗框/窗棂（门在西墙、窗在东墙）
    add_band("Broadcast_Skirt", mat, coll, cx=cx, cz=cz, w=w, d=d, x0=x0, x1=x1, z0=z0, z1=z1,
             y0=0.0, y1=1.0, prot=0.05, thick=0.07, door_side="W", door_l=door_l, door_r=door_r)
    add_band("Broadcast_Dado", mat, coll, cx=cx, cz=cz, w=w, d=d, x0=x0, x1=x1, z0=z0, z1=z1,
             y0=1.0, y1=1.07, prot=0.08, thick=0.06, door_side="W", door_l=door_l, door_r=door_r)
    fdx = x0 - 0.01
    add_box("Broadcast_DoorFrame_N", (0.12, door_h + 0.10, 0.10),
            (fdx, (door_h + 0.10) / 2.0, door_l - 0.05), mat, coll)
    add_box("Broadcast_DoorFrame_S", (0.12, door_h + 0.10, 0.10),
            (fdx, (door_h + 0.10) / 2.0, door_r + 0.05), mat, coll)
    add_box("Broadcast_DoorFrame_Top", (0.12, 0.10, 1.20), (fdx, door_h + 0.05, cz), mat, coll)
    fwx = x1 - 0.01
    add_box("Broadcast_WindowFrame_Top", (0.10, 0.07, 1.52), (fwx, 2.085, cz), mat, coll)
    add_box("Broadcast_WindowFrame_N", (0.10, 1.07, 0.07), (fwx, 1.55, cz - 0.735), mat, coll)
    add_box("Broadcast_WindowFrame_S", (0.10, 1.07, 0.07), (fwx, 1.55, cz + 0.735), mat, coll)
    add_box("Broadcast_WindowMullion_V", (0.06, 1.0, 0.05), (fwx - 0.03, 1.55, cz), mat, coll)
    add_box("Broadcast_WindowMullion_H", (0.06, 0.05, 1.4), (fwx - 0.03, 1.55, cz), mat, coll)


def build_office(scene, mat):
    coll = new_collection(scene, "site_teachers_office")
    cx, cz = 20.0, -27.5
    w, d, h, t = 5.0, 3.6, 2.9, 0.16
    x0, x1 = cx - w / 2.0, cx + w / 2.0
    z0, z1 = cz - d / 2.0, cz + d / 2.0

    add_box("Office_Floor", (w, 0.12, d), (cx, -0.05, cz), mat, coll)
    add_box("Office_Roof", (w + 0.3, 0.14, d + 0.3), (cx, h + 0.07, cz), mat, coll)
    for tag, size, pos in (
        ("N", (w, h, t), (cx, h / 2.0, z0 + t / 2.0)),
        ("S", (w, h, t), (cx, h / 2.0, z1 - t / 2.0)),
        ("E", (t, h, d), (x1 - t / 2.0, h / 2.0, cz)),
    ):
        add_box(f"Office_Wall_{tag}", size, pos, mat, coll)

    door_l, door_r, door_h = cz - 0.5, cz + 0.5, 2.05
    seg_n = door_l - z0
    seg_s = z1 - door_r
    add_box("Office_Wall_W_N", (t, h, seg_n),
            (x0 + t / 2.0, h / 2.0, z0 + seg_n / 2.0), mat, coll)
    add_box("Office_Wall_W_S", (t, h, seg_s),
            (x0 + t / 2.0, h / 2.0, door_r + seg_s / 2.0), mat, coll)
    add_box("Office_Lintel", (t, h - door_h, 1.0),
            (x0 + t / 2.0, door_h + (h - door_h) / 2.0, cz), mat, coll)

    add_box("Office_WindowGlass", (1.5, 1.0, 0.04),
            (cx - 0.6, 1.55, z1 - 0.10), mat, coll)
    add_box("Office_WindowSill", (1.6, 0.06, 0.28),
            (cx - 0.6, 1.0, z1 - 0.18), mat, coll)

    add_box("Office_Desk", (1.8, 0.76, 0.9),
            (cx + 1.0, 0.38, cz), mat, coll)
    add_box("Office_Chair", (0.44, 0.46, 0.44),
            (cx + 1.6, 0.23, cz), mat, coll)
    add_box("Office_ChairBack", (0.44, 0.55, 0.06),
            (cx + 1.85, 0.73, cz), mat, coll)

    add_box("Office_HomeworkA", (0.36, 0.22, 0.26),
            (cx + 0.55, 0.87, cz - 0.22), mat, coll)
    add_box("Office_HomeworkB", (0.36, 0.30, 0.26),
            (cx + 0.55, 0.91, cz + 0.10), mat, coll)
    add_box("Office_Thermos", (0.16, 0.34, 0.16),
            (cx + 1.55, 0.93, cz + 0.32), mat, coll)
    add_box("Office_Mug", (0.11, 0.12, 0.11),
            (cx + 0.25, 0.82, cz - 0.30), mat, coll)

    add_box("Office_Cabinet", (0.45, 1.75, 1.1),
            (x1 - 0.35, 0.88, cz + 0.7), mat, coll)
    add_box("Office_Clock", (0.30, 0.30, 0.05),
            (x0 + 0.12, 2.10, cz + 0.9), mat, coll)
    add_box("Office_Calendar", (0.28, 0.38, 0.02),
            (cx - 1.2, 1.75, z0 + 0.10), mat, coll)
    add_box("Office_Bulb", (0.08, 0.1, 0.08),
            (cx, h - 0.35, cz), mat, coll)

    # ── 2026-12-19 细作：勒脚/墙裙 + 压顶线 + 门套 + 窗框/窗棂（门在西墙、窗在南墙）
    add_band("Office_Skirt", mat, coll, cx=cx, cz=cz, w=w, d=d, x0=x0, x1=x1, z0=z0, z1=z1,
             y0=0.0, y1=1.0, prot=0.05, thick=0.07, door_side="W", door_l=door_l, door_r=door_r)
    add_band("Office_Dado", mat, coll, cx=cx, cz=cz, w=w, d=d, x0=x0, x1=x1, z0=z0, z1=z1,
             y0=1.0, y1=1.07, prot=0.08, thick=0.06, door_side="W", door_l=door_l, door_r=door_r)
    fdx = x0 - 0.01
    add_box("Office_DoorFrame_N", (0.12, door_h + 0.10, 0.10),
            (fdx, (door_h + 0.10) / 2.0, door_l - 0.05), mat, coll)
    add_box("Office_DoorFrame_S", (0.12, door_h + 0.10, 0.10),
            (fdx, (door_h + 0.10) / 2.0, door_r + 0.05), mat, coll)
    add_box("Office_DoorFrame_Top", (0.12, 0.10, 1.20), (fdx, door_h + 0.05, cz), mat, coll)
    xw, fz = cx - 0.6, z1 - 0.01
    add_box("Office_WindowFrame_Top", (1.62, 0.07, 0.10), (xw, 2.085, fz), mat, coll)
    add_box("Office_WindowFrame_L", (0.07, 1.07, 0.10), (xw - 0.785, 1.55, fz), mat, coll)
    add_box("Office_WindowFrame_R", (0.07, 1.07, 0.10), (xw + 0.785, 1.55, fz), mat, coll)
    add_box("Office_WindowMullion_V", (0.05, 1.0, 0.06), (xw, 1.55, fz - 0.03), mat, coll)
    add_box("Office_WindowMullion_H", (1.5, 0.05, 0.06), (xw, 1.55, fz - 0.03), mat, coll)


def build_dorm_404_door(scene, mat):
    coll = new_collection(scene, "dorm_404_door")
    floor_y, door_x, door_z = 9.0, 25.62, -83.0
    door_w, door_h = 1.1, 2.15
    center_y = floor_y + door_h / 2.0

    add_box("Dorm404_DoorPanel", (0.12, door_h, door_w),
            (door_x, center_y, door_z), mat, coll)
    add_box("Dorm404_Lintel", (0.16, 0.12, door_w + 0.18),
            (door_x, floor_y + door_h + 0.06, door_z), mat, coll)
    add_box("Dorm404_JambN", (0.16, door_h, 0.09),
            (door_x, center_y, door_z - door_w / 2.0 - 0.045), mat, coll)
    add_box("Dorm404_JambS", (0.16, door_h, 0.09),
            (door_x, center_y, door_z + door_w / 2.0 + 0.045), mat, coll)
    add_box("Dorm404_Towel", (0.1, 0.05, 0.42),
            (door_x - 0.09, floor_y + 0.03, door_z + 0.18), mat, coll)


def build_dorm_supplies(scene, mat):
    coll = new_collection(scene, "dorm_supplies_station")
    for t in range(2):
        tx = 21.0 + t * 1.6
        tz = -75.6
        add_box(f"DormSupplies_Desk_{t}_Top", (1.6, 0.06, 0.7),
                (tx, 0.73, tz), mat, coll)
        for l in range(4):
            lx = tx + (-0.7 if l < 2 else 0.7)
            lz = tz + (-0.28 if l % 2 == 0 else 0.28)
            add_box(f"DormSupplies_Desk_{t}_Leg_{l}", (0.05, 0.70, 0.05),
                    (lx, 0.35, lz), mat, coll)
    add_box("DormSupplies_SignSheet", (0.22, 0.012, 0.30),
            (23.18, 0.766, -75.48), mat, coll)


def build_dorm_upper_floors(scene, mat):
    coll = new_collection(scene, "dorm_upper_floors")
    slab_t = 0.2
    for top in (6.0, 9.0):
        floor = int(round(top / 3.0)) + 1
        slab_y = top - slab_t / 2.0
        for name, size, pos in (
            (f"Dorm{floor}F_Slab_N", (19.4, slab_t, 6.7), (16.0, slab_y, -87.35)),
            (f"Dorm{floor}F_Slab_S", (19.4, slab_t, 3.3), (16.0, slab_y, -80.95)),
            (f"Dorm{floor}F_Slab_W", (3.3, slab_t, 1.4), (7.95, slab_y, -83.3)),
            (f"Dorm{floor}F_Slab_E", (12.3, slab_t, 1.4), (19.55, slab_y, -83.3)),
            (f"Dorm{floor}F_StairPlatform", (0.72, slab_t, 1.4), (13.04, slab_y, -83.3)),
        ):
            add_box(name, size, pos, mat, coll)


def build_dorm_4f_details(scene, mat):
    coll = new_collection(scene, "dorm_4f_corridor_details")
    top = 9.0
    south_wall_z = -82.5
    nb_x = 18.6
    nb_y = top + 1.55
    add_box("Dorm4F_Notice_Frame", (0.94, 0.66, 0.04),
            (nb_x, nb_y, south_wall_z - 0.03), mat, coll)
    add_box("Dorm4F_Notice_Paper", (0.80, 0.52, 0.012),
            (nb_x, nb_y, south_wall_z - 0.056), mat, coll)
    add_box("Dorm4F_FireBox", (0.56, 0.72, 0.16),
            (15.5, top + 1.1, south_wall_z - 0.09), mat, coll)
    add_box("Dorm4F_Carton_0", (0.52, 0.42, 0.46),
            (22.62, top + 0.21, -82.86), mat, coll)
    add_box("Dorm4F_Carton_1", (0.44, 0.34, 0.40),
            (22.60, top + 0.59, -82.88), mat, coll, yaw_godot=9.0)
    add_box("Dorm4F_Carton_1_Tape", (0.05, 0.006, 0.41),
            (22.60, top + 0.763, -82.88), mat, coll)
    add_box("Dorm4F_Carton_2", (0.38, 0.30, 0.34),
            (21.95, top + 0.15, -82.90), mat, coll)
    add_box("Dorm4F_Basin", (0.34, 0.10, 0.34),
            (22.22, top + 0.05, -82.80), mat, coll)
    add_box("Dorm4F_Bucket", (0.30, 0.28, 0.30),
            (19.62, top + 0.14, -82.86), mat, coll)
    add_box("Dorm4F_MopRod", (0.035, 1.28, 0.035),
            (19.26, top + 0.64, -82.68), mat, coll, roll_godot_z=7.0)
    add_box("Dorm4F_MopHead", (0.10, 0.22, 0.26),
            (19.34, top + 0.11, -82.72), mat, coll)


def build_dorm_stair_flight(scene, mat):
    coll = new_collection(scene, "dorm_stair_flight")
    step_run, step_rise, stair_x0, stair_z = 0.28, 0.25, 9.6, -83.3
    stair_w, tread_t = 1.2, 0.28
    for i in range(1, 12):
        h = step_rise * i
        add_box(f"Step_{i}", (step_run, tread_t, stair_w),
                (stair_x0 + (i - 0.5) * step_run, h - tread_t / 2.0, stair_z),
                mat, coll)

    rail_x0, rail_x1 = stair_x0, 12.68
    rail_y0, rail_y1 = step_rise, 3.0
    rdx, rdy = rail_x1 - rail_x0, rail_y1 - rail_y0
    rlen = math.sqrt(rdx * rdx + rdy * rdy)
    rangle = math.degrees(math.atan2(rdy, rdx))
    for side in range(2):
        z = stair_z + (-0.6 if side == 0 else 0.6)
        add_box(f"Rail_{side}", (rlen, 0.9, 0.06),
                ((rail_x0 + rail_x1) / 2.0, (rail_y0 + rail_y1) / 2.0 + 0.45, z),
                mat, coll, roll_godot_z=rangle)


def build_prop_comfort(scene, mat):
    for stem, size in (
        ("prop_comfort_photo", (0.22, 0.02, 0.16)),
        ("prop_comfort_letter", (0.20, 0.02, 0.14)),
        ("prop_comfort_ticket", (0.12, 0.02, 0.06)),
        ("prop_comfort_amulet", (0.10, 0.06, 0.14)),
    ):
        coll = new_collection(scene, stem)
        add_box(stem, size, (0.0, 0.0, 0.0), mat, coll)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    if args.group == "site":
        mat = make_material("P018Site", (0.78, 0.76, 0.71))
        build_gatehouse(scene, mat)
        build_clinic(scene, mat)
        build_broadcast(scene, mat)
        build_office(scene, mat)
    elif args.group == "dorm":
        mat = make_material("P018Dorm", (0.55, 0.52, 0.48))
        build_dorm_404_door(scene, mat)
        build_dorm_supplies(scene, mat)
        build_dorm_upper_floors(scene, mat)
        build_dorm_4f_details(scene, mat)
        build_dorm_stair_flight(scene, mat)
    else:
        mat = make_material("P018Prop", (0.82, 0.80, 0.72))
        build_prop_comfort(scene, mat)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("P018_ASSETS_SAVED", args.group, os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

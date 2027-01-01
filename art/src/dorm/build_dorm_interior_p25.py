"""S56（2026-12-20）宿舍室内方块件 Blender 真模升级（任务④）。

把旧版占位盒体（build_p0_18_assets.py / build_dorm_shell_s43.py /
build_dorm_finish_s31.py / build_dorm_trim_s30.py）替换为带真实结构的真模，
节点名 / mesh 名 / 层级 / 节点 translation / mesh 数量 / 包围盒口径逐字保留，
运行期按名覆写材质（AUD-541 / AUD-282/283/521 / AUD-301 / P1a 判据不变）。

产物（10 个集合，导出到既有 GLB 路径，--no-tex，images=0）：

A. dorm_upper_floors：3F/4F 楼板各 4 块 + 梯顶平台，共 10 mesh（world 坐标，
   P1a 读 Dorm3F_Slab_N.Position.Y=5.9 / Dorm4F_Slab_N.Position.Y=8.9）。
B. dorm_stair_flight：11 踏步 + 2 栏板，共 13 mesh（局部 y 相对层底；
   运行期 PrefixMeshChildren 改名回 {prefix}_Step_i / {prefix}_Rail_s）。
C. dorm_4f_corridor_details：告示框/纸、消火栓箱、纸箱×3+胶带、脸盆、水桶、
   拖把杆/头，共 11 mesh（world 坐标，纯视觉）。
D. dorm_hall_trim：门厅隔墙 N/E 两片 + 走廊踢脚 N/S 两条，共 4 mesh。
E. dorm_water_shell（4 段墙壳）+ dorm_water_finish（5 瓷砖带 + 4 门套/把手，共 9 mesh）。
F. dorm_room203_shell（6 段墙壳）+ dorm_room203_skirt（SkirtN/W/E 3 件）。
G. dorm_supplies_station：2 桌面 + 8 桌腿 + 签字本，共 11 mesh。
H. dorm_404_door：门板 / 门楣 / 双门套 / 旧毛巾，共 5 mesh（P1a 读
   Dorm404_DoorPanel.Position.Y=10.075）。

建模手段：bmesh 3 段倒角、闭合剖面沿轴挤出、圆管/圆环扫掠、回转体、
锐边阈值平滑着色（大面硬法线、倒角窄带平滑）。坐标：Godot (x,y,z) → Blender (x,-z,y)。

保留节点 translation：mesh 局部坐标以旧盒中心为原点，object location = 旧盒心；
只把旋转/缩放烘进顶点，位置留给 glTF 节点（AUD-301 / P1a 按 GlobalPosition+AABB 反算）。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_dorm_interior_real_s56.py -- --out art/src/dorm/dorm_interior_real_s56.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/dorm/dorm_interior_real_s56.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/dorm --only dorm_upper_floors,dorm_stair_flight,... --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ── 材质（名沿用旧 GLB 语义；运行期按节点名覆盖，兜底共享克隆）────────────────
def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.82
    return mat


# ── 图集分区（与 gen_*_textures.py 的 ZONES 逐值一致；UV 原点左下）──────────────
HOUSE_ZONE = {
    "plaster": (0.02, 0.66, 0.33, 0.98),
    "steel": (0.68, 0.66, 0.98, 0.98),
    "wood": (0.02, 0.35, 0.33, 0.65),
    "stone": (0.68, 0.35, 0.98, 0.65),
    "roofdark": (0.68, 0.02, 0.98, 0.32),
}
DORM_ZONE = {
    "wood": (0.02, 0.52, 0.48, 0.98),
    "iron": (0.52, 0.52, 0.98, 0.98),
    "linen": (0.02, 0.02, 0.34, 0.48),
    "quilt": (0.35, 0.02, 0.66, 0.48),
    "darkwood": (0.67, 0.02, 0.98, 0.48),
}
SITE_PROPS_ZONE = {
    "rubber": (0.35, 0.02, 0.66, 0.32),
}
ZONE_TABLES = {
    "house": HOUSE_ZONE,
    "dorm": DORM_ZONE,
    "site_props": SITE_PROPS_ZONE,
}


def _box_uv(mesh, func):
    """盒投影 UV 公共核：按 Godot 轴法线主轴选投影面后调 func(a, b, poly, li)。

    Blender 局部 (x, y, z) → Godot 局部 (x, z, -y)。Godot 轴法线：x = Blender x，
    y(上) = Blender z，z = -Blender y。
    """
    mesh.update()
    layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        n = poly.normal
        nx, ny_up, nz = abs(n.x), abs(n.z), abs(n.y)
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if ny_up >= nx and ny_up >= nz:       # 水平面（Godot ±Y）：楼板/踏面/桌面
                a, b = gx, gz
            elif nx >= ny_up and nx >= nz:        # 朝 ±X 立面：沿 Z 的墙、门套侧
                a, b = gz, gy
            else:                                 # 朝 ±Z 立面：沿 X 的墙、门板正面
                a, b = gx, gy
            layer.data[li].uv = func(a, b)
    return layer


def add_zone_uv(mesh, atlas, zone, scale=1.5):
    """P0-2：按世界尺度平铺的盒投影 UV，落进图集分区并留 2% 边距（参照 s51/s52）。

    scale = 一个图集周期对应的米数；三向墙面/楼板/踏面等比例平铺、不拉伸。
    """
    u0, v0, u1, v1 = ZONE_TABLES[atlas][zone]
    mu = 0.02 * (u1 - u0)
    mv = 0.02 * (v1 - v0)
    wu = u1 - u0 - 2 * mu
    wv = v1 - v0 - 2 * mv
    return _box_uv(mesh, lambda a, b: (u0 + mu + ((a / scale) % 1.0) * wu,
                                       v0 + mv + ((b / scale) % 1.0) * wv))


def add_world_tile_uv(mesh, tile_u, tile_v):
    """P0-2：独立贴图（CC0 Tiles038，2m×1m 一铺）用的世界尺度平铺 UV（0..1 周期重复）。

    水房瓷砖带保留原 TexturedAsset 贴图（不落图集分区），UV 按 tile_u×tile_v 米一铺。
    """
    return _box_uv(mesh, lambda a, b: ((a / tile_u) % 1.0, (b / tile_v) % 1.0))


# ── bmesh 基础件（局部 Godot 坐标；object 位置由 assemble 写入）───────────────
AREA_HARD = 0.006


def finalize_bm(bm, main_set=None, round=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if round:
        for f in bm.faces:
            f.smooth = True
        for e in bm.edges:
            e.smooth = len(e.link_faces) == 2
    else:
        if main_set is None:
            main_set = {f for f in bm.faces if f.calc_area() >= AREA_HARD}
        main_set = set(main_set)
        for f in bm.faces:
            f.smooth = f not in main_set
        for e in bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = (e.link_faces[0] not in main_set and
                            e.link_faces[1] not in main_set)
            else:
                e.smooth = False
    me = bpy.data.meshes.new("tmp")
    bm.to_mesh(me)
    bm.free()
    return me


def bevel_bm(bm, width, segs=3):
    if width <= 0:
        return
    bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=width,
                    offset_type='OFFSET', segments=segs, profile=0.5,
                    affect='EDGES', clamp_overlap=True)


def _cube_bm(size, center_local, taper_bot=1.0, taper_top=1.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    cx, cy, cz = center_local
    for v in bm.verts:
        c = v.co
        fx = fy = 1.0
        if c.z > 0:
            fx = fy = taper_top
        elif c.z < 0:
            fx = fy = taper_bot
        lx = c.x * sx * fx + cx
        ly = c.y * sy * fy + cy
        lz = c.z * sz + cz
        v.co = Vector((lx, -lz, ly))  # Godot local -> Blender local
    return bm


def box_mesh(size, center_local=(0, 0, 0), bevel=0.0, segs=2,
             taper_bot=1.0, taper_top=1.0):
    bm = _cube_bm(size, center_local, taper_bot, taper_top)
    main = set(bm.faces)
    bevel_bm(bm, bevel, segs)
    return finalize_bm(bm, main)


def profile_mesh(profile_zy, x0, x1, bevel=0.0, segs=2):
    """闭合剖面 (z,y) 沿 X 从 x0 挤到 x1（Godot 局部坐标）。"""
    bm = bmesh.new()
    r0 = [bm.verts.new((x0, -p[0], p[1])) for p in profile_zy]
    r1 = [bm.verts.new((x1, -p[0], p[1])) for p in profile_zy]
    bm.faces.new(list(reversed(r0)))
    bm.faces.new(r1)
    n = len(profile_zy)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    main = set(bm.faces)
    bevel_bm(bm, bevel, segs)
    return finalize_bm(bm, main)


def tube_mesh(points_local, radius, sides=12, caps=True):
    pts = []
    for p in points_local:
        v = Vector((p[0], -p[2], p[1]))
        if not pts or (v - pts[-1]).length > 1e-5:
            pts.append(v)
    bm = bmesh.new()
    rings = []
    prev_n = None
    for i, p in enumerate(pts):
        if i == 0:
            t = (pts[1] - p).normalized()
        elif i == len(pts) - 1:
            t = (p - pts[i - 1]).normalized()
        else:
            t = ((pts[i] - pts[i - 1]).normalized() +
                 (pts[i + 1] - pts[i]).normalized()).normalized()
        if prev_n is None:
            n = t.cross(Vector((0, 0, 1)))
            if n.length < 1e-4:
                n = t.cross(Vector((1, 0, 0)))
            n.normalize()
        else:
            n = (prev_n - t * prev_n.dot(t)).normalized()
        prev_n = n
        b = t.cross(n).normalized()
        ring = []
        for k in range(sides):
            a = 2 * math.pi * k / sides
            ring.append(bm.verts.new(p + n * (math.cos(a) * radius) +
                                     b * (math.sin(a) * radius)))
        rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        for k in range(sides):
            bm.faces.new((ra[k], ra[(k + 1) % sides],
                          rb[(k + 1) % sides], rb[k]))
    if caps:
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[-1])
    return finalize_bm(bm, round=True)


def cyl_mesh(center, radius, depth, axis='y', sides=16, r_top=None):
    cx, cy, cz = center
    h = depth / 2
    rt = r_top if r_top is not None else radius
    if axis == 'x':
        a, b = (cx - h, cy, cz), (cx + h, cy, cz)
    elif axis == 'z':
        a, b = (cx, cy, cz - h), (cx, cy, cz + h)
    else:
        a, b = (cx, cy - h, cz), (cx, cy + h, cz)
    if rt == radius:
        return tube_mesh([a, b], radius, sides=sides)
    return lathe_mesh([(radius, cy - h), (rt, cy + h)], sides,
                      cap_bottom=True, cap_top=True)


def lathe_mesh(profile_ry, segments, round=True, cap_bottom=True, cap_top=False):
    """回转体：闭合截面 [(r, y), ...] 绕 Godot Y 轴旋成壳（局部坐标）。"""
    bm = bmesh.new()
    rings = []
    for r, y in profile_ry:
        ring = []
        for k in range(segments):
            a = 2 * math.pi * k / segments
            ring.append(bm.verts.new((r * math.cos(a), y, r * math.sin(a))))
        rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        for k in range(segments):
            j = (k + 1) % segments
            bm.faces.new((ra[k], ra[j], rb[j], rb[k]))
    if cap_bottom:
        bm.faces.new(list(reversed(rings[0])))
    if cap_top:
        bm.faces.new(rings[-1])
    return finalize_bm(bm, round=round)


def roll_mesh(me, roll_deg: float):
    """烘 Godot Z 向 roll（旧 add_box：Blender -Y 同角）到顶点。"""
    if abs(roll_deg) < 1e-6:
        return
    M = Matrix.Rotation(-math.radians(roll_deg), 4, 'Y')
    bm = bmesh.new()
    bm.from_mesh(me)
    for v in bm.verts:
        v.co = M @ v.co
    bm.to_mesh(me)
    bm.free()


def yaw_mesh(me, yaw_deg: float):
    """烘 Godot Y 向 yaw（旧 add_box：Blender +Z 同角）到顶点。"""
    if abs(yaw_deg) < 1e-6:
        return
    M = Matrix.Rotation(math.radians(yaw_deg), 4, 'Z')
    bm = bmesh.new()
    bm.from_mesh(me)
    for v in bm.verts:
        v.co = M @ v.co
    bm.to_mesh(me)
    bm.free()


def assemble(name, meshes, mat, coll, loc_godot, atlas=None, zone=None, scale=1.5,
             tile_uv=None):
    bm = bmesh.new()
    for me in meshes:
        bm.from_mesh(me)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in meshes:
        bpy.data.meshes.remove(me)
    # 锐边阈值平滑：大面硬法线，倒角/圆管窄带平滑
    b2 = bmesh.new()
    b2.from_mesh(out)
    for f in b2.faces:
        f.smooth = True
    lim = math.radians(38.0)
    for e in b2.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0.0) < lim
        else:
            e.smooth = False
    b2.to_mesh(out)
    b2.free()
    if zone is not None:
        add_zone_uv(out, atlas, zone, scale)
    elif tile_uv is not None:
        add_world_tile_uv(out, *tile_uv)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = (loc_godot[0], -loc_godot[2], loc_godot[1])
    coll.objects.link(ob)
    return ob


def new_collection(scene: bpy.types.Scene, name: str) -> bpy.types.Collection:
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


# ══════════════════════════ A. dorm_upper_floors（10 mesh）═════════════════════════
def build_upper_floors(scene, mat):
    coll = new_collection(scene, "dorm_upper_floors")
    slab_t = 0.2
    slabs = [
        # (name, size, center)  —— 数值照抄 BuildDormUpperFloors
        ("Dorm3F_Slab_N", (19.4, slab_t, 6.7), (16.0, 5.9, -87.35)),
        ("Dorm3F_Slab_S", (19.4, slab_t, 3.3), (16.0, 5.9, -80.95)),
        ("Dorm3F_Slab_W", (3.3, slab_t, 1.4), (7.95, 5.9, -83.3)),
        ("Dorm3F_Slab_E", (12.3, slab_t, 1.4), (19.55, 5.9, -83.3)),
        ("Dorm3F_StairPlatform", (0.72, slab_t, 1.4), (13.04, 5.9, -83.3)),
        ("Dorm4F_Slab_N", (19.4, slab_t, 6.7), (16.0, 8.9, -87.35)),
        ("Dorm4F_Slab_S", (19.4, slab_t, 3.3), (16.0, 8.9, -80.95)),
        ("Dorm4F_Slab_W", (3.3, slab_t, 1.4), (7.95, 8.9, -83.3)),
        ("Dorm4F_Slab_E", (12.3, slab_t, 1.4), (19.55, 8.9, -83.3)),
        ("Dorm4F_StairPlatform", (0.72, slab_t, 1.4), (13.04, 8.9, -83.3)),
    ]
    for name, size, center in slabs:
        sx, sy, sz = size
        parts = []
        # 板体（倒角收边）
        parts.append(box_mesh(size, bevel=0.012, segs=3))
        # 板底周边滴水线（收在板厚内的窄条）
        drip_y = -sy / 2.0 + 0.03
        if sx >= sz:
            parts.append(box_mesh((sx - 0.06, 0.045, 0.05), (0, drip_y, -(sz / 2.0 - 0.05)),
                                  bevel=0.005, segs=2))
            parts.append(box_mesh((sx - 0.06, 0.045, 0.05), (0, drip_y, (sz / 2.0 - 0.05)),
                                  bevel=0.005, segs=2))
        else:
            parts.append(box_mesh((0.05, 0.045, sz - 0.06), (-(sx / 2.0 - 0.05), drip_y, 0),
                                  bevel=0.005, segs=2))
            parts.append(box_mesh((0.05, 0.045, sz - 0.06), ((sx / 2.0 - 0.05), drip_y, 0),
                                  bevel=0.005, segs=2))
        # 板面板缝（两道浅嵌缝条，收在板轮廓内）
        if sx > 2.0:
            for fx in (-sx / 3.0, sx / 3.0):
                parts.append(box_mesh((0.03, 0.012, sz - 0.10), (fx, sy / 2.0 - 0.006, 0),
                                      bevel=0.003, segs=1))
        # 高层楼板/平台：house 图集 stone 分区（水磨石质感，1.5m 一铺）
        assemble(name, parts, mat, coll, center, atlas="house", zone="stone", scale=1.5)


# ══════════════════════════ B. dorm_stair_flight（13 mesh）═════════════════════════
def build_stair_flight(scene, mat):
    coll = new_collection(scene, "dorm_stair_flight")
    step_run, step_rise, stair_x0, stair_z = 0.28, 0.25, 9.6, -83.3
    stair_w, tread_t = 1.2, 0.28

    for i in range(1, 12):
        h = step_rise * i
        cx = stair_x0 + (i - 0.5) * step_run
        cy = h - tread_t / 2.0
        parts = []
        # 踏步板（旧盒口径：run×tread×width）
        parts.append(box_mesh((step_run, tread_t, stair_w), bevel=0.010, segs=2))
        # 圆鼻（前口角圆管，沿 Z）
        parts.append(cyl_mesh((-step_run / 2.0 + 0.012, tread_t / 2.0 - 0.012, 0),
                              0.022, stair_w, axis='z', sides=12))
        # 防滑条（踏面前部窄条）
        parts.append(box_mesh((0.05, 0.014, stair_w - 0.08),
                              (-step_run / 2.0 + 0.075, tread_t / 2.0 - 0.004, 0),
                              bevel=0.004, segs=1))
        # 踢面侧板（后部立面压线，收在板厚内）
        parts.append(box_mesh((0.03, tread_t - 0.04, stair_w - 0.06),
                              (step_run / 2.0 - 0.015, 0, 0), bevel=0.004, segs=1))
        # 踏步：house 图集 stone 分区（与楼板同石材/水泥口径）
        assemble(f"Step_{i}", parts, mat, coll, (cx, cy, stair_z),
                 atlas="house", zone="stone", scale=1.3)

    # 双侧栏板（旧盒：rlen×0.9×0.06，坡角 rangle；局部先按水平/竖直建模再烘 roll）
    rail_x0, rail_x1 = stair_x0, 12.68
    rail_y0, rail_y1 = step_rise, 3.0
    rdx, rdy = rail_x1 - rail_x0, rail_y1 - rail_y0
    rlen = math.sqrt(rdx * rdx + rdy * rdy)
    rangle = math.degrees(math.atan2(rdy, rdx))
    rcx = (rail_x0 + rail_x1) / 2.0
    rcy = (rail_y0 + rail_y1) / 2.0 + 0.45
    for side in range(2):
        z = stair_z + (-0.6 if side == 0 else 0.6)
        parts = []
        # 踢脚板（栏板下沿）
        parts.append(box_mesh((rlen, 0.16, 0.05), (0, -0.37, 0), bevel=0.008, segs=2))
        # 立柱 ×4
        for k in range(4):
            bx = -rlen / 2.0 + (k + 0.5) * rlen / 4.0
            parts.append(box_mesh((0.045, 0.62, 0.045), (bx, -0.05, 0),
                                  bevel=0.005, segs=1, taper_bot=0.85))
        # 扶手圆管（沿坡顶）+ 扶手托板
        parts.append(tube_mesh([(-rlen / 2.0, 0.36, 0), (rlen / 2.0, 0.36, 0)],
                              0.030, sides=12))
        parts.append(box_mesh((rlen, 0.05, 0.06), (0, 0.30, 0), bevel=0.006, segs=2))
        for me in parts:
            roll_mesh(me, rangle)
        # 栏板/扶手：house 图集 steel 分区（刷漆钢件）
        assemble(f"Rail_{side}", parts, mat, coll, (rcx, rcy, z),
                 atlas="house", zone="steel", scale=1.0)


# ══════════════════════════ C. dorm_4f_corridor_details（11 mesh）═════════════════════════
def build_4f_details(scene, mat):
    coll = new_collection(scene, "dorm_4f_corridor_details")
    top = 9.0
    south_wall_z = -82.5

    # ① 告示框 + 告示纸
    nb_x, nb_y = 18.6, top + 1.55
    frame_parts = [
        box_mesh((0.94, 0.66, 0.04), bevel=0.008, segs=2),                      # 背板
        box_mesh((0.94, 0.09, 0.03), (0, 0.285, -0.028), bevel=0.005, segs=1),  # 上框
        box_mesh((0.94, 0.09, 0.03), (0, -0.285, -0.028), bevel=0.005, segs=1),  # 下框
        box_mesh((0.09, 0.48, 0.03), (-0.425, 0, -0.028), bevel=0.005, segs=1),  # 左框
        box_mesh((0.09, 0.48, 0.03), (0.425, 0, -0.028), bevel=0.005, segs=1),   # 右框
    ]
    assemble("Dorm4F_Notice_Frame", frame_parts, mat, coll, (nb_x, nb_y, south_wall_z - 0.03),
             atlas="dorm", zone="darkwood", scale=0.8)
    paper_parts = [
        box_mesh((0.80, 0.52, 0.012), bevel=0.004, segs=1),
        box_mesh((0.72, 0.012, 0.014), (0, 0.20, -0.004), bevel=0.002, segs=1),
    ]
    assemble("Dorm4F_Notice_Paper", paper_parts, mat, coll, (nb_x, nb_y, south_wall_z - 0.056),
             atlas="dorm", zone="linen", scale=0.6)

    # ② 消火栓箱
    fb_x = 15.5
    fb_parts = [
        box_mesh((0.56, 0.72, 0.16), bevel=0.012, segs=2),                       # 箱体
        box_mesh((0.46, 0.60, 0.02), (0, 0, -0.075), bevel=0.005, segs=1),       # 箱门
        box_mesh((0.03, 0.12, 0.03), (0.19, 0, -0.09), bevel=0.004, segs=1),      # 门把手
    ]
    assemble("Dorm4F_FireBox", fb_parts, mat, coll, (fb_x, top + 1.1, south_wall_z - 0.09),
             atlas="site_props", zone="rubber", scale=1.0)

    # ③ 纸箱 ×3（含胶带）
    carton0 = [box_mesh((0.52, 0.42, 0.46), bevel=0.012, segs=2),
               box_mesh((0.24, 0.02, 0.44), (-0.13, 0.215, 0), bevel=0.004, segs=1),
               box_mesh((0.24, 0.02, 0.44), (0.13, 0.215, 0), bevel=0.004, segs=1)]
    assemble("Dorm4F_Carton_0", carton0, mat, coll, (22.62, top + 0.21, -82.86),
             atlas="house", zone="wood", scale=1.0)

    carton1 = [box_mesh((0.44, 0.34, 0.40), bevel=0.012, segs=2),
               box_mesh((0.20, 0.02, 0.38), (-0.11, 0.175, 0), bevel=0.004, segs=1),
               box_mesh((0.20, 0.02, 0.38), (0.11, 0.175, 0), bevel=0.004, segs=1)]
    for me in carton1:
        yaw_mesh(me, 9.0)
    assemble("Dorm4F_Carton_1", carton1, mat, coll, (22.60, top + 0.59, -82.88),
             atlas="house", zone="wood", scale=1.0)
    tape = [box_mesh((0.05, 0.006, 0.41), bevel=0.002, segs=1)]
    for me in tape:
        yaw_mesh(me, 9.0)
    assemble("Dorm4F_Carton_1_Tape", tape, mat, coll, (22.60, top + 0.763, -82.88),
             atlas="dorm", zone="darkwood", scale=0.5)

    carton2 = [box_mesh((0.38, 0.30, 0.34), bevel=0.010, segs=2),
               box_mesh((0.17, 0.02, 0.32), (-0.09, 0.155, 0), bevel=0.004, segs=1),
               box_mesh((0.17, 0.02, 0.32), (0.09, 0.155, 0), bevel=0.004, segs=1)]
    assemble("Dorm4F_Carton_2", carton2, mat, coll, (21.95, top + 0.15, -82.90),
             atlas="house", zone="wood", scale=1.0)

    # ④ 脸盆（回转盆壳 + 翻边）
    basin_prof = [(0.10, -0.05), (0.16, -0.02), (0.17, 0.03), (0.165, 0.05)]
    basin = [lathe_mesh(basin_prof, 16, round=True),
             cyl_mesh((0, 0.05, 0), 0.172, 0.02, axis='y', sides=16)]
    assemble("Dorm4F_Basin", basin, mat, coll, (22.22, top + 0.05, -82.80),
             atlas="house", zone="steel", scale=0.6)

    # ⑤ 水桶（锥形桶身 + 翻边 + 提手弧管）
    bucket_prof = [(0.11, -0.14), (0.13, -0.10), (0.145, 0.10), (0.15, 0.13)]
    bucket = [lathe_mesh(bucket_prof, 16, round=True),
              cyl_mesh((0, 0.13, 0), 0.152, 0.02, axis='y', sides=16),
              tube_mesh([(-0.14, 0.10, 0), (0, 0.24, 0), (0.14, 0.10, 0)], 0.012, sides=10)]
    assemble("Dorm4F_Bucket", bucket, mat, coll, (19.62, top + 0.14, -82.86),
             atlas="dorm", zone="iron", scale=0.6)

    # ⑥ 拖把杆 + 拖把头
    rod = [tube_mesh([(0, -0.64, 0), (0, 0.64, 0)], 0.0175, sides=12)]
    for me in rod:
        roll_mesh(me, 7.0)
    assemble("Dorm4F_MopRod", rod, mat, coll, (19.26, top + 0.64, -82.68),
             atlas="dorm", zone="darkwood", scale=0.8)
    head = [cyl_mesh((0, -0.05, 0), 0.05, 0.18, axis='y', sides=12, r_top=0.07),
            box_mesh((0.10, 0.10, 0.26), (0, -0.14, 0), bevel=0.008, segs=2)]
    assemble("Dorm4F_MopHead", head, mat, coll, (19.34, top + 0.11, -82.72),
             atlas="dorm", zone="linen", scale=0.4)


# ══════════════════════════ D. dorm_hall_trim（4 mesh）═════════════════════════
def build_hall_trim(scene, mat_wall, mat_skirt):
    coll = new_collection(scene, "dorm_hall_trim")

    # 门厅隔墙 N（旧盒 6.9×2.8×0.2 @ (9.75,1.4,-84.1)）
    n_parts = [
        box_mesh((6.9, 2.8, 0.2), bevel=0.010, segs=2),
        # 两端转角收边（与墙厚齐平，避免共面外伸）
        box_mesh((0.08, 2.8, 0.20), (-3.41, 0, 0), bevel=0.008, segs=2),
        box_mesh((0.08, 2.8, 0.20), (3.41, 0, 0), bevel=0.008, segs=2),
        # 墙脚线脚 + 上部压条（贴在走廊侧墙面上，收在墙厚内）
        box_mesh((6.82, 0.12, 0.04), (0, -1.34, 0.08), bevel=0.006, segs=2),
        box_mesh((6.82, 0.10, 0.04), (0, 1.32, 0.08), bevel=0.006, segs=2),
    ]
    assemble("Dorm1F_Vestibule_N", n_parts, mat_wall, coll, (9.75, 1.4, -84.1),
             atlas="house", zone="plaster", scale=2.0)

    # 门厅隔墙 E（旧盒 0.2×2.8×1.5 @ (13.3,1.4,-83.25)）
    e_parts = [
        box_mesh((0.2, 2.8, 1.5), bevel=0.010, segs=2),
        box_mesh((0.20, 2.8, 0.08), (0, 0, -0.71), bevel=0.008, segs=2),
        box_mesh((0.20, 2.8, 0.08), (0, 0, 0.71), bevel=0.008, segs=2),
        box_mesh((0.04, 0.12, 1.42), (0.08, -1.34, 0), bevel=0.006, segs=2),
        box_mesh((0.04, 0.10, 1.42), (0.08, 1.32, 0), bevel=0.006, segs=2),
    ]
    assemble("Dorm1F_Vestibule_E", e_parts, mat_wall, coll, (13.3, 1.4, -83.25),
             atlas="house", zone="plaster", scale=2.0)

    # 2F 走廊踢脚 N/S（旧盒 13.7×0.12×0.03；叠级剖面：下脚条 + 主板 + 上压条）
    for tag, z in (("N", -83.985), ("S", -82.015)):
        skirt_parts = [
            box_mesh((13.7, 0.05, 0.03), (0, -0.035, 0), bevel=0.004, segs=1),   # 下脚条
            box_mesh((13.7, 0.055, 0.026), (0, 0.012, 0), bevel=0.004, segs=1),  # 主板
            box_mesh((13.7, 0.025, 0.032), (0, 0.050, 0), bevel=0.004, segs=1),   # 上压条
        ]
        assemble(f"CorridorSkirt_{tag}", skirt_parts, mat_skirt, coll, (13.45, 3.06, z),
                 atlas="dorm", zone="darkwood", scale=1.0)


# ══════════════════════════ E/F. 墙壳 + 墙裙/门套 ══════════════════════════
def shell_wall_parts(size, thick_axis, edge_strips=True):
    """墙壳主体 + 转角收边（全部收在旧盒 AABB 内，避免与相邻墙共面 z-fighting）。"""
    sx, sy, sz = size
    parts = [box_mesh(size, bevel=0.008, segs=2)]
    if edge_strips:
        if thick_axis == 'x':  # 墙厚沿 X，两端在 Z 向
            parts.append(box_mesh((sx, sy, 0.06), (0, 0, -(sz / 2.0 - 0.03)),
                                  bevel=0.006, segs=2))
            parts.append(box_mesh((sx, sy, 0.06), (0, 0, (sz / 2.0 - 0.03)),
                                  bevel=0.006, segs=2))
        else:                  # 墙厚沿 Z，两端在 X 向
            parts.append(box_mesh((0.06, sy, sz), (-(sx / 2.0 - 0.03), 0, 0),
                                  bevel=0.006, segs=2))
            parts.append(box_mesh((0.06, sy, sz), ((sx / 2.0 - 0.03), 0, 0),
                                  bevel=0.006, segs=2))
    return parts


def build_water_shell(scene, mat):
    """P2-5 水房新址 x[45.800,51.135] z[-35.41,-33.49]：西墙 x=45.800..45.900 开 1.60×2.40 门洞。"""
    coll = new_collection(scene, "dorm_water_shell")
    wx0, wx1 = 45.900, 51.135          # 室内净 x（西墙内皮 45.900）
    wz_n, wz_s = -35.41, -33.49
    floor_y, room_h, wall_t = 3.0, 3.0, 0.10
    w_door_w, w_door_h = 1.60, 2.40
    wcz = (wz_n + wz_s) / 2.0          # -34.45
    wall_x = 45.800 + wall_t / 2.0     # 45.850 西墙中心

    # WA = 北墙垛（门洞北侧 z[-35.41,-35.25]）；WS_P0 = 南墙垛（z[-33.65,-33.49]）
    assemble("Dorm2F_Water_WA",
             shell_wall_parts((wall_t, room_h, 0.16), 'x'),
             mat, coll, (wall_x, floor_y + room_h / 2.0, wz_n + 0.08),
             atlas="house", zone="plaster", scale=2.0)
    assemble("Dorm2F_Water_WS_P0",
             shell_wall_parts((wall_t, room_h, 0.16), 'x'),
             mat, coll, (wall_x, floor_y + room_h / 2.0, wz_s - 0.08),
             atlas="house", zone="plaster", scale=2.0)
    lintel_h = room_h - w_door_h
    assemble("Dorm2F_Water_WS_Lintel",
             shell_wall_parts((wall_t, lintel_h, w_door_w), 'x'),
             mat, coll, (wall_x, floor_y + w_door_h + lintel_h / 2.0, wcz),
             atlas="house", zone="plaster", scale=2.0)
    # WS_P1 = 门洞地面门槛薄条（0.02 高，无碰撞）
    assemble("Dorm2F_Water_WS_P1",
             [box_mesh((wall_t, 0.02, w_door_w), bevel=0.004, segs=1)],
             mat, coll, (wall_x, floor_y + 0.01, wcz),
             atlas="house", zone="plaster", scale=2.0)


def build_water_finish(scene, mat_tile, mat_trim):
    coll = new_collection(scene, "dorm_water_finish")
    x0, x1 = 45.900, 51.135
    zN, zS = -35.41, -33.49
    cx, cz = (x0 + x1) / 2.0, (zN + zS) / 2.0   # 48.5175 / -34.45
    door_w = 1.60
    open_l, open_r = cz - door_w / 2.0, cz + door_w / 2.0   # -35.25 / -33.65

    def band(size, center, name):
        sx, sy, sz = size
        parts = [
            box_mesh(size, bevel=0.006, segs=2),
            box_mesh((sx, 0.07, sz), (0, sy / 2.0 - 0.035, 0), bevel=0.004, segs=1),
            box_mesh((sx, 0.06, sz), (0, -sy / 2.0 + 0.03, 0), bevel=0.004, segs=1),
        ]
        assemble(name, parts, mat_tile, coll, center, tile_uv=(2.0, 1.0))

    # Back=北墙（水槽墙）x 5.1；L=南墙 5.1；R=东墙 1.86；Front_L/R=西墙门洞两侧墙垛 0.16
    band((5.10, 1.5, 0.04), (cx, 3.75, zN + 0.02), "Dorm2F_Water_TileBand_Back")
    band((5.10, 1.5, 0.04), (cx, 3.75, zS - 0.02), "Dorm2F_Water_TileBand_L")
    band((0.04, 1.5, 1.86), (x1 - 0.02, 3.75, cz), "Dorm2F_Water_TileBand_R")
    band((0.04, 1.5, 0.16), (x0 + 0.02, 3.75, zN + 0.08), "Dorm2F_Water_TileBand_Front_L")
    band((0.04, 1.5, 0.16), (x0 + 0.02, 3.75, zS - 0.08), "Dorm2F_Water_TileBand_Front_R")

    # 门套：西墙 x=45.80 走廊侧（x≈45.74）；门洞 z[-35.25,-33.65]，净高 2.40
    trim_x = 45.80 - 0.06
    head_parts = [
        box_mesh((0.12, 0.08, 1.96), bevel=0.006, segs=2),
        box_mesh((0.03, 0.05, 1.80), (-0.035, 0, 0), bevel=0.004, segs=1),
    ]
    assemble("Dorm2F_Water_DoorTrim_0", head_parts, mat_trim, coll, (trim_x, 5.44, cz),
             atlas="house", zone="wood", scale=0.8)
    for tag, tz in (("1", open_l - 0.045), ("2", open_r + 0.045)):
        jamb_parts = [
            box_mesh((0.12, 2.40, 0.09), bevel=0.006, segs=2),
            box_mesh((0.03, 2.28, 0.05), (-0.035, 0, 0), bevel=0.004, segs=1),
        ]
        assemble(f"Dorm2F_Water_DoorTrim_{tag}", jamb_parts, mat_trim, coll, (trim_x, 4.2, tz),
                 atlas="house", zone="wood", scale=0.8)
    handle_parts = [
        box_mesh((0.04, 0.08, 0.05), bevel=0.006, segs=2),
        cyl_mesh((0, 0, 0), 0.014, 0.03, axis='x', sides=12),
    ]
    assemble("Dorm2F_Water_DoorTrim_3", handle_parts, mat_trim, coll,
             (trim_x - 0.07, 4.0, open_r - 0.12),
             atlas="house", zone="wood", scale=0.8)


def build_room203_shell(scene, mat):
    """P2-5 203 新址：西段全进深 x[27.085,30.385] z[-35.41,-33.49]；东墙 x=30.385..30.485，
    南带 z[-34.31,-33.49] 0.82m 开 0.82×2.10 门洞（高 2.10）。"""
    coll = new_collection(scene, "dorm_room203_shell")
    x0, x1 = 27.085, 30.385
    z_n, z_s = -35.41, -33.49
    cx, cz = (x0 + x1) / 2.0, (z_n + z_s) / 2.0   # 28.735 / -34.45
    floor_y, room_h, wall_t = 3.0, 3.0, 0.10
    wall_y = floor_y + room_h / 2.0
    door_h = 2.10
    door_z0, door_z1 = -34.31, -33.49             # 0.82m
    door_cz = (door_z0 + door_z1) / 2.0           # -33.90

    # WA 西墙 / WN 北墙：贴建壳内皮的 2cm 装饰墙板（避免与外壳共面 z-fight）
    assemble("Dorm2F_RoomL0_WA",
             shell_wall_parts((0.02, room_h, 1.92), 'x', edge_strips=False),
             mat, coll, (x0 + 0.01, wall_y, cz),
             atlas="house", zone="plaster", scale=2.0)
    assemble("Dorm2F_RoomL0_WN",
             shell_wall_parts((3.30, room_h, 0.02), 'z', edge_strips=False),
             mat, coll, (cx, wall_y, z_n + 0.01),
             atlas="house", zone="plaster", scale=2.0)
    # WB 东墙北段实体 z[-35.41,-34.31]（厚 0.10，x[30.385,30.485]）
    assemble("Dorm2F_RoomL0_WB",
             shell_wall_parts((wall_t, room_h, door_z0 - z_n), 'x'),
             mat, coll, (x1 + wall_t / 2.0, wall_y, (z_n + door_z0) / 2.0),
             atlas="house", zone="plaster", scale=2.0)
    # WS_Lintel 门楣 y[5.10,6.00] 跨门洞 z[-34.31,-33.49]
    assemble("Dorm2F_RoomL0_WS_Lintel",
             shell_wall_parts((wall_t, room_h - door_h, door_z1 - door_z0), 'x'),
             mat, coll, (x1 + wall_t / 2.0, floor_y + door_h + (room_h - door_h) / 2.0, door_cz),
             atlas="house", zone="plaster", scale=2.0)
    # WS_P0 门洞北侧门框贴边（z[-34.35,-34.31]，不侵 0.82 开口）
    assemble("Dorm2F_RoomL0_WS_P0",
             shell_wall_parts((wall_t, door_h, 0.04), 'x'),
             mat, coll, (x1 + wall_t / 2.0, floor_y + door_h / 2.0, door_z0 - 0.02),
             atlas="house", zone="plaster", scale=2.0)
    # WS_P1 门槛薄条（0.02 高，无碰撞）
    assemble("Dorm2F_RoomL0_WS_P1",
             [box_mesh((wall_t, 0.02, door_z1 - door_z0), bevel=0.004, segs=1)],
             mat, coll, (x1 + wall_t / 2.0, floor_y + 0.01, door_cz),
             atlas="house", zone="plaster", scale=2.0)


def build_room203_trim(scene, mat_trim):
    """P2-5 203 东墙门洞（x=30.485 走廊侧，z[-34.31,-33.49] 0.82×2.10）门套 4 件：楣/北柱/南柱/把手（纯视觉）。"""
    coll = new_collection(scene, "dorm_room203_trim")
    face_x = 30.485
    trim_x = face_x + 0.06            # 门套凸出走廊侧 0.12（x[30.485,30.605]）
    door_z0, door_z1 = -34.31, -33.49
    door_cz = (door_z0 + door_z1) / 2.0
    door_h = 2.10
    head_parts = [
        box_mesh((0.12, 0.08, 1.06), bevel=0.006, segs=2),
        box_mesh((0.03, 0.05, 0.90), (0.035, 0, 0), bevel=0.004, segs=1),
    ]
    assemble("Dorm2F_RoomL0_DoorTrim_0", head_parts, mat_trim, coll,
             (trim_x, 3.0 + door_h + 0.04, door_cz), atlas="house", zone="wood", scale=0.8)
    for tag, tz in (("1", door_z0 - 0.045), ("2", door_z1 + 0.045)):
        jamb_parts = [
            box_mesh((0.12, door_h, 0.09), bevel=0.006, segs=2),
            box_mesh((0.03, door_h - 0.12, 0.05), (0.035, 0, 0), bevel=0.004, segs=1),
        ]
        assemble(f"Dorm2F_RoomL0_DoorTrim_{tag}", jamb_parts, mat_trim, coll,
                 (trim_x, 3.0 + door_h / 2.0, tz), atlas="house", zone="wood", scale=0.8)
    handle_parts = [
        box_mesh((0.04, 0.08, 0.05), bevel=0.006, segs=2),
        cyl_mesh((0, 0, 0), 0.014, 0.03, axis='x', sides=12),
    ]
    assemble("Dorm2F_RoomL0_DoorTrim_3", handle_parts, mat_trim, coll,
             (trim_x + 0.07, 3.0 + 1.0, door_z1 + 0.13), atlas="house", zone="wood", scale=0.8)


def build_room203_skirt(scene, mat):
    coll = new_collection(scene, "dorm_room203_skirt")
    x0, x1 = 27.085, 30.385
    z_n, z_s = -35.41, -33.49
    cx, cz = (x0 + x1) / 2.0, (z_n + z_s) / 2.0
    # SkirtN 沿 X（北墙 3.26）
    n_parts = [
        box_mesh((3.26, 0.04, 0.02), (0, -0.02, 0), bevel=0.003, segs=1),
        box_mesh((3.26, 0.03, 0.018), (0, 0.018, 0), bevel=0.003, segs=1),
        box_mesh((3.26, 0.018, 0.022), (0, 0.036, 0), bevel=0.003, segs=1),
    ]
    assemble("SkirtN", n_parts, mat, coll, (cx, 3.04, z_n + 0.01),
             atlas="dorm", zone="darkwood", scale=1.0)
    # SkirtW 西墙沿 Z 1.88
    w_parts = [
        box_mesh((0.02, 0.04, 1.88), (0, -0.02, 0), bevel=0.003, segs=1),
        box_mesh((0.018, 0.03, 1.88), (0, 0.018, 0), bevel=0.003, segs=1),
        box_mesh((0.022, 0.018, 1.88), (0, 0.036, 0), bevel=0.003, segs=1),
    ]
    assemble("SkirtW", w_parts, mat, coll, (x0 + 0.01, 3.04, cz),
             atlas="dorm", zone="darkwood", scale=1.0)
    # SkirtE 东墙北段沿 Z 1.04（z[-35.39,-34.35]）
    e_parts = [
        box_mesh((0.02, 0.04, 1.04), (0, -0.02, 0), bevel=0.003, segs=1),
        box_mesh((0.018, 0.03, 1.04), (0, 0.018, 0), bevel=0.003, segs=1),
        box_mesh((0.022, 0.018, 1.04), (0, 0.036, 0), bevel=0.003, segs=1),
    ]
    assemble("SkirtE", e_parts, mat, coll, (x1 - 0.01, 3.04, (z_n + (-34.31)) / 2.0),
             atlas="dorm", zone="darkwood", scale=1.0)


# ══════════════════════════ G. dorm_supplies_station（11 mesh）═════════════════════════
def build_supplies(scene, mat):
    coll = new_collection(scene, "dorm_supplies_station")
    for t in range(2):
        tx = 21.0 + t * 1.6
        tz = -75.6
        # 桌面：面板 + 两侧裙板 + 端档（裙板挂在桌板 mesh 内，腿 mesh 保持单腿）
        top_parts = [
            box_mesh((1.6, 0.06, 0.7), bevel=0.010, segs=2),
            box_mesh((1.52, 0.08, 0.04), (0, -0.06, -0.31), bevel=0.005, segs=1),
            box_mesh((1.52, 0.08, 0.04), (0, -0.06, 0.31), bevel=0.005, segs=1),
            box_mesh((0.10, 0.10, 0.62), (-0.72, -0.05, 0), bevel=0.005, segs=1),
            box_mesh((0.10, 0.10, 0.62), (0.72, -0.05, 0), bevel=0.005, segs=1),
        ]
        assemble(f"DormSupplies_Desk_{t}_Top", top_parts, mat, coll, (tx, 0.73, tz),
                 atlas="house", zone="wood", scale=0.9)
        # 桌腿：方腿微收分（单腿 mesh，AABB 即旧腿盒口径）
        for l in range(4):
            lx = tx + (-0.7 if l < 2 else 0.7)
            lz = tz + (-0.28 if l % 2 == 0 else 0.28)
            leg_parts = [
                box_mesh((0.05, 0.70, 0.05), bevel=0.006, segs=2,
                         taper_bot=0.8, taper_top=1.0),
            ]
            assemble(f"DormSupplies_Desk_{t}_Leg_{l}", leg_parts, mat, coll, (lx, 0.35, lz),
                         atlas="dorm", zone="iron", scale=0.6)

    # 签字本（薄板 + 折边）
    sheet_parts = [
        box_mesh((0.22, 0.012, 0.30), bevel=0.004, segs=1),
        box_mesh((0.20, 0.008, 0.03), (0, 0.006, -0.13), bevel=0.002, segs=1),
    ]
    assemble("DormSupplies_SignSheet", sheet_parts, mat, coll, (23.18, 0.766, -75.48),
             atlas="dorm", zone="linen", scale=0.5)


# ══════════════════════════ H. dorm_404_door（5 mesh）═════════════════════════
def build_404_door(scene, mat):
    coll = new_collection(scene, "dorm_404_door")
    floor_y, door_x, door_z = 9.0, 25.62, -83.0
    door_w, door_h = 1.1, 2.15
    center_y = floor_y + door_h / 2.0

    # 门板：板体 + 上下两块格心（正反面压线）
    panel_parts = [
        box_mesh((0.12, door_h, door_w), bevel=0.010, segs=2),
        # 上格心
        box_mesh((0.03, 0.78, 0.82), (-0.045, 0.32, 0), bevel=0.006, segs=1),
        box_mesh((0.03, 0.78, 0.82), (0.045, 0.32, 0), bevel=0.006, segs=1),
        # 下格心
        box_mesh((0.03, 0.56, 0.82), (-0.045, -0.55, 0), bevel=0.006, segs=1),
        box_mesh((0.03, 0.56, 0.82), (0.045, -0.55, 0), bevel=0.006, segs=1),
    ]
    assemble("Dorm404_DoorPanel", panel_parts, mat, coll, (door_x, center_y, door_z),
             atlas="dorm", zone="darkwood", scale=0.9)

    # 门楣（旧盒 0.16×0.12×1.28）
    lintel_parts = [
        box_mesh((0.16, 0.12, door_w + 0.18), bevel=0.008, segs=2),
        box_mesh((0.05, 0.05, door_w + 0.06), (0, 0, 0), bevel=0.004, segs=1),
    ]
    assemble("Dorm404_Lintel", lintel_parts, mat, coll,
             (door_x, floor_y + door_h + 0.06, door_z),
             atlas="dorm", zone="darkwood", scale=0.9)

    # 双门套（N/S）
    for tag, z in (("N", door_z - door_w / 2.0 - 0.045), ("S", door_z + door_w / 2.0 + 0.045)):
        jamb_parts = [
            box_mesh((0.16, door_h, 0.09), bevel=0.008, segs=2),
            box_mesh((0.05, door_h - 0.12, 0.05), (0, 0, 0), bevel=0.004, segs=1),
        ]
        assemble(f"Dorm404_Jamb{tag}", jamb_parts, mat, coll, (door_x, center_y, z),
                 atlas="dorm", zone="darkwood", scale=0.9)

    # 旧毛巾：折叠布片 + 褶皱棱（收在旧盒 0.10×0.05×0.42 内）
    towel_parts = [
        box_mesh((0.10, 0.05, 0.42), bevel=0.012, segs=3),
        box_mesh((0.09, 0.02, 0.36), (0, -0.02, 0), bevel=0.006, segs=2),
    ]
    # 褶皱棱（三道细棱，沿 Z 向起伏）
    for k in range(3):
        fz = -0.13 + k * 0.13
        towel_parts.append(box_mesh((0.102, 0.018, 0.03), (0, 0.018, fz),
                                    bevel=0.006, segs=2))
    assemble("Dorm404_Towel", towel_parts, mat, coll,
             (door_x - 0.09, floor_y + 0.03, door_z + 0.18),
             atlas="dorm", zone="linen", scale=0.5)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    # 旧 GLB 材质名沿用（运行期按名覆盖；兜底共享克隆同旧口径）
    mat_p018 = make_material("P018Dorm", (0.55, 0.52, 0.48))
    mat_floor = make_material("DormFloor", (0.72, 0.70, 0.66))
    mat_skirt = make_material("DormSkirt", (0.55, 0.53, 0.49))
    mat_wall = make_material("DormWall", (0.78, 0.76, 0.71))
    mat_tile = make_material("WashTile", (0.62, 0.66, 0.68))
    mat_trim = make_material("DormDoorTrim", (0.54, 0.42, 0.31))

    build_upper_floors(scene, mat_p018)
    build_stair_flight(scene, mat_p018)
    build_4f_details(scene, mat_p018)
    build_hall_trim(scene, mat_floor, mat_skirt)
    build_water_shell(scene, mat_wall)
    build_water_finish(scene, mat_tile, mat_trim)
    build_room203_shell(scene, mat_wall)
    build_room203_trim(scene, mat_trim)
    build_room203_skirt(scene, mat_skirt)
    build_supplies(scene, mat_p018)
    build_404_door(scene, mat_p018)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S56_INTERIOR_REAL_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

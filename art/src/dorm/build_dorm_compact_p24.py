"""P2-4（2026-12-31）光明院（宿舍）紧凑薄壳 + 楼板/楼梯/走廊/4F 细节/立面附件 资产重导源。

把可进入宿舍「光明院」按冻结坐标（CampusLayout.GuangMing：中心 (39.11,-34.45)、24.65×2.52、
4 层 12m 沿用）压成薄壳并把 P2-4 范围内的结构件全部重导到新址：
  A. dorm_shell_real_s57：DormitoryBuilding（24.65×12×2.52 外壳：墙板内缩 0.08 + 四角壁柱
     到冻结包络；南立面正中 1.2×2.4 门洞；20 樘真窗洞——南/北长边各 4×2 跨 1.94×2.04、
     东西山墙各 2 跨 1.80×2.04；**不再含旧 3.2m 门厅隔墙**）+ DormitoryBuilding_RoofTrim
     （24.65×0.6×2.52 屋面板 @(39.11,12.3,-34.45)，footprint = 冻结 AABB）。
  B. dorm_floor_stairs_real_s57：Dorm2F_Slab_N/S/W/E 四块（拼满净空 24.05×1.92，楼梯井
     3.08×1.4 @x[30.385,33.465] z[-35.15,-33.75]）+ Step_1..11 + Dorm1F_Floor 24.05×0.1×1.92。
  C. dorm_upper_floors：3F/4F 楼板各 4 块 + StairPlatform（10 mesh，y=5.9/8.9）。
  D. dorm_stair_flight：11 薄踏板 + 2 栏板（13 mesh，局部 y 相对层底，新楼梯 x/z）。
  E. dorm_4f_corridor_details：11 mesh（world 坐标，新 4F 走廊比例落位）。
  F. dorm_hall_trim：CorridorSkirt_N/S 迁到新 2F 走廊（长 16.6）；Dorm1F_Vestibule_N/E 属
     P2-5 门厅范围原样保留旧坐标（旧声未动，交接 P2-5）。
  G. dorm_dressing：14 mesh（原正立面外挑件在 2.52m 进深冻结包络内无外挑余量 → 重做为
     门洞内石套/内开双扇门/门槛 + 1F 走廊明线电表箱/接线盒/落水管/楼梯扶手，全部收在
     冻结 AABB 内；节点名逐字保留）。
  H. dorm_plinth_lintel：5 段勒脚（贴新墙皮）+ 隐藏 PorchLintel_Dorm（占位保名）。
  I. dorm_parapets：Parapet_Dorm_F/B/L/R + ParapetCap_Dorm_F/B/L/R（收在冻结 AABB 内）。
  J. dorm_door_canopy：门口檐口 3 件（DoorCanopy_Slab/Brace_L/Brace_R，收在 AABB 内）。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/src/dorm/build_dorm_compact_p24.py -- --out art/src/dorm/dorm_compact_p24.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/dorm/dorm_compact_p24.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/dorm --only dorm_shell_real_s57,dorm_floor_stairs_real_s57,... --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

# ── 冻结坐标（与 src/World/CampusLayout.cs 派生锚点逐值一致）────────────────────
CX, CZ = 39.11, -34.45
WIDTH, DEPTH, HEIGHT = 24.65, 2.52, 12.0
X0, X1 = CX - WIDTH / 2.0, CX + WIDTH / 2.0        # 26.785 / 51.435
Z0, Z1 = CZ - DEPTH / 2.0, CZ + DEPTH / 2.0        # -35.71 / -33.19
WALL = 0.30
INSET = 0.08
IX0, IX1 = X0 + WALL, X1 - WALL                     # 27.085 / 51.135
IZ0, IZ1 = Z0 + WALL, Z1 - WALL                     # -35.41 / -33.49
ZW_S, ZW_N = Z1 - INSET, Z0 + INSET                 # -33.27 / -35.63
XW_W, XW_E = X0 + INSET, X1 - INSET                 # 26.865 / 51.355
DOOR_HALF, DOOR_H = 0.60, 2.40
WELL_X0, WELL_X1 = IX0 + 3.30, IX0 + 3.30 + 3.08    # 30.385 / 33.465
STEP_RUN, STEP_RISE, STAIR_W, STEP_N = 0.28, 0.25, 1.10, 11
# P2-4R 方案 A（应急梯宽 1.10）：梯/井整体贴北内墙（z[-35.41,-34.31]，z 心 -34.86）；南侧通长走道 z[-34.31,-33.49] 0.82m。
WELL_Z0, WELL_Z1 = IZ0, IZ0 + STAIR_W                 # -35.41 / -34.31
WELL_ZC = (WELL_Z0 + WELL_Z1) / 2.0                   # -34.86
PLAT_X1 = WELL_X1 + 0.72                              # 34.185
SOUTH_ZC = (WELL_Z1 + IZ1) / 2.0                      # -33.90
FULL_ZC = (IZ0 + IZ1) / 2.0                           # -34.45
WIN_ROWS = (2.3, 6.4)
WIN_OFFS = (-7.20, -2.45, 2.45, 7.20)
HOLE_W, HOLE_H = 1.94, 2.04
GABLE_HOLE_W = 1.80
SLAB_T = 0.2

# 图集分区（同 gen_*_textures.py / build_dorm_interior_real_s56.py）
HOUSE_ZONE = {"plaster": (0.02, 0.66, 0.33, 0.98), "steel": (0.68, 0.66, 0.98, 0.98),
              "wood": (0.02, 0.35, 0.33, 0.65), "stone": (0.68, 0.35, 0.98, 0.65),
              "roofdark": (0.68, 0.02, 0.98, 0.32)}
DORM_ZONE = {"wood": (0.02, 0.52, 0.48, 0.98), "iron": (0.52, 0.52, 0.98, 0.98),
             "linen": (0.02, 0.02, 0.34, 0.48), "quilt": (0.35, 0.02, 0.66, 0.48),
             "darkwood": (0.67, 0.02, 0.98, 0.48)}
SITE_PROPS_ZONE = {"rubber": (0.35, 0.02, 0.66, 0.32)}
ZONE_TABLES = {"house": HOUSE_ZONE, "dorm": DORM_ZONE, "site_props": SITE_PROPS_ZONE}


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    # 两个 blend 分批：floor = dorm_floor_stairs_real_s57（Step_1..11）/ main = 其余集合
    # （dorm_stair_flight 也有 Step_1..11：同文件内 Blender 会给重名对象加 .001 后缀，故分文件导出）
    ap.add_argument("--part", default="main", choices=("main", "floor", "all"))
    return ap.parse_args(argv)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.86
    return mat


# ── bmesh 基础件（s56/s57 同源；Godot 局部 (x,y,z) → Blender (x,-z,y)）──────────
def finalize_bm(bm, main_set=None, round_=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if round_:
        for f in bm.faces:
            f.smooth = True
        for e in bm.edges:
            e.smooth = len(e.link_faces) == 2
    else:
        if main_set is None:
            main_set = {f for f in bm.faces if f.calc_area() >= 0.006}
        main_set = set(main_set)
        for f in bm.faces:
            f.smooth = f not in main_set
        for e in bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = (e.link_faces[0] not in main_set and e.link_faces[1] not in main_set)
            else:
                e.smooth = False
    me = bpy.data.meshes.new("tmp")
    bm.to_mesh(me)
    bm.free()
    return me


def box_mesh(size, center=(0.0, 0.0, 0.0), bevel=0.0, segs=2, taper_bot=1.0, taper_top=1.0):
    """Godot 局部坐标盒体：局部 (lx, ly, lz) → Blender (lx, -lz, ly)。"""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    cx, cy, cz = center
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
        v.co = Vector((lx, -lz, ly))
    main = set(bm.faces)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=bevel,
                        offset_type='OFFSET', segments=segs, profile=0.5,
                        affect='EDGES', clamp_overlap=True)
    return finalize_bm(bm, main)


def profile_mesh(profile_zy, x0, x1, bevel=0.0, segs=2):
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
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=bevel,
                        offset_type='OFFSET', segments=segs, profile=0.5,
                        affect='EDGES', clamp_overlap=True)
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
            bm.faces.new((ra[k], ra[(k + 1) % sides], rb[(k + 1) % sides], rb[k]))
    if caps:
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[-1])
    return finalize_bm(bm, round_=True)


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
    return lathe_mesh([(radius, cy - h), (rt, cy + h)], sides, cap_bottom=True, cap_top=True)


def lathe_mesh(profile_ry, segments, round_=True, cap_bottom=True, cap_top=False):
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
    return finalize_bm(bm, round_=round_)


def roll_mesh(me, roll_deg: float):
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
    if abs(yaw_deg) < 1e-6:
        return
    M = Matrix.Rotation(math.radians(yaw_deg), 4, 'Z')
    bm = bmesh.new()
    bm.from_mesh(me)
    for v in bm.verts:
        v.co = M @ v.co
    bm.to_mesh(me)
    bm.free()


# ── UV ─────────────────────────────────────────────────────────────────────────
def make_world_uv(tile=2.0):
    def fn(mesh):
        layer = mesh.uv_layers.new(name="UVMap")
        for poly in mesh.polygons:
            n = poly.normal
            nx, ny_up, nz = abs(n.x), abs(n.z), abs(n.y)
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                gx, gy, gz = co.x, co.z, -co.y
                if ny_up >= nx and ny_up >= nz:
                    a, b = gx, gz
                elif nx >= ny_up and nx >= nz:
                    a, b = gz, gy
                else:
                    a, b = gx, gy
                layer.data[li].uv = (a / tile, b / tile)
    return fn


def make_floor_uv(center, size, tile=2.0):
    cx, cy, cz = center
    sx, sy, sz = size
    ox, oy, oz = cx - sx / 2.0, cy - sy / 2.0, cz - sz / 2.0

    def fn(mesh):
        layer = mesh.uv_layers.new(name="UVMap")
        for poly in mesh.polygons:
            n = poly.normal
            nx, ny_up, nz = abs(n.x), abs(n.z), abs(n.y)
            for li in poly.loop_indices:
                co = mesh.vertices[mesh.loops[li].vertex_index].co
                gx, gy, gz = cx + co.x, cy + co.z, cz - co.y
                if ny_up >= nx and ny_up >= nz:
                    u, v = (gx - ox) / tile, (gz - oz) / tile
                elif nx >= ny_up and nx >= nz:
                    u, v = (gz - oz) / tile, (gy - oy) / tile
                else:
                    u, v = (gx - ox) / tile, (gy - oy) / tile
                layer.data[li].uv = (u, v)
    return fn


def _box_uv(mesh, func):
    mesh.update()
    layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        n = poly.normal
        nx, ny_up, nz = abs(n.x), abs(n.z), abs(n.y)
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if ny_up >= nx and ny_up >= nz:
                a, b = gx, gz
            elif nx >= ny_up and nx >= nz:
                a, b = gz, gy
            else:
                a, b = gx, gy
            layer.data[li].uv = func(a, b)
    return layer


def add_zone_uv(mesh, atlas, zone, scale=1.5):
    u0, v0, u1, v1 = ZONE_TABLES[atlas][zone]
    mu = 0.02 * (u1 - u0)
    mv = 0.02 * (v1 - v0)
    wu = u1 - u0 - 2 * mu
    wv = v1 - v0 - 2 * mv
    return _box_uv(mesh, lambda a, b: (u0 + mu + ((a / scale) % 1.0) * wu,
                                       v0 + mv + ((b / scale) % 1.0) * wv))


def add_world_tile_uv(mesh, tile_u, tile_v):
    return _box_uv(mesh, lambda a, b: ((a / tile_u) % 1.0, (b / tile_v) % 1.0))


def assemble(name, meshes, mat, coll, loc_godot=(0.0, 0.0, 0.0), uv_fn=None,
             atlas=None, zone=None, scale=1.5, tile_uv=None):
    bm = bmesh.new()
    for me in meshes:
        bm.from_mesh(me)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in meshes:
        bpy.data.meshes.remove(me)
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
    if uv_fn is not None:
        uv_fn(out)
    elif zone is not None:
        add_zone_uv(out, atlas, zone, scale)
    elif tile_uv is not None:
        add_world_tile_uv(out, *tile_uv)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = (loc_godot[0], -loc_godot[2], loc_godot[1])
    coll.objects.link(ob)
    return ob


def new_collection(scene, name):
    coll = bpy.data.collections.new(name)
    scene.collection.children.link(coll)
    return coll


# ══════════════════════ A. dorm_shell_real_s57（2 mesh）══════════════════════
def _grid_cells(breaks_a, breaks_y, holes):
    """把带矩形洞的墙面拆成实心网格盒（holes: (a_lo,a_hi,y_lo,y_hi) 绝对坐标）。"""
    cells = []
    for ia in range(len(breaks_a) - 1):
        a0, a1 = breaks_a[ia], breaks_a[ia + 1]
        if a1 - a0 < 1e-6:
            continue
        am = (a0 + a1) / 2.0
        for iy in range(len(breaks_y) - 1):
            y0, y1 = breaks_y[iy], breaks_y[iy + 1]
            if y1 - y0 < 1e-6:
                continue
            ym = (y0 + y1) / 2.0
            if any(lo < am < hi and ylo < ym < yhi for lo, hi, ylo, yhi in holes):
                continue
            cells.append((a0, a1, y0, y1))
    return cells


def _dedup(vals):
    out = []
    for v in sorted(vals):
        if not out or abs(v - out[-1]) > 1e-5:
            out.append(v)
    return out


def build_shell(scene, mat):
    coll = new_collection(scene, "dorm_shell_real_s57")
    parts = []

    # ── 四角壁柱 0.30×0.30×12：外皮 = 冻结包络（外壳 AABB 精确 24.65×12×2.52），内皮 = 室内净空 ──
    for px0, pz0 in ((X0, Z1 - WALL), (X1 - WALL, Z1 - WALL), (X0, Z0), (X1 - WALL, Z0)):
        parts.append(box_mesh((WALL, HEIGHT, WALL),
                              (px0 + WALL / 2.0, HEIGHT / 2.0, pz0 + WALL / 2.0)))

    t = WALL - INSET  # 墙板厚 0.22：外面内缩 0.08、内面即室内净空面

    # ── 南立面墙板（z ∈ [IZ1, ZW_S]）：门洞 1.2×2.4 + 1F/3F 各 4 跨真窗洞 ──
    holes_s = [(CX - DOOR_HALF, CX + DOOR_HALF, 0.0, DOOR_H)]
    for wy in WIN_ROWS:
        for off in WIN_OFFS:
            wx = CX + off
            holes_s.append((wx - HOLE_W / 2.0, wx + HOLE_W / 2.0, wy - 1.04, wy + 1.00))
    ba = _dedup([IX0, IX1] + [v for h in holes_s for v in (h[0], h[1])])
    by = _dedup([0.0, HEIGHT] + [v for h in holes_s for v in (h[2], h[3])])
    for a0, a1, y0, y1 in _grid_cells(ba, by, holes_s):
        parts.append(box_mesh((a1 - a0, y1 - y0, t),
                              ((a0 + a1) / 2.0, (y0 + y1) / 2.0, (IZ1 + ZW_S) / 2.0)))

    # ── 北立面墙板（z ∈ [ZW_N, IZ0]）：8 跨真窗洞 ──
    holes_n = []
    for wy in WIN_ROWS:
        for off in WIN_OFFS:
            wx = CX + off
            holes_n.append((wx - HOLE_W / 2.0, wx + HOLE_W / 2.0, wy - 1.04, wy + 1.00))
    ba = _dedup([IX0, IX1] + [v for h in holes_n for v in (h[0], h[1])])
    by = _dedup([0.0, HEIGHT] + [v for h in holes_n for v in (h[2], h[3])])
    for a0, a1, y0, y1 in _grid_cells(ba, by, holes_n):
        parts.append(box_mesh((a1 - a0, y1 - y0, t),
                              ((a0 + a1) / 2.0, (y0 + y1) / 2.0, (ZW_N + IZ0) / 2.0)))

    # ── 西山墙 / 东山墙（x ∈ [XW_*, IX*/IX*]）：1F/3F 各 1 跨真窗洞（z 宽 1.80） ──
    holes_g = []
    for wy in WIN_ROWS:
        holes_g.append((CZ - GABLE_HOLE_W / 2.0, CZ + GABLE_HOLE_W / 2.0, wy - 1.04, wy + 1.00))
    ba = _dedup([IZ0, IZ1] + [v for h in holes_g for v in (h[0], h[1])])
    by = _dedup([0.0, HEIGHT] + [v for h in holes_g for v in (h[2], h[3])])
    for a0, a1, y0, y1 in _grid_cells(ba, by, holes_g):
        parts.append(box_mesh((t, y1 - y0, a1 - a0),
                              ((XW_W + IX0) / 2.0, (y0 + y1) / 2.0, (a0 + a1) / 2.0)))
        parts.append(box_mesh((t, y1 - y0, a1 - a0),
                              ((IX1 + XW_E) / 2.0, (y0 + y1) / 2.0, (a0 + a1) / 2.0)))

    # ── 顶板（y ∈ [11.7,12]，四边咬入墙体 0.1；内墙顶 = 顶板底 11.7） ──
    parts.append(box_mesh((WIDTH - 0.20, 0.30, DEPTH - 0.20), (CX, 11.85, CZ)))

    assemble("DormitoryBuilding", parts, mat, coll, (0.0, 0.0, 0.0), make_world_uv(2.0))

    # ── 屋面板 24.65×0.6×2.52 @(39.11,12.3,-34.45)：footprint = 冻结 AABB，板顶 12.6 ──
    roof_parts = [
        box_mesh((WIDTH - 0.08, 0.44, DEPTH - 0.08), (0.0, -0.08, 0.0), bevel=0.010, segs=2),
        box_mesh((WIDTH, 0.14, DEPTH), (0.0, 0.13, 0.0), bevel=0.010, segs=2),
        box_mesh((WIDTH, 0.10, DEPTH), (0.0, 0.25, 0.0), bevel=0.008, segs=2),
    ]
    assemble("DormitoryBuilding_RoofTrim", roof_parts, mat, coll, (CX, 12.3, CZ),
             make_world_uv(2.0))


# ══════════════════════ B. dorm_floor_stairs_real_s57（16 mesh）══════════════════════
def slab_parts(sx, sy, sz, top_h, border_w, gap, gap_depth,
               body_bevel, border_bevel, panel_bevel, margin=0.004):
    parts = []
    body_h = sy - top_h
    body_cy = -sy / 2.0 + body_h / 2.0
    parts.append(box_mesh((sx, body_h, sz), (0.0, body_cy, 0.0), bevel=body_bevel, segs=2))
    y_top = sy / 2.0
    bcy = y_top - top_h / 2.0
    parts.append(box_mesh((sx, top_h, border_w), (0.0, bcy, -sz / 2.0 + border_w / 2.0),
                          bevel=border_bevel, segs=2))
    parts.append(box_mesh((sx, top_h, border_w), (0.0, bcy, sz / 2.0 - border_w / 2.0),
                          bevel=border_bevel, segs=2))
    parts.append(box_mesh((border_w, top_h, sz - 2.0 * border_w),
                          (-sx / 2.0 + border_w / 2.0, bcy, 0.0), bevel=border_bevel, segs=2))
    parts.append(box_mesh((border_w, top_h, sz - 2.0 * border_w),
                          (sx / 2.0 - border_w / 2.0, bcy, 0.0), bevel=border_bevel, segs=2))
    ix = sx - 2.0 * border_w - 2.0 * margin
    iz = sz - 2.0 * border_w - 2.0 * margin
    nx = max(1, int(round(ix / 2.0)))
    nz = max(1, int(round(iz / 2.0)))
    px = (ix - (nx - 1) * gap) / nx
    pz = (iz - (nz - 1) * gap) / nz
    ph = top_h - gap_depth
    pcy = y_top - top_h + ph / 2.0
    for xi in range(nx):
        x0 = -ix / 2.0 + xi * (px + gap) + px / 2.0
        for zi in range(nz):
            z0 = -iz / 2.0 + zi * (pz + gap) + pz / 2.0
            parts.append(box_mesh((px, ph, pz), (x0, pcy, z0), bevel=panel_bevel, segs=1))
    return parts


def slab_specs2f():
    """2F 四板（P2-4R 方案 A；非重叠拼满净空，除井口 x[30.385,33.465] z[-35.41,-34.21]）：
    S = 南带通长 24.05×0.72；W = 西段北带 3.30×1.20；N = 东翼北带 16.95×1.20；E = 平台北带 0.72×1.20。
    """
    y = 3.0 - SLAB_T / 2.0
    return [
        ("Dorm2F_Slab_S", (WIDTH - 2 * WALL, SLAB_T, IZ1 - WELL_Z1),
         (CX, y, SOUTH_ZC)),
        ("Dorm2F_Slab_W", (WELL_X0 - IX0, SLAB_T, WELL_Z1 - WELL_Z0),
         ((IX0 + WELL_X0) / 2.0, y, WELL_ZC)),
        ("Dorm2F_Slab_N", (IX1 - PLAT_X1, SLAB_T, WELL_Z1 - WELL_Z0),
         ((PLAT_X1 + IX1) / 2.0, y, WELL_ZC)),
        ("Dorm2F_Slab_E", (PLAT_X1 - WELL_X1, SLAB_T, WELL_Z1 - WELL_Z0),
         ((WELL_X1 + PLAT_X1) / 2.0, y, WELL_ZC)),
    ]


def build_floor_stairs(scene, mat):
    coll = new_collection(scene, "dorm_floor_stairs_real_s57")
    for name, size, center in slab_specs2f():
        parts = slab_parts(*size, top_h=0.016, border_w=0.10, gap=0.008, gap_depth=0.004,
                           body_bevel=0.012, border_bevel=0.005, panel_bevel=0.003)
        assemble(name, parts, mat, coll, center, make_floor_uv(center, size))

    for i in range(1, STEP_N + 1):
        h = STEP_RISE * i
        cx = WELL_X0 + (i - 0.5) * STEP_RUN
        cy = h / 2.0
        parts = [
            box_mesh((0.27, h - 0.03, STAIR_W), (0.005, -0.015, 0.0), bevel=0.008, segs=2),
            box_mesh((0.28, 0.025, STAIR_W), (0.0, h / 2.0 - 0.0175, 0.0), bevel=0.010, segs=3),
            box_mesh((0.028, 0.005, 1.08), (-0.105, h / 2.0 - 0.0025, 0.0), bevel=0.0015, segs=1),
            box_mesh((0.028, 0.005, 1.08), (-0.055, h / 2.0 - 0.0025, 0.0), bevel=0.0015, segs=1),
        ]
        assemble(f"Step_{i}", parts, mat, coll, (cx, cy, WELL_ZC), make_world_uv(2.0))

    # 1F 地板 24.05×0.1×1.92 @(39.11,-0.04,-34.45)，板顶 0.01（旧 Teach1F_Floor 已由 P2-3 另立资产，不再入本 kit）
    for name, size, center in [
        ("Dorm1F_Floor", (WIDTH - 2 * WALL, 0.1, DEPTH - 2 * WALL), (CX, -0.04, CZ)),
    ]:
        parts = slab_parts(*size, top_h=0.010, border_w=0.12, gap=0.008, gap_depth=0.004,
                           body_bevel=0.008, border_bevel=0.003, panel_bevel=0.0018)
        assemble(name, parts, mat, coll, center, make_floor_uv(center, size))


# ══════════════════════ C. dorm_upper_floors（10 mesh）═════════════════════════
def build_upper_floors(scene, mat):
    coll = new_collection(scene, "dorm_upper_floors")
    slabs = []
    for top in (6.0, 9.0):
        floor = int(round(top / 3.0)) + 1
        y = top - SLAB_T / 2.0
        slabs += [
            # P2-4R 方案 A：W=西段全进深 3.30×1.92；S=井南带 3.08×0.72；
            # StairPlatform=平台全进深 0.72×1.92；E=东翼北带 16.95×1.20；N=东翼南带 16.95×0.72。
            (f"Dorm{floor}F_Slab_W", (WELL_X0 - IX0, SLAB_T, IZ1 - IZ0), ((IX0 + WELL_X0) / 2.0, y, FULL_ZC)),
            (f"Dorm{floor}F_Slab_S", (WELL_X1 - WELL_X0, SLAB_T, IZ1 - WELL_Z1), ((WELL_X0 + WELL_X1) / 2.0, y, SOUTH_ZC)),
            (f"Dorm{floor}F_Slab_E", (IX1 - PLAT_X1, SLAB_T, WELL_Z1 - WELL_Z0), ((PLAT_X1 + IX1) / 2.0, y, WELL_ZC)),
            (f"Dorm{floor}F_Slab_N", (IX1 - PLAT_X1, SLAB_T, IZ1 - WELL_Z1), ((PLAT_X1 + IX1) / 2.0, y, SOUTH_ZC)),
            (f"Dorm{floor}F_StairPlatform", (PLAT_X1 - WELL_X1, SLAB_T, IZ1 - IZ0), ((WELL_X1 + PLAT_X1) / 2.0, y, FULL_ZC)),
        ]
    for name, size, center in slabs:
        sx, sy, sz = size
        parts = [box_mesh(size, bevel=0.012, segs=3)]
        drip_y = -sy / 2.0 + 0.03
        if sx >= sz:
            parts.append(box_mesh((sx - 0.06, 0.045, 0.05), (0, drip_y, -(sz / 2.0 - 0.05)), bevel=0.005, segs=2))
            parts.append(box_mesh((sx - 0.06, 0.045, 0.05), (0, drip_y, (sz / 2.0 - 0.05)), bevel=0.005, segs=2))
        else:
            parts.append(box_mesh((0.05, 0.045, sz - 0.06), (-(sx / 2.0 - 0.05), drip_y, 0), bevel=0.005, segs=2))
            parts.append(box_mesh((0.05, 0.045, sz - 0.06), ((sx / 2.0 - 0.05), drip_y, 0), bevel=0.005, segs=2))
        if sx > 2.0:
            for fx in (-sx / 3.0, sx / 3.0):
                parts.append(box_mesh((0.03, 0.012, sz - 0.10), (fx, sy / 2.0 - 0.006, 0), bevel=0.003, segs=1))
        assemble(name, parts, mat, coll, center, atlas="house", zone="stone", scale=1.5)


# ══════════════════════ D. dorm_stair_flight（13 mesh）═════════════════════════
def build_stair_flight(scene, mat):
    coll = new_collection(scene, "dorm_stair_flight")
    stair_x0, stair_z, tread_t = WELL_X0, WELL_ZC, 0.28
    for i in range(1, STEP_N + 1):
        h = STEP_RISE * i
        cx = stair_x0 + (i - 0.5) * STEP_RUN
        cy = h - tread_t / 2.0
        parts = [
            box_mesh((STEP_RUN, tread_t, STAIR_W), bevel=0.010, segs=2),
            cyl_mesh((-STEP_RUN / 2.0 + 0.012, tread_t / 2.0 - 0.012, 0), 0.022, STAIR_W, axis='z', sides=12),
            box_mesh((0.05, 0.014, STAIR_W - 0.08), (-STEP_RUN / 2.0 + 0.075, tread_t / 2.0 - 0.004, 0),
                     bevel=0.004, segs=1),
            box_mesh((0.03, tread_t - 0.04, STAIR_W - 0.06), (STEP_RUN / 2.0 - 0.015, 0, 0), bevel=0.004, segs=1),
        ]
        assemble(f"Step_{i}", parts, mat, coll, (cx, cy, stair_z), atlas="house", zone="stone", scale=1.3)

    rail_x0, rail_x1 = stair_x0, WELL_X1
    rail_y0, rail_y1 = STEP_RISE, 3.0
    rdx, rdy = rail_x1 - rail_x0, rail_y1 - rail_y0
    rlen = math.sqrt(rdx * rdx + rdy * rdy)
    rangle = math.degrees(math.atan2(rdy, rdx))
    rcx, rcy = (rail_x0 + rail_x1) / 2.0, (rail_y0 + rail_y1) / 2.0 + 0.45
    for side in range(2):
        # P2-4R：栏板中心 ±(梯宽/2-0.03)=±0.57，可视外缘正好收在梯带 z[-35.41,-34.21] 内。
        z = stair_z + (-(STAIR_W / 2.0 - 0.03) if side == 0 else (STAIR_W / 2.0 - 0.03))
        parts = [box_mesh((rlen, 0.16, 0.05), (0, -0.37, 0), bevel=0.008, segs=2)]
        for k in range(4):
            bx = -rlen / 2.0 + (k + 0.5) * rlen / 4.0
            parts.append(box_mesh((0.045, 0.62, 0.045), (bx, -0.05, 0), bevel=0.005, segs=1, taper_bot=0.85))
        parts.append(tube_mesh([(-rlen / 2.0, 0.36, 0), (rlen / 2.0, 0.36, 0)], 0.030, sides=12))
        parts.append(box_mesh((rlen, 0.05, 0.06), (0, 0.30, 0), bevel=0.006, segs=2))
        for me in parts:
            roll_mesh(me, rangle)
        assemble(f"Rail_{side}", parts, mat, coll, (rcx, rcy, z), atlas="house", zone="steel", scale=1.0)


# ══════════════════════ E. dorm_4f_corridor_details（11 mesh）═════════════════════════
def build_4f_details(scene, mat):
    coll = new_collection(scene, "dorm_4f_corridor_details")
    top = 9.0
    south_wall_z = IZ1               # -33.49（4F 走廊南内墙面）
    x0c, len_old = 13.4, 12.3
    x0n, len_new = PLAT_X1, IX1 - PLAT_X1   # 34.185 / 16.95

    def nx(old_x):
        return round(x0n + (old_x - x0c) / len_old * len_new, 2)

    def nz(old_z):
        return round(south_wall_z + (old_z - (-82.5)), 3)

    nb_x, nb_y = nx(18.6), top + 1.55
    frame_parts = [
        box_mesh((0.94, 0.66, 0.04), bevel=0.008, segs=2),
        box_mesh((0.94, 0.09, 0.03), (0, 0.285, -0.028), bevel=0.005, segs=1),
        box_mesh((0.94, 0.09, 0.03), (0, -0.285, -0.028), bevel=0.005, segs=1),
        box_mesh((0.09, 0.48, 0.03), (-0.425, 0, -0.028), bevel=0.005, segs=1),
        box_mesh((0.09, 0.48, 0.03), (0.425, 0, -0.028), bevel=0.005, segs=1),
    ]
    assemble("Dorm4F_Notice_Frame", frame_parts, mat, coll, (nb_x, nb_y, south_wall_z - 0.03),
             atlas="dorm", zone="darkwood", scale=0.8)
    paper_parts = [
        box_mesh((0.80, 0.52, 0.012), bevel=0.004, segs=1),
        box_mesh((0.72, 0.012, 0.014), (0, 0.20, -0.004), bevel=0.002, segs=1),
    ]
    assemble("Dorm4F_Notice_Paper", paper_parts, mat, coll, (nb_x, nb_y, south_wall_z - 0.056),
             atlas="dorm", zone="linen", scale=0.6)

    fb_x = nx(15.5)
    fb_parts = [
        box_mesh((0.56, 0.72, 0.16), bevel=0.012, segs=2),
        box_mesh((0.46, 0.60, 0.02), (0, 0, -0.075), bevel=0.005, segs=1),
        box_mesh((0.03, 0.12, 0.03), (0.19, 0, -0.09), bevel=0.004, segs=1),
    ]
    assemble("Dorm4F_FireBox", fb_parts, mat, coll, (fb_x, top + 1.1, south_wall_z - 0.09),
             atlas="site_props", zone="rubber", scale=1.0)

    carton0 = [box_mesh((0.52, 0.42, 0.46), bevel=0.012, segs=2),
               box_mesh((0.24, 0.02, 0.44), (-0.13, 0.215, 0), bevel=0.004, segs=1),
               box_mesh((0.24, 0.02, 0.44), (0.13, 0.215, 0), bevel=0.004, segs=1)]
    assemble("Dorm4F_Carton_0", carton0, mat, coll, (nx(22.62), top + 0.21, nz(-82.86)),
             atlas="house", zone="wood", scale=1.0)

    carton1 = [box_mesh((0.44, 0.34, 0.40), bevel=0.012, segs=2),
               box_mesh((0.20, 0.02, 0.38), (-0.11, 0.175, 0), bevel=0.004, segs=1),
               box_mesh((0.20, 0.02, 0.38), (0.11, 0.175, 0), bevel=0.004, segs=1)]
    for me in carton1:
        yaw_mesh(me, 9.0)
    assemble("Dorm4F_Carton_1", carton1, mat, coll, (nx(22.60), top + 0.59, nz(-82.88)),
             atlas="house", zone="wood", scale=1.0)
    tape = [box_mesh((0.05, 0.006, 0.41), bevel=0.002, segs=1)]
    for me in tape:
        yaw_mesh(me, 9.0)
    assemble("Dorm4F_Carton_1_Tape", tape, mat, coll, (nx(22.60), top + 0.763, nz(-82.88)),
             atlas="dorm", zone="darkwood", scale=0.5)

    carton2 = [box_mesh((0.38, 0.30, 0.34), bevel=0.010, segs=2),
               box_mesh((0.17, 0.02, 0.32), (-0.09, 0.155, 0), bevel=0.004, segs=1),
               box_mesh((0.17, 0.02, 0.32), (0.09, 0.155, 0), bevel=0.004, segs=1)]
    assemble("Dorm4F_Carton_2", carton2, mat, coll, (nx(21.95), top + 0.15, nz(-82.90)),
             atlas="house", zone="wood", scale=1.0)

    basin_prof = [(0.10, -0.05), (0.16, -0.02), (0.17, 0.03), (0.165, 0.05)]
    basin = [lathe_mesh(basin_prof, 16, round_=True),
             cyl_mesh((0, 0.05, 0), 0.172, 0.02, axis='y', sides=16)]
    assemble("Dorm4F_Basin", basin, mat, coll, (nx(22.22), top + 0.05, nz(-82.80)),
             atlas="house", zone="steel", scale=0.6)

    bucket_prof = [(0.11, -0.14), (0.13, -0.10), (0.145, 0.10), (0.15, 0.13)]
    bucket = [lathe_mesh(bucket_prof, 16, round_=True),
              cyl_mesh((0, 0.13, 0), 0.152, 0.02, axis='y', sides=16),
              tube_mesh([(-0.14, 0.10, 0), (0, 0.24, 0), (0.14, 0.10, 0)], 0.012, sides=10)]
    assemble("Dorm4F_Bucket", bucket, mat, coll, (nx(19.62), top + 0.14, nz(-82.86)),
             atlas="dorm", zone="iron", scale=0.6)

    rod = [tube_mesh([(0, -0.64, 0), (0, 0.64, 0)], 0.0175, sides=12)]
    for me in rod:
        roll_mesh(me, 7.0)
    assemble("Dorm4F_MopRod", rod, mat, coll, (nx(19.26), top + 0.64, nz(-82.68)),
             atlas="dorm", zone="darkwood", scale=0.8)
    head = [cyl_mesh((0, -0.05, 0), 0.05, 0.18, axis='y', sides=12, r_top=0.07),
            box_mesh((0.10, 0.10, 0.26), (0, -0.14, 0), bevel=0.008, segs=2)]
    assemble("Dorm4F_MopHead", head, mat, coll, (nx(19.34), top + 0.11, nz(-82.72)),
             atlas="dorm", zone="linen", scale=0.4)


# ══════════════════════ F. dorm_hall_trim（4 mesh）═════════════════════════
def build_hall_trim(scene, mat_wall, mat_skirt):
    coll = new_collection(scene, "dorm_hall_trim")

    # ── P2-5 留管（原样未动）：1F 门厅隔墙 N / E（旧位 9.75/13.3, y1.4, -84.1/-83.25）──
    n_parts = [
        box_mesh((6.9, 2.8, 0.2), bevel=0.010, segs=2),
        box_mesh((0.08, 2.8, 0.20), (-3.41, 0, 0), bevel=0.008, segs=2),
        box_mesh((0.08, 2.8, 0.20), (3.41, 0, 0), bevel=0.008, segs=2),
        box_mesh((6.82, 0.12, 0.04), (0, -1.34, 0.08), bevel=0.006, segs=2),
        box_mesh((6.82, 0.10, 0.04), (0, 1.32, 0.08), bevel=0.006, segs=2),
    ]
    assemble("Dorm1F_Vestibule_N", n_parts, mat_wall, coll, (9.75, 1.4, -84.1),
             atlas="house", zone="plaster", scale=2.0)
    e_parts = [
        box_mesh((0.2, 2.8, 1.5), bevel=0.010, segs=2),
        box_mesh((0.20, 2.8, 0.08), (0, 0, -0.71), bevel=0.008, segs=2),
        box_mesh((0.20, 2.8, 0.08), (0, 0, 0.71), bevel=0.008, segs=2),
        box_mesh((0.04, 0.12, 1.42), (0.08, -1.34, 0), bevel=0.006, segs=2),
        box_mesh((0.04, 0.10, 1.42), (0.08, 1.32, 0), bevel=0.006, segs=2),
    ]
    assemble("Dorm1F_Vestibule_E", e_parts, mat_wall, coll, (13.3, 1.4, -83.25),
             atlas="house", zone="plaster", scale=2.0)

    # ── 2F 走廊踢脚 N/S（P2-4：迁到新薄壳 2F 东段走廊，x[34.3,50.9] 长 16.6，
    #    贴北/南内墙面 z=-35.41/-33.49；剖面三层叠级与旧版逐值一致）──
    skirt_len = 16.6
    cx = (PLAT_X1 + IX1) / 2.0                 # 42.66
    for tag, z in (("N", IZ0 + 0.015), ("S", IZ1 - 0.015)):
        skirt_parts = [
            box_mesh((skirt_len, 0.05, 0.03), (0, -0.035, 0), bevel=0.004, segs=1),
            box_mesh((skirt_len, 0.055, 0.026), (0, 0.012, 0), bevel=0.004, segs=1),
            box_mesh((skirt_len, 0.025, 0.032), (0, 0.050, 0), bevel=0.004, segs=1),
        ]
        assemble(f"CorridorSkirt_{tag}", skirt_parts, mat_skirt, coll, (cx, 3.06, z),
                 atlas="dorm", zone="darkwood", scale=1.0)


# ══════════════════════ G. dorm_dressing（14 mesh）═════════════════════════
def build_dressing(scene, mat):
    coll = new_collection(scene, "dorm_dressing")
    zw = ZW_S                    # 南墙面 -33.27（外皮）
    zwi = IZ1                    # 南内墙面 -33.49（室内侧）
    cx = CX

    # ① DormDress_Step：石门套（贴南墙面，凸 0.08 收在冻结包络 -33.19）+ 门洞内石门槛
    steps = [
        box_mesh((0.14, 2.46, 0.08), (cx - 0.67, 1.26, zw + 0.04), bevel=0.014, segs=3),
        box_mesh((0.14, 2.46, 0.08), (cx + 0.67, 1.26, zw + 0.04), bevel=0.014, segs=3),
        box_mesh((0.20, 0.26, 0.08), (cx - 0.67, 0.13, zw + 0.04), bevel=0.014, segs=3),
        box_mesh((0.20, 0.26, 0.08), (cx + 0.67, 0.13, zw + 0.04), bevel=0.014, segs=3),
        box_mesh((1.56, 0.18, 0.08), (cx, 2.51, zw + 0.04), bevel=0.014, segs=3),
        box_mesh((1.80, 0.09, 0.08), (cx, 2.645, zw + 0.04), bevel=0.012, segs=3),
        box_mesh((0.18, 0.24, 0.08), (cx, 2.52, zw + 0.025), bevel=0.010, segs=3, taper_bot=0.74),
        box_mesh((1.20, 0.09, 0.22), (cx, 0.045, zw - 0.11), bevel=0.012, segs=3),   # 门洞内石门槛
    ]
    assemble("DormDress_Step", steps, mat, coll, (0, 0, 0), atlas="house", zone="stone", scale=1.4)

    # 门槛金属压条（门洞内、石门槛上）
    assemble("DormDress_DoorThreshold",
             [box_mesh((1.12, 0.030, 0.16), (cx, 0.105, zw - 0.11), bevel=0.008, segs=2)],
             mat, coll, (0, 0, 0), atlas="house", zone="steel", scale=1.0)

    # ② 敞开的双扇格栅门（90° 内开、沿 -Z 伸入室内；铰链贴门洞两垛内侧）
    door_leaves, door_glass, door_handle = [], [], []
    for side, xhinge, sgn in (("L", cx - 0.54, 1.0), ("R", cx + 0.54, -1.0)):
        cxl = xhinge + sgn * 0.0225
        z0 = zw - 0.17            # -33.44（门洞内 0.17）
        z1 = z0 - 0.575           # -34.015（伸入 1F 走廊 0.525）
        gz0, gz1 = z0 - 0.10, z0 - 0.475
        gy0, gy1 = 1.16, 1.76
        door_leaves.append(box_mesh((0.045, gy0 - 0.13, 0.575), (cxl, (0.13 + gy0) / 2, (z0 + z1) / 2), bevel=0.008, segs=2))
        door_leaves.append(box_mesh((0.045, 2.43 - gy1, 0.575), (cxl, (gy1 + 2.43) / 2, (z0 + z1) / 2), bevel=0.008, segs=2))
        door_leaves.append(box_mesh((0.045, gy1 - gy0, z0 - gz0), (cxl, (gy0 + gy1) / 2, (z0 + gz0) / 2), bevel=0.008, segs=2))
        door_leaves.append(box_mesh((0.045, gy1 - gy0, gz1 - z1), (cxl, (gy0 + gy1) / 2, (gz1 + z1) / 2), bevel=0.008, segs=2))
        for s in (-1.0, 1.0):
            fx = cxl + s * 0.0315
            door_leaves.append(box_mesh((0.018, 2.30, 0.075), (fx, 1.28, z0 - 0.0375), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.018, 2.30, 0.065), (fx, 1.28, z1 + 0.0325), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.018, 0.22, 0.435), (fx, 0.24, (z0 + z1) / 2), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.018, 0.10, 0.435), (fx, 1.11, (z0 + z1) / 2), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.018, 0.14, 0.435), (fx, 2.36, (z0 + z1) / 2), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.016, 0.60, 0.030), (fx, (gy0 + gy1) / 2, (gz0 + gz1) / 2), bevel=0.005, segs=2))
            door_leaves.append(box_mesh((0.016, 0.030, 0.375), (fx, (gy0 + gy1) / 2, (gz0 + gz1) / 2), bevel=0.005, segs=2))
        door_glass.append(box_mesh((0.012, gy1 - gy0, gz0 - gz1), (cxl, (gy0 + gy1) / 2, (gz0 + gz1) / 2)))
        for s in (-1.0, 1.0):
            hx = cxl + s * 0.052
            door_handle.append(cyl_mesh((hx - s * 0.012, 1.02, z1 + 0.075), 0.026, 0.024, axis='x', sides=14))
            door_handle.append(box_mesh((0.018, 0.026, 0.115), (hx, 1.02, z1 + 0.125), bevel=0.006, segs=2))
    assemble("DormDress_Door", door_leaves, mat, coll, (0, 0, 0), atlas="house", zone="wood", scale=1.1)
    assemble("DormDress_DoorGlass", door_glass, mat, coll, (0, 0, 0))
    assemble("DormDress_DoorHandle", door_handle, mat, coll, (0, 0, 0))

    # ③ 1F 楼梯两侧圆管扶手（贴 1F 梯段上方，纯视觉，收在冻结包络内）
    # P2-4R：随楼梯北移，扶手中心 = 新梯心 WELL_ZC ± (梯宽/2-0.03)（外缘仍在梯带内）。
    for side, z in (("L", WELL_ZC - (STAIR_W / 2.0 - 0.03)), ("R", WELL_ZC + (STAIR_W / 2.0 - 0.03))):
        parts = []
        y0, y1 = STEP_RISE + 0.92, 3.0 + 0.92
        parts.append(tube_mesh([(WELL_X0, y0, z), (WELL_X1, y1, z)], 0.032, sides=14))
        for k in range(3):
            fx = WELL_X0 + (k + 0.5) * (WELL_X1 - WELL_X0) / 3.0
            fy = y0 + (fx - WELL_X0) / (WELL_X1 - WELL_X0) * (y1 - y0)
            parts.append(tube_mesh([(fx, fy - 0.90, z), (fx, fy, z)], 0.022, sides=12))
            parts.append(cyl_mesh((fx, fy - 0.90, z), 0.050, 0.024, axis='y', sides=16))
        assemble(f"DormDress_Rail_{side}", parts, mat, coll, (0, 0, 0), atlas="house", zone="steel", scale=1.0)

    # ④ 1F 走廊明线线槽（贴南内墙面 zwi=-33.49，向室内 -Z 凸 ≤0.075）+ 管卡 + 闸阀手轮
    zp = zwi - 0.075
    pipes = []
    pipes.append(tube_mesh([(IX0 + 1.20, 1.20, zp), (cx - 0.81, 1.20, zp)], 0.030, sides=14))
    pipes.append(tube_mesh([(cx + 0.81, 1.20, zp), (IX1 - 0.85, 1.20, zp)], 0.030, sides=14))
    pipes.append(tube_mesh([(IX1 - 0.85, 1.20, zp), (IX1 - 0.85, 0.05, zp)], 0.030, sides=14))
    for px in (IX0 + 1.20, cx - 0.81, cx + 0.81):
        pipes.append(cyl_mesh((px, 1.20, zwi - 0.025), 0.056, 0.05, axis='z', sides=16))
    pipes.append(cyl_mesh((IX1 - 0.85, 0.03, zp), 0.052, 0.036, axis='y', sides=16))
    # 细管（沿墙 y=1.42 至电表箱顶）
    mx, my = cx + 1.60, 1.42
    pipes.append(tube_mesh([(IX0 + 1.20, 1.42, zp - 0.01), (mx, 1.42, zp - 0.01),
                            (mx, my + 0.32, zp - 0.01)], 0.019, sides=12))
    pipes.append(cyl_mesh((IX0 + 1.20, 1.42, zwi - 0.025), 0.040, 0.05, axis='z', sides=14))
    # 竖管（西端上行）
    vx = IX0 + 1.20
    pipes.append(tube_mesh([(vx, 1.18, zp), (vx, 3.62, zp)], 0.030, sides=14))
    pipes.append(cyl_mesh((vx, 3.62, zwi - 0.02), 0.054, 0.05, axis='z', sides=16))
    pipes.append(cyl_mesh((vx, 1.20, zp), 0.045, 0.055, axis='y', sides=16))
    pipes.append(cyl_mesh((vx, 2.20, zp), 0.042, 0.075, axis='y', sides=16))
    pipes.append(cyl_mesh((vx, 2.20, zp - 0.068), 0.016, 0.09, axis='z', sides=10))
    # 管卡
    for cxp in (IX0 + 2.6, IX0 + 5.4, IX0 + 8.2, cx + 2.6, cx + 6.0, IX1 - 2.2):
        pipes.append(cyl_mesh((cxp, 1.20, zp), 0.044, 0.032, axis='x', sides=14))
        pipes.append(box_mesh((0.036, 0.085, 0.030), (cxp, 1.20, zwi - 0.02), bevel=0.006, segs=2))
    for cyp in (2.45, 3.20):
        pipes.append(cyl_mesh((vx, cyp, zp), 0.044, 0.032, axis='y', sides=14))
        pipes.append(box_mesh((0.085, 0.036, 0.030), (vx, cyp, zwi - 0.02), bevel=0.006, segs=2))
    pipes.append(tube_mesh([(mx, 1.15, zp), (mx, 0.05, zp)], 0.018, sides=12))
    assemble("DormDress_Trunk", pipes, mat, coll, (0, 0, 0), atlas="house", zone="steel", scale=1.0)

    # ⑤ 1F 两角明装雨水立管（贴内墙角，收在壳内）
    rain = []
    for rx in (IX0 + 0.22, IX1 - 0.22):
        rz = zwi - 0.115
        rain.append(tube_mesh([(rx, 0.06, rz), (rx, 11.56, rz)], 0.055, sides=16))
        rain.append(box_mesh((0.26, 0.30, 0.17), (rx, 11.70, rz + 0.01), bevel=0.018, segs=3, taper_bot=0.42))
        rain.append(tube_mesh([(rx, 0.30, rz), (rx, 0.075, rz)], 0.055, sides=16))
        for cy in (2.45, 4.85, 7.25, 9.65):
            rain.append(cyl_mesh((rx, cy, rz), 0.070, 0.036, axis='y', sides=16))
            rain.append(box_mesh((0.045, 0.045, 0.09), (rx, cy, zwi - 0.035), bevel=0.008, segs=2))
    assemble("DormDress_Rain", rain, mat, coll, (0, 0, 0), atlas="house", zone="steel", scale=1.0)

    # ⑥ 接线盒 ×2（贴南内墙面）
    for tag, jx in (("A", IX0 + 3.4), ("B", IX1 - 4.2)):
        parts = [
            box_mesh((0.28, 0.36, 0.09), (jx, 1.20, zwi - 0.055), bevel=0.014, segs=3),
            box_mesh((0.23, 0.31, 0.025), (jx, 1.20, zwi - 0.108), bevel=0.010, segs=2),
        ]
        for dx in (-0.085, 0.085):
            for dy in (-0.12, 0.12):
                parts.append(cyl_mesh((jx + dx, 1.20 + dy, zwi - 0.122), 0.010, 0.012, axis='z', sides=8))
        assemble(f"DormDress_Junc_{tag}", parts, mat, coll, (0, 0, 0), atlas="house", zone="steel", scale=1.0)

    # ⑦ 电表箱（贴南内墙面，mx=40.71 门东侧）
    meter = [
        box_mesh((0.42, 0.54, 0.10), (mx, my, zwi - 0.06), bevel=0.016, segs=3),
        box_mesh((0.34, 0.44, 0.03), (mx, my, zwi - 0.122), bevel=0.012, segs=2),
        box_mesh((0.20, 0.16, 0.022), (mx, my + 0.08, zwi - 0.146), bevel=0.006, segs=2),
        cyl_mesh((mx, my + 0.08, zwi - 0.152), 0.052, 0.010, axis='z', sides=18),
    ]
    for hy in (my - 0.14, my + 0.14):
        meter.append(cyl_mesh((mx - 0.175, hy, zwi - 0.118), 0.013, 0.06, axis='y', sides=10))
    for sx in (-0.15, 0.15):
        for sy in (-0.20, 0.20):
            meter.append(cyl_mesh((mx + sx, my + sy, zwi - 0.138), 0.009, 0.01, axis='z', sides=8))
    assemble("DormDress_Meter", meter, mat, coll, (0, 0, 0), atlas="house", zone="steel", scale=1.0)
    assemble("DormDress_MeterGlass",
             [cyl_mesh((mx, my + 0.08, zwi - 0.158), 0.060, 0.006, axis='z', sides=18)], mat, coll, (0, 0, 0))
    assemble("DormDress_MeterKnob",
             [cyl_mesh((mx + 0.16, my - 0.12, zwi - 0.132), 0.016, 0.035, axis='z', sides=12),
              box_mesh((0.016, 0.065, 0.014), (mx + 0.16, my - 0.145, zwi - 0.148), bevel=0.004, segs=2)],
             mat, coll, (0, 0, 0))


# ══════════════════════ H. dorm_plinth_lintel（6 mesh）═════════════════════════
def build_plinth_lintel(scene, mat):
    coll = new_collection(scene, "dorm_plinth_lintel")
    plinth_parts = [
        # (name, size, center) —— 0.08 厚贴主墙面（外皮 = 冻结包络），段间止于四角壁柱
        ("PlinthBand_Dorm_F1", (11.425, 0.60, 0.08), (45.4225, 0.30, ZW_S + 0.04)),
        ("PlinthBand_Dorm_F2", (11.425, 0.60, 0.08), (32.7975, 0.30, ZW_S + 0.04)),
        ("PlinthBand_Dorm_B", (WIDTH - 2 * WALL, 0.60, 0.08), (CX, 0.30, ZW_N - 0.04)),
        ("PlinthBand_Dorm_L", (0.08, 0.60, DEPTH - 2 * WALL), (XW_W - 0.04, 0.30, CZ)),
        ("PlinthBand_Dorm_R", (0.08, 0.60, DEPTH - 2 * WALL), (XW_E + 0.04, 0.30, CZ)),
    ]
    for name, size, center in plinth_parts:
        assemble(name, [box_mesh(size, (0, 0, 0), bevel=0.008, segs=2)], mat, coll, center,
                 make_world_uv(2.0))
    # 隐藏占位（AUD-427 按前缀计 2，运行时 Visible=false 口径同旧）
    assemble("PorchLintel_Dorm", [box_mesh((2.20, 0.28, 0.08), (0, 0, 0), bevel=0.010, segs=2)], mat,
             coll, (CX, 2.54, ZW_S + 0.04), make_world_uv(2.0))


# ══════════════════════ I. dorm_parapets（8 mesh）═════════════════════════
def build_parapets(scene, mat):
    coll = new_collection(scene, "dorm_parapets")
    specs = [
        ("Parapet_Dorm_F", (WIDTH, 0.70, 0.24), (CX, 12.95, Z1 - 0.12)),
        ("Parapet_Dorm_B", (WIDTH, 0.70, 0.24), (CX, 12.95, Z0 + 0.12)),
        ("Parapet_Dorm_L", (0.24, 0.70, DEPTH - 0.48), (X0 + 0.12, 12.95, CZ)),
        ("Parapet_Dorm_R", (0.24, 0.70, DEPTH - 0.48), (X1 - 0.12, 12.95, CZ)),
        ("ParapetCap_Dorm_F", (WIDTH, 0.06, 0.38), (CX, 13.33, Z1 - 0.19)),
        ("ParapetCap_Dorm_B", (WIDTH, 0.06, 0.38), (CX, 13.33, Z0 + 0.19)),
        ("ParapetCap_Dorm_L", (0.38, 0.06, DEPTH - 0.76), (X0 + 0.19, 13.33, CZ)),
        ("ParapetCap_Dorm_R", (0.38, 0.06, DEPTH - 0.76), (X1 - 0.19, 13.33, CZ)),
    ]
    for name, size, center in specs:
        bevel = 0.008 if name.startswith("ParapetCap") else 0.012
        assemble(name, [box_mesh(size, (0, 0, 0), bevel=bevel, segs=2)], mat, coll, center,
                 make_world_uv(2.0))


# ══════════════════════ J. dorm_door_canopy（3 mesh）═════════════════════════
def build_door_canopy(scene, mat):
    coll = new_collection(scene, "dorm_door_canopy")
    specs = [
        ("DoorCanopy_Slab", (2.20, 0.16, 0.08), (CX, 2.82, ZW_S + 0.04)),
        ("DoorCanopy_Brace_L", (0.16, 0.34, 0.06), (CX - 1.02, 2.57, ZW_S + 0.03)),
        ("DoorCanopy_Brace_R", (0.16, 0.34, 0.06), (CX + 1.02, 2.57, ZW_S + 0.03)),
    ]
    for name, size, center in specs:
        assemble(name, [box_mesh(size, (0, 0, 0), bevel=0.010, segs=2)], mat, coll, center,
                 make_world_uv(2.0))


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat_shell = make_material("DormShellS57", (0.75, 0.66, 0.62))
    mat_p018 = make_material("DormP018S56", (0.70, 0.68, 0.64))
    mat_wall = make_material("DormWallS56", (0.80, 0.78, 0.74))
    mat_skirt = make_material("DormSkirtS56", (0.34, 0.26, 0.19))
    mat_trim = make_material("DormFacadeP24", (0.62, 0.60, 0.56))

    if args.part in ("floor", "all"):
        mat_floor = make_material("DormFloorS57", (0.72, 0.70, 0.66))
        build_floor_stairs(scene, mat_floor)
    if args.part in ("main", "all"):
        build_shell(scene, mat_shell)
        build_upper_floors(scene, mat_p018)
        build_stair_flight(scene, mat_p018)
        build_4f_details(scene, mat_p018)
        build_hall_trim(scene, mat_wall, mat_skirt)
        build_dressing(scene, mat_p018)
        build_plinth_lintel(scene, mat_trim)
        build_parapets(scene, mat_trim)
        build_door_canopy(scene, mat_trim)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("P24_DORM_COMPACT_SAVED", os.path.abspath(args.out), "part=" + args.part)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

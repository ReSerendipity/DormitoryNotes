"""P2-6（2027-01-01）服务大楼（食堂）按图放大重导源。

冻结真源：reports/relayout-coordinates-freeze-2026-12-30.md v1.1 §3.1 / §9：
  服务大楼 中心 (64.64, -15.91)，外接 AABB 14.75 × 12.03，L 形（上横条 + 西竖腿），
  东墙 x=72.02=校园东界；高度不冻结（取 2 层 × 4.0 m = 8.0 m 墙高，草稿 2 层 8 m）。

局部坐标系（Godot：x 东、y 上、z 南；pivot = 底面中心 = 楼心）：
  外墙包络 x∈[-7.375, 7.375]，z∈[-6.015, 6.015]，y∈[0, 8.0]
  L 形：北横条 x[-7.375, 7.375] × z[-6.015, -0.19]
        西竖腿 x[-7.375, -0.39] × z[-0.19, 6.015]
        右下缺口 x[-0.39, 7.375] × z[-0.19, 6.015] 不填
  正门（南墙西竖腿西端）1.6×2.4 @ 局部 x=-5.5；打饭窗口洞 1.6×1.85 @ 局部 x=-2.4（南墙）；
  早餐窗口洞 1.4×1.85 @ 局部 z=+4.4（西墙南段）；22 樘窗（W18×20 + W16×2，1F/2F 两排）。

产物（7 个 collection，全部 export_kit.py --no-tex 导出，不内嵌贴图）：
  cant_shell       3 mesh：cant_shell_wall / cant_shell_trim / cant_shell_sign（凹刻「食堂打饭」）
  cant_counter     售卖台（几何沿用旧 build_cant.py，仅按 --no-tex 重导）
  cant_table       餐桌（同上）
  cant_bench       连体凳（同上）
  cant_parapets    9 mesh：Parapet_Canteen_F/B/L/R + ParapetCap_Canteen_F/B/L/R + Canteen_RoofTrim
                   （世界坐标烘焙，节点 translation = 楼心/Y；收在冻结 AABB 内）
  cant_drainpipes  2 mesh：DrainPipe_Canteen_L/R（8 m 高，贴北外墙，flush 冻结包络）

用法（Blender 5.3）：
    blender.exe -b --factory-startup -P art/src/cant/build_cant_p26.py -- \
        --out art/src/cant/cant_p26.blend --textures assets/art/textures/cant
    blender.exe -b art/src/cant/cant_p26.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/cant --only cant_shell,cant_counter,cant_table,cant_bench,cant_parapets,cant_drainpipes \
        --no-tex --vertex-color-mode ACTIVE
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler  # noqa: F401

TOOLS_DIR = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "tools"))
if TOOLS_DIR not in sys.path:
    sys.path.insert(0, TOOLS_DIR)

import build_lib as L  # noqa: E402
import build_cant as BC  # noqa: E402

L.ZONE = BC.ZONE
L.MAT = None  # 由 main() 装配

# ── 冻结尺寸（与 src/World/CampusLayout.cs P2-6 派生字段逐值一致）────────────
CX, CZ = 64.64, -15.91
W, D, H = 14.75, 12.03, 8.0
HX, HZ = W / 2.0, D / 2.0          # 7.375 / 6.015
T = 0.20                            # 墙厚
NX, NZ = -0.39, -0.19               # 凹口边界：x=64.25-64.64 / z=-16.10-(-15.91)
H2 = 3.92                           # 1F 吊顶 / 2F 楼板底
F2 = 4.10                           # 2F 楼面
ROOF_TOP = 8.60                     # 屋面板顶（墙顶 8.0 + 0.6）
PARA_Y = 8.95                       # 女儿墙中心（8.6..9.3）
CAP_Y = 9.33                        # 压顶中心（9.30..9.36）
FLOOR_TOP = 0.02                    # 1F 地板顶（站立面仍 Ground，仅视觉薄板）

# 洞口（Godot 局部）：(a0,a1,y0,y1)，orient='x' 时 a=z，orient='z' 时 a=x
# 打饭窗口洞 1.6×1.85 在南墙西竖腿（见 SOUTH_LEG_HOLES）；西墙保留早餐窗口洞 + 4 樘 W18。
WEST_HOLES = [
    (3.7, 5.1, 0.0, 1.85),        # 早餐窗口洞（局部 z=+4.4，宽 1.4）
    (-1.9, -0.1, 2.05, 3.35),     # 1F W18 @z=-1.0
    (0.3, 2.1, 2.05, 3.35),       # 1F W18 @z=+1.2
    (-4.9, -3.1, 5.55, 6.85),     # 2F W18 @z=-4.0
    (2.6, 4.4, 5.55, 6.85),       # 2F W18 @z=+3.5
]
NORTH_HOLES = [
    (-5.4, -3.6, 2.05, 3.35), (-0.9, 0.9, 2.05, 3.35), (3.6, 5.4, 2.05, 3.35),
    (-5.4, -3.6, 5.55, 6.85), (-0.9, 0.9, 5.55, 6.85), (3.6, 5.4, 5.55, 6.85),
]
EAST_BAR_HOLES = [
    (-4.0, -2.2, 2.05, 3.35),     # 1F W18 @z=-3.1
    (-4.0, -2.2, 5.55, 6.85),     # 2F W18 @z=-3.1
]
SOUTH_BAR_HOLES = [
    (0.4, 2.2, 2.05, 3.35), (3.4, 5.2, 2.05, 3.35),
    (0.4, 2.2, 5.55, 6.85), (3.4, 5.2, 5.55, 6.85),
]
EAST_LEG_HOLES = [
    (0.3, 2.1, 2.05, 3.35), (3.3, 5.1, 2.05, 3.35),
    (0.3, 2.1, 5.55, 6.85), (3.3, 5.1, 5.55, 6.85),
]
SOUTH_LEG_HOLES = [
    (-6.3, -4.7, 0.0, 2.4),       # 正门门洞 1.6×2.4（局部 x=-5.5）
    (-3.2, -1.6, 0.0, 1.85),      # 打饭窗口洞 1.6×1.85（局部 x=-2.4）
    (-6.3, -4.7, 5.55, 6.85),     # 2F W16 @x=-5.5
    (-3.2, -1.6, 5.55, 6.85),     # 2F W16 @x=-2.4
]


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--textures", required=True)
    return ap.parse_args(argv)


# ── Godot 局部轴小工具（x 东 / y 上 / z 南 → Blender x, -z, y）──────────────────
def add_box_g(name, size, loc, zone, coll, bevel=0.006, segments=1, mat=None):
    """Godot 局部轴盒：size=(sx,sy,sz), loc=(x,y,z)。"""
    return L.add_box(name, (size[0], size[2], size[1]), (loc[0], -loc[2], loc[1]), zone,
                     coll, bevel=bevel, segments=segments, mat=mat)


def add_cyl_g(name, radius, depth, loc, zone, coll, verts=14, bevel=0.003, mat=None):
    """Godot 局部轴竖直圆柱（Blender Z = Godot Y）。"""
    return L.add_cyl(name, radius, depth, (loc[0], -loc[2], loc[1]), zone, coll,
                     verts=verts, bevel=bevel, mat=mat)


def subtract_spans(lo, hi, cuts):
    spans = []
    cur = lo
    for c0, c1 in sorted(cuts):
        if c1 <= cur:
            continue
        if c0 > cur:
            spans.append((cur, min(c0, hi)))
        cur = max(cur, c1)
        if cur >= hi:
            break
    if cur < hi:
        spans.append((cur, hi))
    return [(a, b) for a, b in spans if b - a > 1e-4]


def wall_g(name, orient, f0, f1, a0, a1, y0, y1, holes, coll, zone="plaster", bevel=0.006):
    """Godot 局部轴带矩形洞墙。orient='x'：厚度沿 x、切向 a=z；orient='z'：厚度沿 z、切向 a=x。"""
    edges = {a0, a1}
    for (ha0, ha1, _hy0, _hy1) in holes:
        edges.add(max(a0, min(a1, ha0)))
        edges.add(max(a0, min(a1, ha1)))
    edges = sorted(edges)
    parts = []
    for i in range(len(edges) - 1):
        sa, sb = edges[i], edges[i + 1]
        if sb - sa < 1e-4:
            continue
        mid = (sa + sb) * 0.5
        cuts = [(hy0, hy1) for (ha0, ha1, hy0, hy1) in holes if ha0 <= mid <= ha1]
        for (vy0, vy1) in subtract_spans(y0, y1, cuts):
            if orient == "x":
                size = (f1 - f0, vy1 - vy0, sb - sa)
                loc = ((f0 + f1) * 0.5, (vy0 + vy1) * 0.5, mid)
            else:
                size = (sb - sa, vy1 - vy0, f1 - f0)
                loc = (mid, (vy0 + vy1) * 0.5, (f0 + f1) * 0.5)
            parts.append(add_box_g(f"{name}_{i}_{len(parts)}", size, loc, zone, coll,
                                   bevel=bevel, segments=1))
    return parts


def pad_holes(holes, pad=0.015):
    return [(a0 - pad, a1 + pad, y0, y1 + pad) for (a0, a1, y0, y1) in holes]


def slab_tiles_g(name, x0, x1, z0, z1, yb, yt, zone, coll, tile=2.0):
    nx = max(1, int(round((x1 - x0) / tile)))
    nz = max(1, int(round((z1 - z0) / tile)))
    tw, td = (x1 - x0) / nx, (z1 - z0) / nz
    parts = []
    for i in range(nx):
        for j in range(nz):
            x = x0 + tw * (i + 0.5)
            z = z0 + td * (j + 0.5)
            parts.append(add_box_g(f"{name}_{i:02d}_{j:02d}", (tw, yt - yb, td),
                                   (x, (yb + yt) * 0.5, z), zone, coll, bevel=0.0, segments=1))
    return parts


# ── 屋面设备（相对屋面板顶 8.6 的局部偏移，全部收在 L 形屋面内）──────────────────
def roof_equipment(parts, coll, base=ROOF_TOP):
    def box(name, size, loc, zone, bevel=0.006, rot=(0.0, 0.0, 0.0)):
        parts.append(BC.add_box_v2c(name, size, (loc[0], base + loc[1], loc[2]), zone, coll,
                                    rot=rot, bevel=bevel))

    # 太阳能热水器组 ×2（西半屋面：北横条西端 + 西竖腿中南段）
    tilt = math.radians(30.0)
    for g, (cx, cz) in enumerate(((-4.8, -3.4), (-4.8, 3.4))):
        for i, px in enumerate((cx - 0.65, cx + 0.65)):
            parts.append(BC.add_box_v2c(f"solar_panel_{g}_{i}", (1.20, 0.06, 0.95),
                                        (px, base + 0.58, cz), "roofdark", coll,
                                        rot=(tilt, 0.0, 0.0), bevel=0.008))
            box(f"solar_leg_f_{g}_{i}", (0.05, 0.34, 0.05), (px, 0.15, cz + 0.34), "steel", 0.003)
            box(f"solar_leg_b_{g}_{i}", (0.05, 0.78, 0.05), (px, 0.37, cz - 0.34), "steel", 0.003)
        parts.append(BC.add_cyl_x_v2c(f"solar_header_{g}", 0.055, 2.6,
                                      (cx, base + 0.72, cz - 0.42), "steel", coll,
                                      verts=10, bevel=0.002))

    # 不锈钢水箱（北横条中偏南）
    box("tank_curb", (1.30, 0.12, 1.30), (1.40, 0.06, -3.60), "stone", 0.008)
    for i, (sx, sz) in enumerate(((-0.50, -0.50), (-0.50, 0.50), (0.50, -0.50), (0.50, 0.50))):
        box(f"tank_leg_{i}", (0.07, 0.35, 0.07), (1.40 + sx, 0.295, -3.60 + sz), "steel", 0.004)
    parts.append(add_cyl_g("tank_body", 0.50, 0.78, (1.40, base + 0.86, -3.60), "steel",
                           coll, verts=12, bevel=0.002))
    parts.append(add_cyl_g("tank_cap", 0.53, 0.06, (1.40, base + 1.28, -3.60), "roofdark",
                           coll, verts=12, bevel=0.002))
    for i, sx in enumerate((-0.18, 0.18)):
        box(f"tank_ladder_rail_{i}", (0.045, 0.72, 0.045),
            (1.40 + sx, 0.56, -4.12), "steel", 0.003)
    for i, ry in enumerate((0.30, 0.56, 0.82)):
        box(f"tank_ladder_rung_{i}", (0.40, 0.04, 0.04), (1.40, ry, -4.12), "steel", 0.002)

    # 厨房排烟：风机箱 + 弯头 + 立式排烟管 + 风帽（北横条东段）
    box("exhaust_fan", (0.80, 0.50, 0.65), (3.20, 0.25, -2.60), "roofdark", 0.008)
    box("exhaust_elbow", (0.55, 0.30, 0.30), (3.85, 0.35, -2.60), "roofdark", 0.005)
    box("exhaust_stack", (0.55, 1.25, 0.55), (4.20, 0.625, -2.60), "roofdark", 0.006)
    box("exhaust_cap", (0.72, 0.08, 0.72), (4.20, 1.26, -2.60), "steel", 0.005)
    for i, sx in enumerate((-0.28, 0.28)):
        box(f"exhaust_leg_{i}", (0.06, 0.28, 0.06), (3.20 + sx, 0.14, -2.85), "steel", 0.003)

    # 屋面检修口（北横条中偏西）
    box("hatch_curb", (0.95, 0.14, 0.95), (0.60, 0.07, -4.60), "stone", 0.006)
    box("hatch_lid", (0.86, 0.05, 0.86), (0.60, 0.165, -4.60), "steel", 0.004)
    for i, sz in enumerate((-0.25, 0.25)):
        box(f"hatch_hinge_{i}", (0.10, 0.04, 0.12), (0.25, 0.20, -4.60 + sz), "roofdark", 0.003)

    # 屋面雨水口 ×2
    for i, (dx, dz) in enumerate(((-6.00, -3.80), (5.60, -4.40))):
        parts.append(add_cyl_g(f"roof_drain_{i}", 0.15, 0.10, (dx, base + 0.05, dz),
                               "steel", coll, verts=10, bevel=0.002))
        box(f"roof_drain_grate_{i}", (0.30, 0.025, 0.30), (dx, 0.112, dz), "roofdark", 0.0)

    # 女儿墙检修爬梯（西竖腿南段）
    for i, sx in enumerate((-0.30, 0.30)):
        box(f"parapet_ladder_rail_{i}", (0.05, 0.76, 0.05), (-2.00 + sx, 0.38, 5.30), "steel", 0.003)
    for i, ry in enumerate((0.20, 0.48)):
        box(f"parapet_ladder_rung_{i}", (0.64, 0.045, 0.045), (-2.00, ry, 5.30), "steel", 0.002)

    # 屋面分格缝（北横条 + 西竖腿）
    for i, dz in enumerate((-4.20, -2.80, -1.40)):
        box(f"roof_seam_n_x_{i}", (13.80, 0.03, 0.07), (0.00, 0.015, dz), "roofdark", 0.0)
    for i, dx in enumerate((-3.60, -1.20, 1.20, 3.60, 6.00)):
        box(f"roof_seam_n_z_{i}", (0.07, 0.03, 5.40), (dx, 0.015, -3.10), "roofdark", 0.0)
    for i, dz in enumerate((1.40, 2.80, 4.20, 5.20)):
        box(f"roof_seam_s_x_{i}", (6.40, 0.03, 0.07), (-3.88, 0.015, dz), "roofdark", 0.0)
    for i, dx in enumerate((-5.60, -3.90, -2.20, -1.00)):
        box(f"roof_seam_s_z_{i}", (0.07, 0.03, 5.90), (dx, 0.015, 2.90), "roofdark", 0.0)


# ── 「食堂打饭」凹刻字牌（V8 工艺；P2-6 改挂南墙打饭窗口正上方，朝 +Z 南）────────
V8_FONTS = [r"C:\Windows\Fonts\simhei.ttf",
            r"C:\Windows\Fonts\simkai.ttf",
            r"C:\Windows\Fonts\STZHONGS.TTF"]
V8_TEXT = "食堂打饭"
SIGN_CX, SIGN_CY = -2.40, 2.15       # 局部 x/y 中心（南墙打饭窗口正上方）
SIGN_Z_FRONT = HZ + 0.022            # 前脸 z=6.037（贴南墙外皮 6.015，板厚 0.022）
SIGN_THICK = 0.022
SIGN_WIDTH = 1.40
SIGN_HEIGHT = 0.60
SIGN_Z_CENTER = HZ + SIGN_THICK / 2.0
SIGN_GLYPH = 0.20
SIGN_SPACING = 0.24
SIGN_DEPTH = 0.012
SIGN_RES_U = 4
SIGN_BASE_LIN = (0.0732, 0.0508, 0.0279)
SIGN_INK_LIN = (0.8705, 0.8290, 0.7154)


def _font_obj_z(ch, size, loc_bl, font, extrude, name):
    """中文单字 FONT -> mesh：字面朝 Godot +Z（Blender -Y），字右向 +X、上向 +Y。"""
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = ch
    cu.size = size
    cu.align_x = "CENTER"
    cu.align_y = "CENTER"
    cu.extrude = extrude
    cu.resolution_u = SIGN_RES_U
    cu.font = bpy.data.fonts.load(font, check_existing=True)
    ob = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(ob)
    ob.location = loc_bl
    ob.rotation_euler = Euler((math.radians(90.0), 0.0, 0.0), "XYZ")
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target="MESH")
    ob = bpy.context.active_object
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def build_sign(coll):
    board = add_box_g("cant_shell_sign", (SIGN_WIDTH, SIGN_HEIGHT, SIGN_THICK),
                      (SIGN_CX, SIGN_CY, SIGN_Z_CENTER), "paint", coll, bevel=0.0, segments=1)
    font = next(f for f in V8_FONTS if os.path.exists(f))
    n = len(V8_TEXT)
    ext = 0.05 + SIGN_DEPTH / 2.0
    # 前脸朝 +Z（外）；刀具自 z=SIGN_Z_FRONT+0.10 穿入板内 DEPTH（Blender y = -z）
    y_cutter = -(SIGN_Z_FRONT + 0.044)
    before = len(board.data.polygons)
    cutters = []
    for i, ch in enumerate(V8_TEXT):
        x = SIGN_CX + (i - (n - 1) / 2.0) * SIGN_SPACING
        cutters.append(_font_obj_z(ch, SIGN_GLYPH, (x, y_cutter, SIGN_CY), font, ext, f"v8_g{i}"))
    for g in cutters:
        m = board.modifiers.new("carve", "BOOLEAN")
        m.object, m.operation, m.solver = g, "DIFFERENCE", "EXACT"
        bpy.ops.object.select_all(action="DESELECT")
        board.select_set(True)
        bpy.context.view_layer.objects.active = board
        bpy.ops.object.modifier_apply(modifier=m.name)
    for g in cutters:
        bpy.data.objects.remove(g, do_unlink=True)
    for p in board.data.polygons:
        p.use_smooth = False
    board.data.calc_loop_triangles()
    print(f"V8_CARVE {board.name} polys {before}->{len(board.data.polygons)} "
          f"tris {len(board.data.loop_triangles)}")

    me = board.data
    half = SIGN_GLYPH / 2.0 + 0.002
    xs = [SIGN_CX + (i - (n - 1) / 2.0) * SIGN_SPACING for i in range(n)]

    def flags_of(m):
        out = []
        for poly in m.polygons:
            c = poly.center  # Blender (x, -z, y)
            ink = (-SIGN_Z_FRONT + 0.0015 < c.y < -SIGN_Z_FRONT + SIGN_DEPTH + 0.004
                   and abs(c.z - SIGN_CY) <= half
                   and any(abs(c.x - xx) <= half for xx in xs))
            out.append(ink)
        return out

    flags = flags_of(me)
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    fset = [bool(f) for f in flags]
    edges = [e for e in bm.edges
             if len(e.link_faces) == 2
             and fset[e.link_faces[0].index] != fset[e.link_faces[1].index]]
    if edges:
        bmesh.ops.split_edges(bm, edges=edges)
    bm.to_mesh(me)
    bm.free()

    me = board.data
    ca = me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="CORNER")
    flags = flags_of(me)
    ink_faces = 0
    for poly, ink in zip(me.polygons, flags):
        if ink:
            ink_faces += 1
        col = SIGN_INK_LIN if ink else SIGN_BASE_LIN
        for li in poly.loop_indices:
            ca.data[li].color = (col[0], col[1], col[2], 1.0)
    try:
        me.color_attributes.active_color = ca
        me.color_attributes.render_color_index = 0
    except Exception:  # noqa: BLE001
        pass
    print(f"V8_VC {me.name} ink_faces={ink_faces} total={len(me.polygons)} "
          f"verts={len(me.vertices)} tris={len(me.loop_triangles)}")
    return board


def build_shell(coll):
    """L 形两层服务大楼外壳：返回 [cant_shell_wall, cant_shell_trim, cant_shell_sign]。"""
    walls = []
    # ── 外墙（厚 0.20，内收；外包络严格 = 14.75×12.03×8.00 的 L 形）──
    walls += wall_g("w_w", "x", -HX, -HX + T, -HZ, HZ, 0.0, H, WEST_HOLES, coll)
    walls += wall_g("w_n", "z", -HZ, -HZ + T, -HX, HX, 0.0, H, NORTH_HOLES, coll)
    walls += wall_g("w_en", "x", HX - T, HX, -HZ, NZ, 0.0, H, EAST_BAR_HOLES, coll)
    walls += wall_g("w_sn", "z", NZ - T, NZ, NX - T, HX, 0.0, H, SOUTH_BAR_HOLES, coll)
    walls += wall_g("w_es", "x", NX - T, NX, NZ - T, HZ, 0.0, H, EAST_LEG_HOLES, coll)
    walls += wall_g("w_ss", "z", HZ - T, HZ, -HX, NX, 0.0, H, SOUTH_LEG_HOLES, coll)

    parts = []
    # ── 室内抹灰衬面（2cm，洞口放大 1.5cm）──
    lin = 0.02
    parts += wall_g("in_w", "x", -HX + T, -HX + T + lin, -HZ + T, HZ - T, 0.0, H,
                    pad_holes(WEST_HOLES), coll, bevel=0.0)
    parts += wall_g("in_n", "z", -HZ + T, -HZ + T + lin, -HX + T, HX - T, 0.0, H,
                    pad_holes(NORTH_HOLES), coll, bevel=0.0)
    parts += wall_g("in_en", "x", HX - T - lin, HX - T, -HZ + T, NZ - T, 0.0, H,
                    pad_holes(EAST_BAR_HOLES), coll, bevel=0.0)
    parts += wall_g("in_sn", "z", NZ - T - lin, NZ - T, NX - T, HX - T, 0.0, H,
                    pad_holes(SOUTH_BAR_HOLES), coll, bevel=0.0)
    parts += wall_g("in_es", "x", NX - T - lin, NX - T, NZ - T, HZ - T, 0.0, H,
                    pad_holes(EAST_LEG_HOLES), coll, bevel=0.0)
    parts += wall_g("in_ss", "z", HZ - T - lin, HZ - T, -HX + T, NX - T, 0.0, H,
                    pad_holes(SOUTH_LEG_HOLES), coll, bevel=0.0)

    # 1F 地板：薄板 y∈[0, 0.02]（底面贴 y=0，pivot 底面中心不失真；站立面仍 Ground）
    parts += slab_tiles_g("floor_n", -HX + T, HX - T, -HZ + T, NZ - T,
                          0.0, FLOOR_TOP, "tile", coll, tile=2.0)
    parts += slab_tiles_g("floor_s", -HX + T, NX - T, NZ - T, HZ - T,
                          0.0, FLOOR_TOP, "tile", coll, tile=2.0)
    parts.append(add_box_g("slab1_n", (W - 2 * T, F2 - H2, HZ + NZ - 2 * T),
                           (0.0, (H2 + F2) * 0.5, (NZ - HZ) * 0.5), "plaster", coll, bevel=0.0))
    # 西竖腿内空 x[-7.175,-0.59]、z[-0.39,5.815]
    parts.append(add_box_g("slab1_s", (NX - T - (-HX + T), F2 - H2, (HZ - T) - (NZ - T)),
                           ((-HX + T + NX - T) * 0.5, (H2 + F2) * 0.5,
                            ((NZ - T) + (HZ - T)) * 0.5), "plaster", coll, bevel=0.0))
    # 屋面板（L 形两矩形，8.0..8.6）
    parts.append(add_box_g("roof_n", (W, ROOF_TOP - H, HZ + NZ),
                           (0.0, (H + ROOF_TOP) * 0.5, (-HZ + NZ) * 0.5), "roofdark", coll,
                           bevel=0.0, segments=1))
    parts.append(add_box_g("roof_s", (NX + HX, ROOF_TOP - H, HZ - NZ),
                           ((-HX + NX) * 0.5, (H + ROOF_TOP) * 0.5, (NZ + HZ) * 0.5),
                           "roofdark", coll, bevel=0.0, segments=1))

    # ── 洞口窗台 / 窗楣 / 价目牌 / 门套贴面（外挑 ≤3cm，收在冻结包络 ±0.03 内）──
    parts.append(add_box_g("sill_dining", (1.70, 0.06, 0.10), (-2.40, 1.85, HZ - 0.02),
                           "steel", coll, bevel=0.004))
    parts.append(add_box_g("sill_breakfast", (0.10, 0.06, 1.50), (-HX + 0.02, 1.85, 4.40),
                           "steel", coll, bevel=0.004))
    parts.append(add_box_g("breakfast_lintel", (0.06, 0.14, 1.50), (-HX, 2.00, 4.40),
                           "roofdark", coll, bevel=0.004))
    parts.append(add_box_g("menu_board_frame", (0.045, 0.95, 0.75), (-HX - 0.005, 2.28, 2.85),
                           "wood", coll, bevel=0.004))
    parts.append(add_box_g("menu_board_panel", (0.035, 0.82, 0.62), (-HX - 0.010, 2.28, 2.85),
                           "paint", coll, bevel=0.002))
    for i, ry in enumerate((2.48, 2.28, 2.08)):
        parts.append(add_box_g(f"menu_board_strip_{i}", (0.02, 0.06, 0.52),
                               (-HX - 0.015, ry, 2.85), "plaster", coll, bevel=0.0))
    # 正门门套（南墙西竖腿，洞口 x[-6.3,-4.7] y[0,2.4]，外挑 3cm）
    parts.append(add_box_g("door_jamb_w", (0.08, 2.48, 0.06), (-6.34, 1.24, HZ),
                           "stone", coll, bevel=0.004))
    parts.append(add_box_g("door_jamb_e", (0.08, 2.48, 0.06), (-4.66, 1.24, HZ),
                           "stone", coll, bevel=0.004))
    parts.append(add_box_g("door_lintel", (1.76, 0.08, 0.06), (-5.50, 2.44, HZ),
                           "stone", coll, bevel=0.004))

    roof_equipment(parts, coll)

    wall_obj = L.join_parts(walls, "cant_shell_wall")
    trim_obj = L.join_parts(parts, "cant_shell_trim")
    sign_obj = build_sign(coll)
    return [wall_obj, trim_obj, sign_obj]


# ── 女儿墙 / 压顶 / 屋面板（cant_parapets：8 件 + Canteen_RoofTrim）──────────────
def _keep_world_node(obj, y_node):
    """把建筑局部坐标网格的节点挂到世界楼心 (CX, y_node, CZ)。"""
    obj.location = (CX, -CZ, y_node)


def _join_g(parts, name, coll_zone="plaster"):
    return L.join_parts(parts, name)


def build_parapets(coll):
    """9 mesh：Parapet_Canteen_F/B/L/R、ParapetCap_Canteen_F/B/L/R、Canteen_RoofTrim。

    全部节点 translation=(CX, y, CZ)（世界楼心），顶点为建筑局部偏移；外皮齐冻结包络。
    """
    out = []

    def edge_box(prefix, x0, x1, z0, z1, y0, y1, zone="plaster", mat=None):
        return add_box_g(prefix, (x1 - x0, y1 - y0, z1 - z0),
                         ((x0 + x1) * 0.5, (y0 + y1) * 0.5, (z0 + z1) * 0.5),
                         zone, coll, bevel=0.0, segments=1, mat=mat)

    # 女儿墙 0.70 高（局部 y ±0.35），厚 0.20，贴外包络内收
    def parapet_group(name, boxes):
        parts = [edge_box(f"{name}_{i}", *b) for i, b in enumerate(boxes)]
        obj = L.join_parts(parts, name)
        _keep_world_node(obj, PARA_Y)
        out.append(obj)

    parapet_group("Parapet_Canteen_F", [
        (NX - T, HX, NZ - T, NZ, -0.35, 0.35),      # 北横条南墙（凹口北侧）
        (-HX, NX, HZ - T, HZ, -0.35, 0.35),         # 西竖腿南墙
    ])
    parapet_group("Parapet_Canteen_B", [
        (-HX, HX, -HZ, -HZ + T, -0.35, 0.35),
    ])
    parapet_group("Parapet_Canteen_L", [
        (-HX, -HX + T, -HZ, HZ, -0.35, 0.35),
    ])
    parapet_group("Parapet_Canteen_R", [
        (HX - T, HX, -HZ, NZ, -0.35, 0.35),
        (NX - T, NX, NZ - T, HZ, -0.35, 0.35),
    ])

    # 压顶 0.06 高（局部 y ±0.03），比女儿墙内挑 0.06（全部收在包络内）
    def cap_group(name, boxes):
        parts = [edge_box(f"{name}_{i}", *b) for i, b in enumerate(boxes)]
        obj = L.join_parts(parts, name)
        _keep_world_node(obj, CAP_Y)
        out.append(obj)

    cap_group("ParapetCap_Canteen_F", [
        (NX - T, HX, NZ - T - 0.06, NZ, -0.03, 0.03),
        (-HX, NX, HZ - T - 0.06, HZ, -0.03, 0.03),
    ])
    cap_group("ParapetCap_Canteen_B", [
        (-HX, HX, -HZ, -HZ + T + 0.06, -0.03, 0.03),
    ])
    cap_group("ParapetCap_Canteen_L", [
        (-HX, -HX + T + 0.06, -HZ, HZ, -0.03, 0.03),
    ])
    cap_group("ParapetCap_Canteen_R", [
        (HX - T - 0.06, HX, -HZ, NZ, -0.03, 0.03),
        (NX - T - 0.06, NX, NZ - T, HZ, -0.03, 0.03),
    ])

    # 屋面板 Canteen_RoofTrim（局部 y ±0.3，节点 y=8.3 → 8.0..8.6；L 形两矩形）
    roof_parts = [
        add_box_g("Canteen_RoofTrim_n", (W, 0.60, HZ + NZ),
                  (0.0, 0.0, (-HZ + NZ) * 0.5), "roofdark", coll, bevel=0.0, segments=1),
        add_box_g("Canteen_RoofTrim_s", (NX + HX, 0.60, HZ - NZ),
                  ((-HX + NX) * 0.5, 0.0, (NZ + HZ) * 0.5), "roofdark", coll, bevel=0.0, segments=1),
    ]
    roof_obj = L.join_parts(roof_parts, "Canteen_RoofTrim")
    _keep_world_node(roof_obj, 8.30)
    out.append(roof_obj)
    return out


# ── 落水管（cant_drainpipes：2 mesh，局部 y ±4.0，贴北墙 flush）─────────────────
def build_drainpipes(coll):
    out = []
    for side in ("L", "R"):
        name = f"DrainPipe_Canteen_{side}"
        parts = [
            add_cyl_g(f"{name}_pipe", 0.10, 8.0, (0.0, 0.0, 0.0), "steel", coll,
                      verts=10, bevel=0.002),
            add_box_g(f"{name}_hopper", (0.24, 0.26, 0.20), (0.0, 3.75, 0.0),
                      "steel", coll, bevel=0.004),
            add_box_g(f"{name}_clamp0", (0.26, 0.05, 0.20), (0.0, -2.40, 0.0),
                      "steel", coll, bevel=0.002),
            add_box_g(f"{name}_clamp1", (0.26, 0.05, 0.20), (0.0, 0.40, 0.0),
                      "steel", coll, bevel=0.002),
            add_box_g(f"{name}_foot", (0.26, 0.16, 0.20), (0.0, -3.60, 0.0),
                      "steel", coll, bevel=0.004),
        ]
        obj = L.join_parts(parts, name)
        out.append(obj)
    return out


def make_plain_material(name, rgb):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf is not None:
        bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.86
    return mat


def main() -> int:
    args = parse_args()
    out = os.path.abspath(args.out)
    tex_dir = os.path.abspath(args.textures)
    os.makedirs(os.path.dirname(out), exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    kit_mat = BC.build_kit_material(tex_dir)
    BC.build_glass_material()
    L.MAT = kit_mat

    specs_kit = [
        ("cant_shell", build_shell, True),
        ("cant_counter", BC.build_counter, True),
        ("cant_table", BC.build_table, False),
        ("cant_bench", BC.build_bench, False),
    ]
    for name, fn, bottom_only in specs_kit:
        coll = L.new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        piv = BC.normalize_bottom(objs) if bottom_only else L.normalize_item(objs)
        meshes = [o for o in objs if not o.name.startswith("COL_")]
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        mn, mx = L.mesh_bbox(meshes)
        span = mx - mn
        print(f"BUILD {name} meshes={len(meshes)} tris~{tris} "
              f"dims=({span.x:.3f},{span.z:.3f},{span.y:.3f}) "
              f"pivot_local=({piv[0]:.3f},{piv[1]:.3f},{piv[2]:.3f})")
        if name == "cant_shell":
            print(f"P26_BBOX_BLENDER min=({mn.x:.4f},{mn.y:.4f},{mn.z:.4f}) "
                  f"max=({mx.x:.4f},{mx.y:.4f},{mx.z:.4f})")
            print(f"P26_BBOX_GODOT min=({mn.x:.4f},{mn.z:.4f},{-mx.y:.4f}) "
                  f"max=({mx.x:.4f},{mx.z:.4f},{-mn.y:.4f})")

    # 辅助件（无贴图纯色，运行期覆盖为 GeometryKit 共享材质）
    aux_mat = make_plain_material("cant_aux", (0.62, 0.60, 0.56))
    L.MAT = aux_mat
    for name, fn in (("cant_parapets", build_parapets), ("cant_drainpipes", build_drainpipes)):
        coll = L.new_collection(name)
        made = fn(coll)
        objs = made if isinstance(made, list) else [made]
        meshes = [o for o in objs if not o.name.startswith("COL_")]
        tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
        print(f"BUILD {name} meshes={len(meshes)} tris~{tris}")

    bpy.ops.wm.save_as_mainfile(filepath=out)
    print(f"CANT_P26 saved {out}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

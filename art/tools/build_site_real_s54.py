"""S54（2026-12-20）P0-18 三间小平房 Blender 真模升级：site_clinic / site_broadcast_room /
site_teachers_office。

产物（3 个集合，导出到既有 GLB 路径，--no-tex）：

- site_clinic（assets/art/models/site/site_clinic.glb，世界坐标，根节点原点）：
  医务室 6×4.2 小平房。壳体：地面 / 勒脚（下脚条+石面+压顶条）/ 墙裙压顶 / 三面墙 +
  门洞两段墙 / 门上过梁 / 转角木柱 / 双坡屋面（屋面板+屋脊压顶+檐口线脚+滴水圆管+
  檐口檩条）/ 山墙三角填心；门：门套 + 闭合门扇 + 门梃 + 执手；窗：窗框 + 十字中梃 +
  窗台 + 玻璃；室内：诊床（床架/床板/被褥/枕）、药柜（柜身/层板/柜门/玻璃）、桌椅、
  体重秤（底座/立柱/表盘）、白大褂挂架、灯泡。
- site_broadcast_room（site_broadcast_room.glb，世界坐标）：广播室 3.6×3.2。壳体同上；
  室内：广播桌、话筒（底座/立杆/麦头）、功放柜（柜体/散热孔/旋钮）、唱机+唱片、
  屋顶喇叭 ×2（喇叭体/立杆）、灯泡。
- site_teachers_office（site_teachers_office.glb，世界坐标）：高三办公室 5×3.6。壳体同上；
  室内：办公桌（桌面/桌腿/抽屉）、座椅、作业本堆、热水瓶、搪瓷缸、文件柜、挂钟、日历、
  灯泡。

建模手段：bmesh 3 段倒角、闭合剖面沿 X / 沿 Z 挤出（线脚/山墙三角）、圆管/圆环扫掠
（屋脊/滴水/扶手/执手）、锐边阈值平滑着色（面 smooth + 边 sharp 38°）。
坐标：Godot (x,y,z) → Blender (x,-z,y)。

节点名 / world 坐标口径：逐字保留 build_p0_18_assets.py 的旧节点名（C# 按名 glob→材质
映射，P1a/审计按名/坐标取件）；真模细分件全部并入同名旧节点 mesh，不新增节点对象，
故无需补 C# 映射条目。碰撞 `*_Body` 仍由 CampusSpike 运行期代码提供，本脚本不产碰撞。

UV：运行期材质由 GeometryKit 按名覆写（Solid / WindowGlass shader / Glow / Terrazzo
Textured）；GLB 自带材质槽仅兜底，不挂 site 图集。所有 mesh 保底生成盒投影 UV（0..1），
保证 Terrazzo 地砖平铺正常。--no-tex 不内嵌贴图，glb 内 images=0。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_site_real_s54.py -- --out art/src/site/site_real_s54.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b art/src/site/site_real_s54.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/site --only site_clinic,site_broadcast_room,site_teachers_office --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ── 坐标换算（Godot 世界 → Blender）─────────────────────────────────────────
def G(p):
    """Godot (x, y, z) -> Blender (x, -z, y)."""
    return (p[0], -p[2], p[1])


# ── house 共享图集分区（与 gen_site_textures.py house kit 一致）──────────────
# 五区：plaster 外墙抹灰 · steel 金属件 · wood 木门窗/家具 · stone 勒脚石面 · roofdark 屋面
ZONE = {
    "plaster": (0.02, 0.66, 0.33, 0.98),
    "steel": (0.68, 0.66, 0.98, 0.98),
    "wood": (0.02, 0.35, 0.33, 0.65),
    "stone": (0.68, 0.35, 0.98, 0.65),
    "roofdark": (0.68, 0.02, 0.98, 0.32),
}
UV_MARGIN = 0.02
TILE = {"plaster": 3.0, "steel": 0.6, "wood": 1.2, "stone": 1.5, "roofdark": 3.0}


# ── bmesh 基础件 ────────────────────────────────────────────────────────────
# 法线口径（对齐 build_lib 的 Bevel harden_normals）：盒/板等大面保持硬法线（精确面法线），
# 仅倒角窄带内部平滑；大面↔倒角边拆分，避免倒角把大面法线拉斜、掠射角下阴影自遮挡
# （shadow acne）在檐口山墙一圈出密集白点。面积阈值之下视为倒角/小件窄带。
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


def box_mesh(size, center, bevel=0.0, segs=2, taper_bot=1.0, taper_top=1.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    for v in bm.verts:
        c = v.co
        fx = fy = 1.0
        if c.z > 0:
            fx = fy = taper_top
        elif c.z < 0:
            fx = fy = taper_bot
        gx, gy, gz = c.x * sx * fx, c.y * sy * fy, c.z * sz
        v.co = Vector((gx, -gz, gy))
    off = Vector(G(center))
    for v in bm.verts:
        v.co += off
    main = set(bm.faces)
    bevel_bm(bm, bevel, segs)
    return finalize_bm(bm, main)


def profile_mesh(profile_zy, x0, x1, bevel=0.0, segs=2):
    """闭合剖面 (z,y) 沿 X 从 x0 挤到 x1（世界坐标）。

    手动建两端端盖 + 侧面四边形：bmesh extrude_face_region 偶发丢掉原始端盖，
    导致山墙端口敞开、外露 interior 背面出一圈白噪点；显式封两端保证实心闭合。
    """
    bm = bmesh.new()
    n = len(profile_zy)
    r0 = [bm.verts.new((x0, -p[0], p[1])) for p in profile_zy]
    r1 = [bm.verts.new((x1, -p[0], p[1])) for p in profile_zy]
    bm.faces.new(list(reversed(r0)))
    bm.faces.new(r1)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    main = set(bm.faces)
    bevel_bm(bm, bevel, segs)
    return finalize_bm(bm, main)


def prism_mesh(profile_xy, z0, z1, bevel=0.0, segs=2):
    """闭合剖面 (x,y) 沿 Z 从 z0 挤到 z1（世界坐标；山墙三角填心用）。"""
    bm = bmesh.new()
    vs = [bm.verts.new((p[0], -z0, p[1])) for p in profile_xy]
    f = bm.faces.new(vs)
    ret = bmesh.ops.extrude_face_region(bm, geom=[f])
    ev = [e for e in ret['geom'] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=ev, vec=(0.0, -(z1 - z0), 0.0))
    main = set(bm.faces)
    bevel_bm(bm, bevel, segs)
    return finalize_bm(bm, main)


def tube_mesh(points_godot, radius, sides=12, caps=True):
    pts = []
    for p in points_godot:
        v = Vector(G(p))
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
            t = ((pts[i] - pts[i - 1]).normalized() + (pts[i + 1] - pts[i]).normalized()).normalized()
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
            ring.append(bm.verts.new(p + n * (math.cos(a) * radius) + b * (math.sin(a) * radius)))
        rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        for k in range(sides):
            bm.faces.new((ra[k], ra[(k + 1) % sides], rb[(k + 1) % sides], rb[k]))
    if caps:
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[-1])
    return finalize_bm(bm, round=True)


def cyl_mesh(center, radius, depth, axis='y', sides=16):
    cx, cy, cz = center
    h = depth / 2
    if axis == 'x':
        a, b = (cx - h, cy, cz), (cx + h, cy, cz)
    elif axis == 'z':
        a, b = (cx, cy, cz - h), (cx, cy, cz + h)
    else:
        a, b = (cx, cy - h, cz), (cx, cy + h, cz)
    return tube_mesh([a, b], radius, sides=sides)


# ── 组装 / UV ──────────────────────────────────────────────────────────────
def _world(co):
    """Blender 烘焙坐标 (x,-z,y) → Godot 世界 (x,y,z)。"""
    return (co.x, co.z, -co.y)


def map_zone(u: float, v: float, zone: str) -> tuple[float, float]:
    """世界尺度平铺进图集分区：fu/fv 按 TILE 取模，2% 边距内不跨区（沿用 teach 口径）。"""
    u0, v0, u1, v1 = ZONE[zone]
    m = UV_MARGIN
    fu = (u / TILE[zone]) % 1.0
    fv = (v / TILE[zone]) % 1.0
    return (u0 + m + fu * (u1 - u0 - 2 * m), v0 + m + fv * (v1 - v0 - 2 * m))


def assign_zone_uv(me, zone: str):
    """按面法向盒投影，UV 用世界坐标映射进 house 图集分区（2% 边距，不采黑边）。"""
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            wc = _world(co)
            uv.data[li].uv = map_zone(wc[a], wc[b], zone)


def assign_fallback_uv(me):
    """盒投影保底 UV（0..1）：Terrazzo 地砖按 mesh 包围盒平铺，纯色材质忽略 UV。"""
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    coords = [_world(v.co) for v in me.vertices]
    mn = [min(c[i] for c in coords) for i in range(3)]
    mx = [max(c[i] for c in coords) for i in range(3)]
    size = [max(mx[i] - mn[i], 1e-5) for i in range(3)]
    for poly in me.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        a, b = [i for i in range(3) if i != axis]
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            wc = _world(co)
            u = (wc[a] - mn[a]) / size[a]
            v = (wc[b] - mn[b]) / size[b]
            uv.data[li].uv = (u, v)


def assemble(name, parts, mat, coll, zone=None):
    bm = bmesh.new()
    for me in parts:
        bm.from_mesh(me)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in parts:
        bpy.data.meshes.remove(me)
    b2 = bmesh.new()
    b2.from_mesh(out)
    finalize_bm(b2)  # 合并后按面积重分大面硬法线 / 倒角窄带平滑（harden-normals 口径）
    out.materials.append(mat)
    if zone in ZONE:
        assign_zone_uv(out, zone)
    else:
        assign_fallback_uv(out)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


# ── 共用壳体构件 ────────────────────────────────────────────────────────────
def build_roof(cx, cz, w, d, h, overhang, parts):
    """双坡屋面：屋面板楔形 + 屋脊压顶 + 前后檐口线脚 + 滴水圆管 + 檐口檩条。"""
    x0, x1 = cx - w / 2.0, cx + w / 2.0
    ox0, ox1 = x0 - overhang, x1 + overhang
    ye, yr = h + 0.10, h + 0.55
    d2 = (d / 2.0) + overhang
    zN, zS, zR = cz - d2, cz + d2, cz
    # 屋面板楔形（z-y 闭合剖面，世界坐标，沿 X 挤出）
    prof = [(zN, ye), (zR, yr), (zS, ye),
            (zS, ye - 0.09), (zR, yr - 0.11), (zN, ye - 0.09)]
    parts.append(profile_mesh(prof, ox0, ox1, bevel=0.008, segs=2))
    # 屋脊压顶（圆管沿 X）
    parts.append(tube_mesh([(ox0, yr + 0.035, zR), (ox1, yr + 0.035, zR)], 0.045, sides=14))
    # 前后檐口线脚（剖面沿 X 挤出，收在檐口外缘内）
    eave_prof = [(zN, ye - 0.08), (zN + 0.02, ye - 0.08), (zN + 0.02, ye - 0.02),
                 (zN + 0.05, ye + 0.02), (zN, ye + 0.02)]
    parts.append(profile_mesh(eave_prof, ox0, ox1, bevel=0.005, segs=2))
    eave_prof_s = [(zS, ye - 0.08), (zS - 0.02, ye - 0.08), (zS - 0.02, ye - 0.02),
                   (zS - 0.05, ye + 0.02), (zS, ye + 0.02)]
    parts.append(profile_mesh(eave_prof_s, ox0, ox1, bevel=0.005, segs=2))
    # 滴水圆管（前后檐口）
    parts.append(tube_mesh([(ox0, ye + 0.005, zN + 0.03), (ox1, ye + 0.005, zN + 0.03)],
                          0.022, sides=12))
    parts.append(tube_mesh([(ox0, ye + 0.005, zS - 0.03), (ox1, ye + 0.005, zS - 0.03)],
                          0.022, sides=12))
    # 檐口檩条（沿 Z，压在板底）
    for px in (cx - w * 0.28, cx, cx + w * 0.28):
        parts.append(box_mesh((0.06, 0.04, d2 * 1.7), (px, ye - 0.06, zR),
                              bevel=0.005, segs=1))


def cx_mid(a, b):
    return (a + b) / 2.0


def gable_panels(cx, cz, w, d, h, oh, prefix, coll, mat):
    """两端山墙抹灰三角板：封死屋面端盖与墙顶之间的缺口，山墙外观为连续抹灰大面。

    屋脊沿 X，山墙在 x0 / x1 端；三角剖面 (z,y) 沿 X 挤出。节点名归入既有
    `<Prefix>_Wall_*` 通配，运行期覆写 house 图集 plaster 分区，无需补 C# 映射。
    """
    zN = cz - (d / 2.0 + oh)
    zS = cz + (d / 2.0 + oh)
    yr = h + 0.55
    prof = [(zN, h), (cz, yr), (zS, h)]
    x0, x1 = cx - w / 2.0, cx + w / 2.0
    assemble(prefix + "_Wall_GableW", [profile_mesh(prof, x0 - 0.02, x0 + 0.08, bevel=0.0)],
             mat, coll, "plaster")
    assemble(prefix + "_Wall_GableE", [profile_mesh(prof, x1 - 0.08, x1 + 0.02, bevel=0.0)],
             mat, coll, "plaster")


def skirt_band(cx, cz, w, d, x0, x1, z0, z1,
               door_side, door_l, door_r, y_lo, y_hi, prot, thick):
    """勒脚/墙裙分层叠级：石面 + 压顶条；返回 dict 按侧/分段分组的 mesh 件。

    键：N / S / W / E（整墙）或 WN / WS（门洞两段）；门在 E 时 E 拆 E_N/E_S，
    门在 W 时 W 拆 W_N/W_S。
    """
    groups: dict[str, list] = {"N": [], "S": []}
    seg_y = y_hi - y_lo
    yc = (y_lo + y_hi) / 2.0
    cap_h = 0.07

    def side_box(size, center):
        return box_mesh(size, center, bevel=0.006, segs=2)

    # 北 / 南
    groups["N"].append(side_box((w + 2 * prot, seg_y, thick), (cx, yc, z0 - prot + thick / 2.0)))
    groups["S"].append(side_box((w + 2 * prot, seg_y, thick), (cx, yc, z1 + prot - thick / 2.0)))
    # 压顶条（叠级，footprint 不超出石面）
    groups["N"].append(side_box((w + 2 * prot, cap_h, thick + 0.02),
                                (cx, y_hi - cap_h / 2.0, z0)))
    groups["S"].append(side_box((w + 2 * prot, cap_h, thick + 0.02),
                                (cx, y_hi - cap_h / 2.0, z1)))
    seg_n = door_l - z0
    seg_s = z1 - door_r
    if door_side == "E":
        groups["W"] = [side_box((thick, seg_y, d + 2 * prot),
                                (x0 - prot + thick / 2.0, yc, cz))]
        groups["E_N"] = [side_box((thick, seg_y, seg_n),
                                  (x1 + prot - thick / 2.0, yc, z0 + seg_n / 2.0))]
        groups["E_S"] = [side_box((thick, seg_y, seg_s),
                                  (x1 + prot - thick / 2.0, yc, door_r + seg_s / 2.0))]
    else:
        groups["E"] = [side_box((thick, seg_y, d + 2 * prot),
                                (x1 + prot - thick / 2.0, yc, cz))]
        groups["W_N"] = [side_box((thick, seg_y, seg_n),
                                   (x0 - prot + thick / 2.0, yc, z0 + seg_n / 2.0))]
        groups["W_S"] = [side_box((thick, seg_y, seg_s),
                                  (x0 - prot + thick / 2.0, yc, door_r + seg_s / 2.0))]
    return groups


def door_frame_and_panel(prefix, fx, door_zc, door_l, door_r, door_h, wall_side,
                         parts_frame, parts_panel):
    """门套（两侧立框+上槛）+ 闭合门扇（门扇+门梃+执手）。wall_side: 'E'/'W'。"""
    fw = 0.12
    jamb = 0.10
    # 两侧立框
    parts_frame.append(box_mesh((fw, door_h + 0.10, jamb),
                               (fx, (door_h + 0.10) / 2.0, door_l - 0.05),
                               bevel=0.008, segs=2))
    parts_frame.append(box_mesh((fw, door_h + 0.10, jamb),
                               (fx, (door_h + 0.10) / 2.0, door_r + 0.05),
                               bevel=0.008, segs=2))
    # 上槛
    parts_frame.append(box_mesh((fw, 0.10, door_r - door_l + 0.20),
                               (fx, door_h + 0.05, door_zc), bevel=0.008, segs=2))
    # 门扇（闭合，厚度填满墙厚，整板封堵门洞，不留空框）
    door_w = door_r - door_l - 0.04
    panel_thick = 0.10
    panel_x = fx
    parts_panel.append(box_mesh((panel_thick, door_h, door_w),
                               (panel_x, door_h / 2.0, door_zc),
                               bevel=0.008, segs=2))
    # 门梃（上下冒头 + 两侧，凸起于门扇面）
    face = panel_x + (panel_thick / 2.0 + 0.006 if wall_side == "E" else
                      -(panel_thick / 2.0 + 0.006))
    for sgn in (-1.0, 1.0):
        parts_panel.append(box_mesh((0.016, door_h - 0.12, 0.07),
                                    (face, door_h / 2.0, door_l + 0.10),
                                    bevel=0.005, segs=1))
        parts_panel.append(box_mesh((0.016, door_h - 0.12, 0.07),
                                    (face, door_h / 2.0, door_r - 0.10),
                                    bevel=0.005, segs=1))
    parts_panel.append(box_mesh((0.016, 0.18, door_w - 0.14),
                               (face, 0.26, door_zc), bevel=0.005, segs=1))
    parts_panel.append(box_mesh((0.016, 0.14, door_w - 0.14),
                               (face, door_h - 0.20, door_zc), bevel=0.005, segs=1))
    # 执手（圆座 + 拨杆）
    hx = face + (0.020 if wall_side == "E" else -0.020)
    parts_panel.append(cyl_mesh((hx, 1.02, door_zc + door_w / 2.0 - 0.12), 0.024, 0.024,
                                axis='x', sides=14))
    parts_panel.append(box_mesh((0.018, 0.024, 0.11),
                               (hx, 1.02, door_zc + door_w / 2.0 - 0.06),
                               bevel=0.005, segs=1))


def window_assembly(prefix, wx, wy, wz, win_w, win_h, wall_normal,
                    parts_frame, parts_mull, parts_sill, parts_glass):
    """窗框（左右+上框）+ 十字中梃 + 窗台 + 玻璃。wall_normal: 'S'/'E'（窗朝外方向）。"""
    ft = 0.07
    depth = 0.10
    if wall_normal == "S":
        # 窗在南墙，法向 +Z
        parts_frame.append(box_mesh((ft, win_h, depth), (wx - win_w / 2, wy, wz),
                                    bevel=0.008, segs=2))
        parts_frame.append(box_mesh((ft, win_h, depth), (wx + win_w / 2, wy, wz),
                                    bevel=0.008, segs=2))
        parts_frame.append(box_mesh((win_w + ft, ft, depth), (wx, wy + win_h / 2, wz),
                                    bevel=0.008, segs=2))
        parts_mull.append(box_mesh((0.05, win_h - 0.14, 0.06), (wx, wy, wz - 0.02),
                                   bevel=0.005, segs=1))
        parts_mull.append(box_mesh((win_w - 0.14, 0.05, 0.06), (wx, wy, wz - 0.02),
                                   bevel=0.005, segs=1))
        parts_sill.append(box_mesh((win_w + 0.16, 0.06, 0.28), (wx, wy - win_h / 2 - 0.05, wz),
                                   bevel=0.008, segs=2))
        parts_glass.append(box_mesh((win_w - 0.12, win_h - 0.12, 0.004),
                                    (wx, wy, wz), bevel=0.0))
    else:
        # 窗在东墙，法向 +X
        parts_frame.append(box_mesh((depth, win_h, ft), (wx, wy, wz - win_w / 2),
                                    bevel=0.008, segs=2))
        parts_frame.append(box_mesh((depth, win_h, ft), (wx, wy, wz + win_w / 2),
                                    bevel=0.008, segs=2))
        parts_frame.append(box_mesh((depth, ft, win_w + ft), (wx, wy + win_h / 2, wz),
                                    bevel=0.008, segs=2))
        parts_mull.append(box_mesh((0.06, win_h - 0.14, 0.05), (wx - 0.02, wy, wz),
                                   bevel=0.005, segs=1))
        parts_mull.append(box_mesh((0.06, 0.05, win_w - 0.14), (wx - 0.02, wy, wz),
                                   bevel=0.005, segs=1))
        parts_sill.append(box_mesh((0.26, 0.06, win_w + 0.16), (wx, wy - win_h / 2 - 0.05, wz),
                                   bevel=0.008, segs=2))
        parts_glass.append(box_mesh((0.004, win_h - 0.12, win_w - 0.12),
                                    (wx, wy, wz), bevel=0.0))


# ────────────────────────── 1. 医务室 site_clinic ──────────────────────────
def build_clinic(coll, mat):
    cx, cz = -33.0, -62.0
    w, d, h, t = 6.0, 4.2, 3.0, 0.18
    x0, x1 = cx - w / 2.0, cx + w / 2.0
    z0, z1 = cz - d / 2.0, cz + d / 2.0
    door_l, door_r, door_h = cz - 0.5, cz + 0.5, 2.1

    # 地面
    assemble("Clinic_Floor", [box_mesh((w, 0.12, d), (cx, -0.05, cz), bevel=0.010, segs=2)],
             mat, coll)

    # 墙体：N / S / W 整墙；E 门洞两段 + 门上过梁
    wall_n = [box_mesh((w, h, t), (cx, h / 2.0, z0 + t / 2.0), bevel=0.008, segs=2)]
    wall_s = [box_mesh((w, h, t), (cx, h / 2.0, z1 - t / 2.0), bevel=0.008, segs=2)]
    wall_w = [box_mesh((t, h, d), (x0 + t / 2.0, h / 2.0, cz), bevel=0.008, segs=2)]
    seg_n = door_l - z0
    seg_s = z1 - door_r
    wall_e_n = [box_mesh((t, h, seg_n), (x1 - t / 2.0, h / 2.0, z0 + seg_n / 2.0),
                         bevel=0.008, segs=2)]
    wall_e_s = [box_mesh((t, h, seg_s), (x1 - t / 2.0, h / 2.0, door_r + seg_s / 2.0),
                         bevel=0.008, segs=2)]
    lintel = [box_mesh((t, h - door_h, 1.0), (x1 - t / 2.0, door_h + (h - door_h) / 2.0, cz),
                       bevel=0.008, segs=2)]
    # 转角木柱（并入相邻墙件）
    for px in (x0, x1):
        wall_n.append(box_mesh((0.10, h, 0.10), (px, h / 2.0, z0), bevel=0.008, segs=2))
        wall_s.append(box_mesh((0.10, h, 0.10), (px, h / 2.0, z1), bevel=0.008, segs=2))
    # 山墙端由屋面板楔形两端端盖闭合（profile_mesh 已显式封端）。
    ridge_y = h + 0.55
    assemble("Clinic_Wall_N", wall_n, mat, coll, "plaster")
    assemble("Clinic_Wall_S", wall_s, mat, coll, "plaster")
    assemble("Clinic_Wall_W", wall_w, mat, coll, "plaster")
    assemble("Clinic_Wall_E_N", wall_e_n, mat, coll, "plaster")
    assemble("Clinic_Wall_E_S", wall_e_s, mat, coll, "plaster")
    assemble("Clinic_Lintel", lintel, mat, coll, "plaster")

    # 勒脚（0→1.05）与墙裙压顶（1.05→1.12）——分侧/分段沿用旧节点名
    skirt = skirt_band(cx, cz, w, d, x0, x1, z0, z1, "E", door_l, door_r,
                       0.0, 1.05, 0.05, 0.07)
    assemble("Clinic_Skirt_N", skirt["N"], mat, coll, "stone")
    assemble("Clinic_Skirt_S", skirt["S"], mat, coll, "stone")
    assemble("Clinic_Skirt_W", skirt["W"], mat, coll, "stone")
    assemble("Clinic_Skirt_E_N", skirt["E_N"], mat, coll, "stone")
    assemble("Clinic_Skirt_E_S", skirt["E_S"], mat, coll, "stone")
    dado = skirt_band(cx, cz, w, d, x0, x1, z0, z1, "E", door_l, door_r,
                      1.05, 1.12, 0.08, 0.06)
    assemble("Clinic_Dado_N", dado["N"], mat, coll, "stone")
    assemble("Clinic_Dado_S", dado["S"], mat, coll, "stone")
    assemble("Clinic_Dado_W", dado["W"], mat, coll, "stone")
    assemble("Clinic_Dado_E_N", dado["E_N"], mat, coll, "stone")
    assemble("Clinic_Dado_E_S", dado["E_S"], mat, coll, "stone")

    # 屋面
    roof: list = []
    build_roof(cx, cz, w, d, h, 0.22, roof)
    assemble("Clinic_Roof", roof, mat, coll, "roofdark")
    gable_panels(cx, cz, w, d, h, 0.22, "Clinic", coll, mat)

    # 门（门套挂 woodMat，门扇并入 DoorFrame 前缀）
    frame: list = []
    panel: list = []
    door_frame_and_panel("Clinic_DoorFrame", x1 + 0.01, cz, door_l, door_r, door_h,
                         "E", frame, panel)
    assemble("Clinic_DoorFrame_N", [frame[0]], mat, coll, "wood")
    assemble("Clinic_DoorFrame_S", [frame[1]], mat, coll, "wood")
    assemble("Clinic_DoorFrame_Top", [frame[2]], mat, coll, "wood")
    assemble("Clinic_DoorFrame_Panel", panel, mat, coll, "wood")

    # 窗（南墙）
    f_frame: list = []
    f_mull: list = []
    f_sill: list = []
    f_glass: list = []
    window_assembly("Clinic_Window", cx + 1.2, 1.55, z1 - 0.01, 1.5, 1.0, "S",
                    f_frame, f_mull, f_sill, f_glass)
    assemble("Clinic_WindowFrame_L", [f_frame[0]], mat, coll, "wood")
    assemble("Clinic_WindowFrame_R", [f_frame[1]], mat, coll, "wood")
    assemble("Clinic_WindowFrame_Top", [f_frame[2]], mat, coll, "wood")
    assemble("Clinic_WindowMullion_V", [f_mull[0]], mat, coll, "wood")
    assemble("Clinic_WindowMullion_H", [f_mull[1]], mat, coll, "wood")
    assemble("Clinic_WindowSill", f_sill, mat, coll, "wood")
    assemble("Clinic_WindowGlass", f_glass, mat, coll)

    # ── 室内家具 ──
    # 诊床：床架（两侧帮/床腿/床头床尾板）+ 床板 + 被褥 + 枕
    bed_x, bed_z = cx - 1.7, cz + 1.0
    bed_frame = [
        box_mesh((1.9, 0.06, 0.62), (bed_x, 0.45, bed_z), bevel=0.008, segs=2),  # 床板
        box_mesh((1.9, 0.10, 0.06), (bed_x, 0.30, bed_z - 0.30), bevel=0.006, segs=1),
        box_mesh((1.9, 0.10, 0.06), (bed_x, 0.30, bed_z + 0.30), bevel=0.006, segs=1),
    ]
    for lx in (bed_x - 0.85, bed_x + 0.85):
        for lz in (bed_z - 0.26, bed_z + 0.26):
            bed_frame.append(box_mesh((0.07, 0.30, 0.07), (lx, 0.15, lz),
                                      bevel=0.005, segs=1))
    bed_frame.append(box_mesh((0.06, 0.55, 0.62), (bed_x - 0.92, 0.45, bed_z),
                              bevel=0.008, segs=2))
    assemble("Clinic_BedFrame", bed_frame, mat, coll, "wood")
    bed_sheet = [
        box_mesh((1.86, 0.08, 0.58), (bed_x, 0.54, bed_z), bevel=0.012, segs=2),
        box_mesh((0.36, 0.09, 0.50), (bed_x - 0.70, 0.60, bed_z), bevel=0.014, segs=2),
    ]
    assemble("Clinic_BedSheet", bed_sheet, mat, coll)

    # 药柜：柜身 + 层板 + 柜门 + 玻璃门
    cab_x, cab_z = x0 + 0.3, cz - 0.6
    cabinet = [
        box_mesh((0.42, 1.85, 1.30), (cab_x, 0.93, cab_z), bevel=0.010, segs=2),
        box_mesh((0.36, 0.04, 1.20), (cab_x + 0.02, 0.60, cab_z), bevel=0.005, segs=1),
        box_mesh((0.36, 0.04, 1.20), (cab_x + 0.02, 1.10, cab_z), bevel=0.005, segs=1),
        box_mesh((0.36, 0.04, 1.20), (cab_x + 0.02, 1.55, cab_z), bevel=0.005, segs=1),
        # 柜门两扇（西向正面）
        box_mesh((0.03, 1.75, 0.60), (cab_x + 0.20, 0.93, cab_z - 0.31), bevel=0.006, segs=1),
        box_mesh((0.03, 1.75, 0.60), (cab_x + 0.20, 0.93, cab_z + 0.31), bevel=0.006, segs=1),
    ]
    assemble("Clinic_Cabinet", cabinet, mat, coll, "wood")
    assemble("Clinic_CabinetGlass",
             [box_mesh((0.04, 1.30, 1.10), (x0 + 0.53, 1.25, cab_z), bevel=0.0)],
             mat, coll)

    # 桌 + 椅
    desk_x, desk_z = cx + 1.3, cz - 1.2
    desk = [
        box_mesh((1.20, 0.06, 0.60), (desk_x, 0.75, desk_z), bevel=0.008, segs=2),
        box_mesh((1.05, 0.10, 0.46), (desk_x, 0.62, desk_z), bevel=0.006, segs=1),
    ]
    for lx in (desk_x - 0.52, desk_x + 0.52):
        for lz in (desk_z - 0.24, desk_z + 0.24):
            desk.append(box_mesh((0.06, 0.72, 0.06), (lx, 0.36, lz), bevel=0.005, segs=1))
    assemble("Clinic_Desk", desk, mat, coll, "wood")
    chair = [
        box_mesh((0.40, 0.06, 0.40), (desk_x, 0.45, desk_z - 0.4), bevel=0.008, segs=2),
    ]
    for lx in (desk_x - 0.16, desk_x + 0.16):
        for lz in (desk_z - 0.56, desk_z - 0.24):
            chair.append(box_mesh((0.05, 0.42, 0.05), (lx, 0.21, lz), bevel=0.005, segs=1))
    assemble("Clinic_Chair", chair, mat, coll, "wood")
    assemble("Clinic_ChairBack",
             [box_mesh((0.40, 0.50, 0.06), (desk_x, 0.68, desk_z - 0.2),
                       bevel=0.008, segs=2)], mat, coll, "wood")

    # 体重秤：底座 + 立柱 + 表盘
    scale_x, scale_z = cx - 0.2, cz - 1.4
    assemble("Clinic_ScaleBase",
             [box_mesh((0.40, 0.08, 0.50), (scale_x, 0.04, scale_z), bevel=0.012, segs=2)],
             mat, coll)
    assemble("Clinic_ScalePost",
             [box_mesh((0.12, 1.10, 0.12), (scale_x, 0.60, scale_z - 0.2),
                       bevel=0.006, segs=1),
              cyl_mesh((scale_x, 1.12, scale_z - 0.2), 0.10, 0.05, axis='x', sides=16)],
             mat, coll)

    # 白大褂挂架（挂钩 + 大衣板）
    assemble("Clinic_Coat",
             [box_mesh((0.06, 0.95, 0.50), (x1 - 0.35, 1.55, cz - 0.9),
                       bevel=0.012, segs=2),
              cyl_mesh((x1 - 0.35, 1.98, cz - 0.9), 0.03, 0.06, axis='x', sides=12)],
             mat, coll)

    # 灯泡（灯头 + 发光泡体）
    assemble("Clinic_Bulb",
             [cyl_mesh((cx, h - 0.35 + 0.03, cz), 0.05, 0.06, axis='y', sides=12),
              cyl_mesh((cx, h - 0.35 - 0.03, cz), 0.035, 0.08, axis='y', sides=12)],
             mat, coll)


# ────────────────────────── 2. 广播室 site_broadcast_room ───────────────────
def build_broadcast(coll, mat):
    cx, cz = 7.0, -24.0
    w, d, h, t = 3.6, 3.2, 2.8, 0.16
    x0, x1 = cx - w / 2.0, cx + w / 2.0
    z0, z1 = cz - d / 2.0, cz + d / 2.0
    door_l, door_r, door_h = cz - 0.5, cz + 0.5, 2.0

    assemble("Broadcast_Floor", [box_mesh((w, 0.12, d), (cx, -0.05, cz), bevel=0.010, segs=2)],
             mat, coll)

    wall_n = [box_mesh((w, h, t), (cx, h / 2.0, z0 + t / 2.0), bevel=0.008, segs=2)]
    wall_s = [box_mesh((w, h, t), (cx, h / 2.0, z1 - t / 2.0), bevel=0.008, segs=2)]
    wall_e = [box_mesh((t, h, d), (x1 - t / 2.0, h / 2.0, cz), bevel=0.008, segs=2)]
    seg_n = door_l - z0
    seg_s = z1 - door_r
    wall_w_n = [box_mesh((t, h, seg_n), (x0 + t / 2.0, h / 2.0, z0 + seg_n / 2.0),
                         bevel=0.008, segs=2)]
    wall_w_s = [box_mesh((t, h, seg_s), (x0 + t / 2.0, h / 2.0, door_r + seg_s / 2.0),
                         bevel=0.008, segs=2)]
    lintel = [box_mesh((t, h - door_h, 1.0), (x0 + t / 2.0, door_h + (h - door_h) / 2.0, cz),
                       bevel=0.008, segs=2)]
    for px in (x0, x1):
        wall_n.append(box_mesh((0.09, h, 0.09), (px, h / 2.0, z0), bevel=0.008, segs=2))
        wall_s.append(box_mesh((0.09, h, 0.09), (px, h / 2.0, z1), bevel=0.008, segs=2))
    ridge_y = h + 0.55
    assemble("Broadcast_Wall_N", wall_n, mat, coll, "plaster")
    assemble("Broadcast_Wall_S", wall_s, mat, coll, "plaster")
    assemble("Broadcast_Wall_E", wall_e, mat, coll, "plaster")
    assemble("Broadcast_Wall_W_N", wall_w_n, mat, coll, "plaster")
    assemble("Broadcast_Wall_W_S", wall_w_s, mat, coll, "plaster")
    assemble("Broadcast_Lintel", lintel, mat, coll, "plaster")

    skirt = skirt_band(cx, cz, w, d, x0, x1, z0, z1, "W", door_l, door_r,
                       0.0, 1.0, 0.05, 0.07)
    assemble("Broadcast_Skirt_N", skirt["N"], mat, coll, "stone")
    assemble("Broadcast_Skirt_S", skirt["S"], mat, coll, "stone")
    assemble("Broadcast_Skirt_E", skirt["E"], mat, coll, "stone")
    assemble("Broadcast_Skirt_W_N", skirt["W_N"], mat, coll, "stone")
    assemble("Broadcast_Skirt_W_S", skirt["W_S"], mat, coll, "stone")
    dado = skirt_band(cx, cz, w, d, x0, x1, z0, z1, "W", door_l, door_r,
                      1.0, 1.07, 0.08, 0.06)
    assemble("Broadcast_Dado_N", dado["N"], mat, coll, "stone")
    assemble("Broadcast_Dado_S", dado["S"], mat, coll, "stone")
    assemble("Broadcast_Dado_E", dado["E"], mat, coll, "stone")
    assemble("Broadcast_Dado_W_N", dado["W_N"], mat, coll, "stone")
    assemble("Broadcast_Dado_W_S", dado["W_S"], mat, coll, "stone")

    roof: list = []
    build_roof(cx, cz, w, d, h, 0.20, roof)
    assemble("Broadcast_Roof", roof, mat, coll, "roofdark")
    gable_panels(cx, cz, w, d, h, 0.20, "Broadcast", coll, mat)

    frame: list = []
    panel: list = []
    door_frame_and_panel("Broadcast_DoorFrame", x0 - 0.01, cz, door_l, door_r, door_h,
                         "W", frame, panel)
    assemble("Broadcast_DoorFrame_N", [frame[0]], mat, coll, "wood")
    assemble("Broadcast_DoorFrame_S", [frame[1]], mat, coll, "wood")
    assemble("Broadcast_DoorFrame_Top", [frame[2]], mat, coll, "wood")
    assemble("Broadcast_DoorFrame_Panel", panel, mat, coll, "wood")

    f_frame: list = []
    f_mull: list = []
    f_sill: list = []
    f_glass: list = []
    window_assembly("Broadcast_Window", x1 - 0.10, 1.55, cz, 1.4, 1.0, "E",
                    f_frame, f_mull, f_sill, f_glass)
    assemble("Broadcast_WindowFrame_N", [f_frame[0]], mat, coll, "wood")
    assemble("Broadcast_WindowFrame_S", [f_frame[1]], mat, coll, "wood")
    assemble("Broadcast_WindowFrame_Top", [f_frame[2]], mat, coll, "wood")
    assemble("Broadcast_WindowMullion_V", [f_mull[0]], mat, coll, "wood")
    assemble("Broadcast_WindowMullion_H", [f_mull[1]], mat, coll, "wood")
    assemble("Broadcast_WindowSill", f_sill, mat, coll, "wood")
    assemble("Broadcast_WindowGlass", f_glass, mat, coll)

    # 广播桌
    desk_x, desk_z = cx, cz + 0.5
    desk = [
        box_mesh((1.60, 0.06, 0.70), (desk_x, 0.75, desk_z), bevel=0.008, segs=2),
        box_mesh((1.40, 0.55, 0.10), (desk_x, 0.42, desk_z - 0.28), bevel=0.006, segs=1),
    ]
    for lx in (desk_x - 0.72, desk_x + 0.72):
        for lz in (desk_z - 0.28, desk_z + 0.28):
            desk.append(box_mesh((0.06, 0.72, 0.06), (lx, 0.36, lz), bevel=0.005, segs=1))
    assemble("Broadcast_Desk", desk, mat, coll, "wood")

    # 话筒：底座 / 立杆 / 麦头
    mic_x, mic_z = cx - 0.3, cz + 0.4
    assemble("Broadcast_MicBase",
             [cyl_mesh((mic_x, 0.77, mic_z), 0.08, 0.04, axis='y', sides=14)], mat, coll, "steel")
    assemble("Broadcast_MicArm",
             [box_mesh((0.03, 0.50, 0.03), (mic_x, 1.00, mic_z), bevel=0.004, segs=1)],
             mat, coll, "steel")
    assemble("Broadcast_MicHead",
             [cyl_mesh((mic_x, 1.28, mic_z), 0.045, 0.12, axis='y', sides=14)], mat, coll, "steel")

    # 功放柜：柜体 + 散热孔 + 旋钮
    amp_x, amp_z = x1 - 0.5, z0 + 0.6
    amp = [
        box_mesh((0.50, 1.00, 0.50), (amp_x, 0.50, amp_z), bevel=0.010, segs=2),
    ]
    for i in range(4):
        amp.append(box_mesh((0.40, 0.03, 0.02), (amp_x - 0.02, 0.30 + i * 0.18, amp_z - 0.24),
                            bevel=0.003, segs=1))
    for i in range(2):
        amp.append(cyl_mesh((amp_x - 0.24, 0.72, amp_z - 0.12 + i * 0.20), 0.03, 0.04,
                            axis='x', sides=12))
    assemble("Broadcast_AmpRack", amp, mat, coll, "steel")

    # 唱机 + 唱片
    tt_x, tt_z = cx + 0.5, cz + 0.5
    assemble("Broadcast_Turntable",
             [box_mesh((0.50, 0.18, 0.42), (tt_x, 0.84, tt_z), bevel=0.008, segs=2)],
             mat, coll, "steel")
    assemble("Broadcast_Record",
             [cyl_mesh((tt_x, 0.95, tt_z), 0.17, 0.02, axis='y', sides=20)], mat, coll)

    # 屋顶喇叭 ×2（喇叭体 + 立杆）
    for suffix, dz in (("m07", -0.7), ("p07", 0.7)):
        horn_x, horn_z = x1 + 0.15, cz + dz
        assemble(f"Broadcast_Horn_{suffix}",
                 [cyl_mesh((horn_x, h + 0.55, horn_z), 0.16, 0.32, axis='x', sides=16),
                  cyl_mesh((horn_x + 0.18, h + 0.55, horn_z), 0.10, 0.06, axis='x', sides=14)],
                 mat, coll, "steel")
        assemble(f"Broadcast_HornPole_{suffix}",
                 [box_mesh((0.06, 0.50, 0.06), (horn_x, h + 0.25, horn_z),
                           bevel=0.005, segs=1)], mat, coll, "steel")

    assemble("Broadcast_Bulb",
             [cyl_mesh((cx, h - 0.35 + 0.03, cz), 0.05, 0.06, axis='y', sides=12),
              cyl_mesh((cx, h - 0.35 - 0.03, cz), 0.035, 0.08, axis='y', sides=12)],
             mat, coll)


# ────────────────────────── 3. 高三办公室 site_teachers_office ─────────────
def build_office(coll, mat):
    cx, cz = 20.0, -27.5
    w, d, h, t = 5.0, 3.6, 2.9, 0.16
    x0, x1 = cx - w / 2.0, cx + w / 2.0
    z0, z1 = cz - d / 2.0, cz + d / 2.0
    door_l, door_r, door_h = cz - 0.5, cz + 0.5, 2.05

    assemble("Office_Floor", [box_mesh((w, 0.12, d), (cx, -0.05, cz), bevel=0.010, segs=2)],
             mat, coll)

    wall_n = [box_mesh((w, h, t), (cx, h / 2.0, z0 + t / 2.0), bevel=0.008, segs=2)]
    wall_s = [box_mesh((w, h, t), (cx, h / 2.0, z1 - t / 2.0), bevel=0.008, segs=2)]
    wall_e = [box_mesh((t, h, d), (x1 - t / 2.0, h / 2.0, cz), bevel=0.008, segs=2)]
    seg_n = door_l - z0
    seg_s = z1 - door_r
    wall_w_n = [box_mesh((t, h, seg_n), (x0 + t / 2.0, h / 2.0, z0 + seg_n / 2.0),
                         bevel=0.008, segs=2)]
    wall_w_s = [box_mesh((t, h, seg_s), (x0 + t / 2.0, h / 2.0, door_r + seg_s / 2.0),
                         bevel=0.008, segs=2)]
    lintel = [box_mesh((t, h - door_h, 1.0), (x0 + t / 2.0, door_h + (h - door_h) / 2.0, cz),
                       bevel=0.008, segs=2)]
    for px in (x0, x1):
        wall_n.append(box_mesh((0.09, h, 0.09), (px, h / 2.0, z0), bevel=0.008, segs=2))
        wall_s.append(box_mesh((0.09, h, 0.09), (px, h / 2.0, z1), bevel=0.008, segs=2))
    ridge_y = h + 0.55
    assemble("Office_Wall_N", wall_n, mat, coll, "plaster")
    assemble("Office_Wall_S", wall_s, mat, coll, "plaster")
    assemble("Office_Wall_E", wall_e, mat, coll, "plaster")
    assemble("Office_Wall_W_N", wall_w_n, mat, coll, "plaster")
    assemble("Office_Wall_W_S", wall_w_s, mat, coll, "plaster")
    assemble("Office_Lintel", lintel, mat, coll, "plaster")

    skirt = skirt_band(cx, cz, w, d, x0, x1, z0, z1, "W", door_l, door_r,
                       0.0, 1.0, 0.05, 0.07)
    assemble("Office_Skirt_N", skirt["N"], mat, coll, "stone")
    assemble("Office_Skirt_S", skirt["S"], mat, coll, "stone")
    assemble("Office_Skirt_E", skirt["E"], mat, coll, "stone")
    assemble("Office_Skirt_W_N", skirt["W_N"], mat, coll, "stone")
    assemble("Office_Skirt_W_S", skirt["W_S"], mat, coll, "stone")
    dado = skirt_band(cx, cz, w, d, x0, x1, z0, z1, "W", door_l, door_r,
                      1.0, 1.07, 0.08, 0.06)
    assemble("Office_Dado_N", dado["N"], mat, coll, "stone")
    assemble("Office_Dado_S", dado["S"], mat, coll, "stone")
    assemble("Office_Dado_E", dado["E"], mat, coll, "stone")
    assemble("Office_Dado_W_N", dado["W_N"], mat, coll, "stone")
    assemble("Office_Dado_W_S", dado["W_S"], mat, coll, "stone")

    roof: list = []
    build_roof(cx, cz, w, d, h, 0.20, roof)
    assemble("Office_Roof", roof, mat, coll, "roofdark")
    gable_panels(cx, cz, w, d, h, 0.20, "Office", coll, mat)

    frame: list = []
    panel: list = []
    door_frame_and_panel("Office_DoorFrame", x0 - 0.01, cz, door_l, door_r, door_h,
                         "W", frame, panel)
    assemble("Office_DoorFrame_N", [frame[0]], mat, coll, "wood")
    assemble("Office_DoorFrame_S", [frame[1]], mat, coll, "wood")
    assemble("Office_DoorFrame_Top", [frame[2]], mat, coll, "wood")
    assemble("Office_DoorFrame_Panel", panel, mat, coll, "wood")

    f_frame: list = []
    f_mull: list = []
    f_sill: list = []
    f_glass: list = []
    window_assembly("Office_Window", cx - 0.6, 1.55, z1 - 0.01, 1.5, 1.0, "S",
                    f_frame, f_mull, f_sill, f_glass)
    assemble("Office_WindowFrame_L", [f_frame[0]], mat, coll, "wood")
    assemble("Office_WindowFrame_R", [f_frame[1]], mat, coll, "wood")
    assemble("Office_WindowFrame_Top", [f_frame[2]], mat, coll, "wood")
    assemble("Office_WindowMullion_V", [f_mull[0]], mat, coll, "wood")
    assemble("Office_WindowMullion_H", [f_mull[1]], mat, coll, "wood")
    assemble("Office_WindowSill", f_sill, mat, coll, "wood")
    assemble("Office_WindowGlass", f_glass, mat, coll)

    # 办公桌：桌面 + 桌腿 + 抽屉
    desk_x, desk_z = cx + 1.0, cz
    desk = [
        box_mesh((1.80, 0.06, 0.90), (desk_x, 0.76, desk_z), bevel=0.008, segs=2),
        box_mesh((0.40, 0.55, 0.80), (desk_x - 0.60, 0.42, desk_z), bevel=0.006, segs=1),
        box_mesh((0.36, 0.16, 0.70), (desk_x - 0.60, 0.62, desk_z), bevel=0.005, segs=1),
    ]
    for lx in (desk_x + 0.78,):
        for lz in (desk_z - 0.38, desk_z + 0.38):
            desk.append(box_mesh((0.06, 0.72, 0.06), (lx, 0.36, lz), bevel=0.005, segs=1))
    assemble("Office_Desk", desk, mat, coll, "wood")

    chair = [
        box_mesh((0.44, 0.06, 0.44), (desk_x + 0.60, 0.46, desk_z), bevel=0.008, segs=2),
    ]
    for lx in (desk_x + 0.44, desk_x + 0.76):
        for lz in (desk_z - 0.18, desk_z + 0.18):
            chair.append(box_mesh((0.05, 0.44, 0.05), (lx, 0.22, lz), bevel=0.005, segs=1))
    assemble("Office_Chair", chair, mat, coll, "wood")
    assemble("Office_ChairBack",
             [box_mesh((0.44, 0.55, 0.06), (desk_x + 0.85, 0.73, desk_z),
                       bevel=0.008, segs=2)], mat, coll, "wood")

    # 作业本堆（两叠）
    assemble("Office_HomeworkA",
             [box_mesh((0.36, 0.22, 0.26), (desk_x - 0.45, 0.87, desk_z - 0.22),
                       bevel=0.006, segs=1)], mat, coll)
    assemble("Office_HomeworkB",
             [box_mesh((0.36, 0.30, 0.26), (desk_x - 0.45, 0.91, desk_z + 0.10),
                       bevel=0.006, segs=1)], mat, coll)
    # 热水瓶 + 搪瓷缸
    assemble("Office_Thermos",
             [cyl_mesh((desk_x + 0.55, 0.93, desk_z + 0.32), 0.08, 0.34, axis='y', sides=16),
              cyl_mesh((desk_x + 0.55, 1.12, desk_z + 0.32), 0.04, 0.06, axis='y', sides=12)],
             mat, coll)
    assemble("Office_Mug",
             [cyl_mesh((desk_x - 0.75, 0.82, desk_z - 0.30), 0.055, 0.12, axis='y', sides=14)],
             mat, coll)

    # 文件柜：柜身 + 层板 + 柜门
    cab_x, cab_z = x1 - 0.35, cz + 0.7
    cabinet = [
        box_mesh((0.45, 1.75, 1.10), (cab_x, 0.88, cab_z), bevel=0.010, segs=2),
        box_mesh((0.38, 0.04, 1.00), (cab_x - 0.02, 0.60, cab_z), bevel=0.005, segs=1),
        box_mesh((0.38, 0.04, 1.00), (cab_x - 0.02, 1.10, cab_z), bevel=0.005, segs=1),
        box_mesh((0.03, 1.65, 0.52), (cab_x - 0.22, 0.88, cab_z - 0.28), bevel=0.006, segs=1),
        box_mesh((0.03, 1.65, 0.52), (cab_x - 0.22, 0.88, cab_z + 0.28), bevel=0.006, segs=1),
    ]
    assemble("Office_Cabinet", cabinet, mat, coll, "wood")

    # 挂钟（圆面 + 边框）
    assemble("Office_Clock",
             [cyl_mesh((x0 + 0.12, 2.10, cz + 0.9), 0.15, 0.05, axis='x', sides=20),
              cyl_mesh((x0 + 0.15, 2.10, cz + 0.9), 0.11, 0.02, axis='x', sides=18)],
             mat, coll)
    # 日历
    assemble("Office_Calendar",
             [box_mesh((0.28, 0.38, 0.02), (cx - 1.2, 1.75, z0 + 0.10),
                       bevel=0.006, segs=1)], mat, coll)

    assemble("Office_Bulb",
             [cyl_mesh((cx, h - 0.35 + 0.03, cz), 0.05, 0.06, axis='y', sides=12),
              cyl_mesh((cx, h - 0.35 - 0.03, cz), 0.035, 0.08, axis='y', sides=12)],
             mat, coll)


def make_material(name: str, rgb) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat = make_material("SiteReal", (0.78, 0.76, 0.71))

    col_clinic = bpy.data.collections.new("site_clinic")
    scene.collection.children.link(col_clinic)
    build_clinic(col_clinic, mat)

    col_broadcast = bpy.data.collections.new("site_broadcast_room")
    scene.collection.children.link(col_broadcast)
    build_broadcast(col_broadcast, mat)

    col_office = bpy.data.collections.new("site_teachers_office")
    scene.collection.children.link(col_office)
    build_office(col_office, mat)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("SITE_REAL_S54_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

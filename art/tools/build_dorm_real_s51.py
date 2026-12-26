"""D2（2026-12-20）宿舍近景样板 v2：Blender 真模细化（倒角 3 段 + 锐边平滑着色 +
剖面线脚 + 圆管扫掠 + 圆环扫掠 + 敞开门扇/格栅/管阀细节）。

产物（4 个集合，一次导出）：
- dorm_window_real：真窗模块（外窗套+珠线环+主框+内扇+十字梃+窗执手+曲线剖面窗台/滴水条/
  卷涡牛腿+牙饰+叠级窗楣+拱心石+玻璃）；DormWin_Frame / DormWin_Glass。
- dorm_dressing：入口真模 v2——石材门套（门柱/柱础/柱头/门楣/檐口/拱心石）+ 带侧颊/圆鼻台阶 +
  圆管弯头扶手（带接头箍）+ 圆管线槽（绕门分段/管卡/阀门手轮/竖管）+ 接线盒 + 电表箱（表门/表镜/旋钮/合页）+
  敞开的双扇格栅门（门框/门槛/四段门板/玻璃/中梃/球形执手）。
  节点：DormDress_Step / Rail_L,R / Trunk / Junc_A,B / Meter / MeterGlass / MeterKnob /
        Door / DoorGlass / DoorHandle。
- site_dorm_door_canopy：斜挑雨棚板 + 檐口滴水条 + 檐沟圆管 + 底部檩条 + 圆钢拉杆（墙座/端座/垫圈）。
- ac_unit：真模空调外机（圆角机壳/风扇罩环/百叶/铭牌 + 风扇背板/同心格栅环/辐条/轮毂 +
  两片三角形牛腿支架）——节点名保持 AcBody / AcFan / AcBracket。

建模手段：bmesh 倒角（segments 3）、闭合剖面沿 X 挤出（线脚/窗台/挑板/支架）、
圆截面沿折线/圆环扫掠（圆管/扶手/拉杆/格栅环）、锐边角阈值平滑着色（面 smooth + 边 sharp）。
坐标：Godot (x,y,z) → Blender (x,-z,y)；导出 --no-tex，运行期换共享材质。

用法：
    blender -b --factory-startup -P art/tools/build_dorm_real_s51.py -- --out art/src/site/dorm_real_s51.blend
    blender -b art/src/site/dorm_real_s51.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only dorm_window_real,dorm_dressing,site_dorm_door_canopy,ac_unit --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Vector

# V5d：招牌字形凹刻字体（黑体优先，与既有 Label3D 的无衬线读感一致）
V5D_GLYPH_FONTS = [r"C:\Windows\Fonts\simhei.ttf",
                   r"C:\Windows\Fonts\simkai.ttf",
                   r"C:\Windows\Fonts\STZHONGS.TTF"]


def _v5d_glyph_obj(ch, size, loc, font, extrude, name):
    """中文单字 FONT curve -> mesh（法线朝 -Y，字面 X 右 / Z 上）。"""
    cu = bpy.data.curves.new(name, 'FONT')
    cu.body = ch
    cu.size = size
    cu.align_x = 'CENTER'
    cu.align_y = 'CENTER'
    cu.extrude = extrude
    cu.resolution_u = 6
    cu.font = bpy.data.fonts.load(font, check_existing=True)
    ob = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = Euler((math.radians(90.0), 0.0, 0.0), 'XYZ')
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target='MESH')
    ob = bpy.context.active_object
    # Blender 5.3 的 FONT->mesh 在棱线处留下重复顶点（每个边都是 boundary），
    # 不焊接会导致布尔差分产生碎片；焊接后成为封闭实体。
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def v5d_carve_glyphs(obj, text, size, spacing, cx, cz, front_y, depth, tag="v5d"):
    """在 obj 的 -Y 前面上凹刻中文 text（V5d 合规路径 B：字形并入既有 mesh）。

    字形沿 X 排列、沿 Z 向上，front_y 为前面的 Blender Y 坐标，depth 为凹刻深度；
    只减材料，不动 mesh 名 / 节点名 / 表面数 / 旧 AABB。
    """
    font = next(f for f in V5D_GLYPH_FONTS if os.path.exists(f))
    ext = 0.05 + depth / 2.0
    cy = front_y + depth / 2.0 - 0.05
    n = len(text)
    before = len(obj.data.polygons)
    cutters = []
    for i, ch in enumerate(text):
        x = cx + (i - (n - 1) / 2.0) * spacing
        cutters.append(_v5d_glyph_obj(ch, size, (x, cy, cz), font, ext,
                                      f"{tag}_g{i}"))
    for g in cutters:
        m = obj.modifiers.new("carve", 'BOOLEAN')
        m.object, m.operation, m.solver = g, 'DIFFERENCE', 'EXACT'
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=m.name)
    for g in cutters:
        bpy.data.objects.remove(g, do_unlink=True)
    # 布尔重三角化后平滑着色会在前脸读成大块明暗碎片；平直着色让凹刻边缘干净。
    for p in obj.data.polygons:
        p.use_smooth = False
    obj.data.calc_loop_triangles()
    print(f"V5D_CARVE {obj.name} polys {before}->{len(obj.data.polygons)} "
          f"tris {len(obj.data.loop_triangles)}")


def _v5d_face_flags(me, cx, cz, half_w, half_h, front_y, depth):
    lo_x, hi_x = cx - half_w, cx + half_w
    lo_z, hi_z = cz - half_h, cz + half_h
    y_lo, y_hi = front_y + 0.0015, front_y + depth + 0.004
    flags = []
    for poly in me.polygons:
        c = poly.center
        flags.append(lo_x <= c.x <= hi_x and lo_z <= c.z <= hi_z and y_lo < c.y < y_hi)
    return flags


def v5d_paint_glyph_ink(obj, cx, cz, half_w, half_h, front_y, depth,
                        base_rgb, ink_rgb, tag="v5d"):
    """给凹刻字面（槽壁/槽底）写浅色墨顶点色，其余顶点保持板色（V5d 对比度修复）。

    运行期材质为白底 + VertexColorUseAsAlbedo：albedo = 白 × COLOR_0，
    板色区恰好还原原共享材质色，字面变为浅色墨。仅写逐角属性，不动表面数/AABB。
    注意：glTF 的 COLOR_0 是逐顶点属性，槽边界与前面共享顶点会让墨色在大三角面上
    被插值扩散；故先按面分类拆分异色边界边，使每个面顶点同色（本件平直着色）。
    """
    me = obj.data
    flags = _v5d_face_flags(me, cx, cz, half_w, half_h, front_y, depth)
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

    me = obj.data
    ca = me.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='CORNER')
    flags = _v5d_face_flags(me, cx, cz, half_w, half_h, front_y, depth)
    ink_faces = 0
    for poly, ink in zip(me.polygons, flags):
        if ink:
            ink_faces += 1
        col = ink_rgb if ink else base_rgb
        for li in poly.loop_indices:
            ca.data[li].color = (col[0], col[1], col[2], 1.0)
    try:
        me.color_attributes.active_color = ca
        me.color_attributes.render_color_index = 0
    except Exception:
        pass
    print(f"V5D_INK {obj.name} ink_faces={ink_faces} total={len(me.polygons)} "
          f"verts={len(me.vertices)}")


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def G(p):
    """Godot (x, y, z) -> Blender (x, -z, y)."""
    return (p[0], -p[2], p[1])


def mesh_from_bm(bm, smooth=True, sharp_deg=38.0):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if smooth:
        lim = math.radians(sharp_deg)
        for f in bm.faces:
            f.smooth = True
        for e in bm.edges:
            if len(e.link_faces) == 2:
                e.smooth = e.calc_face_angle(0.0) < lim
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


def box_mesh(size, center, bevel=0.0, segs=3, taper_bot=1.0, taper_top=1.0):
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
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def ring_mesh(ow, oh, iw, ih, z0, z1, cx=0.0, cy=0.0, bevel=0.0, segs=3):
    bm = bmesh.new()

    def rect(w, h, z):
        pts = [(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2),
               (cx + w / 2, cy + h / 2), (cx - w / 2, cy + h / 2)]
        return [bm.verts.new(G((p[0], p[1], z))) for p in pts]

    of, ob = rect(ow, oh, z1), rect(ow, oh, z0)
    i_f, i_b = rect(iw, ih, z1), rect(iw, ih, z0)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((of[i], of[j], i_f[j], i_f[i]))
        bm.faces.new((ob[j], ob[i], i_b[i], i_b[j]))
        bm.faces.new((of[j], of[i], ob[i], ob[j]))
        bm.faces.new((i_f[i], i_f[j], i_b[j], i_b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def profile_mesh(profile_zy, x0, x1, bevel=0.0, segs=3):
    """Godot (z,y) 闭合剖面沿 X 从 x0 挤到 x1（剖面 z 直接作为世界 z）。"""
    bm = bmesh.new()
    vs = [bm.verts.new((x0, -p[0], p[1])) for p in profile_zy]
    f = bm.faces.new(vs)
    ret = bmesh.ops.extrude_face_region(bm, geom=[f])
    ev = [e for e in ret['geom'] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=ev, vec=(x1 - x0, 0.0, 0.0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def profile_mesh_at(profile_zy, x0, x1, z_wall, bevel=0.0, segs=3):
    """Godot (depth,y) 闭合剖面沿 X 挤出的，剖面深度相对墙面 z_wall（V2d 修正腰线贴面）。"""
    bm = bmesh.new()
    vs = [bm.verts.new((x0, -(z_wall + p[0]), p[1])) for p in profile_zy]
    f = bm.faces.new(vs)
    ret = bmesh.ops.extrude_face_region(bm, geom=[f])
    ev = [e for e in ret['geom'] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=ev, vec=(x1 - x0, 0.0, 0.0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def fillet_path(pts, radius, steps=7):
    if len(pts) < 3:
        return [tuple(p) for p in pts]
    out = [tuple(pts[0])]
    for i in range(1, len(pts) - 1):
        p0, p1, p2 = Vector(pts[i - 1]), Vector(pts[i]), Vector(pts[i + 1])
        d1, d2 = p0 - p1, p2 - p1
        l1, l2 = d1.length, d2.length
        if l1 < 1e-6 or l2 < 1e-6:
            continue
        r = min(radius, l1 * 0.45, l2 * 0.45)
        a = p1 + d1.normalized() * r
        b = p1 + d2.normalized() * r
        for s in range(steps + 1):
            t = s / steps
            q = a * (1 - t) ** 2 + p1 * 2 * (1 - t) * t + b * t ** 2
            out.append(tuple(q))
    out.append(tuple(pts[-1]))
    return out


def tube_mesh(points_godot, radius, sides=12, caps=True):
    """圆截面沿折线扫掠（平行输运标架）。"""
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
    return mesh_from_bm(bm)


def cyl_mesh(center, radius, depth, axis='z', sides=16):
    cx, cy, cz = center
    h = depth / 2
    if axis == 'x':
        a, b = (cx - h, cy, cz), (cx + h, cy, cz)
    elif axis == 'y':
        a, b = (cx, cy - h, cz), (cx, cy + h, cz)
    else:
        a, b = (cx, cy, cz - h), (cx, cy, cz + h)
    return tube_mesh([a, b], radius, sides=sides)


def loop_ring(center, radius, tube_r, axis='z', sides=8, seg=22):
    """闭合圆环管（格栅环/手轮）。"""
    cx, cy, cz = center
    pts = []
    for i in range(seg + 1):
        a = 2 * math.pi * i / seg
        if axis == 'z':
            pts.append((cx + radius * math.cos(a), cy + radius * math.sin(a), cz))
        elif axis == 'y':
            pts.append((cx + radius * math.cos(a), cy, cz + radius * math.sin(a)))
        else:
            pts.append((cx, cy + radius * math.cos(a), cz + radius * math.sin(a)))
    return tube_mesh(pts, tube_r, sides=sides, caps=False)


# house 图集分区（gen_site_textures.LAYOUT["house"] 实际填充：plaster/steel/wood/stone/roofdark）
HOUSE_ZONE = {
    "plaster": (0.02, 0.66, 0.33, 0.98),
    "steel": (0.68, 0.66, 0.98, 0.98),
    "wood": (0.02, 0.35, 0.33, 0.65),
    "stone": (0.68, 0.35, 0.98, 0.65),
    "roofdark": (0.68, 0.02, 0.98, 0.32),
}
# dorm 图集分区（gen_dorm_textures.ZONES）
DORM_ZONE = {
    "wood": (0.02, 0.52, 0.48, 0.98),
    "iron": (0.52, 0.52, 0.98, 0.98),
    "linen": (0.02, 0.02, 0.34, 0.48),
    "quilt": (0.35, 0.02, 0.66, 0.48),
    "darkwood": (0.67, 0.02, 0.98, 0.48),
}


def add_zone_uv(mesh, zone, scale=1.5):
    """按世界尺度平铺 UV，落在图集 zone 内并留 2% 边距（避开分区黑边）。

    Blender (x,y,z) → Godot (x, z, -y)；UV 用 gx / gy 两个水平+竖直轴投影。
    """
    u0, v0, u1, v1 = zone
    mu = 0.02 * (u1 - u0)
    mv = 0.02 * (v1 - v0)
    layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            gx, gy = co.x, co.z
            fu = (gx / scale) % 1.0
            fv = (gy / scale) % 1.0
            layer.data[li].uv = (u0 + mu + fu * (u1 - u0 - 2 * mu),
                                 v0 + mv + fv * (v1 - v0 - 2 * mv))


def assemble(name, meshes, mat, coll, atlas=None, zone=None, scale=1.5):
    bm = bmesh.new()
    for me in meshes:
        bm.from_mesh(me)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for me in meshes:
        bpy.data.meshes.remove(me)
    # 合并后重新按角度标记锐边（子网格原有锐边已转成顶点法线；这里统一重算）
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
        table = HOUSE_ZONE if atlas == "house" else DORM_ZONE
        add_zone_uv(out, table[zone], scale)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


# ────────────────────────── 1. 真窗模块 v2 ──────────────────────────
def build_window(coll, mat):
    W, H = 1.6, 1.4
    frame = []
    # 外窗套线脚（宽 0.13 环带）+ 珠线压边环
    frame.append(ring_mesh(W + 0.26, H + 0.26, W, H, -0.02, 0.048, bevel=0.012, segs=3))
    frame.append(ring_mesh(W + 0.03, H + 0.03, W, H, 0.018, 0.072, bevel=0.008, segs=2))
    # 主框 + 内扇
    frame.append(ring_mesh(W, H, W - 0.24, H - 0.24, -0.02, 0.085, bevel=0.012, segs=3))
    frame.append(ring_mesh(W - 0.24, H - 0.24, W - 0.34, H - 0.34, 0.05, 0.112, bevel=0.008, segs=3))
    # 十字中梃（圆鼓边）
    frame.append(box_mesh((0.055, H - 0.34, 0.058), (0.0, 0.0, 0.083), bevel=0.010, segs=3))
    frame.append(box_mesh((W - 0.34, 0.046, 0.058), (0.0, 0.0, 0.083), bevel=0.010, segs=3))
    # 窗执手（右扇竖梃上，小圆座 + 拨杆）
    frame.append(cyl_mesh((0.60, 0.02, 0.118), 0.024, 0.016, axis='z', sides=14))
    frame.append(box_mesh((0.020, 0.095, 0.022), (0.60, -0.022, 0.136), bevel=0.006, segs=2))
    # 曲线剖面窗台（鼻口卷边 + 底收凹）+ 滴水条
    sill_prof = [(-0.02, -0.84), (0.245, -0.84), (0.245, -0.855), (0.232, -0.868),
                 (0.175, -0.878), (0.15, -0.888), (-0.02, -0.888)]
    frame.append(profile_mesh(sill_prof, -(W / 2 + 0.17), W / 2 + 0.17, bevel=0.007, segs=2))
    frame.append(box_mesh((W + 0.30, 0.030, 0.028), (0.0, -0.905, 0.165), bevel=0.006, segs=2))
    # 卷涡牛腿 ×2（收底块 + 底部卷涡柱）
    for sx in (-0.64, 0.64):
        frame.append(box_mesh((0.09, 0.135, 0.15), (sx, -0.972, 0.075),
                              bevel=0.010, taper_bot=0.55))
        frame.append(cyl_mesh((sx, -1.030, 0.130), 0.032, 0.092, axis='x', sides=14))
    # 叠级窗楣（曲线剖面）+ 牙饰 9 枚 + 拱心石
    lintel_prof = [(-0.015, 0.835), (0.118, 0.835), (0.118, 0.862), (0.104, 0.878),
                   (0.104, 0.902), (0.082, 0.915), (0.082, 0.94), (0.048, 0.962),
                   (-0.015, 0.962)]
    frame.append(profile_mesh(lintel_prof, -(W / 2 + 0.19), W / 2 + 0.19, bevel=0.006, segs=3))
    for i in range(9):
        dx = -0.60 + 0.15 * i
        frame.append(box_mesh((0.075, 0.052, 0.038), (dx, 0.815, 0.066), bevel=0.006, segs=2))
    frame.append(box_mesh((0.20, 0.24, 0.12), (0.0, 0.905, 0.065),
                          bevel=0.010, segs=3, taper_bot=0.74))
    assemble("DormWin_Frame", frame, mat, coll, atlas="dorm", zone="wood", scale=1.2)
    glass = box_mesh((W - 0.19, H - 0.19, 0.004), (0.0, 0.0, 0.066))
    assemble("DormWin_Glass", [glass], mat, coll)


# ────────────────────────── 2. 入口真模 v2（入口中心 x=16） ──────────────────────────
def build_dressing(coll, mat):
    zw = -79.0
    cx = 16.0

    # 台阶：平台 + 下级踏步（倒角 3 段）+ 圆鼻 + 两侧颊墙
    steps = [
        box_mesh((1.86, 0.10, 0.62), (cx, 0.075, -78.68), bevel=0.022, segs=3),
        box_mesh((2.10, 0.06, 0.34), (cx, 0.045, -78.20), bevel=0.018, segs=3),
        cyl_mesh((cx, 0.104, -78.372), 0.019, 1.86, axis='x', sides=14),
        cyl_mesh((cx, 0.066, -78.032), 0.016, 2.10, axis='x', sides=14),
    ]
    for sx in (-0.98, 0.98):
        steps.append(box_mesh((0.10, 0.135, 0.62), (cx + sx, 0.0675, -78.68), bevel=0.016, segs=3))
    for sx in (-1.10, 1.10):
        steps.append(box_mesh((0.10, 0.085, 0.34), (cx + sx, 0.0425, -78.20), bevel=0.014, segs=3))
    # 石材门套：门柱 / 柱础 / 柱头 / 门楣 / 檐口 / 拱心石（门洞 x∈[15.4,16.6]）
    for x in (cx - 0.67, cx + 0.67):
        steps.append(box_mesh((0.14, 2.34, 0.11), (x, 1.29, zw + 0.055), bevel=0.014, segs=3))
        steps.append(box_mesh((0.19, 0.34, 0.15), (x, 0.17, zw + 0.075), bevel=0.014, segs=3))
        steps.append(box_mesh((0.175, 0.07, 0.14), (x, 2.36, zw + 0.07), bevel=0.010, segs=2))
        steps.append(box_mesh((0.20, 0.10, 0.15), (x, 2.47, zw + 0.075), bevel=0.012, segs=3))
    steps.append(box_mesh((1.86, 0.15, 0.16), (cx, 2.525, zw + 0.08), bevel=0.014, segs=3))
    steps.append(box_mesh((1.98, 0.055, 0.22), (cx, 2.635, zw + 0.11), bevel=0.012, segs=3))
    steps.append(box_mesh((0.20, 0.26, 0.14), (cx, 2.56, zw + 0.10), bevel=0.010, segs=3, taper_bot=0.74))
    # 门框：两竖框 + 上槛 + 门槛（门扇敞开后的框体）
    steps.append(box_mesh((0.06, 2.30, 0.15), (15.43, 1.28, zw + 0.15), bevel=0.010, segs=2))
    steps.append(box_mesh((0.06, 2.30, 0.15), (16.57, 1.28, zw + 0.15), bevel=0.010, segs=2))
    steps.append(box_mesh((1.20, 0.06, 0.15), (cx, 2.40, zw + 0.15), bevel=0.010, segs=2))
    # E：层间腰线（y 3.52..3.68，正面曲线剖面通长 + 两侧山墙压边包角）
    # V2d 修正：原实现 profile_mesh 把剖面 z 当世界 z 用，正面腰带落到 z≈0（离墙 79m）；
    # 改用 profile_mesh_at 以墙面 zw 为基准，落到正面 z∈[-79.01,-78.925]。
    band_prof = [(-0.01, 3.52), (0.075, 3.52), (0.075, 3.57), (0.055, 3.60),
                 (0.055, 3.63), (0.02, 3.68), (-0.01, 3.68)]
    steps.append(profile_mesh_at(band_prof, 6.0, 26.0, zw, bevel=0.006, segs=2))
    for bx, sgn in ((6.0, -1.0), (26.0, 1.0)):
        steps.append(box_mesh((0.075, 0.16, 12.0), (bx + sgn * 0.0375, 3.60, -85.0), bevel=0.010, segs=2))

    # ── V2d：宿舍正立面空墙治理（全部并入 DormDress_Step 旧 AABB，不新增节点/批次）──
    # 墙裙分格（水平通长 + 竖向短缝）：深色石面，离墙 0.04。
    steps.append(box_mesh((19.4, 0.05, 0.05), (16.0, 0.70, zw + 0.025), bevel=0.006, segs=2))
    for gx in (9.0, 13.0, 17.0, 21.0, 25.0):
        steps.append(box_mesh((0.05, 0.60, 0.05), (gx, 0.36, zw + 0.025), bevel=0.006, segs=2))
    # 入口门垫（深色）+ 门右侧双层鞋架（深色木感）。
    steps.append(box_mesh((1.10, 0.025, 0.46), (cx, 0.012, -78.52), bevel=0.006, segs=2))
    for sx in (-0.42, 0.42):
        steps.append(box_mesh((0.05, 0.42, 0.26), (17.45 + sx, 0.21, -78.72), bevel=0.008, segs=2))
    for sy in (0.14, 0.34):
        steps.append(box_mesh((0.86, 0.035, 0.26), (17.45, sy, -78.72), bevel=0.006, segs=2))
    assemble("DormDress_Step", steps, mat, coll, atlas="house", zone="stone", scale=1.4)

    # 门槛（深色金属压条）
    assemble("DormDress_DoorThreshold",
             [box_mesh((1.12, 0.030, 0.16), (cx, 0.108, zw + 0.16), bevel=0.008, segs=2)],
             mat, coll, atlas="house", zone="steel", scale=1.0)

    # 敞开的双扇格栅门（90° 内开，沿 Z 轴向室内；左右镜像）
    door_leaves = []
    door_glass = []
    door_handle = []
    for side, xhinge, sgn in (("L", 15.46, 1.0), ("R", 16.54, -1.0)):
        cxl = xhinge + sgn * 0.0225         # 门扇厚度中心平面
        z0 = -78.84                         # 铰链端
        z1 = z0 - 0.575                     # 门扇末端
        # 门扇厚板按玻璃开洞拆成 4 块：下/上/铰链侧/锁侧
        gz0, gz1 = z0 - 0.10, z0 - 0.475    # 玻璃洞口（沿 z）
        gy0, gy1 = 1.16, 1.76               # 玻璃洞口（沿 y）
        door_leaves.append(box_mesh((0.045, gy0 - 0.13, 0.575), (cxl, (0.13 + gy0) / 2, (z0 + z1) / 2), bevel=0.008, segs=2))
        door_leaves.append(box_mesh((0.045, 2.43 - gy1, 0.575), (cxl, (gy1 + 2.43) / 2, (z0 + z1) / 2), bevel=0.008, segs=2))
        door_leaves.append(box_mesh((0.045, gy1 - gy0, z0 - gz0), (cxl, (gy0 + gy1) / 2, (z0 + gz0) / 2), bevel=0.008, segs=2))
        door_leaves.append(box_mesh((0.045, gy1 - gy0, gz1 - z1), (cxl, (gy0 + gy1) / 2, (gz1 + z1) / 2), bevel=0.008, segs=2))
        # 双面凸起门梃/冒头（厚 0.018）
        for s in (-1.0, 1.0):
            fx = cxl + s * 0.0315
            door_leaves.append(box_mesh((0.018, 2.30, 0.075), (fx, 1.28, z0 - 0.0375), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.018, 2.30, 0.065), (fx, 1.28, z1 + 0.0325), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.018, 0.22, 0.435), (fx, 0.24, (z0 + z1) / 2), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.018, 0.10, 0.435), (fx, 1.11, (z0 + z1) / 2), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.018, 0.14, 0.435), (fx, 2.36, (z0 + z1) / 2), bevel=0.006, segs=2))
            door_leaves.append(box_mesh((0.016, 0.60, 0.030), (fx, (gy0 + gy1) / 2, (gz0 + gz1) / 2), bevel=0.005, segs=2))
            door_leaves.append(box_mesh((0.016, 0.030, 0.375), (fx, (gy0 + gy1) / 2, (gz0 + gz1) / 2), bevel=0.005, segs=2))
        # 玻璃
        door_glass.append(box_mesh((0.012, gy1 - gy0, gz0 - gz1), (cxl, (gy0 + gy1) / 2, (gz0 + gz1) / 2)))
        # 执手（双面：圆座 + 长拨杆）
        for s in (-1.0, 1.0):
            hx = cxl + s * 0.052
            door_handle.append(cyl_mesh((hx - s * 0.012, 1.02, z1 + 0.075), 0.026, 0.024, axis='x', sides=14))
            door_handle.append(box_mesh((0.018, 0.026, 0.115), (hx, 1.02, z1 + 0.125), bevel=0.006, segs=2))
    assemble("DormDress_Door", door_leaves, mat, coll, atlas="house", zone="wood", scale=1.1)
    assemble("DormDress_DoorGlass", door_glass, mat, coll)
    assemble("DormDress_DoorHandle", door_handle, mat, coll)

    # 扶手栏杆（两侧）：圆管顶扶手（弯头下地）+ 中横管 + 立柱 + 接头箍 + 墙/地法兰
    for side, x in (("L", cx - 0.83), ("R", cx + 0.83)):
        parts = []
        top_path = fillet_path([(x, 0.95, zw + 0.03), (x, 0.95, -76.86), (x, 0.045, -76.86)], 0.10)
        parts.append(tube_mesh(top_path, 0.032, sides=14))
        parts.append(tube_mesh([(x, 0.56, zw + 0.03), (x, 0.56, -76.86)], 0.018, sides=12))
        parts.append(tube_mesh([(x, 0.04, -77.86), (x, 0.935, -77.86)], 0.025, sides=14))
        parts.append(cyl_mesh((x, 0.93, -77.86), 0.036, 0.045, axis='y', sides=16))
        parts.append(cyl_mesh((x, 0.56, -77.86), 0.034, 0.040, axis='y', sides=16))
        parts.append(cyl_mesh((x, 0.95, zw + 0.012), 0.060, 0.026, axis='z', sides=18))
        parts.append(cyl_mesh((x, 0.56, zw + 0.012), 0.048, 0.024, axis='z', sides=16))
        parts.append(cyl_mesh((x, 0.035, -76.86), 0.055, 0.032, axis='y', sides=18))
        parts.append(cyl_mesh((x, 0.035, -77.86), 0.055, 0.032, axis='y', sides=18))
        assemble(f"DormDress_Rail_{side}", parts, mat, coll, atlas="house", zone="steel", scale=1.0)

    # 外露圆管线槽：主横管 y=1.20 绕门分左右两段；细管进电表箱顶；左端竖管上行 + 阀门手轮；管卡
    zp = zw + 0.075
    pipes = []
    pipes.append(tube_mesh([(9.05, 1.20, zp), (15.16, 1.20, zp)], 0.030, sides=14))
    pipes.append(tube_mesh(fillet_path([(17.05, 1.20, zp), (25.53, 1.20, zp), (25.53, 0.04, zp)], 0.12),
                           0.030, sides=14))
    pipes.append(cyl_mesh((9.05, 1.20, zw + 0.025), 0.056, 0.05, axis='z', sides=16))
    pipes.append(cyl_mesh((15.16, 1.20, zw + 0.025), 0.056, 0.05, axis='z', sides=16))
    pipes.append(cyl_mesh((17.05, 1.20, zw + 0.025), 0.056, 0.05, axis='z', sides=16))
    pipes.append(cyl_mesh((25.53, 0.03, zp), 0.052, 0.036, axis='y', sides=16))
    thin_path = fillet_path([(9.05, 1.42, zp - 0.01), (17.4, 1.42, zp - 0.01), (17.4, 1.74, zp - 0.01)], 0.08)
    pipes.append(tube_mesh(thin_path, 0.019, sides=12))
    pipes.append(cyl_mesh((9.05, 1.42, zw + 0.025), 0.040, 0.05, axis='z', sides=14))
    pipes.append(tube_mesh([(9.05, 1.18, zp), (9.05, 3.62, zp)], 0.030, sides=14))
    pipes.append(cyl_mesh((9.05, 3.62, zw + 0.02), 0.054, 0.05, axis='z', sides=16))
    pipes.append(cyl_mesh((9.05, 1.20, zp), 0.045, 0.055, axis='y', sides=16))
    # 竖管闸阀手轮（y=2.20）
    pipes.append(cyl_mesh((9.05, 2.20, zp), 0.042, 0.075, axis='y', sides=16))
    pipes.append(cyl_mesh((9.05, 2.20, zp + 0.068), 0.016, 0.09, axis='z', sides=10))
    pipes.append(loop_ring((9.05, 2.20, zp + 0.118), 0.080, 0.011, axis='z', sides=8, seg=20))
    # 管卡（鞍座 + 箍环）
    for cxp in (11.3, 14.2, 18.3, 20.0, 23.0):
        pipes.append(cyl_mesh((cxp, 1.20, zp), 0.044, 0.032, axis='x', sides=14))
        pipes.append(box_mesh((0.036, 0.085, 0.030), (cxp, 1.20, zw + 0.02), bevel=0.006, segs=2))
    for cyp in (2.45, 3.20):
        pipes.append(cyl_mesh((9.05, cyp, zp), 0.044, 0.032, axis='y', sides=14))
        pipes.append(box_mesh((0.085, 0.036, 0.030), (9.05, cyp, zw + 0.02), bevel=0.006, segs=2))
    pipes.append(tube_mesh([(17.4, 1.15, zp), (17.4, 0.04, zp)], 0.018, sides=12))
    assemble("DormDress_Trunk", pipes, mat, coll, atlas="house", zone="steel", scale=1.0)

    # E：正面两角真模镀锌落水管（立管 + 顶部雨水斗 + 底弯出水口 + 管卡）
    rain = []
    for rx in (6.28, 25.72):
        rz = zw + 0.095
        rain.append(tube_mesh([(rx, 0.06, rz), (rx, 11.66, rz)], 0.055, sides=16))
        rain.append(box_mesh((0.26, 0.30, 0.17), (rx, 11.80, rz - 0.01), bevel=0.018, segs=3, taper_bot=0.42))
        rain.append(tube_mesh(fillet_path([(rx, 0.30, rz), (rx, 0.075, rz), (rx, 0.060, rz + 0.18)], 0.07),
                              0.055, sides=16))
        for cy in (2.45, 4.85, 7.25, 9.65):
            rain.append(cyl_mesh((rx, cy, rz), 0.070, 0.036, axis='y', sides=16))
            rain.append(box_mesh((0.045, 0.045, 0.12), (rx, cy, zw + 0.035), bevel=0.008, segs=2))

    # ── V2d：宿舍正立面空墙治理（全部并入 DormDress_Rain 旧 AABB）──
    # 上段无窗大墙是 09/16 最主要的空面：两道水平腰线 + 两根壁柱 + 两条竖向分格缝 +
    # 空调外机位 + 排气百叶罩 + 2F 窗间晾晒杆（生活层）。全部贴 z=-79 面、外凸 ≤0.28。
    bx0, bx1 = 6.45, 25.55
    # 层间腰线（钢灰）：y 8.86..9.02 与 11.30..11.42，通长。
    rain.append(box_mesh((bx1 - bx0, 0.16, 0.075), ((bx0 + bx1) / 2, 8.94, zw + 0.0375),
                         bevel=0.008, segs=2))
    rain.append(box_mesh((bx1 - bx0, 0.12, 0.060), ((bx0 + bx1) / 2, 11.36, zw + 0.030),
                         bevel=0.006, segs=2))
    # 竖向分格缝（与腰线同色，细窄）：x=13.5 / 21.5，y 0.65..11.30。
    for sx in (13.5, 21.5):
        rain.append(box_mesh((0.06, 10.65, 0.045), (sx, 5.975, zw + 0.0225), bevel=0.005, segs=2))
    # 壁柱（plaster 感的钢灰色）：x=9.5 / 17.5，y 7.55..11.30，凸 0.10。
    for px in (9.5, 17.5):
        rain.append(box_mesh((0.26, 3.75, 0.10), (px, 9.425, zw + 0.05), bevel=0.010, segs=2))
    # 空调外机 ×2（2F 窗间实墙，x=11 / 23，y 4.42..4.98，凸 0.24；避开楼名匾与入口雨棚）。
    for ax in (11.0, 23.0):
        rain.append(box_mesh((0.85, 0.55, 0.24), (ax, 4.70, zw + 0.12), bevel=0.012, segs=2))
        rain.append(box_mesh((0.68, 0.40, 0.03), (ax, 4.70, zw + 0.245), bevel=0.006, segs=2))
        for bxs in (-0.30, 0.30):
            rain.append(box_mesh((0.07, 0.05, 0.20), (ax + bxs, 4.38, zw + 0.10), bevel=0.006, segs=2))
    # 排气百叶罩 ×2（楼梯间高窗侧实墙，x=11.5 / 19.5，y 9.35..10.05）。
    for vx in (11.5, 19.5):
        rain.append(box_mesh((0.72, 0.72, 0.14), (vx, 9.70, zw + 0.07), bevel=0.010, segs=2))
        for sy in (9.48, 9.63, 9.78, 9.93):
            rain.append(box_mesh((0.58, 0.07, 0.03), (vx, sy, zw + 0.145), bevel=0.004, segs=1))
    # 壁挂公告牌（右端实墙 x 24.15..25.45，y 1.00..2.30，板面 + 边框 + 纸面）。
    bcx, bcy = 24.80, 1.65
    rain.append(box_mesh((1.30, 1.30, 0.10), (bcx, bcy, zw + 0.05), bevel=0.010, segs=2))
    for bdx, bdy, bsx, bsy in ((0.0, 0.69, 1.46, 0.08), (0.0, -0.69, 1.46, 0.08),
                               (-0.69, 0.0, 0.08, 1.30), (0.69, 0.0, 0.08, 1.30)):
        rain.append(box_mesh((bsx, bsy, 0.14), (bcx + bdx, bcy + bdy, zw + 0.07),
                             bevel=0.008, segs=2))
    rain.append(box_mesh((1.14, 1.14, 0.02), (bcx, bcy, zw + 0.095), bevel=0.004, segs=1))
    # 2F 窗间晾晒：三段不锈钢杆（上下双杆，y 4.30/4.05，避开楼名匾底沿 4.67）+
    # 支架 + 几何床单/被罩面片。全部落在 2F 窗台（5.34）与 1F 窗顶（3.32）之间。
    segs = ((12.30, 13.70), (16.20, 17.90), (20.30, 21.70))
    cloth = ((0.40, 0.52), (0.48, 0.62), (0.34, 0.46))
    for si, (xa, xb) in enumerate(segs):
        xm = (xa + xb) / 2
        ln = xb - xa
        for ly in (4.30, 4.05):
            rain.append(cyl_mesh((xm, ly, zw + 0.20), 0.022, ln, axis='x', sides=10))
        for ex in (xa + 0.06, xb - 0.06):
            rain.append(box_mesh((0.045, 0.055, 0.20), (ex, 4.30, zw + 0.10), bevel=0.005, segs=2))
        for ci, frac in enumerate((0.30, 0.68)):
            cw, ch = cloth[(si + ci) % len(cloth)]
            cxk = xa + ln * frac
            rain.append(box_mesh((cw, ch, 0.014), (cxk, 4.30 - ch / 2, zw + 0.17),
                                 bevel=0.004, segs=1))
    assemble("DormDress_Rain", rain, mat, coll, atlas="house", zone="steel", scale=1.0)

    # 接线盒 ×2（倒角箱 + 盖板 + 四角螺钉）
    for tag, jx in (("A", 13.4), ("B", 21.0)):
        parts = [
            box_mesh((0.28, 0.36, 0.09), (jx, 1.20, zw + 0.055), bevel=0.014, segs=3),
            box_mesh((0.23, 0.31, 0.025), (jx, 1.20, zw + 0.108), bevel=0.010, segs=2),
        ]
        for dx in (-0.085, 0.085):
            for dy in (-0.12, 0.12):
                parts.append(cyl_mesh((jx + dx, 1.20 + dy, zw + 0.122), 0.010, 0.012, axis='z', sides=8))
        assemble(f"DormDress_Junc_{tag}", parts, mat, coll, atlas="house", zone="steel", scale=1.0)

    # 电表箱：倒角箱 + 表门 + 表盘窗框 + 表盘 + 表镜 + 旋钮 + 合页
    mx, my = 17.4, 1.42
    meter = [
        box_mesh((0.42, 0.54, 0.10), (mx, my, zw + 0.06), bevel=0.016, segs=3),
        box_mesh((0.34, 0.44, 0.03), (mx, my, zw + 0.122), bevel=0.012, segs=2),
        ring_mesh(0.20, 0.16, 0.16, 0.12, zw + 0.135, zw + 0.157, cx=mx, cy=my + 0.08, bevel=0.005, segs=2),
        cyl_mesh((mx, my + 0.08, zw + 0.140), 0.052, 0.010, axis='z', sides=18),
    ]
    for hy in (my - 0.14, my + 0.14):
        meter.append(cyl_mesh((mx - 0.175, hy, zw + 0.118), 0.013, 0.06, axis='y', sides=10))
    for sx in (-0.15, 0.15):
        for sy in (-0.20, 0.20):
            meter.append(cyl_mesh((mx + sx, my + sy, zw + 0.138), 0.009, 0.01, axis='z', sides=8))
    assemble("DormDress_Meter", meter, mat, coll, atlas="house", zone="steel", scale=1.0)
    assemble("DormDress_MeterGlass",
             [cyl_mesh((mx, my + 0.08, zw + 0.150), 0.060, 0.006, axis='z', sides=18)], mat, coll)
    assemble("DormDress_MeterKnob",
             [cyl_mesh((mx + 0.16, my - 0.12, zw + 0.132), 0.016, 0.035, axis='z', sides=12),
              box_mesh((0.016, 0.065, 0.014), (mx + 0.16, my - 0.145, zw + 0.148), bevel=0.004, segs=2)],
             mat, coll)


# ────────────────────────── 3. 门头雨棚真模 v2（局部坐标） ──────────────────────────
def build_canopy(coll, mat):
    slab = [
        profile_mesh([(-0.56, -0.065), (0.55, -0.065), (0.55, 0.025), (-0.56, 0.075)],
                     -1.50, 1.50, bevel=0.014, segs=3),
        profile_mesh([(0.50, -0.095), (0.575, -0.095), (0.575, 0.012), (0.55, 0.03), (0.50, 0.02)],
                     -1.52, 1.52, bevel=0.008, segs=2),
        tube_mesh([(-1.54, 0.032, 0.585), (1.54, 0.032, 0.585)], 0.042, sides=14),  # 檐沟
    ]
    for px in (-0.95, 0.0, 0.95):   # 底部檩条
        slab.append(box_mesh((0.045, 0.035, 1.02), (px, -0.080, -0.02), bevel=0.008, segs=2))
    assemble("DoorCanopy_Slab", slab, mat, coll, atlas="house", zone="plaster", scale=1.2)
    for side, x in (("L", -1.30), ("R", 1.30)):
        brace = [
            tube_mesh([(x, -0.70, -0.56), (x, -0.075, 0.40)], 0.022, sides=12),
            cyl_mesh((x, -0.70, -0.555), 0.060, 0.032, axis='z', sides=18),
            cyl_mesh((x, -0.075, 0.40), 0.040, 0.024, axis='z', sides=16),
            box_mesh((0.075, 0.24, 0.028), (x, -0.60, -0.535), bevel=0.008, segs=2, taper_bot=0.55),
        ]
        assemble(f"DoorCanopy_Brace_{side}", brace, mat, coll, atlas="house", zone="steel", scale=1.0)


# ────────────────────────── 4. 真模空调外机（局部坐标，3 节点名不变） ──────────────────────────
def build_ac_unit(coll, mat):
    # V5c：在 S51 真模基础上加密百叶片 / 加风扇罩网外圈与辐条 / 加支架螺栓；
    # 三件包络逐值不变，节点名 / 表面数 / 材质槽不变。
    fan_c = (-0.125, 0.0)
    # AcBody：圆角机壳 + 风扇罩环 + 右侧百叶（9 片）+ 罩环螺栓 + 铭牌 + 底脚
    body = [
        box_mesh((0.86, 0.62, 0.315), (0.0, 0.0, -0.0125), bevel=0.032, segs=3),
        loop_ring((fan_c[0], fan_c[1], 0.148), 0.232, 0.016, axis='z', sides=10, seg=26),
    ]
    n_louvre = 9
    for i in range(n_louvre):
        yy = -0.21 + 0.42 * i / (n_louvre - 1)
        body.append(box_mesh((0.235, 0.016, 0.016), (0.30, yy, 0.150),
                             bevel=0.005, segs=2))
    # 风扇罩环螺栓 ×4（环上 45° 方位，轴向不超机壳前面）
    for k in range(4):
        ang = math.radians(45.0 + 90.0 * k)
        body.append(cyl_mesh((fan_c[0] + 0.232 * math.cos(ang),
                              fan_c[1] + 0.232 * math.sin(ang), 0.150),
                             0.014, 0.016, axis='z', sides=8))
    body.append(box_mesh((0.10, 0.042, 0.012), (-0.10, -0.255, 0.150), bevel=0.005, segs=2))
    for fx in (-0.33, 0.33):
        body.append(box_mesh((0.07, 0.045, 0.06), (fx, -0.335, 0.02), bevel=0.010, segs=2))
    assemble("AcBody", body, mat, coll, atlas="house", zone="plaster", scale=1.0)

    # AcFan：风扇背板 + 同心格栅环 ×3 + 外罩网圈 + 4 根辐条 + 轮毂 + 轴端盖
    fan = [
        cyl_mesh((fan_c[0], fan_c[1], 0.150), 0.218, 0.012, axis='z', sides=26),
        loop_ring((fan_c[0], fan_c[1], 0.168), 0.222, 0.009, axis='z', sides=8, seg=26),
        loop_ring((fan_c[0], fan_c[1], 0.168), 0.150, 0.008, axis='z', sides=8, seg=24),
        loop_ring((fan_c[0], fan_c[1], 0.168), 0.078, 0.008, axis='z', sides=8, seg=20),
        loop_ring((fan_c[0], fan_c[1], 0.176), 0.222, 0.007, axis='z', sides=6, seg=20),
    ]
    for k in range(4):
        ang = math.radians(22.5 + 45.0 * k)
        dx, dy = 0.222 * math.cos(ang), 0.222 * math.sin(ang)
        fan.append(tube_mesh([
            (fan_c[0] + 0.045 * math.cos(ang), fan_c[1] + 0.045 * math.sin(ang), 0.176),
            (fan_c[0] + dx, fan_c[1] + dy, 0.176),
        ], 0.006, sides=6))
    fan.append(box_mesh((0.436, 0.016, 0.014), (fan_c[0], fan_c[1], 0.168), bevel=0.004, segs=2))
    fan.append(box_mesh((0.016, 0.436, 0.014), (fan_c[0], fan_c[1], 0.168), bevel=0.004, segs=2))
    fan.append(cyl_mesh((fan_c[0], fan_c[1], 0.172), 0.050, 0.026, axis='z', sides=18))
    fan.append(cyl_mesh((fan_c[0], fan_c[1], 0.176), 0.020, 0.016, axis='z', sides=8))
    assemble("AcFan", fan, mat, coll, atlas="house", zone="steel", scale=1.0)

    # AcBracket：两片三角牛腿支架 + 墙板螺栓 ×4
    bracket = []
    prof = [(-0.165, -0.385), (0.14, -0.385), (-0.165, -0.13)]
    for bx in (-0.335, 0.335):
        bracket.append(profile_mesh(prof, bx - 0.028, bx + 0.028, bevel=0.008, segs=2))
        bracket.append(box_mesh((0.062, 0.022, 0.50), (bx, -0.372, 0.062), bevel=0.008, segs=2))
        bracket.append(box_mesh((0.070, 0.30, 0.022), (bx, -0.245, -0.160), bevel=0.008, segs=2))
        for bz in (-0.10, 0.22):
            bracket.append(cyl_mesh((bx, -0.245, bz), 0.016, 0.018, axis='z', sides=6))
    assemble("AcBracket", bracket, mat, coll, atlas="house", zone="steel", scale=1.0)


# ────────────────────────── 5. 真模公共电话亭（局部坐标：原点=亭底中心，+Z 为正面） ──────────────────────────
def build_phone_booth(coll, mat):
    frame = []
    # 四角立柱 / 底座 / 后板 / 侧面下围板
    for sx in (-0.41, 0.41):
        for sz in (-0.41, 0.41):
            frame.append(box_mesh((0.075, 2.06, 0.075), (sx, 1.08, sz), bevel=0.012, segs=3))
    frame.append(box_mesh((0.88, 0.10, 0.88), (0.0, 0.05, 0.0), bevel=0.016, segs=3))
    frame.append(box_mesh((0.82, 0.03, 0.82), (0.0, 0.11, 0.0), bevel=0.008, segs=2))
    frame.append(box_mesh((0.76, 1.86, 0.045), (0.0, 1.08, -0.41), bevel=0.010, segs=3))
    frame.append(box_mesh((0.70, 0.56, 0.022), (0.0, 0.48, -0.382), bevel=0.008, segs=2))
    for sx in (-0.41, 0.41):
        frame.append(box_mesh((0.045, 1.24, 0.76), (sx, 0.74, 0.0), bevel=0.010, segs=3))
        frame.append(box_mesh((0.020, 1.04, 0.56), (sx * 1.085, 0.74, 0.0), bevel=0.008, segs=2))
    # 侧面上亮子（框条 + 中梃 + 玻璃）
    for sx in (-0.41, 0.41):
        frame.append(box_mesh((0.045, 0.05, 0.76), (sx, 2.00, 0.0), bevel=0.008, segs=2))
        frame.append(box_mesh((0.045, 0.05, 0.76), (sx, 1.385, 0.0), bevel=0.008, segs=2))
        frame.append(box_mesh((0.040, 0.60, 0.04), (sx, 1.69, 0.0), bevel=0.006, segs=2))
    glass = []
    for sx in (-0.41, 0.41):
        glass.append(box_mesh((0.008, 0.58, 0.70), (sx, 1.69, 0.0)))
    # 顶檐：额枋 + 挑檐 + 顶盖
    frame.append(box_mesh((0.94, 0.10, 0.94), (0.0, 2.14, 0.0), bevel=0.016, segs=3))
    frame.append(box_mesh((1.02, 0.04, 1.02), (0.0, 2.205, 0.0), bevel=0.012, segs=3))
    frame.append(box_mesh((0.90, 0.055, 0.90), (0.0, 2.245, 0.0), bevel=0.014, segs=3, taper_top=0.82))
    # 正面：门楣横档 / 踢脚板 / 写字台板 + 托架
    frame.append(box_mesh((0.82, 0.06, 0.06), (0.0, 1.90, 0.415), bevel=0.010, segs=2))
    frame.append(box_mesh((0.78, 0.10, 0.035), (0.0, 0.17, 0.42), bevel=0.008, segs=2))
    frame.append(box_mesh((0.72, 0.03, 0.22), (0.0, 1.00, -0.29), bevel=0.008, segs=2))
    for bx in (-0.30, 0.30):
        frame.append(box_mesh((0.03, 0.12, 0.05), (bx, 0.955, -0.365), bevel=0.006, segs=2))
    # 招牌底板（深绿）
    sign = [box_mesh((0.74, 0.20, 0.045), (0.0, 1.98, 0.425), bevel=0.012, segs=3)]
    # V5d：把「公共电话」4 字以凹刻并入招牌板（Label3D PhoneSign 同时 Visible=false）。
    # 牌面 0.74×0.20×0.045；字高 0.15，间距 0.165，凹深 0.030（余料 0.015）。
    # Blender 轴：x=godot x、y=-godot z、z=godot y；前面 y=-0.4475。
    sign_obj = assemble("PhoneBooth_Sign", sign, mat, coll)
    v5d_carve_glyphs(sign_obj, "公共电话", size=0.15, spacing=0.165,
                     cx=0.0, cz=1.98, front_y=-0.4475, depth=0.030, tag="phone")
    # V5d 对比度修复：凹刻字面写浅色墨（板色 0.20/0.32/0.28，墨 0.94/0.92/0.86）。
    # V5e 校准：Godot 顶点色按线性解释，需写入 sRGB 设计色的线性化值
    # （实测：线性化后与非 VC 同 albedo 参考逐值一致，见 v5e/calib）。
    v5d_paint_glyph_ink(sign_obj, cx=0.0, cz=1.98,
                        half_w=0.2475 + 0.075, half_h=0.075,
                        front_y=-0.4475, depth=0.030,
                        base_rgb=(0.0331, 0.0840, 0.0649),
                        ink_rgb=(0.8705, 0.8290, 0.7154),
                        tag="phone")
    # 话机：机身/键盘板/按键/投币口/显示屏/听筒/听筒叉簧/螺旋线
    phone = [
        box_mesh((0.28, 0.36, 0.09), (-0.10, 1.36, -0.36), bevel=0.014, segs=3),
        box_mesh((0.15, 0.17, 0.022), (-0.04, 1.29, -0.303), bevel=0.006, segs=2),
        box_mesh((0.12, 0.035, 0.014), (-0.04, 1.42, -0.305), bevel=0.005, segs=2),
        box_mesh((0.05, 0.020, 0.012), (-0.10, 1.495, -0.308), bevel=0.004, segs=2),
        box_mesh((0.07, 0.24, 0.06), (-0.27, 1.34, -0.305), bevel=0.022, segs=3),
    ]
    for ix in (-0.09, -0.04, 0.01):
        for iy in (1.24, 1.29, 1.34):
            phone.append(cyl_mesh((-0.04 + ix + 0.04, iy, -0.286), 0.014, 0.012, axis='z', sides=10))
    for hy in (1.44, 1.26):
        phone.append(cyl_mesh((-0.27, hy, -0.352), 0.012, 0.035, axis='z', sides=10))
    phone.append(tube_mesh(fillet_path([(-0.27, 1.215, -0.295), (-0.25, 1.12, -0.33),
                                        (-0.16, 1.16, -0.34), (-0.135, 1.24, -0.325)], 0.03, steps=5),
                           0.009, sides=8))
    assemble("PhoneBooth_Frame", frame, mat, coll)
    assemble("PhoneBooth_Glass", glass, mat, coll)
    assemble("PhoneBooth_Phone", phone, mat, coll)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    mat = bpy.data.materials.new("DormRealS51")
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.62, 0.60, 0.56, 1.0)

    for cname, builder in (("dorm_window_real", build_window),
                           ("dorm_dressing", build_dressing),
                           ("site_dorm_door_canopy", build_canopy),
                           ("ac_unit", build_ac_unit),
                           ("phone_booth", build_phone_booth)):
        c = bpy.data.collections.new(cname)
        scene.collection.children.link(c)
        builder(c, mat)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("DORM_REAL_S51_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
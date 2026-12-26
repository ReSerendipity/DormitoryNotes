"""S59 / B2b（2026-12-23）剩余立面收口资产：食堂真模窗 / 两翼玻璃 / 雨水管 / 消防栓。

4 个 collection（同一 blend，`--no-tex`，运行期按名覆盖共享材质）：
1. `cant_window_real_s59`（→ assets/art/models/cant/）：
   - CantWin_Frame_W16 / CantWin_Frame_W18：窗框（外贴脸环 + 洞内衬框 + 中竖梃 + 中横梃 + 执手），
     W16 适配南墙 1.6 宽洞（3 樘），W18 适配东西山墙 1.8 宽洞（4 樘）；局部原点=窗心、+Z 朝外、外墙皮 z=0。
   - CantWin_Glass_W16 / CantWin_Glass_W18：薄玻璃盒（逐面 0..1 UV，顶=0/底=1，与 Godot BoxMesh 面 UV
     同向，WindowGlass shader 竖向天光渐变一致）。
   - CantWin_Sill：共用窗台（曲线剖面+滴水）+叠级窗楣（2.00 宽，同旧 sill 宽度）。
2. `teach_wing_glass_s59`（→ assets/art/models/teach/）：
   - 单 mesh 合并 69 片玻璃（左翼 28 + 右翼 28 + 山墙侧 12 + 连桥 1），世界坐标，逐片逐面 0..1 UV
     （顶=0/底=1），替换原 69 个 GeometryKit.Box；尺寸/中心与原代码逐值一致（±0.001）。
3. `facade_drainpipes_s59`（→ assets/art/models/site/）：
   - 6 个 mesh 节点 DrainPipe_{Teach,Canteen,Dorm}_{L,R}，局部原点=原圆柱中心（y ±H/2），
     圆管（14 边）+ 底部 90° 弯头出户 + 顶部雨水斗 + 3 道卡箍（含贴墙支臂）。
4. `hydrant_real_s59`（→ assets/art/models/site/）：
   - Hydrant_Body（红：法兰底座+6 螺栓+栓体+双出水口+前出水口）/ Hydrant_Cap（灰：阀帽+操作螺母
     +出水口闷盖×3+4 环链条）；局部原点=底面中心 y=0。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup `
        -P art/tools/build_b2_facade_s59.py -- --out art/src/teach/b2_facade_s59.blend
    blender -b art/src/teach/b2_facade_s59.blend -P art/tools/export_kit.py -- --out assets/art/models/cant   --only cant_window_real_s59 --no-tex
    blender -b ... --out assets/art/models/teach  --only teach_wing_glass_s59 --no-tex
    blender -b ... --out assets/art/models/site   --only facade_drainpipes_s59 --no-tex
    blender -b ... --out assets/art/models/site   --only hydrant_real_s59 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

# ── 坐标（Godot 局部 (x,y,z) → Blender (x,-z,y)）──────────────────────────
def _b(x, y, z):
    return (x, -z, y)


def mesh_from_bm(bm, name="tmp"):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    return me


def bevel_bm(bm, width, segs=2):
    if width <= 0.0005:
        return
    bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=width,
                    offset_type='OFFSET', segments=segs, profile=0.5,
                    affect='EDGES', clamp_overlap=True)


def box_mesh(size, center=(0.0, 0.0, 0.0), bevel=0.0, segs=2):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = size
    cx, cy, cz = center
    for v in bm.verts:
        c = v.co
        v.co = Vector(_b(c.x * sx + cx, c.y * sy + cy, c.z * sz + cz))
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def ring_mesh_xy(ow, oh, iw, ih, z0, z1, bevel=0.0, segs=2):
    """XY 平面矩形环沿 Z 拉伸（Godot：x 宽 y 高，z 深），居中。"""
    bm = bmesh.new()

    def rect(w, h, z):
        pts = [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]
        return [bm.verts.new(Vector(_b(p[0], p[1], z))) for p in pts]

    of, ob = rect(ow, oh, z1), rect(ow, oh, z0)
    inf, inb = rect(iw, ih, z1), rect(iw, ih, z0)
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((of[i], of[j], inf[j], inf[i]))
        bm.faces.new((ob[j], ob[i], inb[i], inb[j]))
        bm.faces.new((of[j], of[i], ob[i], ob[j]))
        bm.faces.new((inf[i], inf[j], inb[j], inb[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def prism_x_mesh(section_zy, x0, x1, bevel=0.0, segs=2):
    """Godot 截面 [(z,y)] 沿 X 挤出。"""
    bm = bmesh.new()
    a = [bm.verts.new(Vector(_b(x0, y, z))) for (z, y) in section_zy]
    b = [bm.verts.new(Vector(_b(x1, y, z))) for (z, y) in section_zy]
    bm.verts.ensure_lookup_table()
    n = len(section_zy)
    bm.faces.new(list(reversed(a)))
    bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def tube_mesh(points, radius, sides=12, caps=True):
    """Godot 局部坐标折线扫掠圆管（平行传输框，圆滑弯头）。"""
    pts = []
    for p in points:
        v = Vector(_b(*p))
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
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_from_bm(bm)


def lathe_y_mesh(profile, sides=16, cap_bottom=True, cap_top=True):
    """Godot 局部坐标：剖面 [(radius, y)] 绕 Y 轴旋转（法线朝外）。"""
    bm = bmesh.new()
    rings = []
    for r, y in profile:
        ring = []
        for k in range(sides):
            a = 2.0 * math.pi * k / sides
            ring.append(bm.verts.new(Vector(_b(r * math.cos(a), y, r * math.sin(a)))))
        rings.append(ring)
    for ra, rb in zip(rings, rings[1:]):
        for k in range(sides):
            bm.faces.new((ra[k], ra[(k + 1) % sides], rb[(k + 1) % sides], rb[k]))
    if cap_bottom:
        bm.faces.new(rings[0][::-1])
    if cap_top:
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_from_bm(bm)


def torus_mesh(center, ring_r, tube_r, axis='x', ring_seg=10, tube_seg=6):
    cx, cy, cz = center
    pts = []
    for i in range(ring_seg):
        a = 2.0 * math.pi * i / ring_seg
        if axis == 'x':
            pts.append((cx, cy + ring_r * math.cos(a), cz + ring_r * math.sin(a)))
        elif axis == 'y':
            pts.append((cx + ring_r * math.cos(a), cy, cz + ring_r * math.sin(a)))
        else:
            pts.append((cx + ring_r * math.cos(a), cy + ring_r * math.sin(a), cz))
    pts.append(pts[0])
    return tube_mesh(pts, tube_r, sides=tube_seg, caps=False)


def assign_box_uv_godot(me):
    """逐多边形 0..1 UV，v 顶=0/底=1（Godot 口径）；Blender 写反相 v 由 glTF 导出翻转。"""
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        # 该面自身的水平/竖直范围（Godot 坐标）
        loops = list(poly.loop_indices)
        gco = []
        for li in loops:
            co = me.vertices[me.loops[li].vertex_index].co
            gco.append((co.x, co.z, -co.y))  # gx, gy, gz
        n = poly.normal
        ngx, ngy, ngz = abs(n.x), abs(n.z), abs(n.y)
        gy_min = min(c[1] for c in gco)
        gy_max = max(c[1] for c in gco)
        gy_rng = max(gy_max - gy_min, 1e-6)
        if ngx >= ngy and ngx >= ngz:
            vals = [c[2] for c in gco]  # 法向 ±X：横向用 z
        else:
            vals = [c[0] for c in gco]  # 法向 ±Z / ±Y：横向用 x
        v_min, v_max = min(vals), max(vals)
        v_rng = max(v_max - v_min, 1e-6)
        for idx, li in enumerate(loops):
            gx, gy, gz = gco[idx]
            horiz = gz if (ngx >= ngy and ngx >= ngz) else gx
            u = (horiz - v_min) / v_rng
            # Godot: top(max gy) -> v=0, bottom(min gy) -> v=1
            # Blender uv.v = 1 - Godot v（glTF 导出再翻转回来）
            bv = (gy - gy_min) / gy_rng
            uv.data[li].uv = (u, bv)


def smooth_shade(me_or_ob, angle_deg=38.0):
    if isinstance(me_or_ob, bpy.types.Object):
        me = me_or_ob.data
    else:
        me = me_or_ob
    bm = bmesh.new()
    bm.from_mesh(me)
    lim = math.radians(angle_deg)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0.0) < lim
        else:
            e.smooth = False
    bm.to_mesh(me)
    bm.free()


def assemble(name, mesh_list, mat, coll, do_smooth=True):
    bm = bmesh.new()
    for m in mesh_list:
        bm.from_mesh(m)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for m in mesh_list:
        bpy.data.meshes.remove(m)
    if do_smooth:
        smooth_shade(out, 38.0)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = (0.0, 0.0, 0.0)
    coll.objects.link(ob)
    return ob


def new_material(name, rgb=(0.7, 0.7, 0.7)):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


# ══════════════════ 1. 食堂窗模块 cant_window_real_s59 ══════════════════
def build_cant_frame(name, W, mat, coll):
    h_total = 1.30
    parts = []
    # 外贴脸环（盖洞边 3cm、压墙面 6cm）
    parts.append(ring_mesh_xy(W + 0.12, h_total + 0.12, W - 0.06, h_total - 0.06,
                               -0.010, 0.045, bevel=0.008, segs=2))
    # 洞内衬框（7cm 宽，深至内墙面内 1.5cm）
    parts.append(ring_mesh_xy(W - 0.004, h_total - 0.004, W - 0.14, 1.16,
                               -0.185, 0.020, bevel=0.008, segs=2))
    # 中竖梃 / 中横梃（2×2 分格，退在玻璃前）
    parts.append(box_mesh((0.060, 1.16, 0.060), (0.0, 0.0, -0.045), bevel=0.006, segs=2))
    parts.append(box_mesh((W - 0.14, 0.060, 0.060), (0.0, 0.0, -0.045), bevel=0.006, segs=2))
    # 执手（中竖梃下部）
    parts.append(box_mesh((0.026, 0.13, 0.026), (0.048, -0.16, -0.004), bevel=0.005, segs=2))
    parts.append(box_mesh((0.090, 0.024, 0.022), (0.075, -0.20, -0.012), bevel=0.004, segs=2))
    return assemble(name, parts, mat, coll)


def build_cant_glass(name, W, mat, coll):
    me = box_mesh((W - 0.10, 1.18, 0.016), (0.0, 0.0, -0.060), bevel=0.0)
    assign_box_uv_godot(me)
    return assemble(name, [me], mat, coll, do_smooth=False)


def build_cant_sill(name, mat, coll):
    parts = []
    # 窗台：外挑至 z=+0.115，顶面 -0.665，带滴水斜口
    sill_prof = [(-0.06, -0.665), (0.02, -0.665), (0.02, -0.675), (0.115, -0.700),
                 (0.115, -0.745), (0.075, -0.745), (0.060, -0.728), (-0.06, -0.728)]
    parts.append(prism_x_mesh(sill_prof, -1.00, 1.00, bevel=0.005, segs=2))
    # 叠级窗楣（主檐 + 压顶）
    parts.append(box_mesh((1.88, 0.060, 0.115), (0.0, 0.695, 0.028), bevel=0.006, segs=2))
    parts.append(box_mesh((1.96, 0.045, 0.125), (0.0, 0.748, 0.043), bevel=0.008, segs=2))
    # 下滴水线（窗楣底）
    parts.append(box_mesh((1.80, 0.022, 0.030), (0.0, 0.655, 0.055), bevel=0.004, segs=2))
    return assemble(name, parts, mat, coll)


def build_cant_window(scene, mat):
    coll = bpy.data.collections.new("cant_window_real_s59")
    scene.collection.children.link(coll)
    for tag, W in (("W16", 1.60), ("W18", 1.80)):
        build_cant_frame(f"CantWin_Frame_{tag}", W, mat, coll)
        build_cant_glass(f"CantWin_Glass_{tag}", W, mat, coll)
    build_cant_sill("CantWin_Sill", mat, coll)


# ══════════════════ 2. 两翼玻璃 teach_wing_glass_s59 ══════════════════
def build_wing_glass(scene, mat):
    coll = bpy.data.collections.new("teach_wing_glass_s59")
    scene.collection.children.link(coll)
    left_x = (-40.6, -38.3, -36.0, -33.7, -31.4, -29.1, -26.8)
    right_x = (0.8, 3.1, 5.4, 7.7, 10.0, 12.3, 14.6)
    wing_y = (2.35, 5.55, 8.75, 11.70)
    meshes = []
    for wy in wing_y:
        for wx in left_x:
            meshes.append(box_mesh((1.32, 1.42, 0.03), (wx, wy, -59.928)))
        for wx in right_x:
            meshes.append(box_mesh((1.32, 1.42, 0.03), (wx, wy, -54.328)))
        for wz in (-69.0, -65.5, -62.0):
            meshes.append(box_mesh((0.02, 1.44, 1.34), (-25.938, wy, wz)))
    meshes.append(box_mesh((2.24, 1.06, 0.03), (-1.10, 3.83, -53.905)))
    bm = bmesh.new()
    for m in meshes:
        bm.from_mesh(m)
        bpy.data.meshes.remove(m)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new("teach_wing_glass_s59")
    bm.to_mesh(out)
    bm.free()
    assign_box_uv_godot(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new("teach_wing_glass_s59", out)
    ob.location = (0.0, 0.0, 0.0)
    coll.objects.link(ob)
    print("S59_WING_GLASS panes=69 tris=%d" % len(out.polygons))


# ══════════════════ 3. 雨水管 facade_drainpipes_s59 ══════════════════
def build_pipe_mesh(H):
    parts = []
    r_pipe = 0.075
    y_end = -H / 2.0 + r_pipe                # 弯头水平段中心线（管底 = -H/2）
    y_start = y_end + 0.10
    # 竖管
    parts.append(tube_mesh([(0.0, y_start, 0.0), (0.0, H / 2.0 - 0.03, 0.0)],
                           r_pipe, sides=16, caps=True))
    # 底部 90° 弯头 + 出户短管（朝 -Z 离开墙面）
    bend = [(0.0, y_start, 0.0)]
    for i in range(1, 6):
        th = -math.pi / 2.0 * i / 5.0
        z = -0.10 + 0.10 * math.cos(th)
        y = y_start + 0.10 * math.sin(th)
        bend.append((0.0, y, z))
    bend.append((0.0, y_end, -0.24))
    parts.append(tube_mesh(bend, r_pipe, sides=16, caps=True))
    # 顶部雨水斗（喇叭口 + 口沿）
    hopper = lathe_y_mesh([(0.075, H / 2.0 - 0.16), (0.086, H / 2.0 - 0.14),
                           (0.112, H / 2.0 - 0.035), (0.120, H / 2.0 - 0.005),
                           (0.120, H / 2.0)], sides=16)
    parts.append(hopper)
    # 3 道卡箍 + 贴墙支臂（+Z 朝墙，墙面在 z=+0.06）
    for k, frac in enumerate((0.20, 0.50, 0.80)):
        yc = -H / 2.0 + H * frac
        clamp = lathe_y_mesh([(0.078, yc - 0.030), (0.094, yc - 0.024),
                              (0.094, yc + 0.024), (0.078, yc + 0.030)], sides=16,
                             cap_bottom=True, cap_top=True)
        parts.append(clamp)
        parts.append(box_mesh((0.036, 0.048, 0.085), (0.0, yc, 0.040), bevel=0.004, segs=1))
        parts.append(box_mesh((0.090, 0.070, 0.018), (0.0, yc, 0.070), bevel=0.004, segs=1))
    return parts


def build_drainpipes(scene, mat):
    coll = bpy.data.collections.new("facade_drainpipes_s59")
    scene.collection.children.link(coll)
    pipes = [
        ("DrainPipe_Teach_L", 16.2), ("DrainPipe_Teach_R", 16.2),
        ("DrainPipe_Canteen_L", 4.2), ("DrainPipe_Canteen_R", 4.2),
        ("DrainPipe_Dorm_L", 12.0), ("DrainPipe_Dorm_R", 12.0),
    ]
    for name, H in pipes:
        parts = build_pipe_mesh(H)
        ob = assemble(name, parts, mat, coll)
        # 雨水管用纯色共享材质（DrainPipe），无需 UV；smooth 已按 38° 设
        print(f"S59_PIPE {name} H={H} tris={len(ob.data.polygons)}")


# ══════════════════ 4. 消防栓 hydrant_real_s59 ══════════════════
def build_hydrant(scene, mat):
    coll = bpy.data.collections.new("hydrant_real_s59")
    scene.collection.children.link(coll)
    body = []
    # 法兰底座
    body.append(lathe_y_mesh([(0.190, 0.0), (0.190, 0.045), (0.176, 0.060)], sides=18))
    # 6 颗地脚螺栓
    for i in range(6):
        a = 2 * math.pi * i / 6 + 0.26
        bx, bz = 0.155 * math.cos(a), 0.155 * math.sin(a)
        body.append(lathe_y_mesh([(0.017, 0.060), (0.017, 0.080), (0.011, 0.086)], sides=6))
        body[-1].transform(Matrix.Translation(Vector(_b(bx, 0.0, bz))))
    # 栓体（带腰环、颈环）
    body.append(lathe_y_mesh([
        (0.140, 0.060), (0.135, 0.100), (0.148, 0.110), (0.148, 0.150),
        (0.128, 0.160), (0.128, 0.330), (0.133, 0.335), (0.133, 0.420),
        (0.128, 0.425), (0.128, 0.540), (0.140, 0.555), (0.140, 0.565),
    ], sides=18))
    # 双侧出水口（±X，带法兰环）
    for sx in (-1.0, 1.0):
        body.append(tube_mesh([(sx * 0.11, 0.385, 0.0), (sx * 0.245, 0.385, 0.0)],
                              0.055, sides=12, caps=True))
        body.append(tube_mesh([(sx * 0.145, 0.385, 0.0), (sx * 0.180, 0.385, 0.0)],
                              0.074, sides=14, caps=True))
    # 前常压出水口（+Z，带法兰环）
    body.append(tube_mesh([(0.0, 0.300, 0.10), (0.0, 0.300, 0.265)], 0.078, sides=14, caps=True))
    body.append(tube_mesh([(0.0, 0.300, 0.150), (0.0, 0.300, 0.190)], 0.100, sides=16, caps=True))
    assemble("Hydrant_Body", body, mat, coll)

    # 阀帽 / 闷盖 / 链条（灰）
    cap = []
    cap.append(lathe_y_mesh([
        (0.148, 0.560), (0.160, 0.590), (0.158, 0.620), (0.135, 0.648),
        (0.100, 0.662), (0.070, 0.668), (0.050, 0.672), (0.050, 0.700),
        (0.062, 0.704), (0.062, 0.718), (0.040, 0.722), (0.040, 0.742),
        (0.020, 0.748), (0.020, 0.760),
    ], sides=18))
    # 五角操作螺母
    cap.append(lathe_y_mesh([(0.045, 0.760), (0.045, 0.790)], sides=5))
    # 出水口闷盖（双侧 + 前）
    for sx in (-1.0, 1.0):
        cap.append(tube_mesh([(sx * 0.245, 0.385, 0.0), (sx * 0.272, 0.385, 0.0)],
                             0.064, sides=12, caps=True))
    cap.append(tube_mesh([(0.0, 0.300, 0.265), (0.0, 0.300, 0.295)], 0.088, sides=14, caps=True))
    # 闷盖小方榫
    cap.append(box_mesh((0.050, 0.050, 0.022), (0.285, 0.385, 0.0), bevel=0.004, segs=1))
    cap.append(box_mesh((0.050, 0.050, 0.022), (-0.285, 0.385, 0.0), bevel=0.004, segs=1))
    cap.append(box_mesh((0.060, 0.060, 0.022), (0.0, 0.300, 0.306), bevel=0.004, segs=1))
    # 链条（4 环：从阀帽侧耳到右侧闷盖）
    chain_pts = [(0.120, 0.650, 0.010), (0.165, 0.610, 0.020),
                 (0.205, 0.560, 0.020), (0.232, 0.505, 0.010)]
    for i, (cx, cy, cz) in enumerate(chain_pts):
        cap.append(torus_mesh((cx, cy, cz), 0.024, 0.006,
                              axis=('z' if i % 2 == 0 else 'x'), ring_seg=10, tube_seg=6))
    assemble("Hydrant_Cap", cap, mat, coll)


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    mat = new_material("b2_facade_s59", (0.72, 0.72, 0.70))
    build_cant_window(scene, mat)
    build_wing_glass(scene, mat)
    build_drainpipes(scene, mat)
    build_hydrant(scene, mat)

    total = 0
    for coll in bpy.data.collections:
        for ob in coll.objects:
            ob.data.calc_loop_triangles()
            tris = len(ob.data.loop_triangles)
            total += tris
            print(f"S59_TRIS {coll.name}/{ob.name} {tris}")
    print(f"S59_TRIS_TOTAL {total}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S59_B2_FACADE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
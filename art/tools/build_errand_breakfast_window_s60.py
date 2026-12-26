"""S60 / B3b（2026-12-23）早餐取物窗口 Blender 真模套件。

产物：1 个 collection `errand_breakfast_window_s60`（`--no-tex`，导出到
assets/art/models/site/errand_breakfast_window_s60.glb）：
- 根坐标系 = 原窗口 `ErrandSource_CanteenWindow` 的局部系（Godot：局部 -X 朝主干道、
  +Y 向上、Z 沿墙方向；1 unit = 1m）。节点物体原点保留原 8 个语义件的原局部锚点，
  运行期逐件摘到 window / Frame StaticBody 下，世界位置不变。
- `FrameMesh`：0.3m 实厚窗框墙（原 0.3×1.8×2.4 AABB），真实 1.4×1.1m 洞口（x -0.15..+0.15
  贯通，内壁有 0.265m 进深），前脸叠级窗套/内圈压条/下裙板嵌线/两侧竖嵌板/拱心石。
- `SvcWin_Open_A`：节点锚点保持原位；网格实际位于洞内深处 x=+0.062..+0.080 的暗色内衬
  背板（1.4×1.1 同尺寸）+ 两层内搁板/背板竖向分格筋，替换原贴在前表面的 0.02m 平板。
- `Counter`：带圆角前缘/前挑滴水线的 0.4×0.12×2.0 台面 + 两只浅托盘围边 + 两只三角托架。
- `SvcWin_Jamb_A_L/R`：两片 0.02×1.3×0.18 百叶/镶板窗扇（边框凸起、芯板后退、铰链/执手）。
- `SvcWin_Menu_Board`：0.02×0.55×0.55 木框菜单牌（凸起边框 + 退芯板 + 背板压条）。
- `SvcWin_Menu_Paper1/2`：0.01×0.13×0.10 纸张（双面有厚度、一角轻卷、表面压印标题/行线）。
- `SvcWin_Menu_Clips`（附加真模五金件，非旧 8 个 BoxMesh 之一）：夹在两张菜单纸上沿的
  2 只夹子 + 菜单牌背面 2 处挂墙木垫块。

坐标：Godot (x,y,z) → Blender (x,-z,y)（export_kit.py 再 +Y Up 转回）。
所有对象单材质槽；运行期 C# 以 GeometryKit 共享材质逐件覆盖（CanteenWindowFrame /
CanteenWindowTray / DoorDark / BoardFrame），GLB 本身 --no-tex（images=0）。

用法（Blender 5.3）：
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup ^
        -P art/tools/build_errand_breakfast_window_s60.py -- ^
        --out art/src/site/errand_breakfast_window_s60.blend
    & "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" ^
        -b art/src/site/errand_breakfast_window_s60.blend ^
        -P art/tools/export_kit.py -- --out assets/art/models/site ^
        --only errand_breakfast_window_s60 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Vector

# 原窗口局部坐标锚点（Godot 局部）
WINDOW_ORIGIN = (0.0, 0.0, 0.0)
FRAME_ORIGIN = (0.0, 0.9, 0.0)        # StaticBody Frame 的位置；FrameMesh 原局部 0
COUNTER_ORIGIN = (-0.35, 0.95, 0.0)
OPEN_ORIGIN = (-0.17, 1.15, 0.0)
JAMB_L_ORIGIN = (-0.17, 1.15, -0.85)
JAMB_R_ORIGIN = (-0.17, 1.15, 0.85)
BOARD_ORIGIN = (0.175, 1.6, 1.7)
PAPER1_ORIGIN = (0.15, 1.72, 1.62)
PAPER2_ORIGIN = (0.15, 1.48, 1.78)
CLIPS_ORIGIN = (0.155, 1.6, 1.7)


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


# ── 坐标 / bmesh 基础件 ──────────────────────────────────────────────────────
def _b(x, y, z):
    """Godot 局部 (x,y,z) → Blender (x,-z,y)。"""
    return (x, -z, y)


def bvec(x, y, z):
    return Vector(_b(x, y, z))


def mesh_from_bm(bm, name="tmp"):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    return me


def bevel_bm(bm, width, segs=2):
    if width <= 0.0004:
        return
    bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=width,
                    offset_type='OFFSET', segments=segs, profile=0.5,
                    affect='EDGES', clamp_overlap=True)


def box_mesh_bounds(x0, x1, y0, y1, z0, z1, bevel=0.0, segs=2):
    """Godot 轴向包围盒 → mesh（倒角以世界米计）。"""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        c = v.co
        gx = x0 + (c.x + 0.5) * (x1 - x0)
        gy = y0 + (c.y + 0.5) * (y1 - y0)
        gz = z0 + (c.z + 0.5) * (z1 - z0)
        v.co = bvec(gx, gy, gz)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def ring_x_mesh(y0o, y1o, z0o, z1o, y0i, y1i, z0i, z1i, x0, x1,
                bevel=0.0, segs=2):
    """YZ 平面矩形环沿 X 拉伸（Godot 轴）：外框 (y0o..z1o)，内孔 (y0i..z1i)。"""
    bm = bmesh.new()
    outer = [(y0o, z0o), (y1o, z0o), (y1o, z1o), (y0o, z1o)]
    inner = [(y0i, z0i), (y1i, z0i), (y1i, z1i), (y0i, z1i)]
    oa = [bm.verts.new(bvec(x0, y, z)) for y, z in outer]
    ob = [bm.verts.new(bvec(x1, y, z)) for y, z in outer]
    ia = [bm.verts.new(bvec(x0, y, z)) for y, z in inner]
    ib = [bm.verts.new(bvec(x1, y, z)) for y, z in inner]
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((oa[i], oa[j], ia[j], ia[i]))          # x0 端面
        bm.faces.new((ob[j], ob[i], ib[i], ib[j]))          # x1 端面
        bm.faces.new((oa[j], oa[i], ob[i], ob[j]))          # 外侧面
        bm.faces.new((ia[i], ia[j], ib[j], ib[i]))          # 内侧面
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def ring_y_mesh(x0o, x1o, z0o, z1o, x0i, x1i, z0i, z1i, y0, y1,
                bevel=0.0, segs=2):
    """XZ 平面矩形环沿 Y 拉伸（Godot 轴）：用于台面浅托盘围边。"""
    bm = bmesh.new()
    outer = [(x0o, z0o), (x1o, z0o), (x1o, z1o), (x0o, z1o)]
    inner = [(x0i, z0i), (x1i, z0i), (x1i, z1i), (x0i, z1i)]
    oa = [bm.verts.new(bvec(x, y0, z)) for x, z in outer]
    ob = [bm.verts.new(bvec(x, y1, z)) for x, z in outer]
    ia = [bm.verts.new(bvec(x, y0, z)) for x, z in inner]
    ib = [bm.verts.new(bvec(x, y1, z)) for x, z in inner]
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((oa[i], oa[j], ia[j], ia[i]))
        bm.faces.new((ob[j], ob[i], ib[i], ib[j]))
        bm.faces.new((oa[j], oa[i], ob[i], ob[j]))
        bm.faces.new((ia[i], ia[j], ib[j], ib[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def prism_z_mesh(section_xy, z0, z1, bevel=0.0, segs=2):
    """XY 剖面 [(x,y)] 沿 Z 拉伸（台面剖面/托架）。"""
    bm = bmesh.new()
    a = [bm.verts.new(bvec(x, y, z0)) for x, y in section_xy]
    b = [bm.verts.new(bvec(x, y, z1)) for x, y in section_xy]
    n = len(section_xy)
    bm.faces.new(list(reversed(a)))
    bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, segs)
    return mesh_from_bm(bm)


def tube_x_mesh(x0, x1, y, z, radius, sides=8):
    """沿 X 轴的小圆销/铰链轴（Godot 轴）。"""
    bm = bmesh.new()
    r0, r1 = [], []
    for k in range(sides):
        a = 2.0 * math.pi * k / sides
        cy, cz = y + radius * math.cos(a), z + radius * math.sin(a)
        r0.append(bm.verts.new(bvec(x0, cy, cz)))
        r1.append(bm.verts.new(bvec(x1, cy, cz)))
    for k in range(sides):
        j = (k + 1) % sides
        bm.faces.new((r0[k], r0[j], r1[j], r1[k]))
    bm.faces.new(list(reversed(r0)))
    bm.faces.new(r1)
    return mesh_from_bm(bm)


def curved_paper_mesh(name, yc, zc, w=0.10, h=0.13, sign_u=1.0, sign_v=-1.0,
                      nx=8, ny=10):
    """双面有厚度的纸张（0.01×0.13×0.10 原包围盒内：x .145..155、一角轻卷 2.5mm）。"""
    x_front_flat = 0.1475
    thickness = 0.0075
    curl_max = 0.0025
    verts_f = {}
    verts_b = {}
    bm = bmesh.new()
    for i in range(nx + 1):
        u = (i / nx - 0.5) * w
        for j in range(ny + 1):
            v = (j / ny - 0.5) * h
            cu = max(0.0, (sign_u * u - 0.010) / 0.040)
            cv = max(0.0, (sign_v * v - 0.036) / 0.029)
            c = min(1.0, cu) * min(1.0, cv)
            c = c * c * (3.0 - 2.0 * c)   # smoothstep
            xf = x_front_flat - curl_max * c
            verts_f[(i, j)] = bm.verts.new(bvec(xf, yc + v, zc + u))
            verts_b[(i, j)] = bm.verts.new(bvec(xf + thickness, yc + v, zc + u))
    for i in range(nx):
        for j in range(ny):
            bm.faces.new((verts_f[(i, j)], verts_f[(i + 1, j)],
                          verts_f[(i + 1, j + 1)], verts_f[(i, j + 1)]))
            bm.faces.new((verts_b[(i, j)], verts_b[(i, j + 1)],
                          verts_b[(i + 1, j + 1)], verts_b[(i + 1, j)]))
    for i in range(nx):
        bm.faces.new((verts_f[(i, 0)], verts_b[(i, 0)],
                      verts_b[(i + 1, 0)], verts_f[(i + 1, 0)]))
        bm.faces.new((verts_f[(i, ny)], verts_f[(i + 1, ny)],
                      verts_b[(i + 1, ny)], verts_b[(i, ny)]))
    for j in range(ny):
        bm.faces.new((verts_f[(0, j)], verts_f[(0, j + 1)],
                      verts_b[(0, j + 1)], verts_b[(0, j)]))
        bm.faces.new((verts_f[(nx, j)], verts_b[(nx, j)],
                      verts_b[(nx, j + 1)], verts_f[(nx, j + 1)]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_from_bm(bm, name)


def smooth_shade(me_or_ob, angle_deg=38.0):
    me = me_or_ob.data if isinstance(me_or_ob, bpy.types.Object) else me_or_ob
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


def assign_box_uv_godot(me):
    """逐面 0..1 盒投影 UV（与 BoxMesh 同向；顶=0/底=1，DoorDark 贴图沿用原口径）。"""
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        loops = list(poly.loop_indices)
        gco = []
        for li in loops:
            co = me.vertices[me.loops[li].vertex_index].co
            gco.append((co.x, co.z, -co.y))
        n = poly.normal
        ngx, ngy, ngz = abs(n.x), abs(n.z), abs(n.y)
        gy_min = min(c[1] for c in gco)
        gy_max = max(c[1] for c in gco)
        gy_rng = max(gy_max - gy_min, 1e-6)
        if ngx >= ngy and ngx >= ngz:
            vals = [c[2] for c in gco]
        else:
            vals = [c[0] for c in gco]
        v_min, v_max = min(vals), max(vals)
        v_rng = max(v_max - v_min, 1e-6)
        for li in loops:
            gx, gy, gz = gco[loops.index(li)]
            horiz = gz if (ngx >= ngy and ngx >= ngz) else gx
            u = (horiz - v_min) / v_rng
            bv = (gy - gy_min) / gy_rng
            uv.data[li].uv = (u, bv)


def assemble(name, mesh_list, mat, coll, origin, do_smooth=True):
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
    # 顶点从窗口局部移到对象局部（锚点 = 原语义节点位置）
    ob_bl = bvec(*origin)
    for v in out.vertices:
        v.co -= ob_bl
    assign_box_uv_godot(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    ob.location = ob_bl
    coll.objects.link(ob)
    return ob


def make_material(name, rgb, rough=0.82, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


# ── V5e：「早餐窗口」字牌（并入 SvcWin_Menu_Board 既有 mesh，BoardFrame 材质）──────
V5E_FONTS = [r"C:\Windows\Fonts\simhei.ttf",
             r"C:\Windows\Fonts\simkai.ttf",
             r"C:\Windows\Fonts\STZHONGS.TTF"]


def _v5e_font_obj_x(ch, size, loc, font, extrude, name, res_u=4):
    """中文单字 FONT -> mesh（法线朝 -X，字面右向 -Y、上向 +Z，即贴 -X 墙面竖排读向）。"""
    cu = bpy.data.curves.new(name, 'FONT')
    cu.body = ch
    cu.size = size
    cu.align_x = 'CENTER'
    cu.align_y = 'CENTER'
    cu.extrude = extrude
    cu.resolution_u = res_u
    cu.font = bpy.data.fonts.load(font, check_existing=True)
    ob = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(ob)
    ob.location = loc
    ob.rotation_euler = Euler((math.radians(90.0), 0.0, math.radians(-90.0)), 'XYZ')
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.convert(target='MESH')
    ob = bpy.context.active_object
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def v5e_carve_x_glyphs(obj, text, size, spacing, cy, cz, front_x, depth,
                        tag="v5e", res_u=4):
    """在 obj 的 -X 前面上横排凹刻中文（沿 godot +Z 阅读），只减材料。"""
    font = next(f for f in V5E_FONTS if os.path.exists(f))
    ext = 0.05 + depth / 2.0
    cx = front_x + depth / 2.0 - 0.05
    n = len(text)
    before = len(obj.data.polygons)
    cutters = []
    for i, ch in enumerate(text):
        z = cz + (i - (n - 1) / 2.0) * spacing
        cutters.append(_v5e_font_obj_x(ch, size, (cx, -z, cy), font, ext,
                                       f"{tag}_g{i}", res_u))
    for g in cutters:
        m = obj.modifiers.new("carve", 'BOOLEAN')
        m.object, m.operation, m.solver = g, 'DIFFERENCE', 'EXACT'
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=m.name)
    for g in cutters:
        bpy.data.objects.remove(g, do_unlink=True)
    for p in obj.data.polygons:
        p.use_smooth = False
    obj.data.calc_loop_triangles()
    print(f"V5E_CARVE_X {obj.name} polys {before}->{len(obj.data.polygons)} "
          f"tris {len(obj.data.loop_triangles)}")


def v5e_paint_vc_x(obj, x_lo, x_hi, y_lo, y_hi, z_lo, z_hi,
                   base_rgb, ink_rgb, tag="v5e"):
    """整件写板色顶点色，指定局部包围盒内的凹刻槽底/槽壁写浅墨。

    顶点色按线性解释：base_rgb/ink_rgb 为 sRGB 设计色的线性化值。
    坐标为 obj 局部坐标（assemble 已减去原节点锚点）。
    """
    me = obj.data

    def flags_of(m):
        out = []
        for poly in m.polygons:
            c = poly.center
            out.append(x_lo <= c.x <= x_hi and y_lo <= c.y <= y_hi
                       and z_lo <= c.z <= z_hi)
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

    me = obj.data
    ca = me.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='CORNER')
    flags = flags_of(me)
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
    print(f"V5E_VC_X {obj.name} ink_faces={ink_faces} total={len(me.polygons)} "
          f"verts={len(me.vertices)}")


# ── 1. FrameMesh：实厚窗框 + 真洞口 + 叠级窗套 ────────────────────────────────
def build_frame(mat, coll):
    parts = []
    # 主墙框：外 2.4×1.8，洞 1.4×1.1（y 0.60..1.70，z ±0.70），x -0.115..0.15 实厚贯通
    parts.append(ring_x_mesh(0.0, 1.8, -1.2, 1.2, 0.60, 1.70, -0.70, 0.70,
                             -0.115, 0.15, bevel=0.0))
    # 外脸叠级第一层（整面 2cm 凸板，洞口同 1.4×1.1）
    parts.append(ring_x_mesh(0.0, 1.8, -1.2, 1.2, 0.60, 1.70, -0.70, 0.70,
                             -0.135, -0.110, bevel=0.008, segs=2))
    # 洞口内圈压条（前凸至 -0.15，外扩 4cm、内孔仍 1.4×1.1，形成斜面压边）
    parts.append(ring_x_mesh(0.555, 1.745, -0.785, 0.785, 0.60, 1.70, -0.70, 0.70,
                             -0.150, -0.128, bevel=0.007, segs=2))
    # 下裙板嵌线（外沿凸起框，内部露第一层脸板）
    parts.append(ring_x_mesh(0.075, 0.475, -0.94, 0.94, 0.145, 0.405, -0.84, 0.84,
                             -0.150, -0.132, bevel=0.006, segs=2))
    # 两侧竖嵌板压线（左右各一组）
    for zc in (-1.035, 1.035):
        parts.append(ring_x_mesh(0.66, 1.64, zc - 0.070, zc + 0.070,
                                 0.73, 1.57, zc - 0.035, zc + 0.035,
                                 -0.150, -0.131, bevel=0.005, segs=2))
    # 顶拱心石（锁孔石）
    parts.append(box_mesh_bounds(-0.150, -0.130, 1.700, 1.780, -0.105, 0.105,
                                 bevel=0.008, segs=2))
    # 顶部小滴水檐线（仅压在框面内，不超出 1.8 高）
    parts.append(box_mesh_bounds(-0.150, -0.126, 1.755, 1.800, -0.78, 0.78,
                                 bevel=0.006, segs=2))
    # 洞口内衬压口（内侧 4 条细压条，稍微收窄净口，增强进深层次）
    parts.append(ring_x_mesh(0.612, 1.688, -0.688, 0.688, 0.628, 1.672, -0.672, 0.672,
                             -0.060, -0.020, bevel=0.004, segs=1))
    return assemble("FrameMesh", parts, mat, coll, FRAME_ORIGIN)


# ── 2. SvcWin_Open_A：洞内暗色内衬背板 + 内部搁板/分格筋 ──────────────────────
def build_open(mat, coll):
    parts = []
    # 背板落在洞内深处（x 0.062..0.080），尺寸仍 1.4×1.1 的暗色内衬
    parts.append(box_mesh_bounds(0.060, 0.080, 0.604, 1.696, -0.696, 0.696,
                                 bevel=0.007, segs=2))
    # 两道内搁板（从背板向前伸 6cm，带倒角）形成取餐口内景进深
    for y in (1.17, 1.48):
        parts.append(box_mesh_bounds(0.005, 0.066, y, y + 0.032, -0.63, 0.63,
                                     bevel=0.006, segs=2))
    # 背板竖向分格筋（3 条细肋，暗色同材质，靠光影读出层次）
    for z in (-0.36, 0.0, 0.36):
        parts.append(box_mesh_bounds(0.050, 0.064, 0.66, 1.65, z - 0.018, z + 0.018,
                                     bevel=0.004, segs=1))
    # 背板下部小横档
    parts.append(box_mesh_bounds(0.050, 0.064, 0.635, 0.675, -0.63, 0.63,
                                 bevel=0.004, segs=1))
    return assemble("SvcWin_Open_A", parts, mat, coll, OPEN_ORIGIN)


# ── 3. Counter：圆角/前挑滴水线台面 + 浅托盘围边 + 三角托架 ────────────────────
def build_counter(mat, coll):
    parts = []
    # 台面剖面：前缘圆鼻外挑 + 底部滴水线，x -0.55..-0.16、y 0.94..1.002
    section = [
        (-0.160, 0.955), (-0.512, 0.955), (-0.524, 0.938), (-0.546, 0.938),
        (-0.550, 0.952), (-0.550, 0.992), (-0.541, 1.002), (-0.160, 1.002),
    ]
    parts.append(prism_z_mesh(section, -1.0, 1.0, bevel=0.005, segs=2))
    # 两只浅托盘围边（顶 y=1.010，原台面 0.89..1.01 包络内）
    for z0, z1 in ((-0.86, -0.06), (0.06, 0.86)):
        parts.append(ring_y_mesh(-0.50, -0.24, z0, z1,
                                 -0.475, -0.265, z0 + 0.022, z1 - 0.022,
                                 1.000, 1.010, bevel=0.003, segs=1))
    # 前缘压条/滴水槽挡边（与台面同高，增加前缘层次）
    parts.append(box_mesh_bounds(-0.550, -0.538, 0.965, 1.000, -1.0, 1.0,
                                 bevel=0.004, segs=1))
    # 两只三角托架（贴窗框前脸，垂直边在 x=-0.15；y 落 0.89..0.955 包络内）
    tri = [(-0.150, 0.955), (-0.455, 0.955), (-0.150, 0.892)]
    for zc in (-0.72, 0.72):
        parts.append(prism_z_mesh(tri, zc - 0.032, zc + 0.032, bevel=0.005, segs=2))
    # 托架端部小圆头
    for zc in (-0.72, 0.72):
        parts.append(box_mesh_bounds(-0.462, -0.438, 0.944, 0.958, zc - 0.034, zc + 0.034,
                                     bevel=0.005, segs=1))
    return assemble("Counter", parts, mat, coll, COUNTER_ORIGIN)


# ── 4. SvcWin_Jamb_A_L/R：带边框/芯板/铰链/执手的镶板窗扇 ────────────────────
def build_jamb(name, zc, mat, coll, origin):
    parts = []
    # 背板/芯板（原 0.02m 厚包络内：x -0.174..-0.160）
    parts.append(box_mesh_bounds(-0.174, -0.160, 0.50, 1.80, zc - 0.090, zc + 0.090,
                                 bevel=0.003, segs=1))
    # 凸起边框：上下冒头 + 左右梃（前凸到 -0.180）
    parts.append(box_mesh_bounds(-0.180, -0.166, 1.72, 1.80, zc - 0.090, zc + 0.090,
                                 bevel=0.004, segs=2))
    parts.append(box_mesh_bounds(-0.180, -0.166, 0.50, 0.58, zc - 0.090, zc + 0.090,
                                 bevel=0.004, segs=2))
    for dz in (-0.090, 0.068):
        parts.append(box_mesh_bounds(-0.180, -0.166, 0.58, 1.72, zc + dz, zc + dz + 0.022,
                                     bevel=0.004, segs=2))
    # 中横档（腰档）
    parts.append(box_mesh_bounds(-0.180, -0.166, 1.13, 1.17, zc - 0.068, zc + 0.068,
                                 bevel=0.004, segs=2))
    # 两枚铰链轴套/合页片（靠外侧；严格留在 -0.180..-0.160 原包络内）
    outer = zc + (0.072 if zc > 0 else -0.072)
    for yc in (0.78, 1.48):
        parts.append(box_mesh_bounds(-0.180, -0.172, yc - 0.046, yc + 0.046,
                                     outer - 0.016, outer + 0.016, bevel=0.003, segs=1))
        parts.append(tube_x_mesh(-0.180, -0.172, yc, outer, 0.0075, sides=8))
    # 执手（靠洞口内侧）：小圆盘 + 短柄（横柄朝扇内延伸，不出原包络）
    inner = zc - (0.070 if zc > 0 else -0.070)
    parts.append(tube_x_mesh(-0.180, -0.170, 1.13, inner, 0.010, sides=10))
    hz0 = inner - (0.010 if zc > 0 else 0.040)
    hz1 = inner + (0.040 if zc > 0 else 0.010)
    parts.append(box_mesh_bounds(-0.180, -0.172, 1.115, 1.145, hz0, hz1,
                                 bevel=0.003, segs=1))
    return assemble(name, parts, mat, coll, origin)


# ── 5. SvcWin_Menu_Board：凸框木牌 + 退芯板 + 背后压条 ────────────────────────
def build_menu_board(mat, coll):
    parts = []
    # 退芯背板（x .176..185，保留在 0.02 原厚内）
    parts.append(box_mesh_bounds(0.176, 0.185, 1.325, 1.875, 1.425, 1.975,
                                 bevel=0.003, segs=1))
    # 四边框（前凸到 0.165，内孔让出芯板）
    parts.append(ring_x_mesh(1.325, 1.875, 1.425, 1.975,
                             1.370, 1.830, 1.470, 1.930,
                             0.165, 0.178, bevel=0.006, segs=2))
    # 芯板横向压条 2 道（木牌拼板线）
    for y in (1.50, 1.61, 1.71):
        parts.append(box_mesh_bounds(0.172, 0.178, y, y + 0.012, 1.474, 1.926,
                                     bevel=0.002, segs=1))
    # 顶部小檐口线（严格留在 x .165..185 原板厚包络内）
    parts.append(box_mesh_bounds(0.165, 0.178, 1.848, 1.875, 1.432, 1.968,
                                 bevel=0.005, segs=2))
    # 底部小托线
    parts.append(box_mesh_bounds(0.165, 0.178, 1.325, 1.350, 1.432, 1.968,
                                 bevel=0.005, segs=2))
    # V5e：早餐窗口字牌背板（x -0.30..-0.15 / y 1.80..2.40 / z ±1.00，批准 AABB 内）。
    # 单一干净盒单独凹刻后并入本 mesh，避免在重叠组合体上跑布尔。
    sign = box_mesh_bounds(-0.30, -0.15, 1.80, 2.40, -1.00, 1.00,
                           bevel=0.006, segs=2)
    tmp = bpy.data.objects.new("breakfast_sign_tmp", sign)
    coll.objects.link(tmp)
    v5e_carve_x_glyphs(tmp, "早餐窗口", size=0.42, spacing=0.47,
                        cy=2.10, cz=0.0, front_x=-0.30, depth=0.030,
                        tag="bfsign", res_u=4)
    parts.append(tmp.data)
    bpy.data.objects.remove(tmp, do_unlink=True)
    return assemble("SvcWin_Menu_Board", parts, mat, coll, BOARD_ORIGIN)


# ── 6. SvcWin_Menu_Paper1/2：有厚度、一角微卷、压印行线 ───────────────────────
def build_paper(name, yc, zc, sign_u, sign_v, bars, mat, coll, origin):
    parts = [curved_paper_mesh(name + "_sheet", yc, zc, sign_u=sign_u, sign_v=sign_v)]
    # 纸面压印：标题粗线 + 三行细线（凸出 ~2mm，仍落原 x .145..155 包络）
    for (dy, length, dz_center, thick, hgt) in bars:
        z0 = zc + dz_center - length / 2.0
        z1 = zc + dz_center + length / 2.0
        parts.append(box_mesh_bounds(0.1455, 0.1480, yc + dy - hgt / 2.0,
                                     yc + dy + hgt / 2.0, z0, z1,
                                     bevel=0.0008, segs=1))
    # 纸面右下/左下折角小压痕（不超出 z/y 包络）
    return assemble(name, parts, mat, coll, origin)


# ── 7. SvcWin_Menu_Clips：菜单纸夹 + 安装件（附加真模五金）─────────────────────
def build_clips(mat, coll):
    parts = []
    # 每张纸上沿中央一只夹子：前夹板 + 顶部折弯跨到菜单牌前
    for top_y, zc in ((1.785, 1.62), (1.545, 1.78)):
        parts.append(box_mesh_bounds(0.1385, 0.1455, top_y - 0.020, top_y + 0.008,
                                     zc - 0.014, zc + 0.014, bevel=0.002, segs=1))
        parts.append(box_mesh_bounds(0.1385, 0.1665, top_y + 0.003, top_y + 0.012,
                                     zc - 0.014, zc + 0.014, bevel=0.002, segs=1))
        # 夹子两侧小弹簧圈
        for dz in (-0.017, 0.017):
            parts.append(tube_x_mesh(0.1405, 0.1450, top_y + 0.001, zc + dz, 0.0045, sides=7))
    # 纸张下沿小压条/挡纸钩（Menu board 底沿之上，留在纸面外侧）
    for (yc, zc) in ((1.655, 1.62), (1.415, 1.78)):
        parts.append(box_mesh_bounds(0.1450, 0.1600, yc - 0.006, yc + 0.006,
                                     zc - 0.018, zc + 0.018, bevel=0.002, segs=1))
    # 背面挂墙木垫块（x .185.. .198，贴食堂西墙 x_local=.20 留 2mm 缝）
    for zc in (1.50, 1.90):
        parts.append(box_mesh_bounds(0.185, 0.198, 1.78, 1.84, zc - 0.035, zc + 0.035,
                                     bevel=0.004, segs=1))
    return assemble("SvcWin_Menu_Clips", parts, mat, coll, CLIPS_ORIGIN)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("errand_breakfast_window_s60")
    scene.collection.children.link(coll)

    # 单材质槽：与运行期 GeometryKit 共享材质同名；只作 GLB 兜底色
    mat_frame = make_material("CanteenWindowFrame", (0.44, 0.42, 0.38), rough=0.84)
    mat_tray = make_material("CanteenWindowTray", (0.72, 0.70, 0.64), rough=0.60)
    mat_dark = make_material("DoorDark", (0.17, 0.20, 0.23), rough=0.35)
    mat_board = make_material("BoardFrame", (0.30, 0.25, 0.18), rough=0.78)

    build_frame(mat_frame, coll)
    build_open(mat_dark, coll)
    build_counter(mat_tray, coll)
    build_jamb("SvcWin_Jamb_A_L", -0.85, mat_frame, coll, JAMB_L_ORIGIN)
    build_jamb("SvcWin_Jamb_A_R", 0.85, mat_frame, coll, JAMB_R_ORIGIN)
    build_menu_board(mat_board, coll)
    mb = bpy.data.objects["SvcWin_Menu_Board"]
    # V5e 顶点色：整件写线性化 BoardFrame 底（与教学/食堂匾一致），字面写线性化浅墨。
    # 局部坐标 = 窗口系减去 BOARD_ORIGIN(0.175,1.6,1.7)；凹刻盒前脸局部 x≈-0.475。
    v5e_paint_vc_x(mb, x_lo=-0.4735, x_hi=-0.4410, y_lo=0.75, y_hi=2.65,
                   z_lo=0.25, z_hi=0.75,
                   base_rgb=(0.0732, 0.0508, 0.0279),
                   ink_rgb=(0.8705, 0.8290, 0.7154), tag="bfsign")
    build_paper("SvcWin_Menu_Paper1", 1.72, 1.62, 1.0, -1.0, [
        (0.037, 0.074, -0.004, 0.0023, 0.008),
        (0.014, 0.066, -0.006, 0.0023, 0.0055),
        (-0.005, 0.058, -0.007, 0.0023, 0.0055),
        (-0.024, 0.044, -0.008, 0.0023, 0.0055),
        (-0.040, 0.052, -0.002, 0.0023, 0.0040),
    ], mat_tray, coll, PAPER1_ORIGIN)
    build_paper("SvcWin_Menu_Paper2", 1.48, 1.78, -1.0, -1.0, [
        (0.037, 0.074, 0.002, 0.0023, 0.008),
        (0.014, 0.064, 0.000, 0.0023, 0.0055),
        (-0.005, 0.056, -0.002, 0.0023, 0.0055),
        (-0.024, 0.046, -0.003, 0.0023, 0.0055),
        (-0.040, 0.034, 0.004, 0.0023, 0.0040),
    ], mat_tray, coll, PAPER2_ORIGIN)
    build_clips(mat_board, coll)

    total = 0
    for ob in sorted(coll.objects, key=lambda o: o.name):
        ob.data.calc_loop_triangles()
        tris = len(ob.data.loop_triangles)
        total += tris
        loc = ob.location
        # 打印导出前（对象局部）包围盒尺寸与三角数，便于收口报告
        xs = [v.co.x for v in ob.data.vertices]
        ys = [v.co.z for v in ob.data.vertices]       # Godot y
        zs = [-v.co.y for v in ob.data.vertices]      # Godot z
        print(f"S60_TRIS {ob.name} {tris} "
              f"anchor=({loc.x:.4f},{loc.z:.4f},{-loc.y:.4f}) "
              f"aabb=({min(xs):.4f}..{max(xs):.4f}, {min(ys):.4f}..{max(ys):.4f}, "
              f"{min(zs):.4f}..{max(zs):.4f})")
    print(f"S60_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S60_BREAKFAST_WINDOW_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

"""S66 / B4d (2026-12-24) south gate post / name pylon / lamp head real-model kit.

Product: one collection `south_gate_real_s66`, exported (--no-tex) to
assets/art/models/site/south_gate_real_s66.glb. Three meshes keep the original
semantic node names / local anchors (node origin = old BoxMesh centre):

  SouthGate_PostL      : old Box 0.82 x 3.30 x 0.82 @ (-8.0, 1.65, 1.5)
                         -> local AABB x/z +/-0.41, y +/-1.65
                         dressed-stone shaft: beveled blocks + recessed joints
  SouthGate_NamePylon  : old Box 1.70 x 4.90 x 1.70 @ (6.20, 2.45, 0)
                         -> local AABB x/z +/-0.85, y +/-2.45
                         stone monolith with beveled arris + raised front/back
                         border frame (front recess 1 cm; Label3D stays in front)
  SouthGate_PostL_Lamp : old Box 0.46 x 0.12 x 0.46 @ (-8.0, 3.60, 1.5)
                         -> local AABB x/z +/-0.23, y +/-0.06
                         lantern head (rim + tapered body + lid), single slot

Existing S29 stone caps/bases (site_south_gate_stone.glb) and the S28 iron
panel are untouched. Zero colliders (C# keeps SouthGate_PostL_Collider /
SouthGate_NamePylon_Collider via StaticBox); zero interaction. Runtime C#
overrides the fallback materials with the shared GeometryKit
SouthGatePostStoneSmooth / SouthGateGraniteSmooth / GatePostLampGlow instances
(the lamp keeps layer 32 + CastShadow Off; P1a 4227 reads its MaterialOverride).

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py then
applies +Y Up. Objects sit at the kit origin; CampusSpike pins the old node
positions with AdoptKitMesh.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_south_gate_real_s66.py -- \
        --out art/src/site/south_gate_real_s66.blend
    blender.exe -b art/src/site/south_gate_real_s66.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only south_gate_real_s66 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Vector

UV_WORLD_SCALE = 1.0 / 0.55

# V5e：名碑竖排「第一中学」凹刻字体（黑体优先，与 Label3D 读感一致）
V5E_GLYPH_FONTS = [r"C:\Windows\Fonts\simhei.ttf",
                   r"C:\Windows\Fonts\simkai.ttf",
                   r"C:\Windows\Fonts\STZHONGS.TTF"]


def _v5e_glyph_obj(ch, size, loc, font, extrude, name, res_u=6):
    """中文单字 FONT curve -> mesh（法线朝 -Y，字面 X 右 / Z 上）。"""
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
    ob.rotation_euler = Euler((math.radians(90.0), 0.0, 0.0), 'XYZ')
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


def v5e_carve_vertical_glyphs(obj, text, size, spacing, cx, cz, front_y,
                               depth, tag="v5e", res_u=6):
    """在 obj 的 -Y 前面上竖排凹刻中文（自上而下），只减材料。"""
    font = next(f for f in V5E_GLYPH_FONTS if os.path.exists(f))
    ext = 0.05 + depth / 2.0
    cy = front_y + depth / 2.0 - 0.05
    n = len(text)
    before = len(obj.data.polygons)
    cutters = []
    for i, ch in enumerate(text):
        z = cz + ((n - 1) / 2.0 - i) * spacing
        cutters.append(_v5e_glyph_obj(ch, size, (cx, cy, z), font, ext,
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
    print(f"V5E_CARVE {obj.name} polys {before}->{len(obj.data.polygons)} "
          f"tris {len(obj.data.loop_triangles)}")


def v5e_paint_vc(obj, cx, cz, half_w, half_h, front_y, depth,
                 base_rgb, ink_rgb, tag="v5e"):
    """整件写板色顶点色，凹刻槽底/槽壁写浅墨（运行期白底 VC 材质）。

    顶点色按线性解释：base_rgb/ink_rgb 需为 sRGB 设计色的线性化值。
    先按面分类拆分异色边界边，避免墨色在大三角面上插值扩散。
    """
    me = obj.data
    lo_x, hi_x = cx - half_w, cx + half_w
    lo_z, hi_z = cz - half_h, cz + half_h
    y_lo, y_hi = front_y + 0.0015, front_y + depth + 0.004
    flags = []
    for poly in me.polygons:
        c = poly.center
        flags.append(lo_x <= c.x <= hi_x and lo_z <= c.z <= hi_z
                     and y_lo < c.y < y_hi)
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
    flags = []
    for poly in me.polygons:
        c = poly.center
        flags.append(lo_x <= c.x <= hi_x and lo_z <= c.z <= hi_z
                     and y_lo < c.y < y_hi)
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
    print(f"V5E_VC {obj.name} ink_faces={ink_faces} total={len(me.polygons)} "
          f"verts={len(me.vertices)}")


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def _b(x, y, z):
    """Godot local (x,y,z) -> Blender (x,-z,y)."""
    return (x, -z, y)


def bvec(x, y, z):
    return Vector(_b(x, y, z))


def bevel_bm(bm, width, segs=2):
    if width <= 0.0004:
        return
    bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges), offset=width,
                    offset_type='OFFSET', segments=segs, profile=0.5,
                    affect='EDGES', clamp_overlap=True)


def box_bounds(gx0, gx1, gy0, gy1, gz0, gz1, bevel=0.008, segs=2):
    """Axis-aligned Godot box (extents in Godot local coords) -> Blender mesh."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        c = v.co
        gx = gx0 + (c.x + 0.5) * (gx1 - gx0)
        gy = gy0 + (c.y + 0.5) * (gy1 - gy0)
        gz = gz0 + (c.z + 0.5) * (gz1 - gz0)
        v.co = bvec(gx, gy, gz)
    bevel_bm(bm, bevel, segs)
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me)
    bm.free()
    return me


def tapered_box(x0b, x1b, z0b, z1b, x0t, x1t, z0t, z1t, y0, y1, bevel=0.006):
    """Frustum box: bottom rectangle at y0, top rectangle at y1 (Godot coords)."""
    bm = bmesh.new()
    pts = [
        (x0b, y0, z0b), (x1b, y0, z0b), (x1b, y0, z1b), (x0b, y0, z1b),
        (x0t, y1, z0t), (x1t, y1, z0t), (x1t, y1, z1t), (x0t, y1, z1t),
    ]
    vs = [bm.verts.new(bvec(*p)) for p in pts]
    for quad in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1),
                 (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)):
        bm.faces.new([vs[i] for i in quad])
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, 2)
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me)
    bm.free()
    return me


def smooth_shade(me, angle_deg=40.0):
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


def assign_box_uv_meters(me):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        n = poly.normal
        ngx, ngy, ngz = abs(n.x), abs(n.z), abs(n.y)
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if ngx >= ngy and ngx >= ngz:
                u, v = gz, gy
            elif ngy >= ngx and ngy >= ngz:
                u, v = gx, gz
            else:
                u, v = gx, gy
            uv.data[li].uv = (u * UV_WORLD_SCALE, v * UV_WORLD_SCALE)


def assemble(name, parts, mat, coll, bevel_angle=40.0):
    bm = bmesh.new()
    for m in parts:
        bm.from_mesh(m)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for m in parts:
        bpy.data.meshes.remove(m)
    smooth_shade(out, bevel_angle)
    assign_box_uv_meters(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


def make_material(name, rgb, rough=0.85, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


def build_post_l(coll, mat):
    """Dressed stone shaft: V5b 7 段石块 + 6 道内凹灰缝（缝芯倒角）.

    段高均分 3.30m，灰缝净宽 0.028；单段最外沿仍 +-0.41（旧包络 0.82）。
    """
    parts = []
    hx = 0.41
    gap = 0.028
    n = 7
    bh = (3.30 - gap * (n - 1)) / n
    segments = []
    y = -1.65
    for _ in range(n):
        segments.append((y, y + bh))
        y += bh + gap
    for (y0, y1) in segments:
        parts.append(box_bounds(-hx, hx, y0, y1, -hx, hx, bevel=0.020, segs=2))
    for k in range(n - 1):
        y0 = segments[k][1]
        y1 = segments[k + 1][0]
        jx = hx - 0.020
        parts.append(box_bounds(-jx, jx, y0, y1, -jx, jx, bevel=0.006, segs=2))
    return assemble("SouthGate_PostL", parts, mat, coll, 38.0)


def build_name_pylon(coll, mat):
    """V5b：三段叠石（顶段微收分）+ 2 道内凹水平石缝 + 四周凹凸双层边框线脚。

    最大外沿仍 +-0.85（x）/+-0.85（z）/+-2.45（y）：下段边框外沿即旧包络。
    """
    parts = []
    hy = 2.45
    gap = 0.030
    # (y0, y1, hx, hz)：向上逐段微收分
    blocks = [(-2.45, -0.75, 0.850, 0.840),
              (-0.72, 0.90, 0.835, 0.830),
              (0.93, 2.45, 0.820, 0.820)]
    # 缝芯：退台 0.06，令两道水平缝内凹可读
    parts.append(box_bounds(-0.79, 0.79, -hy, hy, -0.79, 0.79, bevel=0.010, segs=1))
    fw = 0.16          # 外框宽
    ft = 0.010         # 外框厚（下段 0.84 -> 0.85 = 旧包络）
    mw = 0.05          # 内沿线脚宽
    mt = 0.006         # 内沿凸起厚（与外框之间形成凹槽）
    inset = 0.10       # 内沿相对外框内缩
    inner_blocks = {1}  # 仅中段（碑名所在的主视面）做内凹双线脚，控总面数
    main_boxes = []
    for bi, (y0, y1, hx, hz) in enumerate(blocks):
        mb = box_bounds(-hx, hx, y0, y1, -hz, hz, bevel=0.020, segs=2)
        parts.append(mb)
        main_boxes.append(mb)
        for sgn in (1.0, -1.0):
            z0 = hz if sgn > 0 else -hz - ft
            z1 = hz + ft if sgn > 0 else -hz
            parts.append(box_bounds(-hx, hx, y1 - fw, y1, z0, z1, bevel=0.006, segs=1))
            parts.append(box_bounds(-hx, hx, y0, y0 + fw, z0, z1, bevel=0.006, segs=1))
            parts.append(box_bounds(-hx, -hx + fw, y0 + fw, y1 - fw, z0, z1,
                                    bevel=0.006, segs=1))
            parts.append(box_bounds(hx - fw, hx, y0 + fw, y1 - fw, z0, z1,
                                    bevel=0.006, segs=1))
            # 内凹线脚：位于外框内侧的第二道细环，环间留槽即「内凹边框」。
            # 仅中段 + 碑名所在的 +Z 主视面（Label3D 贴在 +Z 面前）做，控总面数。
            if bi not in inner_blocks or sgn < 0:
                continue
            iz0 = hz if sgn > 0 else -hz - mt
            iz1 = hz + mt if sgn > 0 else -hz
            ix0 = -hx + fw + inset
            ix1 = hx - fw - inset
            iy0 = y0 + fw + inset
            iy1 = y1 - fw - inset
            # 细线脚用素面盒（拓扑面数低，避免总额冲上上限）
            parts.append(box_bounds(ix0, ix1, iy1 - mw, iy1, iz0, iz1, bevel=0.0004, segs=1))
            parts.append(box_bounds(ix0, ix1, iy0, iy0 + mw, iz0, iz1, bevel=0.0004, segs=1))
            parts.append(box_bounds(ix0, ix0 + mw, iy0 + mw, iy1 - mw, iz0, iz1,
                                    bevel=0.0004, segs=1))
            parts.append(box_bounds(ix1 - mw, ix1, iy0 + mw, iy1 - mw, iz0, iz1,
                                    bevel=0.0004, segs=1))
    # V5e：竖排「第一中学」只凹刻进中段主块（单一封闭盒），避免在互相重叠的
    # 组合体上跑布尔；装配后仍并入同一 mesh / 表面 / 材质槽。
    mid = main_boxes[1]
    tmp = bpy.data.objects.new("pylon_mid_carve", mid)
    coll.objects.link(tmp)
    v5e_carve_vertical_glyphs(tmp, "第一中学", size=0.23, spacing=0.275,
                               cx=0.0, cz=0.09, front_y=-0.83, depth=0.030,
                               tag="pylon", res_u=2)
    idx = parts.index(mid)
    parts[idx] = tmp.data
    bpy.data.objects.remove(tmp, do_unlink=True)
    return assemble("SouthGate_NamePylon", parts, mat, coll, 38.0)


def build_lamp(coll, mat):
    """V5b：多层收分灯体 + 底沿线脚，仍在旧 0.46 x 0.12 x 0.46 包络内。

    断面自下而上：底沿 -> 下灯室（微外张）-> 中环 -> 上灯室（收分）->
    顶盖 -> 顶收分尖。最大外沿 +-0.23、y +-0.06 逐值保持。
    """
    parts = []
    parts.append(box_bounds(-0.23, 0.23, -0.060, -0.046, -0.23, 0.23,
                            bevel=0.006, segs=2))                       # 底沿线脚
    parts.append(tapered_box(-0.205, 0.205, -0.205, 0.205,
                             0.215, 0.215, -0.215, 0.215,
                             -0.046, -0.036, bevel=0.005))             # 下台阶
    parts.append(tapered_box(-0.200, 0.200, -0.200, 0.200,
                             0.212, 0.212, -0.212, 0.212,
                             -0.036, -0.014, bevel=0.006))             # 下灯室
    parts.append(box_bounds(-0.222, 0.222, -0.014, -0.004, -0.222, 0.222,
                            bevel=0.004, segs=1))                        # 中环
    parts.append(tapered_box(-0.205, 0.205, -0.205, 0.205,
                             0.190, 0.190, -0.190, 0.190,
                             -0.004, 0.026, bevel=0.006))              # 上灯室
    parts.append(box_bounds(-0.198, 0.198, 0.026, 0.034, -0.198, 0.198,
                            bevel=0.004, segs=1))                        # 顶环
    parts.append(tapered_box(-0.180, 0.180, -0.180, 0.180,
                             0.060, 0.060, -0.060, 0.060,
                             0.034, 0.060, bevel=0.005))               # 顶盖+收分尖
    return assemble("SouthGate_PostL_Lamp", parts, mat, coll, 42.0)


def report(ob, tag):
    ob.data.calc_loop_triangles()
    tris = len(ob.data.loop_triangles)
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.z for v in ob.data.vertices]   # Godot y
    zs = [-v.co.y for v in ob.data.vertices]  # Godot z
    print(f"{tag} {ob.name} {tris} local_aabb=({min(xs):.4f}..{max(xs):.4f}, "
          f"{min(ys):.4f}..{max(ys):.4f}, {min(zs):.4f}..{max(zs):.4f})")
    return tris


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("south_gate_real_s66")
    scene.collection.children.link(coll)

    mat_post = make_material("SouthGatePostStoneSmooth", (0.45, 0.46, 0.47), rough=0.94)
    mat_pylon = make_material("SouthGateGraniteSmooth", (0.47, 0.48, 0.49), rough=0.92)
    mat_lamp = make_material("GatePostLampGlow", (1.0, 0.886, 0.682), rough=0.5)

    total = 0
    total += report(build_post_l(coll, mat_post), "S66_SOUTHGATE_TRIS")
    pylon = build_name_pylon(coll, mat_pylon)
    # V5e 顶点色：整件写花岗岩底色（凹刻已在build_name_pylon内完成），槽底/槽壁写浅墨。
    v5e_paint_vc(pylon, cx=0.0, cz=0.09, half_w=0.20, half_h=0.55,
                 front_y=-0.83, depth=0.030,
                 base_rgb=(0.1873, 0.1960, 0.2049),
                 ink_rgb=(0.8705, 0.8290, 0.7154), tag="pylon")
    total += report(pylon, "S66_SOUTHGATE_TRIS")
    total += report(build_lamp(coll, mat_lamp), "S66_SOUTHGATE_TRIS")
    print(f"S66_SOUTHGATE_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S66_SOUTHGATE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

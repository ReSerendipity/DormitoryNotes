"""S33：楼名匾背板（教学楼/食堂/宿舍 + 图书馆）。

- `facade_name_plaques.glb`：NamePlaque_Teach / Canteen / Dorm，
  campus 世界坐标烘焙；运行时把 Teach 那件移到 FacadeDetailsTeach。
- `lib_name_plaque.glb`：NamePlaque_Lib，图书馆 root 局部坐标。

只替代背板盒，`PlaqueText_*` / `LibrarySign` Label3D 仍由代码创建。
导出 `--no-tex`，运行期覆盖回 `BoardFrame` 共享材质；无碰撞。
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler

# V5d：楼名匾字形凹刻字体（黑体优先）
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
    # 焊接重复顶点，使字体网格成为封闭实体（否则布尔差分会产生碎片）
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def v5d_carve_glyphs(obj, text, size, spacing, cx, cz, front_y, depth, tag="v5d"):
    """在 obj 的 -Y 前面上凹刻中文 text（V5d 合规路径 B：字形并入既有 mesh）。
    字形沿 X 排列、沿 Z 向上；只减材料，不动 mesh 名 / 表面数 / 旧 AABB。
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
    # 平直着色让凹刻边缘干净（与板体原默认一致）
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

    glTF 的 COLOR_0 是逐顶点属性；先按面分类拆分异色边界边，避免墨色在大三角面上
    被插值扩散成整块浅区（本件平直着色，不受拆边影响）。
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
    ap = argparse.ArgumentParser(description="Build S33 name plaque boards.")
    ap.add_argument("--out", required=True, help="输出 .blend")
    return ap.parse_args(argv)


def make_material(name: str) -> bpy.types.Material:
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.30, 0.25, 0.18, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    return mat


def add_box(name: str, size, center, mat, coll) -> None:
    loc = (center[0], -center[2], center[1])
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ob.data.materials.append(mat)
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    coll.objects.link(ob)


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    mat = make_material("BoardFrame")

    facade = bpy.data.collections.new("facade_name_plaques")
    scene.collection.children.link(facade)
    # plaqueW = len(text)*0.52 + 0.5；z = baseZ + sizeZ/2 + 0.04。
    add_box("NamePlaque_Teach", (2.06, 0.85, 0.06), (-14.0, 3.6, -53.96), mat, facade)
    add_box("NamePlaque_Canteen", (1.54, 0.85, 0.06), (18.0, 1.6, -39.96), mat, facade)
    add_box("NamePlaque_Dorm", (2.06, 0.85, 0.06), (16.0, 5.1, -78.96), mat, facade)
    dorm = bpy.data.objects["NamePlaque_Dorm"]
    # V5d：把「宿舍楼」3 字以凹刻并入宿舍匾（Label3D PlaqueText_Dorm 同时 Visible=false）。
    # 牌面 2.06×0.85×0.06；字高 0.44，间距 0.50，凹深 0.030（余料 0.030）。
    # add_box 映射：Blender (x, -z, y)；前面 y = -(-78.96 + 0.03) = 78.93。
    v5d_carve_glyphs(dorm, "宿舍楼", size=0.44, spacing=0.50,
                     cx=16.0, cz=5.1, front_y=78.93, depth=0.030, tag="dormplaque")
    # V5d 对比度修复：凹刻字面写浅色墨（板色 0.30/0.25/0.18，墨 0.94/0.92/0.86）。
    # V5e 校准：顶点色按线性解释，写 sRGB 设计色的线性化值（见 v5e/calib）。
    v5d_paint_glyph_ink(dorm, cx=16.0, cz=5.1,
                        half_w=0.50 + 0.22, half_h=0.22,
                        front_y=78.93, depth=0.030,
                        base_rgb=(0.0732, 0.0508, 0.0279),
                        ink_rgb=(0.8705, 0.8290, 0.7154),
                        tag="dormplaque")

    lib = bpy.data.collections.new("lib_name_plaque")
    scene.collection.children.link(lib)
    # 图书馆 root 局部：东墙 x=5.53，匾长沿 z。
    add_box("NamePlaque_Lib", (0.06, 0.85, 2.1), (5.53, 7.4, 0.0), mat, lib)

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S33_PROPS_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

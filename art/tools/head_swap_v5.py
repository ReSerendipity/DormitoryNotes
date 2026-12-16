"""把 Cowork/Tripo 新出的头颈半身像换进 ai_hero_v4_hq.glb（保留骨骼/7 条动作/身体/背包）。

blender -b --factory-startup -P art/tools/head_swap_v5.py -- <hq.glb> <bust.fbx> <out.glb> <head_tex.png>

流程：
  1. 打开 hq.glb，找到骨架与 hero_head 表面（按材质名），记下材质与世界变换；
  2. 删掉旧的 hero_head 网格；
  3. 导入 bust.fbx：绕 Z 转 180°（bust 脸朝 +X）、按「头宽带」缩放到目标头宽、按颈段中心对齐颈轴、
     头顶对齐 TARGET_TOP；切掉 CUT_Z 以下；减面到 HEAD_TRIS；
  4. 按高度建 Head/Neck/UpperChest 顶点组，挂 Armature 修改器，套回 hero_head 材质；
  5. 导出 GLB（ACTION 模式保留全部动作），并把 bust 的 basecolor 存成引擎用的头贴。
"""
from __future__ import annotations

import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
HQ_GLB = os.path.abspath(argv[0])
BUST_FBX = os.path.abspath(argv[1])
OUT_GLB = os.path.abspath(argv[2])
HEAD_TEX = os.path.abspath(argv[3]) if len(argv) > 3 else None

TARGET_HEAD_WIDTH = 0.233   # 现役头（收过发量）左右宽
TARGET_TOP = 1.709          # 头顶高度（当前资产）
NECK_AXIS = (-0.016, -0.013)  # Blender 空间（glTF x=-0.016, z=0.013）
CUT_Z = 1.368
HEAD_TRIS = 16000
# v6 bust 脸颊左侧（y 负向）外悬着一小块减面残留的浮片（贴图为灰白色，~100 面，3/4 近距可见）。
# 它在面颊表面之外（该高度面颊在 y≈-0.08，浮片在 y≈-0.10~-0.11），按包围盒+中性亮色删掉。
V6_SCRAP_BBOX = (-0.13, -0.05, -0.14, -0.092, 1.49, 1.56)
V6_SCRAP_CLEAN = True
SKIRT_Z = 1.345
FILL_HAIR_GAP = False
HAIR_SKIRT = False          # 发壳下沿向下拉一圈「发裙」贴住颈柱，封掉透出夹克领的缝
SKIRT_R = 0.070
SOLIDIFY_HAIR = False
HAIR_TUCK = False
HAIR_TUCK_K = 0.90
HAIR_THICK = 0.009
BLEND_HEAD_TOP = 1.496
BLEND_HEAD_BOT = 1.411
BLEND_NECK_BOT = 1.360


def bounds(obj):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    mw = obj.matrix_world
    for c in obj.bound_box:
        p = mw @ Vector(c)
        mn = Vector((min(mn.x, p.x), min(mn.y, p.y), min(mn.z, p.z)))
        mx = Vector((max(mx.x, p.x), max(mx.y, p.y), max(mx.z, p.z)))
    return mn, mx


def band(obj, z0f, z1f, zmin, zmax):
    h = zmax - zmin
    z0, z1 = zmin + h * z0f, zmin + h * z1f
    mw = obj.matrix_world
    pts = [mw @ v.co for v in obj.data.vertices]
    sel = [p for p in pts if z0 <= p.z <= z1]
    if not sel:
        return None
    xs = [p.x for p in sel]
    ys = [p.y for p in sel]
    return {"n": len(sel), "width": max(ys) - min(ys), "depth": max(xs) - min(xs),
            "cx": (max(xs) + min(xs)) * 0.5, "cy": (max(ys) + min(ys)) * 0.5}


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=HQ_GLB)
    objs = list(bpy.context.scene.objects)
    arms = [o for o in objs if o.type == "ARMATURE"]
    meshes = [o for o in objs if o.type == "MESH"]
    if len(arms) != 1:
        raise SystemExit(f"SWAP_FAIL arms={len(arms)}")
    arm = arms[0]
    head = None
    body = None
    for o in meshes:
        names = [m.name if m else "" for m in o.data.materials]
        if "hero_head" in names:
            head = o
    # 身体取顶点最多的那件：GLB 里身体节点的对象名可能是 Icosphere 之类的遗留名
    rest = [o for o in meshes if o is not head]
    if rest:
        body = max(rest, key=lambda o: len(o.data.vertices))
    print(f"SWAP_PICK body={body.name if body else None} "
          f"verts={len(body.data.vertices) if body else 0}")
    if head is None:
        raise SystemExit("SWAP_FAIL no hero_head surface")
    head_mat = head.data.materials[[m.name if m else "" for m in head.data.materials].index("hero_head")]
    print(f"SWAP_HQ arm={arm.name} body={body.name if body else None} head={head.name} "
          f"actions={len(bpy.data.actions)}")

    bpy.data.objects.remove(head, do_unlink=True)

    before = {o.name for o in bpy.data.objects}
    bpy.ops.import_scene.fbx(filepath=BUST_FBX)
    new_objs = [o for o in bpy.data.objects if o.name not in before]
    bust = next(o for o in new_objs if o.type == "MESH")
    bpy.context.view_layer.update()
    mn, mx = bounds(bust)
    print(f"SWAP_BUST bounds x[{mn.x:+.3f},{mx.x:+.3f}] y[{mn.y:+.3f},{mx.y:+.3f}] "
          f"z[{mn.z:+.3f},{mx.z:+.3f}] verts={len(bust.data.vertices)}")

    hb = band(bust, 0.55, 0.85, mn.z, mx.z)
    nb = band(bust, 0.33, 0.42, mn.z, mx.z)
    if not hb or not nb:
        raise SystemExit("SWAP_FAIL bust bands empty")
    scale = TARGET_HEAD_WIDTH / hb["width"]
    print(f"SWAP_BUST head_width={hb['width']:.4f} neck_center=({nb['cx']:+.3f},{nb['cy']:+.3f}) "
          f"scale={scale:.4f}")

    rot = Matrix.Rotation(math.radians(180.0), 4, "Z")
    # 先把 bust 的颈段中心挪到原点，再缩放、再平移到 v4 颈轴
    m = Matrix.Translation(Vector((NECK_AXIS[0], NECK_AXIS[1], 0.0))) \
        @ Matrix.Diagonal((scale, scale, scale, 1.0)) \
        @ rot @ Matrix.Translation(Vector((-nb["cx"], -nb["cy"], 0.0)))
    bust.matrix_world = m @ bust.matrix_world
    bpy.context.view_layer.update()
    mn2, mx2 = bounds(bust)
    dz = TARGET_TOP - mx2.z
    bust.matrix_world = Matrix.Translation(Vector((0, 0, dz))) @ bust.matrix_world
    bpy.context.view_layer.update()

    bpy.ops.object.select_all(action="DESELECT")
    bust.select_set(True)
    bpy.context.view_layer.objects.active = bust
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    mn3, mx3 = bounds(bust)
    print(f"SWAP_PLACED x[{mn3.x:+.3f},{mx3.x:+.3f}] y[{mn3.y:+.3f},{mx3.y:+.3f}] "
          f"z[{mn3.z:+.3f},{mx3.z:+.3f}]")

    # 切掉领口以上以下：bust 自带的水手领（白/蓝贴图，最高到 ~1.43）会和身体领子打架，
    # 在 3/4 近距露出一条灰蓝细边。这里在 CUT_Z 处直接截断，再把开口边界向下拉出一段
    # 「颈裙」埋进身体领口里（不向下拉会在领口上方留一个悬空开口）。
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(bust.data)
    rm = [v for v in bm.verts if v.co.z < CUT_Z]
    bmesh.ops.delete(bm, geom=rm, context="VERTS")
    boundary = [e for e in bm.edges if e.is_boundary]
    if boundary:
        ret = bmesh.ops.extrude_edge_only(bm, edges=boundary)
        new_verts = [g for g in ret["geom"] if isinstance(g, bmesh.types.BMVert)]
        ax, ay = -0.016, -0.013  # Blender 里的颈轴（glTF x, -z）
        for v in new_verts:
            v.co.x = ax + (v.co.x - ax) * 0.95
            v.co.y = ay + (v.co.y - ay) * 0.95
            v.co.z = SKIRT_Z
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        print(f"SWAP_SKIRT boundary_edges={len(boundary)} new_verts={len(new_verts)} -> z={SKIRT_Z}")
    bm.to_mesh(bust.data)
    bm.free()
    bust.data.update()
    bust.data.calc_loop_triangles()
    print(f"SWAP_CUT below={CUT_Z} removed={len(rm)} tris={len(bust.data.loop_triangles)}")

    # 补发丝下沿的缺口：头发是壳，颈柱细，两者之间有一圈缝，透出后面夹克的领子
    # （3/4 近距那条灰蓝细边就是这个）。把发丝边界向颈轴拉一圈，缺口封成「头发内衬」。
    if FILL_HAIR_GAP:
        bm = bmesh.new()
        bm.from_mesh(bust.data)
        ax, ay = -0.016, -0.013
        bnd = [e for e in bm.edges if e.is_boundary
               and all(math.hypot(v.co.x - ax, v.co.y - ay) > 0.072 for v in e.verts)]
        if bnd:
            ret = bmesh.ops.extrude_edge_only(bm, edges=bnd)
            for g in ret["geom"]:
                if isinstance(g, bmesh.types.BMVert):
                    dx, dy = g.co.x - ax, g.co.y - ay
                    L = math.hypot(dx, dy) or 1.0
                    g.co.x = ax + dx / L * 0.058
                    g.co.y = ay + dy / L * 0.058
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            print(f"SWAP_HAIRGAP edges={len(bnd)} sealed")
        bm.to_mesh(bust.data)
        bm.free()
        bust.data.update()
        bust.data.calc_loop_triangles()

    # 发裙：把「只属于发丝面」的边界边向下拉一小圈，收成贴颈的锥面，
    # 把发壳下沿到衣领之间那道缝（透出夹克领）封住。只取发丝边界，避免把白衣边带进来。
    if HAIR_SKIRT:
        img = None
        for mat in [m for m in bpy.data.materials if m and m.use_nodes]:
            for n in mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image:
                    img = n.image
                    break
            if img:
                break
        if img is not None:
            W, H = img.size
            px = list(img.pixels)

            def _sample(u, v):
                x = int((u % 1.0) * W) % W
                y = int((1.0 - (v % 1.0)) * H) % H
                i = (y * W + x) * 4
                return px[i], px[i + 1], px[i + 2]

            bm = bmesh.new()
            bm.from_mesh(bust.data)
            uvl = bm.loops.layers.uv.active
            hair = set()
            for f in bm.faces:
                cols = [_sample(lp[uvl].uv[0], lp[uvl].uv[1]) for lp in f.loops]
                r0 = sum(c[0] for c in cols) / len(cols)
                g0 = sum(c[1] for c in cols) / len(cols)
                b0 = sum(c[2] for c in cols) / len(cols)
                if 0.2126 * r0 + 0.7152 * g0 + 0.0722 * b0 < 0.18:
                    hair.add(f)
            ax, ay = NECK_AXIS
            bnd = []
            for e in bm.edges:
                if not e.is_boundary or not e.link_faces:
                    continue
                if any(f not in hair for f in e.link_faces):
                    continue
                if all(math.hypot(v.co.x - ax, v.co.y - ay) > 0.062 for v in e.verts):
                    bnd.append(e)
            if bnd:
                ret = bmesh.ops.extrude_edge_only(bm, edges=bnd)
                for g in ret["geom"]:
                    if isinstance(g, bmesh.types.BMVert):
                        dx, dy = g.co.x - ax, g.co.y - ay
                        L = math.hypot(dx, dy) or 1.0
                        g.co.x = ax + dx / L * SKIRT_R
                        g.co.y = ay + dy / L * SKIRT_R
                        g.co.z = SKIRT_Z
                newf = [g for g in ret["geom"] if isinstance(g, bmesh.types.BMFace)]
                if newf:
                    bmesh.ops.recalc_face_normals(bm, faces=newf)
                print(f"SWAP_HAIR_SKIRT edges={len(bnd)} r={SKIRT_R} z={SKIRT_Z}")
            bm.to_mesh(bust.data)
            bm.free()
            bust.data.update()
            bust.data.calc_loop_triangles()

    if len(bust.data.loop_triangles) > HEAD_TRIS:
        mod = bust.modifiers.new("HeadDecimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = (HEAD_TRIS - 200) / float(len(bust.data.loop_triangles))
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = bust
        bpy.ops.object.modifier_apply(modifier=mod.name)
        bust.data.calc_loop_triangles()
    print(f"SWAP_TRIS {len(bust.data.loop_triangles)}")

    # 头侧发片内收：下颌两侧的发片与颈柱之间有一道楔形缝（透出深蓝的水手领）。
    # 只把这一段（z 1.415~1.505、r>0.070）的发丝顶点向颈轴轻推 10%，让发片贴住颈侧。
    if HAIR_TUCK:
        img2 = None
        for mat in [m for m in bpy.data.materials if m and m.use_nodes]:
            for n in mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image:
                    img2 = n.image
                    break
            if img2:
                break
        if img2 is not None:
            W2, H2 = img2.size
            px2 = list(img2.pixels)

            def _s2(u, v):
                x = int((u % 1.0) * W2) % W2
                y = int((1.0 - (v % 1.0)) * H2) % H2
                i = (y * W2 + x) * 4
                return px2[i], px2[i + 1], px2[i + 2]

            bm = bmesh.new()
            bm.from_mesh(bust.data)
            uvl = bm.loops.layers.uv.active
            ax, ay = NECK_AXIS
            moved = 0
            for f in bm.faces:
                cols = [_s2(lp[uvl].uv[0], lp[uvl].uv[1]) for lp in f.loops]
                rr = sum(c[0] for c in cols) / len(cols)
                gg = sum(c[1] for c in cols) / len(cols)
                bb = sum(c[2] for c in cols) / len(cols)
                if 0.2126 * rr + 0.7152 * gg + 0.0722 * bb >= 0.18:
                    continue
                for v in f.verts:
                    if not (1.415 <= v.co.z <= 1.505):
                        continue
                    dx, dy = v.co.x - ax, v.co.y - ay
                    if math.hypot(dx, dy) <= 0.070:
                        continue
                    v.co.x = ax + dx * HAIR_TUCK_K
                    v.co.y = ay + dy * HAIR_TUCK_K
                    moved += 1
            bm.to_mesh(bust.data)
            bm.free()
            bust.data.update()
            bust.data.calc_loop_triangles()
            print(f"SWAP_HAIR_TUCK verts={moved} k={HAIR_TUCK_K}")

    # 发壳加厚：头发是单层壳，掠射角能看穿壳沿（露出发后面夹克领子的背光面）。
    # 只对「深色（发丝）」的面做 solidify，给它加一层内壁 + 壳沿封边。
    if SOLIDIFY_HAIR:
        img = None
        for mat in [m for m in bpy.data.materials if m and m.use_nodes]:
            for n in mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image:
                    img = n.image
                    break
            if img:
                break
        if img is not None:
            W, H = img.size
            px = list(img.pixels)

            def sample(u, v):
                x = int((u % 1.0) * W) % W
                y = int((1.0 - (v % 1.0)) * H) % H
                i = (y * W + x) * 4
                return px[i], px[i + 1], px[i + 2]

            bm = bmesh.new()
            bm.from_mesh(bust.data)
            uvl = bm.loops.layers.uv.active
            hair = []
            for f in bm.faces:
                cols = [sample(lp[uvl].uv[0], lp[uvl].uv[1]) for lp in f.loops]
                r = sum(c[0] for c in cols) / len(cols)
                g = sum(c[1] for c in cols) / len(cols)
                b = sum(c[2] for c in cols) / len(cols)
                if 0.2126 * r + 0.7152 * g + 0.0722 * b < 0.18:
                    hair.append(f)
            if hair:
                bmesh.ops.solidify(bm, geom=hair, thickness=HAIR_THICK)
                bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            bm.to_mesh(bust.data)
            bm.free()
            bust.data.update()
            bust.data.calc_loop_triangles()
            print(f"SWAP_HAIR_SOLID faces={len(hair)} thick={HAIR_THICK} "
                  f"tris={len(bust.data.loop_triangles)}")

            if len(bust.data.loop_triangles) > 24000:
                mod = bust.modifiers.new("HeadDecimate2", "DECIMATE")
                mod.decimate_type = "COLLAPSE"
                mod.ratio = (HEAD_TRIS - 100) / float(len(bust.data.loop_triangles))
                mod.use_collapse_triangulate = True
                bpy.context.view_layer.objects.active = bust
                bpy.ops.object.modifier_apply(modifier=mod.name)
                bust.data.calc_loop_triangles()
                print(f"SWAP_TRIS_AFTER_SOLID {len(bust.data.loop_triangles)}")

    # v6 脸颊浮片清理（见文件头 V6_SCRAP_BBOX 注释）。注意贴图采样要用不翻转的 v（Blender 图像底行在 v=0）。
    if V6_SCRAP_CLEAN:
        img = None
        for mat in [m for m in bpy.data.materials if m and m.use_nodes]:
            for n in mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image:
                    img = n.image
                    break
            if img:
                break
        if img is not None:
            W, H = img.size
            px = list(img.pixels)
            bx0, bx1, by0, by1, bz0, bz1 = V6_SCRAP_BBOX

            def _sample_nf(u, v):
                x = int((u % 1.0) * W) % W
                y = int((v % 1.0) * H) % H
                i = (y * W + x) * 4
                return px[i], px[i + 1], px[i + 2]

            bm = bmesh.new()
            bm.from_mesh(bust.data)
            bm.faces.ensure_lookup_table()
            uvl = bm.loops.layers.uv.active
            mw = bust.matrix_world
            scrap = []
            for f in bm.faces:
                c = mw @ f.calc_center_median()
                if not (bx0 <= c.x <= bx1 and by0 <= c.y <= by1 and bz0 <= c.z <= bz1):
                    continue
                cols = [_sample_nf(lp[uvl].uv[0], lp[uvl].uv[1]) for lp in f.loops]
                r = sum(x[0] for x in cols) / len(cols)
                g = sum(x[1] for x in cols) / len(cols)
                b = sum(x[2] for x in cols) / len(cols)
                lum = 0.2126 * r + 0.7152 * g + 0.0722 * b
                if lum > 0.35 and b >= r - 0.03:
                    scrap.append(f)
            if scrap:
                bmesh.ops.delete(bm, geom=scrap, context="FACES")
                loose = [v for v in bm.verts if not v.link_faces]
                if loose:
                    bmesh.ops.delete(bm, geom=loose, context="VERTS")
            bm.to_mesh(bust.data)
            bm.free()
            bust.data.update()
            bust.data.calc_loop_triangles()
            print(f"SWAP_SCRAP_CLEAN faces={len(scrap)} tris={len(bust.data.loop_triangles)}")

    # bust 自带水手领（白/蓝贴图）。删面会在颈根开口（实测破洞），默认保留；
    # 需要时把 REMOVE_CLOTH 打开。
    REMOVE_CLOTH = False
    img = None
    if REMOVE_CLOTH:
        for mat in [m for m in bpy.data.materials if m and m.use_nodes]:
            for n in mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image:
                    img = n.image
                    break
            if img:
                break
    if img is not None:
        W, H = img.size
        px = list(img.pixels)
        uv = bust.data.uv_layers.active.data

        def sample(u, v):
            x = int((u % 1.0) * W) % W
            y = int((1.0 - (v % 1.0)) * H) % H
            i = (y * W + x) * 4
            return px[i] * 255.0, px[i + 1] * 255.0, px[i + 2] * 255.0

        import bmesh
        bm = bmesh.new()
        bm.from_mesh(bust.data)
        bm.faces.ensure_lookup_table()
        uvl = bm.loops.layers.uv.active
        rm = []
        for f in bm.faces:
            if f.calc_center_median().z > 1.455:
                continue
            cols = [sample(lp[uvl].uv[0], lp[uvl].uv[1]) for lp in f.loops]
            r = sum(c[0] for c in cols) / len(cols)
            g = sum(c[1] for c in cols) / len(cols)
            b = sum(c[2] for c in cols) / len(cols)
            if min(r, g, b) > 150 or (b > r + 25 and max(r, g, b) > 60):
                rm.append(f)
        if rm:
            bmesh.ops.delete(bm, geom=rm, context="FACES")
            loose = [v for v in bm.verts if not v.link_faces]
            if loose:
                bmesh.ops.delete(bm, geom=loose, context="VERTS")
        bm.to_mesh(bust.data)
        bm.free()
        bust.data.update()
        bust.data.calc_loop_triangles()
        print(f"SWAP_CLOTH_REMOVED faces={len(rm)} tris={len(bust.data.loop_triangles)}")

    # 顶点组
    for vg in list(bust.vertex_groups):
        bust.vertex_groups.remove(vg)
    g_head = bust.vertex_groups.new(name="Head")
    g_neck = bust.vertex_groups.new(name="Neck")
    g_chest = bust.vertex_groups.new(name="UpperChest")
    for v in bust.data.vertices:
        z = (bust.matrix_world @ v.co).z
        if z >= BLEND_HEAD_TOP:
            wh, wn, wc = 1.0, 0.0, 0.0
        elif z >= BLEND_HEAD_BOT:
            t = (z - BLEND_HEAD_BOT) / (BLEND_HEAD_TOP - BLEND_HEAD_BOT)
            wh, wn, wc = t, 1.0 - t, 0.0
        elif z >= BLEND_NECK_BOT:
            t = (z - BLEND_NECK_BOT) / (BLEND_HEAD_BOT - BLEND_NECK_BOT)
            wh, wn, wc = 0.0, t, 1.0 - t
        else:
            wh, wn, wc = 0.0, 0.0, 1.0
        g_head.add([v.index], wh, "REPLACE")
        g_neck.add([v.index], wn, "REPLACE")
        g_chest.add([v.index], wc, "REPLACE")

    # 材质与骨架
    bust.data.materials.clear()
    bust.data.materials.append(head_mat)
    bust.name = "hero_head"
    # glTF 的蒙皮网格顶点必须落在骨架空间里（body 的本地坐标就是 world/1.7001），
    # 直接 parent 会让父级缩放 1.7 再乘一遍，头会被放大到 2.3~2.9m。
    bust.data.transform(arm.matrix_world.inverted())
    bust.parent = arm
    bust.matrix_parent_inverse = Matrix.Identity(4)
    bust.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    md = bust.modifiers.new("Armature", "ARMATURE")
    md.object = arm
    md.use_vertex_groups = True

    # 头贴导出（引擎按表面名加载 ai_hero_v4_head_basecolor.png）
    if HEAD_TEX:
        img = None
        for mat in [m for m in bpy.data.materials if m and m.use_nodes]:
            for n in mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image:
                    img = n.image
                    break
            if img:
                break
        if img is None:
            print("SWAP_WARN no basecolor image found")
        else:
            os.makedirs(os.path.dirname(HEAD_TEX), exist_ok=True)
            img.filepath_raw = HEAD_TEX
            img.file_format = "PNG"
            img.save()
            print(f"SWAP_TEX {HEAD_TEX} {os.path.getsize(HEAD_TEX)} size={tuple(img.size)}")

    bpy.ops.object.select_all(action="DESELECT")
    for o in (arm, bust):
        o.select_set(True)
    if body:
        body.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.gltf(
        filepath=OUT_GLB, export_format="GLB", use_selection=True,
        export_yup=True, export_apply=False, export_animations=True,
        export_animation_mode="ACTIONS", export_nla_strips=False,
        export_skins=True, export_morph=False, export_materials="EXPORT",
        export_image_format="NONE", export_texcoords=True,
        export_normals=True, export_tangents=True,
    )
    print(f"SWAP_EXPORT {OUT_GLB} {os.path.getsize(OUT_GLB)} actions={len(bpy.data.actions)}")


if __name__ == "__main__":
    main()












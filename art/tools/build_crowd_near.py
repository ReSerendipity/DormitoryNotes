"""P1-1 人群近档 crowd_near：crowd_v5 的高保真版（CrowdLod 26m 内使用，远档仍是 crowd_far）。

    blender -b --factory-startup -P art/tools/build_crowd_near.py

与 v5 的差别（v5 面数 16k：body 11,000 + head 5,000，近景折面 + 顶点色碎斑）：
- 面数预算提到 36.5k：body 30,000 + head 6,500（v5 的 2.3×，仍是主角 HQ 108k 的 1/3）；
- 顶点色不再走「减面后 KD 最近点投影」：v5 的 project_colors 让同一顶点的不同
  corner 各自挑最近原面片，布料层（外套/内衬/背带）交界处随机跳色 → 破碎三角色块；
  本档在减面前按 UV 逐 corner 烘色（与 v5 同源），减面直接携带 COLOR_0 插值传播；
- 其余口径与 v5 一致：源 ai_hero_v4_hq.glb 的 idle 帧、身高 1.70、双材质槽
  CrowdV5Clothes / CrowdV5Skin（运行期仍走 VertexColorUseAsAlbedo 共享材质），
  Tripo 正面 +X 朝向（运行期 +270° 对齐 -Z），位置居中于原点、脚底 z=0。
"""
import os

import bpy
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v4_hq.glb")
TEX_BODY = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v4_basecolor.jpg")
TEX_HEAD = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v4_head_basecolor.png")
OUT = os.path.join(ROOT, "assets", "art", "models", "nature", "crowd_near.glb")

TARGET_TRIS = 36_500
# 头颈单独给预算：6,500 面保住眼鼻口轮廓（v5 5,000 略糊），且五官不被全局比例压扁
HEAD_TRIS = 6_500
HEIGHT = 1.70
TEX_RES = 1024
# 头颈 = CrowdV5Skin 槽（引擎侧不染色），其余 = CrowdV5Clothes 槽（按变体染色）


def count_tris(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def to_world(obj):
    """把变形烘进顶点数据，物体变换复位成单位阵，后续按世界坐标处理。"""
    obj.data.transform(obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)


def bounds(obj):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for v in obj.data.vertices:
        for k in range(3):
            mn[k] = min(mn[k], v.co[k])
            mx[k] = max(mx[k], v.co[k])
    return mn, mx


def combined_bounds(objs):
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        a, b = bounds(o)
        for k in range(3):
            mn[k] = min(mn[k], a[k])
            mx[k] = max(mx[k], b[k])
    return mn, mx


def ensure_color_layer(obj):
    me = obj.data
    attr = me.color_attributes.get("Col")
    if attr is None:
        attr = me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="CORNER")
    return attr


def pixels_of(path):
    img = bpy.data.images.load(path)
    img.scale(TEX_RES, TEX_RES)
    w, h = img.size
    buf = [0.0] * (w * h * 4)
    img.pixels.foreach_get(buf)
    return img, w, h, buf


def bake(obj, w, h, buf):
    """按 UV 采样贴图写顶点色。"""
    me = obj.data
    attr = ensure_color_layer(obj)
    uv = me.uv_layers.active.data
    for loop_index in range(len(me.loops)):
        u, v = uv[loop_index].uv
        x = min(max(int(u % 1.0 * w), 0), w - 1)
        y = min(max(int(v % 1.0 * h), 0), h - 1)
        base = (y * w + x) * 4
        attr.data[loop_index].color = (buf[base], buf[base + 1], buf[base + 2], 1.0)


def decimate(obj, target):
    tris = count_tris(obj)
    if tris <= target:
        return tris
    mod = obj.modifiers.new("CrowdDecimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = target / float(tris)
    mod.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    return count_tris(obj)


def vcol_material(name):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    vcol = mat.node_tree.nodes.new("ShaderNodeVertexColor")
    vcol.layer_name = "Col"
    mat.node_tree.links.new(vcol.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


def mean_color(obj):
    attr = obj.data.color_attributes["Col"]
    acc = [0.0, 0.0, 0.0]
    for d in attr.data:
        c = d.color
        for k in range(3):
            acc[k] += c[k]
    n = max(len(attr.data), 1)
    return Vector((acc[0] / n, acc[1] / n, acc[2] / n))


def set_single_material(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.material_index = 0


def rebake_by_slot(obj, ib, ih):
    attr = ensure_color_layer(obj)
    uv = obj.data.uv_layers.active.data
    for poly in obj.data.polygons:
        mat = obj.data.materials[poly.material_index]
        src, sw, sh = (ih[3], ih[1], ih[2]) if mat and mat.name.startswith("CrowdV5Skin") \
            else (ib[3], ib[1], ib[2])
        for li in poly.loop_indices:
            u, v = uv[li].uv
            x = min(max(int(u % 1.0 * sw), 0), sw - 1)
            y = min(max(int(v % 1.0 * sh), 0), sh - 1)
            base = (y * sw + x) * 4
            attr.data[li].color = (src[base], src[base + 1], src[base + 2], 1.0)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=SRC)
    scene = bpy.context.scene
    scene.frame_set(1)

    named = {o.name: o for o in scene.objects if o.type == "MESH"}
    body = named.get("hero_body")
    head = named.get("hero_head")
    if body is None or head is None:
        raise SystemExit("CROWD5_FAIL hero_body/hero_head missing")
    # 静止帧必须显式取 idle：ai_hero_v4_hq.glb 现在带 6 条 clip，
    # 而 glTF 的「默认动画」由导出器决定（实测是 crouch_idle），
    # 直接 frame_set(1) 会烘出一群蹲着的人群。
    arm0 = next((o for o in scene.objects if o.type == "ARMATURE"), None)
    if arm0 is not None and arm0.animation_data is not None:
        idle = bpy.data.actions.get("idle")
        if idle is None:
            raise SystemExit("CROWD5_FAIL 基线里没有 idle clip，别拿默认动画烘静止帧")
        arm0.animation_data.action = idle
        slots = list(getattr(idle, "slots", []))
        if slots:
            arm0.animation_data.action_slot = slots[0]
    # GLB 里的辅助网格（Tripo 原点在 icosphere 上）不要带进人群
    for o in scene.objects:
        if o.type == "MESH" and o not in (body, head):
            bpy.data.objects.remove(o, do_unlink=True)

    meshes = [body, head]
    total0 = sum(count_tris(o) for o in meshes)
    for o in meshes:
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        for mod in list(o.modifiers):
            if mod.type == "ARMATURE":
                bpy.ops.object.modifier_apply(modifier=mod.name)
        o.parent = None
        to_world(o)
    for o in scene.objects:
        if o.type == "ARMATURE":
            bpy.data.objects.remove(o, do_unlink=True)

    mn, mx = combined_bounds(meshes)
    scale = HEIGHT / max(mx.z - mn.z, 1e-6)
    for o in meshes:
        for v in o.data.vertices:
            v.co.x = (v.co.x - mn.x) * scale + mn.x
            v.co.y = (v.co.y - mn.y) * scale + mn.y
            v.co.z = (v.co.z - mn.z) * scale
    bpy.context.view_layer.update()
    mn, mx = combined_bounds(meshes)
    print(f"CROWD5_PRE tris={total0} h={mx.z - mn.z:.3f}")

    ib = pixels_of(TEX_BODY)
    ih = pixels_of(TEX_HEAD)

    # 头颈：烘皮肤贴图，减面后随身体一起导出
    bake(head, ih[1], ih[2], ih[3])

    # 身体：整个 Tripo 壳是一块连通网格（手和袖子连着），拆不出皮肤岛，
    # 所以皮肤槽只给头颈，其余全走衣物槽。染色只压到 ±0.2，手部不会变色过头。
    bake(body, ib[1], ib[2], ib[3])
    set_single_material(body, vcol_material("CrowdV5Clothes"))
    set_single_material(head, vcol_material("CrowdV5Skin"))

    # 减面直接携带 COLOR_0 插值传播（不再做 KD 最近点投影——那是 v5 碎斑的来源）：
    # corner 域浮点色属性在 Decimate COLLAPSE 里按折叠边权重线性插值，
    # 同一顶点各 corner 随共享面平滑过渡，不在布料层交界处随机跳色。
    body_tris = decimate(body, TARGET_TRIS - HEAD_TRIS)
    head_tris = decimate(head, HEAD_TRIS)
    print(f"CROWD_NEAR_DEC body={body_tris} head={head_tris} total={body_tris + head_tris}")

    # 两侧 UV 层名必须一致，否则 join 会分出第二个 UV 层、采样拿错层
    for o in (body, head):
        if o.data.uv_layers.active is not None:
            o.data.uv_layers.active.name = "UVMap"
        attr = o.data.color_attributes.get("Col")
        if attr is not None:
            attr.name = "Col"

    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    head.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    crowd = bpy.context.view_layer.objects.active
    crowd.name = "crowd_near"
    crowd.data.name = "crowd_near"

    mn, mx = bounds(crowd)
    print(f"CROWD_NEAR_BOUNDS z={mn.z:.3f}..{mx.z:.3f} "
          f"size={(mx - mn).x:.3f}x{(mx - mn).y:.3f}x{(mx - mn).z:.3f} "
          f"tris={count_tris(crowd)} slots={[m.name for m in crowd.data.materials]}")
    for i in range(len(crowd.data.materials)):
        n = sum(1 for p in crowd.data.polygons if p.material_index == i)
        print(f"CROWD_NEAR_SLOT {i} {crowd.data.materials[i].name} faces={n}")

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    crowd.select_set(True)
    bpy.context.view_layer.objects.active = crowd
    bpy.ops.export_scene.gltf(
        filepath=OUT, export_format="GLB", use_selection=True,
        export_apply=True, export_yup=True, export_materials="EXPORT")
    print(f"CROWD_NEAR_EXPORT {OUT} {os.path.getsize(OUT)} bytes")


if __name__ == "__main__":
    main()

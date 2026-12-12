"""HQ 前片修正：删掉胸前重复背包，补一块贴合胸口的白色内搭前片，并缩小背侧旧包。

零积分路线：不重新生成身体，只修正 v4 低模的前胸拓扑。
- 胸前背包：按连通域 max X < -0.10 且 min X <= -0.18 删除（与诊断脚本一致）。
- 前片：10 段高度 × 16 段宽度的弧面，位于外套前缘之后，UV 取身体图集的白布料点，
  权重按 Hips/Spine/Chest/UpperChest/Neck 渐变，随骨骼形变。
- 背侧旧包：min X > 0.18 的连通块，宽度/厚度 ×0.85、高度 ×0.80。
"""
from __future__ import annotations

from pathlib import Path
import math

import bpy

ROOT = Path(__file__).resolve().parents[2]
GLB = ROOT / "assets/art/models/avatar/ai_hero_v4_all.glb"
OUT = ROOT / "assets/art/models/avatar/ai_hero_v4_hq.glb"
WHITE_UV = (0.6806, 0.4008)
UV_SPAN = 0.004

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 60
bpy.ops.import_scene.gltf(filepath=str(GLB))
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
body = bpy.data.objects["hero_body"]
head = bpy.data.objects["hero_head"]
arm.data.pose_position = "REST"
bpy.context.view_layer.update()
mesh = body.data


def components(m):
    parent = list(range(len(m.vertices)))

    def find(x):
        while parent[x] != x:
            parent[x] = parent[parent[x]]
            x = parent[x]
        return x

    def union(a, b):
        ra, rb = find(a), find(b)
        if ra != rb:
            parent[rb] = ra

    for e in m.edges:
        union(e.vertices[0], e.vertices[1])
    groups = {}
    for v in m.vertices:
        groups.setdefault(find(v.index), []).append(v.index)
    return groups


def delete_verts(verts):
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="DESELECT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for vi in verts:
        mesh.vertices[vi].select = True
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.delete(type="VERT")
    bpy.ops.object.mode_set(mode="OBJECT")


# 1) 删除胸前重复背包（按连通块几何范围；v4 的背包与外套同材质，亮度筛选会留下黑边）
front_verts = set()
for verts in components(mesh).values():
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    xs = [p.x for p in pts]
    ys = [p.y for p in pts]
    zs = [p.z for p in pts]
    if max(xs) >= -0.10 or min(xs) > -0.18:
        continue
    if max(zs) < 0.74 or min(zs) > 1.36:
        continue
    if max(ys) > 0.20 or min(ys) < -0.20:
        continue
    front_verts.update(verts)
delete_verts(front_verts)
print("FRONT_PACK_DELETED", len(front_verts))

# 2) 弧形内搭前片
rows = [
    (0.79, 0.190, -0.075, 0.050),
    (0.85, 0.205, -0.076, 0.055),
    (0.91, 0.218, -0.078, 0.060),
    (0.97, 0.228, -0.079, 0.064),
    (1.03, 0.232, -0.080, 0.066),
    (1.09, 0.230, -0.080, 0.066),
    (1.15, 0.222, -0.079, 0.062),
    (1.21, 0.208, -0.078, 0.056),
    (1.26, 0.180, -0.076, 0.048),
    (1.30, 0.125, -0.074, 0.036),
]
seg = 16
verts = []
for z, w, x0, bulge in rows:
    phase = (z - rows[0][0]) / (rows[-1][0] - rows[0][0])
    for i in range(seg + 1):
        y = -w + 2 * w * i / seg
        t = y / w
        fold = 0.0035 * math.sin(2.0 * math.pi * i / seg) * math.sin(math.pi * phase)
        x = x0 - bulge * (1.0 - t * t) - fold
        verts.append((x, y, z))
faces = []
stride = seg + 1
for j in range(len(rows) - 1):
    for i in range(seg):
        a = j * stride + i
        b = j * stride + i + 1
        c = (j + 1) * stride + i + 1
        d = (j + 1) * stride + i
        faces.append((a, d, c, b))

shirt_mesh = bpy.data.meshes.new("ChestShirtMesh")
shirt_mesh.from_pydata(verts, [], faces)
shirt_mesh.validate()
shirt_mesh.update()
print("SHIRT_NORMAL_X", round(sum(p.normal.x for p in shirt_mesh.polygons) / max(1, len(shirt_mesh.polygons)), 3))
shirt = bpy.data.objects.new("ChestShirt", shirt_mesh)
bpy.context.scene.collection.objects.link(shirt)
body_mat = body.data.materials[0]
shirt_mesh.materials.append(body_mat)
uv_layer = shirt_mesh.uv_layers.new(name="UVMap")
for poly in shirt_mesh.polygons:
    poly.use_smooth = True
    for li in poly.loop_indices:
        vi = shirt_mesh.loops[li].vertex_index
        i = vi % stride
        j = vi // stride
        uv_layer.data[li].uv = (
            WHITE_UV[0] + UV_SPAN * i / seg,
            WHITE_UV[1] + UV_SPAN * j / max(1, len(rows) - 1),
        )

for name in ("Hips", "Spine", "Chest", "UpperChest", "Neck"):
    if name not in shirt.vertex_groups:
        shirt.vertex_groups.new(name=name)
for vi, (_, _, z) in enumerate(verts):
    if z <= 0.92:
        weights = {"Hips": 0.15, "Spine": 0.85}
    elif z <= 1.04:
        weights = {"Spine": 0.60, "Chest": 0.40}
    elif z <= 1.16:
        weights = {"Chest": 0.50, "UpperChest": 0.50}
    elif z <= 1.26:
        weights = {"UpperChest": 0.70, "Chest": 0.30}
    else:
        weights = {"UpperChest": 0.50, "Neck": 0.50}
    for name, w in weights.items():
        shirt.vertex_groups[name].add([vi], w, "REPLACE")

# 2b) 中央拉链：窄条，UV 取图集藏青区，压在前片前面
zip_rows = 14
zip_verts = []
zip_faces = []
for j in range(zip_rows):
    z = 0.82 + (1.29 - 0.82) * j / (zip_rows - 1)
    # 线性插值前片中心 x
    for k in range(len(rows) - 1):
        if rows[k][0] <= z <= rows[k + 1][0]:
            t = (z - rows[k][0]) / (rows[k + 1][0] - rows[k][0])
            xc = (rows[k][2] - rows[k][3]) * (1 - t) + (rows[k + 1][2] - rows[k + 1][3]) * t
            break
    else:
        xc = rows[-1][2] - rows[-1][3]
    x = xc - 0.004
    zip_verts.append((x, -0.0045, z))
    zip_verts.append((x, 0.0045, z))
for j in range(zip_rows - 1):
    a = j * 2
    b = a + 1
    c = a + 3
    d = a + 2
    zip_faces.append((a, d, c, b))
zip_mesh = bpy.data.meshes.new("ChestZipMesh")
zip_mesh.from_pydata(zip_verts, [], zip_faces)
zip_mesh.validate()
zip_mesh.update()
zip_obj = bpy.data.objects.new("ChestZip", zip_mesh)
bpy.context.scene.collection.objects.link(zip_obj)
zip_mesh.materials.append(body_mat)
zip_uv = zip_mesh.uv_layers.new(name="UVMap")
for poly in zip_mesh.polygons:
    for li in poly.loop_indices:
        vi = zip_mesh.loops[li].vertex_index
        zip_uv.data[li].uv = (0.3344 + 0.001 * (vi % 2), 0.1991 + 0.001 * (vi // 2))
for name in ("Hips", "Spine", "Chest", "UpperChest", "Neck"):
    if name not in zip_obj.vertex_groups:
        zip_obj.vertex_groups.new(name=name)
for vi, (_, _, z) in enumerate(zip_verts):
    if z <= 0.92:
        weights = {"Hips": 0.15, "Spine": 0.85}
    elif z <= 1.04:
        weights = {"Spine": 0.60, "Chest": 0.40}
    elif z <= 1.16:
        weights = {"Chest": 0.50, "UpperChest": 0.50}
    elif z <= 1.26:
        weights = {"UpperChest": 0.70, "Chest": 0.30}
    else:
        weights = {"UpperChest": 0.50, "Neck": 0.50}
    for name, w in weights.items():
        zip_obj.vertex_groups[name].add([vi], w, "REPLACE")

# 合并进 body，继承骨架与表面
bpy.ops.object.select_all(action="DESELECT")
shirt.select_set(True)
zip_obj.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
mesh = body.data
print("SHIRT_JOINED verts", len(verts), "faces", len(faces), "zip", len(zip_verts), "total_verts", len(mesh.vertices))

# 3) 背侧旧包缩小
pack_verts = set()
for verts in components(mesh).values():
    pts = [body.matrix_world @ mesh.vertices[i].co for i in verts]
    xs = [p.x for p in pts]
    ys = [p.y for p in pts]
    zs = [p.z for p in pts]
    if min(xs) <= 0.18:
        continue
    if max(xs) < 0.24 or (min(xs) + max(xs)) * 0.5 < 0.20:
        continue
    if max(zs) < 0.80 or min(zs) > 1.34:
        continue
    if max(ys) < -0.28 or min(ys) > 0.28:
        continue
    pack_verts.update(verts)
pivot_x, pivot_z = 0.15, 1.30
for vi in pack_verts:
    v = mesh.vertices[vi]
    p = body.matrix_world @ v.co
    p.x = pivot_x + (p.x - pivot_x) * 0.85
    p.y *= 0.85
    p.z = pivot_z + (p.z - pivot_z) * 0.80
    v.co = body.matrix_world.inverted() @ p
mesh.update()
print("PACK_SCALE", len(pack_verts))

# 关键：前面为按 rest pose 改几何把 armature 设成了 REST。导出前必须切回 POSE，
# 否则 ACTIONS 导出会把每条 clip 都烘成静止 rest 姿态（walk/run 脚踝行程为 0）。
arm.data.pose_position = "POSE"
bpy.context.view_layer.update()
print("POSE_POSITION", arm.data.pose_position)

bpy.ops.object.select_all(action="DESELECT")
for obj in (arm, body, head):
    obj.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.gltf(
    filepath=str(OUT), export_format="GLB", use_selection=True,
    export_yup=True, export_apply=False, export_animations=True,
    export_animation_mode="ACTIONS", export_nla_strips=False,
    export_skins=True, export_morph=False, export_materials="EXPORT",
    export_image_format="NONE", export_texcoords=True,
    export_normals=True, export_tangents=True,
)
print("HQ_EXPORTED", OUT, OUT.stat().st_size)

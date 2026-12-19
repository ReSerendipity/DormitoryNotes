"""ART-01 性能：给具名 NPC 做一份减面版主角骨架（保留 67 骨/7 动作/双材质）。

    blender -b --factory-startup -P art/tools/build_npc_lod.py

原 HQ 资产 60k+8k 顶点 ×6 名 NPC 同屏会把 Medium 拖到 41fps；
减面后仍保留脸/手指轮廓，运行时材质由 NpcRiggedVisual 覆写。

**换头后必须重跑**（2026-12-19 教训）：本文件是 `ai_hero_v4_hq.glb` 的快照，
主角头在 12-15（v5）/12-16（v6）两次换头后没有重导，导致 NPC 的旧头 UV
去采样新头贴图 → 满脸迷彩。脚本开头会打印源 GLB 的 md5，换头后请对照重跑。

面数配比：身体 25%，头 45%（v6 头 15.6k tris → ~7k，保住五官；全 25% 只剩 3.9k 太糊）。
"""
import hashlib
import os

import bpy

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "assets", "art", "models", "avatar", "ai_hero_v4_hq.glb")
OUT = os.path.join(ROOT, "assets", "art", "models", "npc", "npc_lod_v1.glb")

BODY_RATIO = 0.25
HEAD_RATIO = 0.45

src_md5 = hashlib.md5(open(SRC, "rb").read()).hexdigest().upper()
print(f"LOD_SRC {SRC} md5={src_md5} bytes={os.path.getsize(SRC)}")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)

arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
print(f"LOD_IMPORT bones={len(arm.data.bones)} meshes={len(meshes)} actions={len(bpy.data.actions)}")

for obj in meshes:
    before = len(obj.data.polygons)
    is_head = "head" in obj.name.lower()
    mod = obj.modifiers.new("NpcLodDecimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = HEAD_RATIO if is_head else BODY_RATIO
    mod.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    print(f"LOD_MESH {obj.name} ratio={HEAD_RATIO if is_head else BODY_RATIO} "
          f"faces {before} -> {len(obj.data.polygons)} "
          f"groups={len(obj.vertex_groups)}")

bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
for obj in meshes:
    obj.select_set(True)
bpy.context.view_layer.objects.active = arm
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.gltf(
    filepath=OUT,
    export_format="GLB",
    use_selection=True,
    export_apply=False,
    export_yup=True,
    export_animations=True,
    export_animation_mode="ACTIONS",
    export_skins=True,
    export_morph=False,
)
print(f"LOD_OK {OUT} bytes={os.path.getsize(OUT)}")

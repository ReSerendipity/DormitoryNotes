"""Inspect a downloaded FBX: objects, materials, textures, armature, actions, bounds.

Usage:
  blender -b --factory-startup --python tools/blender/inspect_fbx.py -- <fbx path>
"""
import sys
import bpy

argv = sys.argv
path = argv[argv.index("--") + 1] if "--" in argv else None
if not path:
    raise SystemExit("missing fbx path")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=path)

print("== objects ==")
for ob in bpy.data.objects:
    extra = ""
    if ob.type == "MESH":
        extra = f" verts={len(ob.data.vertices)} polys={len(ob.data.polygons)} mats={[m.name for m in ob.data.materials]}"
        extra += f" skin={'yes' if any(m.type=='ARMATURE' for m in ob.modifiers) else 'no'}"
    if ob.type == "ARMATURE":
        extra = f" bones={len(ob.data.bones)}"
    print(f"{ob.type:10s} {ob.name!r} scale={tuple(round(v,4) for v in ob.scale)}{extra}")

print("== materials ==")
for mat in bpy.data.materials:
    tex = []
    if mat.node_tree:
        for node in mat.node_tree.nodes:
            if node.type == "TEX_IMAGE" and node.image:
                tex.append((node.image.name, tuple(node.image.size), node.image.filepath))
    print(f"{mat.name!r} diffuse={tuple(round(v,3) for v in mat.diffuse_color)} textures={tex}")

print("== images ==")
for img in bpy.data.images:
    print(f"{img.name!r} size={tuple(img.size)} src={img.source} path={img.filepath!r} has_data={img.has_data}")

def count_fcurves(act):
    try:
        return len(act.fcurves)
    except AttributeError:
        n = 0
        for layer in act.layers:
            for strip in layer.strips:
                for cb in strip.channelbags:
                    n += len(cb.fcurves)
        return n


print("== actions ==")
print(f"count={len(bpy.data.actions)}")
for act in bpy.data.actions:
    print(f"{act.name!r} frames={tuple(round(v,2) for v in act.frame_range)} fcurves={count_fcurves(act)}")

print("== animation ==")
for ob in bpy.data.objects:
    ad = ob.animation_data
    if ad:
        act = ad.action.name if ad.action else None
        print(f"{ob.name!r} action={act!r} nla={len(ad.nla_tracks)}")
print(f"scene frames {bpy.context.scene.frame_start}-{bpy.context.scene.frame_end} fps={bpy.context.scene.render.fps}")

print("== nodes ==")
for mat in bpy.data.materials:
    if mat.node_tree:
        print(mat.name, [n.type for n in mat.node_tree.nodes])

print("== bounds ==")
for ob in bpy.data.objects:
    if ob.type == "MESH":
        bb = [ob.matrix_world @ __import__("mathutils").Vector(c) for c in ob.bound_box]
        xs = [v.x for v in bb]; ys = [v.y for v in bb]; zs = [v.z for v in bb]
        print(f"{ob.name!r} x=[{min(xs):.3f},{max(xs):.3f}] y=[{min(ys):.3f},{max(ys):.3f}] z=[{min(zs):.3f},{max(zs):.3f}]")

"""Zero-credit colouring pass for tuanjie_avatar_v2_walk.fbx.

Bakes an outfit palette into COLOR_0 by dominant bone + geometry position,
then renders three check views and exports a GLB with the skeleton and action.

blender -b --factory-startup --python tj_colorize.py -- <in.fbx> <out.glb> <render_dir>
"""
import sys
import os
import math
import bpy
from mathutils import Vector

argv = sys.argv
args = argv[argv.index("--") + 1:]
in_fbx, out_glb, render_dir = args[0], args[1], args[2]
os.makedirs(render_dir, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=in_fbx)

mesh_ob = next(o for o in bpy.data.objects if o.type == "MESH")
arm_ob = next(o for o in bpy.data.objects if o.type == "ARMATURE")
me = mesh_ob.data
mw = mesh_ob.matrix_world


def srgb_to_linear(c):
    if c <= 0.04045:
        return c / 12.92
    return ((c + 0.055) / 1.055) ** 2.4


def lin(rgb):
    return tuple(srgb_to_linear(v) for v in rgb)


# sRGB palette (target look)
PAL = {
    "hair":     lin((0.045, 0.045, 0.055)),
    "skin":     lin((0.800, 0.640, 0.520)),
    "shirt":    lin((0.940, 0.940, 0.925)),
    "jacket":   lin((0.640, 0.650, 0.670)),
    "navy":     lin((0.150, 0.180, 0.270)),
    "pants":    lin((0.400, 0.400, 0.420)),
    "white":    lin((0.945, 0.945, 0.935)),
    "shoe":     lin((0.930, 0.925, 0.905)),
    "backpack": lin((0.060, 0.060, 0.070)),
}

# dominant bone per vertex
gidx = {g.index: g.name for g in mesh_ob.vertex_groups}
dom = {}
for v in me.vertices:
    if not v.groups:
        dom[v.index] = ""
        continue
    best = max(v.groups, key=lambda g: g.weight)
    dom[v.index] = gidx.get(best.group, "")

# world positions
wco = [mw @ v.co for v in me.vertices]

by_bone = {}
for i, b in dom.items():
    by_bone.setdefault(b, []).append(i)

for b in sorted(by_bone, key=lambda k: -len(by_bone[k]))[:12]:
    idxs = by_bone[b]
    p = [wco[i] for i in idxs]
    print(f"BONE-DOM {b or '<none>'} n={len(idxs)} x=[{min(q.x for q in p):.3f},{max(q.x for q in p):.3f}] y=[{min(q.y for q in p):.3f},{max(q.y for q in p):.3f}] z=[{min(q.z for q in p):.3f},{max(q.z for q in p):.3f}]")

# --- adaptive thresholds ---
head_ids = by_bone.get("Head", []) + by_bone.get("Neck", [])
head_z = [wco[i].z for i in head_ids]
h_lo, h_hi = min(head_z), max(head_z)
head_y = [wco[i].y for i in head_ids]
y_mid = (min(head_y) + max(head_y)) * 0.5

torso_ids = by_bone.get("Spine2", []) + by_bone.get("Spine1", []) + by_bone.get("Spine", [])
tor_z = [wco[i].z for i in torso_ids]
t_lo, t_hi = min(tor_z), max(tor_z)

leg_ids = by_bone.get("LeftUpLeg", []) + by_bone.get("RightUpLeg", []) + by_bone.get("LeftLeg", []) + by_bone.get("RightLeg", [])
leg_xabs = [abs(wco[i].x) for i in leg_ids]
stripe_thr = max(leg_xabs) * 0.86 if leg_xabs else 0.14
leg_y = [wco[i].y for i in leg_ids]
stripe_y_mid = (min(leg_y) + max(leg_y)) * 0.5
stripe_y_band = 0.024

fore_ids = by_bone.get("LeftForeArm", []) + by_bone.get("RightForeArm", [])
fz = [wco[i].z for i in fore_ids]
fz_lo, fz_hi = (min(fz), max(fz)) if fz else (0.0, 1.0)
cuff_z = fz_lo + 0.17 * (fz_hi - fz_lo)

print(f"THRESH head z {h_lo:.3f}-{h_hi:.3f} y_mid {y_mid:.3f} | torso z {t_lo:.3f}-{t_hi:.3f} | stripe>{stripe_thr:.3f} y[{stripe_y_mid - stripe_y_band:.3f},{stripe_y_mid + stripe_y_band:.3f}] | cuff_z {cuff_z:.3f}")

ARM_BONES = {"LeftArm", "RightArm", "LeftForeArm", "RightForeArm", "LeftShoulder", "RightShoulder"}
HAND_BONES = {"LeftHand", "RightHand"}
LEG_BONES = {"LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg"}
FOOT_BONES = {"LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase"}

colors = []
for i in range(len(me.vertices)):
    b = dom.get(i, "")
    p = wco[i]
    c = PAL["jacket"]

    if b in HAND_BONES:
        c = PAL["skin"]
    elif b == "Head" or b == "Neck":
        if b == "Neck":
            c = PAL["skin"]
        else:
            # hair covers the crown and the back of the head
            if p.z > h_lo + 0.52 * (h_hi - h_lo) and p.y > y_mid - 0.35 * (h_hi - h_lo) * 0:
                c = PAL["hair"]
            elif p.y > y_mid + 0.012:
                c = PAL["hair"]
            elif p.z > h_lo + 0.70 * (h_hi - h_lo):
                c = PAL["hair"]
            else:
                c = PAL["skin"]
    elif b in FOOT_BONES:
        c = PAL["shoe"]
    elif b in LEG_BONES or b == "Hips":
        c = PAL["pants"]
        if b in LEG_BONES and abs(p.x) > stripe_thr and abs(p.y - stripe_y_mid) < stripe_y_band:
            c = PAL["white"]
    elif b in ARM_BONES:
        c = PAL["jacket"]
        if p.z < cuff_z and b in {"LeftForeArm", "RightForeArm"}:
            c = PAL["navy"]
    elif b in {"Spine", "Spine1", "Spine2"}:
        # shirt placket down the centre front
        if abs(p.x) < 0.026 and p.y < -0.01:
            c = PAL["shirt"]
        # navy collar around the neck opening
        elif p.z > t_hi - 0.045:
            c = PAL["navy"]
        else:
            c = PAL["jacket"]
    else:
        c = PAL["jacket"]

    # backpack: body behind the torso
    if 0.86 < p.z < 1.27 and p.y > 0.135:
        c = PAL["backpack"]

    colors.append((c[0], c[1], c[2], 1.0))

# write colour attribute
attr = me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="POINT")
for i, col in enumerate(colors):
    attr.data[i].color = col
me.color_attributes.active_color_index = 0
me.color_attributes.render_color_index = 0
print("COLOR-ATTR", attr.name, attr.domain, attr.data_type, len(attr.data))

# material that reads the attribute, so renders and glTF both show it
mat = me.materials[0] if me.materials else None
if mat is None:
    mat = bpy.data.materials.new("AvatarV2")
    me.materials.append(mat)
mat.use_nodes = True
nt = mat.node_tree
for n in list(nt.nodes):
    nt.nodes.remove(n)
out_n = nt.nodes.new("ShaderNodeOutputMaterial")
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
attr_n = nt.nodes.new("ShaderNodeVertexColor")
attr_n.layer_name = "Col"
nt.links.new(attr_n.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.85
bsdf.inputs["Metallic"].default_value = 0.0
nt.links.new(bsdf.outputs["BSDF"], out_n.inputs["Surface"])

# --- render three checks ---
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 24
scene.cycles.use_denoising = False
scene.render.resolution_x = 320
scene.render.resolution_y = 480
scene.render.film_transparent = False

world = bpy.data.worlds.new("W")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.57, 0.60, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.7
scene.world = world

sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", type="SUN"))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(55), 0, math.radians(35))
scene.collection.objects.link(sun)

cam_data = bpy.data.cameras.new("Cam")
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam_data.lens = 55
center = Vector((0, 0, 0.85))
dist = 3.2
views = {
    "front": (0, -1),
    "side": (1, 0),
    "back": (0, 1),
}
for name, (dx, dy) in views.items():
    cam.location = center + Vector((dx * dist, dy * dist, 0.20))
    direction = center - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(render_dir, f"v2_{name}.png")
    bpy.ops.render.render(write_still=True)
    print("RENDER", scene.render.filepath)

# --- export GLB with skin + action ---
for ob in bpy.data.objects:
    ob.select_set(ob.type in {"MESH", "ARMATURE"})
bpy.context.view_layer.objects.active = arm_ob
kw = dict(
    filepath=out_glb,
    export_format="GLB",
    export_apply=False,
    export_animations=True,
    use_selection=True,
)
try:
    kw["export_vertex_color"] = "ACTIVE"
    kw["export_all_vertex_colors"] = False
    bpy.ops.export_scene.gltf(**kw)
except TypeError as exc:
    print("EXPORT fallback:", exc)
    kw.pop("export_vertex_color", None)
    kw.pop("export_all_vertex_colors", None)
    bpy.ops.export_scene.gltf(**kw)
print("GLB written", out_glb, os.path.getsize(out_glb))

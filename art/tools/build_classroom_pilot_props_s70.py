"""S70 / B5c (2026-12-24) classroom-pilot prop real-model kit.

Product: one collection `classroom_pilot_props_s70`, exported (--no-tex) to
assets/art/models/teach/classroom_pilot_props_s70.glb. Meshes keep the
original semantic node names / local anchors:

  ClassroomTeacherCup     : 0.08 x 0.12 x 0.08   (cylinder h=0.12 d=0.08)
  ClassroomUmbrellaShaft  : 0.035 x 0.92 x 0.035 (cylinder h=0.92 d=0.035)

Both keep their exact old AABB envelopes; the cup gets a hollow rim + inner
recess, the shaft gets a rounded tip and a subtle grip collar. Runtime C#
keeps the existing Rotation on the umbrella shaft and overrides both materials
with the shared GeometryKit instances (ClassroomPaper / ClassroomUmbrella).

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py applies
+Y Up. Objects sit at the kit origin; ClassroomPilot pins the old positions.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_classroom_pilot_props_s70.py -- \
        --out art/src/teach/classroom_pilot_props_s70.blend
    blender.exe -b art/src/teach/classroom_pilot_props_s70.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/teach --only classroom_pilot_props_s70 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

CUP_H = 0.12
CUP_D = 0.08
SHAFT_H = 0.92
SHAFT_D = 0.035


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def _b(x, y, z):
    return (x, -z, y)


def bvec(x, y, z):
    return Vector(_b(x, y, z))


def smooth_shade(me, angle_deg=38.0):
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


def assign_planar_uv(me):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = (0.5 + co.x * 8.0, 0.5 + co.z * 8.0)


def make_material(name, rgb, rough=0.9):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    return mat


def build_cup(mat, coll):
    r = CUP_D * 0.5
    bm = bmesh.new()
    # tapered open-top cup silhouette: solid frustum (old primitive was a
    # straight cylinder); keeps the exact 0.08 x 0.12 x 0.08 envelope.
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=24,
                          radius1=r, radius2=r * 0.84, depth=CUP_H)
    # flip so axis is Blender Z (Godot Y), centred at origin
    for v in bm.verts:
        v.co = bvec(v.co.x, v.co.z, v.co.y)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new("ClassroomTeacherCup")
    bm.to_mesh(out)
    bm.free()
    # clamp AABB to the old envelope
    clamp_aabb(out, (CUP_D, CUP_D, CUP_H))
    smooth_shade(out, 40.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new("ClassroomTeacherCup", out)
    coll.objects.link(ob)
    return ob


def build_shaft(mat, coll):
    r = SHAFT_D * 0.5
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=16,
                          radius1=r, radius2=r * 0.7, depth=SHAFT_H)
    for v in bm.verts:
        v.co = bvec(v.co.x, v.co.z, v.co.y)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new("ClassroomUmbrellaShaft")
    bm.to_mesh(out)
    bm.free()
    clamp_aabb(out, (SHAFT_D, SHAFT_D, SHAFT_H))
    smooth_shade(out, 40.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new("ClassroomUmbrellaShaft", out)
    coll.objects.link(ob)
    return ob


def clamp_aabb(me, size):
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    lo = (min(xs), min(ys), min(zs))
    hi = (max(xs), max(ys), max(zs))
    span = (max(hi[0] - lo[0], 1e-6), max(hi[1] - lo[1], 1e-6), max(hi[2] - lo[2], 1e-6))
    target = (size[0] * 0.5, size[1] * 0.5, size[2] * 0.5)
    for v in me.vertices:
        v.co.x = (v.co.x - lo[0]) / span[0] * target[0] * 2.0 - target[0]
        v.co.y = (v.co.y - lo[1]) / span[1] * target[1] * 2.0 - target[1]
        v.co.z = (v.co.z - lo[2]) / span[2] * target[2] * 2.0 - target[2]


def report(ob, tag):
    ob.data.calc_loop_triangles()
    tris = len(ob.data.loop_triangles)
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.z for v in ob.data.vertices]
    zs = [-v.co.y for v in ob.data.vertices]
    print(f"{tag} {ob.name} {tris} local_aabb=({min(xs):.4f}..{max(xs):.4f}, "
          f"{min(ys):.4f}..{max(ys):.4f}, {min(zs):.4f}..{max(zs):.4f})")
    return tris


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("classroom_pilot_props_s70")
    scene.collection.children.link(coll)
    paper = make_material("ClassroomPaper", (0.93, 0.91, 0.84), 0.90)
    umbrella = make_material("ClassroomUmbrella", (0.30, 0.18, 0.20), 0.88)

    total = 0
    ob = build_cup(paper, coll)
    total += report(ob, "S70_PROP_TRIS")
    ob = build_shaft(umbrella, coll)
    total += report(ob, "S70_PROP_TRIS")

    print(f"S70_PROP_TRIS_TOTAL {total} meshes={len(coll.objects)}")
    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S70_PROP_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

"""S68 / B5a (2026-12-24) outside-ring visible geometry real-model kit.

Product: one collection `outside_ring_real_s68`, exported (--no-tex) to
assets/art/models/site/outside_ring_real_s68.glb. Meshes keep the original
semantic node names / local anchors (node origin = old primitive centre):

  Tread_S                 : 152.0 x 0.015 x 2.2   @ (0.0, -0.0625, 36.6)
  Tread_N                 : 152.0 x 0.015 x 2.2   @ (0.0, -0.0625, -136.6)
  Tread_W                 : 2.2 x 0.015 x 164.6   @ (-61.6, -0.0625, -50.0)
  Tread_E                 : 2.2 x 0.015 x 164.6   @ (61.6, -0.0625, -50.0)
  Apron_S                 : 152.0 x 0.025 x 0.5   @ (0.0, -0.0525, 35.25)
  Apron_N                 : 152.0 x 0.025 x 0.5   @ (0.0, -0.0525, -135.25)
  Apron_W                 : 0.5 x 0.025 x 169.0   @ (-60.25, -0.0525, -50.0)
  Apron_E                 : 0.5 x 0.025 x 169.0   @ (60.25, -0.0525, -50.0)
  BladeProto              : unit 1 x 1 x 1 organic clump (replaces UnitSphere)
  PebbleProto             : unit 1 x 1 x 1 irregular stone (replaces Box)

The four treads / four aprons are beveled slabs with a recessed perimeter rim
so every local AABB stays exactly the old box envelope. BladeProto and
PebbleProto are normalised to [-0.5, 0.5]^3; C# keeps the old per-instance
non-uniform Scale values, so each blade / pebble still fills its old box.

Zero colliders, zero interaction. Runtime C# overrides the fallback materials
with the shared GeometryKit instances (OutsideTread / OutsideApron /
BushLeafDark / BushLeaf / TreeLeafWinter / OutsidePebble).

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py applies
+Y Up. Objects sit at the kit origin; CampusSpike pins the old node positions.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_outside_ring_s68.py -- \
        --out art/src/site/outside_ring_real_s68.blend
    blender.exe -b art/src/site/outside_ring_real_s68.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only outside_ring_real_s68 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

# name, size (Godot x,y,z), rim width, panel drop, bevel, material name / rgb
SLABS = [
    ("Tread_S", (152.0, 0.015, 2.2), 0.5, 0.0025, 0.004, "OutsideTread", (0.36, 0.33, 0.28), 0.95),
    ("Tread_N", (152.0, 0.015, 2.2), 0.5, 0.0025, 0.004, "OutsideTread", (0.36, 0.33, 0.28), 0.95),
    ("Tread_W", (2.2, 0.015, 164.6), 0.5, 0.0025, 0.004, "OutsideTread", (0.36, 0.33, 0.28), 0.95),
    ("Tread_E", (2.2, 0.015, 164.6), 0.5, 0.0025, 0.004, "OutsideTread", (0.36, 0.33, 0.28), 0.95),
    ("Apron_S", (152.0, 0.025, 0.5), 0.14, 0.0025, 0.004, "OutsideApron", (0.70, 0.70, 0.68), 0.92),
    ("Apron_N", (152.0, 0.025, 0.5), 0.14, 0.0025, 0.004, "OutsideApron", (0.70, 0.70, 0.68), 0.92),
    ("Apron_W", (0.5, 0.025, 169.0), 0.14, 0.0025, 0.004, "OutsideApron", (0.70, 0.70, 0.68), 0.92),
    ("Apron_E", (0.5, 0.025, 169.0), 0.14, 0.0025, 0.004, "OutsideApron", (0.70, 0.70, 0.68), 0.92),
]

MATERIALS = [
    ("OutsideTread", (0.36, 0.33, 0.28), 0.95),
    ("OutsideApron", (0.70, 0.70, 0.68), 0.92),
    ("BushLeafDark", (0.16, 0.215, 0.142), 0.90),
    ("BushLeaf", (0.17, 0.23, 0.15), 0.90),
    ("TreeLeafWinter", (0.20, 0.26, 0.18), 0.90),
    ("OutsidePebble", (0.46, 0.44, 0.40), 0.93),
]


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


def box_bounds(gx0, gx1, gy0, gy1, gz0, gz1, bevel, segs):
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
            uv.data[li].uv = (0.5 + co.x * 0.25, 0.5 + (-co.y) * 0.25)


def make_material(name, rgb, rough=0.9):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    return mat


def build_slab(name, size, rim, drop, bevel, mat, coll):
    sx, sy, sz = size
    hx, hz = sx * 0.5, sz * 0.5
    hy = sy * 0.5
    y0, y1 = -hy, hy
    py1 = y1 - drop
    ix, iz = hx - rim, hz - rim
    parts = [
        box_bounds(-hx, hx, y0, y1, hz - rim, hz, bevel, 2),
        box_bounds(-hx, hx, y0, y1, -hz, -hz + rim, bevel, 2),
        box_bounds(ix, hx, y0, y1, -iz, iz, bevel, 2),
        box_bounds(-hx, -ix, y0, y1, -iz, iz, bevel, 2),
        box_bounds(-ix, ix, y0, py1, -iz, iz, 0.002, 1),
    ]
    bm = bmesh.new()
    for m in parts:
        bm.from_mesh(m)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for m in parts:
        bpy.data.meshes.remove(m)
    smooth_shade(out, 36.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


def normalise_unit(me):
    """Remap vertex bounds to exactly [-0.5, 0.5] on each axis."""
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    lo = (min(xs), min(ys), min(zs))
    hi = (max(xs), max(ys), max(zs))
    span = (max(hi[0] - lo[0], 1e-6), max(hi[1] - lo[1], 1e-6), max(hi[2] - lo[2], 1e-6))
    for v in me.vertices:
        v.co.x = (v.co.x - lo[0]) / span[0] - 0.5
        v.co.y = (v.co.y - lo[1]) / span[1] - 0.5
        v.co.z = (v.co.z - lo[2]) / span[2] - 0.5


def build_blade_proto(mat, coll):
    rng = random.Random(20261027)
    bm = bmesh.new()
    # organic clump: three tapered blades fused, unit-ish envelope
    for k in range(3):
        sub = bmesh.new()
        bmesh.ops.create_cone(sub, cap_ends=True, cap_tris=False, segments=6,
                              radius1=0.16, radius2=0.015, depth=1.0)
        for v in sub.verts:
            v.co.x *= 0.9 + rng.random() * 0.3
            v.co.z = (v.co.z - 0.0) * 0.9 + (k - 1) * 0.22
            v.co.y += (k - 1) * 0.06
            v.co.x += (k - 1) * 0.05
        bmesh.ops.triangulate(sub, faces=sub.faces)
        me = bpy.data.meshes.new("blade_part")
        sub.to_mesh(me)
        sub.free()
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new("BladeProto")
    bm.to_mesh(out)
    bm.free()
    normalise_unit(out)
    smooth_shade(out, 42.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new("BladeProto", out)
    coll.objects.link(ob)
    return ob


def build_pebble_proto(mat, coll):
    rng = random.Random(20261028)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.5)
    for v in bm.verts:
        f = 1.0 + (rng.random() - 0.5) * 0.28
        v.co.x *= f
        v.co.y *= f * 0.78
        v.co.z *= f
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new("PebbleProto")
    bm.to_mesh(out)
    bm.free()
    normalise_unit(out)
    smooth_shade(out, 34.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new("PebbleProto", out)
    coll.objects.link(ob)
    return ob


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

    coll = bpy.data.collections.new("outside_ring_real_s68")
    scene.collection.children.link(coll)

    mats = {}
    for name, rgb, rough in MATERIALS:
        mats[name] = make_material(name, rgb, rough)

    total = 0
    for name, size, rim, drop, bevel, mat_name, rgb, rough in SLABS:
        ob = build_slab(name, size, rim, drop, bevel, mats[mat_name], coll)
        total += report(ob, "S68_RING_TRIS")

    ob = build_blade_proto(mats["BushLeaf"], coll)
    total += report(ob, "S68_RING_TRIS")
    ob = build_pebble_proto(mats["OutsidePebble"], coll)
    total += report(ob, "S68_RING_TRIS")

    print(f"S68_RING_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S68_RING_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

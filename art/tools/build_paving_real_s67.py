"""S67 / B4e (2026-12-24) site paving / ground-patch real-model kit.

Product: one collection `paving_real_s67`, exported (--no-tex) to
assets/art/models/site/paving_real_s67.glb. Seven meshes keep the original
semantic node names / local anchors (node origin = old Box/Plane centre):

  ParkingPad                : 10.0 x 0.06 x 7.0   @ (-34.7, 0.03, -58.8)
  Path_TB2                  : 10.0 x 0.08 x 3.0   @ (-9.5, -0.01, -68.5)
  Path_TB3                  : 31.0 x 0.08 x 3.0   @ (-20.0, -0.01, -68.5)
  Surface (ParkingLot child): 32.0 x 0.10 x 26.0  @ (36.0, -0.02, -24.0)
  Vis_GateApronRoad         : 7.0 x 0.04 x 18.0   @ (0.0, 0.02, 60.0)
  Vis_GateOuterGround       : 220.0 x 0.10 x 160  @ (0.0, -0.11, 149.0)
  Vis_ForecourtSeamUnderlay : 34.0 x 0.0 x 68.0   @ (0.0, 0.009, -16.0)
                              single up-facing quad (old PlaneMesh; zero thick)

The six slabs are beveled perimeter rims (full old thickness) + a recessed
inner panel (6-20 mm drop) so every local AABB stays exactly the old box
envelope. The forecourt underlay stays a single flat quad at local y=0.

UVs on slabs are normalised 0..1 across the footprint (top/bottom) so the
existing GeometryKit.Textured Uv1Scale values keep their intended tile
densities (PathCement* 5 x 1, ParkingAsphalt 10/3 x 7/3, GateApronRoad 3.5 x 9,
GateOuterDirt 60 x 60). Zero colliders (C# keeps ParkingPad_Collider via
StaticBox); zero interaction. Runtime C# overrides the fallback materials with
the shared GeometryKit instances.

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py then
applies +Y Up. Objects sit at the kit origin; CampusSpike pins the old node
positions with AdoptKitMesh.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_paving_real_s67.py -- \
        --out art/src/site/paving_real_s67.blend
    blender.exe -b art/src/site/paving_real_s67.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only paving_real_s67 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

# name, size (Godot x,y,z), rim width, panel drop, bevel, material name / rgb
SLABS = [
    ("Path_TB2", (10.0, 0.08, 3.0), 0.16, 0.008, 0.008, "PathCement2", (0.62, 0.60, 0.56), 0.90),
    ("Path_TB3", (31.0, 0.08, 3.0), 0.16, 0.008, 0.008, "PathCement3", (0.62, 0.60, 0.56), 0.90),
    ("ParkingPad", (10.0, 0.06, 7.0), 0.18, 0.008, 0.007, "ParkingAsphalt", (0.22, 0.22, 0.24), 0.92),
    ("Surface", (32.0, 0.10, 26.0), 0.30, 0.012, 0.010, "ParkingLotAsphalt", (0.22, 0.22, 0.24), 0.92),
    ("Vis_GateApronRoad", (7.0, 0.04, 18.0), 0.14, 0.006, 0.006, "GateApronRoad", (0.30, 0.30, 0.30), 0.88),
    ("Vis_GateOuterGround", (220.0, 0.10, 160.0), 1.20, 0.020, 0.010, "GateOuterDirt", (0.34, 0.29, 0.23), 0.95),
]

SEAM_SIZE = (34.0, 68.0)  # x, z; y thickness 0 (old PlaneMesh)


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


def assign_slab_uv(me, hx, hz, half_y):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        top = abs(poly.normal.z) > 0.5
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if top:
                u = 0.5 + gx / (2.0 * hx)
                v = 0.5 + gz / (2.0 * hz)
            else:
                u = 0.5 + (gx / hx + gz / hz) * 0.25
                v = 0.5 + gy / (2.0 * half_y)
            uv.data[li].uv = (u, v)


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
        box_bounds(-ix, ix, y0, py1, -iz, iz, 0.004, 1),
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
    assign_slab_uv(out, hx, hz, hy)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


def build_seam_underlay(coll, mat):
    hx, hz = SEAM_SIZE[0] * 0.5, SEAM_SIZE[1] * 0.5
    # Blender coords, CCW viewed from +Z (normal = Godot +Y up).
    bl = [(-hx, -hz, 0.0), (hx, -hz, 0.0), (hx, hz, 0.0), (-hx, hz, 0.0)]
    me = bpy.data.meshes.new("Vis_ForecourtSeamUnderlay")
    me.from_pydata(bl, [], [(0, 1, 2, 3)])
    me.update()
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gz = co.x, -co.y
            uv.data[li].uv = (0.5 + gx / (2.0 * hx), 0.5 + gz / (2.0 * hz))
    me.materials.append(mat)
    ob = bpy.data.objects.new("Vis_ForecourtSeamUnderlay", me)
    coll.objects.link(ob)
    return ob


def report(ob, tag):
    ob.data.calc_loop_triangles()
    tris = len(ob.data.loop_triangles)
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.z for v in ob.data.vertices]   # Godot y
    zs = [-v.co.y for v in ob.data.vertices]  # Godot z
    nzs = [p.normal.z for p in ob.data.polygons]
    print(f"{tag} {ob.name} {tris} local_aabb=({min(xs):.4f}..{max(xs):.4f}, "
          f"{min(ys):.4f}..{max(ys):.4f}, {min(zs):.4f}..{max(zs):.4f}) "
          f"bnz=({min(nzs):.2f}..{max(nzs):.2f})")
    return tris


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("paving_real_s67")
    scene.collection.children.link(coll)

    total = 0
    for name, size, rim, drop, bevel, mat_name, rgb, rough in SLABS:
        mat = make_material(mat_name, rgb, rough)
        ob = build_slab(name, size, rim, drop, bevel, mat, coll)
        total += report(ob, "S67_PAVING_TRIS")

    seam_mat = make_material("ForecourtSeamUnderlay", (0.055, 0.065, 0.075), 0.96)
    ob = build_seam_underlay(coll, seam_mat)
    total += report(ob, "S67_PAVING_TRIS")

    print(f"S67_PAVING_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S67_PAVING_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

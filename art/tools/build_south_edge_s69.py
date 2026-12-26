"""S69 / B5b (2026-12-24) south boundary + dirt-band cover real-model kit.

Product: one collection `south_edge_real_s69`, exported (--no-tex) to
assets/art/models/site/south_edge_real_s69.glb. Meshes keep the original
semantic node names / local anchors (node origin = old primitive centre):

  SouthEdgeShelf      : 71.4 x 0.06 x 3.0   @ (+/-40.3, -0.1, 52.5)  (x2, same mesh)
  SouthEdgeBerm       : 71.4 x 0.75 x 2.0   @ (+/-40.3, 0.3, 52.2)   (x2, same mesh)
  Outside_S_Mesh      : 152.0 x 0.06 x 16.0 @ (0.0, -0.1, 43.0)
  Outside_N_Mesh      : 152.0 x 0.06 x 16.0 @ (0.0, -0.1, -143.0)
  Outside_W_Mesh      : 16.0 x 0.06 x 170.0 @ (-68.0, -0.1, -50.0)
  Outside_E_Mesh      : 16.0 x 0.06 x 170.0 @ (68.0, -0.1, -50.0)

The shelf / bands are beveled dirt slabs with a recessed top panel so every
local AABB stays exactly the old box envelope. The berm keeps its full 0.75 m
height but gets a rounded, slightly irregular crown (P1a reads GetAabb().Size.Y
<= 1.0 on the first SouthEdgeBerm, so the AABB must stay 0.75).

Collision is NOT baked: C# keeps the StaticBody3D + BoxShape3D of each dirt
band (AUD-607) and adds no collision for the shelf / berm.

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py applies
+Y Up. Objects sit at the kit origin; CampusSpike pins the old node positions.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_south_edge_s69.py -- \
        --out art/src/site/south_edge_real_s69.blend
    blender.exe -b art/src/site/south_edge_real_s69.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only south_edge_real_s69 --no-tex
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

# name, size (Godot x,y,z), rim width, panel drop, bevel
SLABS = [
    ("SouthEdgeShelf", (71.4, 0.06, 3.0), 0.30, 0.006, 0.006),
    ("Outside_S_Mesh", (152.0, 0.06, 16.0), 0.60, 0.008, 0.006),
    ("Outside_N_Mesh", (152.0, 0.06, 16.0), 0.60, 0.008, 0.006),
    ("Outside_W_Mesh", (16.0, 0.06, 170.0), 0.60, 0.008, 0.006),
    ("Outside_E_Mesh", (16.0, 0.06, 170.0), 0.60, 0.008, 0.006),
]

BERM_SIZE = (71.4, 0.75, 2.0)


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def _b(x, y, z):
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


def build_berm(mat, coll):
    sx, sy, sz = BERM_SIZE
    hx, hz = sx * 0.5, sz * 0.5
    hy = sy * 0.5
    rng = random.Random(20261029)
    bm = bmesh.new()
    # low irregular mound: grid over footprint, crown falls off toward edges
    nx, nz = 24, 8
    grid = {}
    for i in range(nx + 1):
        for j in range(nz + 1):
            u = i / nx
            v = j / nz
            gx = -hx + u * sx
            gz = -hz + v * sz
            edge = min(u, 1.0 - u) * 2.0
            crown = max(0.0, 1.0 - (abs(gz) / hz) ** 2)
            gy = -hy + sy * (0.35 + 0.65 * crown) * (0.9 + rng.random() * 0.1)
            grid[(i, j)] = bm.verts.new(bvec(gx, gy, gz))
    bm.verts.ensure_lookup_table()
    for i in range(nx):
        for j in range(nz):
            bm.faces.new((grid[(i, j)], grid[(i + 1, j)],
                          grid[(i + 1, j + 1)], grid[(i, j + 1)]))
    # skirt down to the base rectangle
    base = [bm.verts.new(bvec(-hx, -hy, -hz)), bm.verts.new(bvec(hx, -hy, -hz)),
            bm.verts.new(bvec(hx, -hy, hz)), bm.verts.new(bvec(-hx, -hy, hz))]
    for j in range(nz):
        bm.faces.new((grid[(0, j)], base[0], base[1], grid[(0, j + 1)]))
        bm.faces.new((grid[(nx, j)], base[1], base[0], grid[(nx, j + 1)]))
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new("SouthEdgeBerm")
    bm.to_mesh(out)
    bm.free()
    # clamp crown so AABB Y stays exactly sy
    ys = [v.co.z for v in out.vertices]
    lo, hi = min(ys), max(ys)
    if hi - lo > 1e-6:
        scale = sy / (hi - lo)
        for v in out.vertices:
            v.co.z = (v.co.z - lo) * scale - hy
    smooth_shade(out, 40.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new("SouthEdgeBerm", out)
    coll.objects.link(ob)
    return ob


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

    coll = bpy.data.collections.new("south_edge_real_s69")
    scene.collection.children.link(coll)
    mat = make_material("OutsideDirt", (0.34, 0.29, 0.23), 0.95)

    total = 0
    for name, size, rim, drop, bevel in SLABS:
        ob = build_slab(name, size, rim, drop, bevel, mat, coll)
        total += report(ob, "S69_EDGE_TRIS")
    ob = build_berm(mat, coll)
    total += report(ob, "S69_EDGE_TRIS")

    print(f"S69_EDGE_TRIS_TOTAL {total} meshes={len(coll.objects)}")
    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S69_EDGE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

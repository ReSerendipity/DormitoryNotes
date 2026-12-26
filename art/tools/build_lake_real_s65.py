"""S65 / B4c (2026-12-24) lake water + stepping stones + reeds real-model kit.

Product: one collection `lake_real_s65`, exported (--no-tex) to
assets/art/models/site/lake_real_s65.glb. 22 meshes keep the original semantic
node names / local anchors (mesh-local geometry, node origin = old anchor):

  WaterSurface : diameter 28.0 (r14), height 0.10  -> local AABB 28 x 0.10 x 28
  Rock_0/1/2   : old SpherePart ellipsoids
                 Rock_0 scale (1.10,0.60,1.00) -> local AABB 1.10 x 0.60 x 1.00
                 Rock_1 scale (0.95,0.60,0.90) -> local AABB 0.95 x 0.60 x 0.90
                 Rock_2 scale (0.80,0.60,0.80) -> local AABB 0.80 x 0.60 x 0.80
  Reed_<i>_<j> : 6 clusters x 3 stalks (i=0..5, j=0..2). Height h =
                 0.95 + ((i+j)%3)*0.22; old stalk radius 0.025; bottom y =
                 -h/2, top y = +h/2. New stalks taper + carry 3 blades + a
                 cattail seed head (blade reach <= ~0.08 m, intentional
                 silhouette upgrade; height / anchor / base radius unchanged).

Zero colliders, zero interaction. Runtime C# overrides the fallback materials
with the shared GeometryKit LakeWater / LakeRock / ReedGreen instances
(`MaterialOverride`; P1a reads the WaterSurface override for UV drift/tint).

UVs: water top/bottom use a planar circle 0..1 across the 28 m diameter
(GeometryKit.Textured(LakeWater, Water, (7,7,1)) -> 4 m per tile, matching the
surface def); side walls / reeds / stones use cylindrical coordinates.

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py then
applies +Y Up. Objects sit at the kit origin; CampusSpike pins the exact old
node positions with AdoptKitMesh.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_lake_real_s65.py -- \
        --out art/src/site/lake_real_s65.blend
    blender.exe -b art/src/site/lake_real_s65.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only lake_real_s65 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

WATER_R = 14.0
WATER_HALF_H = 0.05
WATER_SIDES = 96

ROCKS = [
    ("Rock_0", (0.55, 0.30, 0.50), 11.0),
    ("Rock_1", (0.475, 0.30, 0.45), 23.0),
    ("Rock_2", (0.40, 0.30, 0.40), 37.0),
]

REED_ANGLES = [150.0 + i * 36.0 for i in range(6)]
REED_RADIUS = 17.4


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


def mesh_from_pydata(name, verts_godot, faces):
    me = bpy.data.meshes.new(name)
    me.from_pydata([_b(*v) for v in verts_godot], [], faces)
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    return me


def lathe_y(profile, sides):
    """Revolve a (r, y) profile about the Godot Y axis. r==0 collapses to one vertex."""
    verts = []
    faces = []
    rings = []
    for (r, y) in profile:
        if r <= 1e-7:
            rings.append([len(verts)])
            verts.append((0.0, y, 0.0))
        else:
            ring = []
            for j in range(sides):
                th = 2.0 * math.pi * j / sides
                ring.append(len(verts))
                verts.append((r * math.cos(th), y, r * math.sin(th)))
            rings.append(ring)
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        if len(a) > 1 and len(b) > 1:
            for j in range(sides):
                j2 = (j + 1) % sides
                faces.append((a[j], a[j2], b[j2], b[j]))
        elif len(a) > 1 and len(b) == 1:
            for j in range(sides):
                j2 = (j + 1) % sides
                faces.append((a[j], a[j2], b[0]))
        elif len(a) == 1 and len(b) > 1:
            for j in range(sides):
                j2 = (j + 1) % sides
                faces.append((a[0], b[j], b[j2]))
    return verts, faces


def smooth_shade(me, angle_deg=46.0):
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


def make_material(name, rgb, rough=0.85, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


def assign_cyl_uv(me, radius, half_h):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            u = math.atan2(gz, gx) / (2.0 * math.pi) + 0.5
            v = (gy + half_h) / (2.0 * half_h)
            uv.data[li].uv = (u, v)


def assign_water_uv(me):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    inv = 1.0 / (2.0 * WATER_R)
    for poly in me.polygons:
        if abs(poly.normal.z) > 0.6:  # up/down faces (Blender Z == Godot Y)
            for li in poly.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                gx, gz = co.x, -co.y
                uv.data[li].uv = (0.5 + gx * inv, 0.5 + gz * inv)
        else:
            for li in poly.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                gx, gy, gz = co.x, co.z, -co.y
                uv.data[li].uv = (math.atan2(gz, gx) / (2.0 * math.pi) + 0.5,
                                  (gy + WATER_HALF_H) / (2.0 * WATER_HALF_H))


def build_water(coll, mat):
    r = WATER_R
    hh = WATER_HALF_H
    prof = [
        (0.0, -hh), (r - 0.08, -hh), (r, -hh + 0.008),
        (r, hh - 0.008), (r - 0.08, hh), (0.0, hh),
    ]
    verts, faces = lathe_y(prof, WATER_SIDES)
    me = mesh_from_pydata("WaterSurface", verts, faces)
    assign_water_uv(me)
    smooth_shade(me, 30.0)
    me.materials.append(mat)
    ob = bpy.data.objects.new("WaterSurface", me)
    coll.objects.link(ob)
    return ob


def build_rock(name, half_extents, seed, coll, mat):
    hx, hy, hz = half_extents
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    bm.verts.index_update()
    dirs = [(v.co.x, v.co.y, v.co.z) for v in bm.verts]
    faces = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()

    p0 = seed * 0.71
    pts = []
    for (ux, uy, uz) in dirs:
        # Treat icosphere axes as Godot (x, y-up, z) directions.
        f = (1.0
             + 0.14 * math.sin(ux * 2.9 + p0)
             + 0.11 * math.sin(uz * 3.3 + p0 * 1.7)
             + 0.09 * math.sin(uy * 3.7 + p0 * 2.3)
             + 0.05 * math.sin((ux + uz) * 6.1 + p0 * 0.6)
             + 0.035 * math.sin((ux - uz) * 9.3 + uy * 4.1 + p0))
        pts.append((ux * f, uy * f, uz * f))

    # Normalize each axis to the exact old ellipsoid half extents so the local
    # AABB is bit-for-bit the old UnitSphere-scaled envelope.
    for axis, half in enumerate((hx, hy, hz)):
        lo = min(p[axis] for p in pts)
        hi = max(p[axis] for p in pts)
        mid = 0.5 * (lo + hi)
        span = hi - lo
        k = (2.0 * half) / span if span > 1e-9 else 1.0
        updated = []
        for p in pts:
            q = list(p)
            q[axis] = (q[axis] - mid) * k
            updated.append(tuple(q))
        pts = updated

    me = mesh_from_pydata(name, pts, faces)
    # Spherical UVs (only a fallback; runtime uses shared Solid LakeRock).
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            uv.data[li].uv = (math.atan2(gz, gx) / (2.0 * math.pi) + 0.5,
                              max(0.0, min(1.0, gy / (2.0 * hy) + 0.5)))
    smooth_shade(me, 52.0)
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


def add_tube(verts, faces, path, sides=6):
    """Append a closed tapered tube along a list of (center, radius) rings."""
    rings = []
    for idx, (center, radius) in enumerate(path):
        cx, cy, cz = center
        if idx == 0:
            tangent = Vector(path[1][0]) - Vector(path[0][0])
        elif idx == len(path) - 1:
            tangent = Vector(path[-1][0]) - Vector(path[-2][0])
        else:
            tangent = Vector(path[idx + 1][0]) - Vector(path[idx - 1][0])
        if tangent.length < 1e-8:
            tangent = Vector((0, 1, 0))
        tangent.normalize()
        ref = Vector((1, 0, 0)) if abs(tangent.x) < 0.9 else Vector((0, 0, 1))
        e1 = tangent.cross(ref).normalized()
        e2 = tangent.cross(e1).normalized()
        ring = []
        for j in range(sides):
            a = 2.0 * math.pi * j / sides
            p = Vector((cx, cy, cz)) + e1 * (math.cos(a) * radius) + e2 * (math.sin(a) * radius)
            ring.append(len(verts))
            verts.append((p.x, p.y, p.z))
        rings.append(ring)
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        for j in range(sides):
            j2 = (j + 1) % sides
            faces.append((a[j], a[j2], b[j2], b[j]))
    # caps
    a0, a1 = rings[0], rings[-1]
    faces.append(tuple(reversed(a0)))
    faces.append(tuple(a1))


def add_blade(verts, faces, base, angle, rise, reach, width, thick):
    """A curved, tapering, diamond-section leaf blade in Godot coordinates."""
    cx, cy, cz = base
    ca, sa = math.cos(angle), math.sin(angle)
    samp = 4
    rings = []
    for k in range(samp):
        t = k / (samp - 1)
        rad = 0.012 + (reach - 0.012) * (t ** 0.85)
        y = cy + rise * (t ** 0.92)
        cx_k = cx + ca * rad
        cz_k = cz + sa * rad
        w = max(0.0015, width * (1.0 - 0.88 * t))
        th = max(0.0008, thick * (1.0 - 0.75 * t))
        # width runs horizontal perpendicular to the radial direction
        sx, sz = -sa, ca
        ring = []
        for (du, dv) in ((1, 0), (0, 1), (-1, 0), (0, -1)):
            p = (cx_k + sx * w * du, y + th * dv, cz_k + sz * w * du)
            ring.append(len(verts))
            verts.append(p)
        rings.append(ring)
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        for j in range(4):
            j2 = (j + 1) % 4
            faces.append((a[j], a[j2], b[j2], b[j]))
    faces.append(tuple(reversed(rings[0])))
    faces.append(tuple(rings[-1]))


def build_reed(name, h, seed, coll, mat):
    verts = []
    faces = []
    half = h * 0.5
    # Main stalk: old bottom radius 0.025, tapered tip at the exact top y=+h/2.
    stalk = [
        ((0.0, -half, 0.0), 0.025),
        ((0.0, -half + 0.22 * h, 0.0), 0.023),
        ((0.0, -half + 0.52 * h, 0.0), 0.019),
        ((0.0, -half + 0.80 * h, 0.0), 0.015),
        ((0.0, half - 0.005, 0.0), 0.011),
        ((0.0, half, 0.0), 0.004),
    ]
    add_tube(verts, faces, stalk, sides=8)

    # Cattail seed head around 0.70..0.88 of the height.
    yc = -half + 0.79 * h
    seed_path = [
        ((0.0, yc - 0.10 * h, 0.0), 0.013),
        ((0.0, yc - 0.08 * h, 0.0), 0.020),
        ((0.0, yc, 0.0), 0.022),
        ((0.0, yc + 0.05 * h, 0.0), 0.020),
        ((0.0, yc + 0.075 * h, 0.0), 0.014),
        ((0.0, yc + 0.09 * h, 0.0), 0.008),
    ]
    add_tube(verts, faces, seed_path, sides=8)

    # Three blades fanning out (stay below the top; max reach kept <= ~0.08).
    base_ang = seed * 1.37
    blades = [
        (-0.28 * h, base_ang + 0.0, 0.38 * h, 0.072, 0.014),
        (-0.06 * h, base_ang + 2.15, 0.34 * h, 0.060, 0.013),
        (0.14 * h, base_ang + 4.25, 0.30 * h, 0.078, 0.012),
    ]
    for (y0, ang, rise, reach, width) in blades:
        add_blade(verts, faces, (0.0, y0, 0.0), ang, rise, reach, width, 0.0035)

    me = mesh_from_pydata(name, verts, faces)
    assign_cyl_uv(me, 0.08, half)
    smooth_shade(me, 50.0)
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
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

    coll = bpy.data.collections.new("lake_real_s65")
    scene.collection.children.link(coll)

    mat_water = make_material("LakeWater", (0.16, 0.27, 0.31), rough=0.22)
    mat_rock = make_material("LakeRock", (0.32, 0.32, 0.34), rough=0.88)
    mat_reed = make_material("ReedGreen", (0.30, 0.36, 0.22), rough=0.85)

    total = 0
    ob = build_water(coll, mat_water)
    total += report(ob, "S65_LAKE_TRIS")

    for name, half_extents, seed in ROCKS:
        ob = build_rock(name, half_extents, seed, coll, mat_rock)
        total += report(ob, "S65_LAKE_TRIS")

    for i in range(6):
        ang = math.radians(REED_ANGLES[i])
        base_x = math.cos(ang) * REED_RADIUS
        base_z = -math.sin(ang) * REED_RADIUS
        for j in range(3):
            h = 0.95 + ((i + j) % 3) * 0.22
            name = f"Reed_{i}_{j}"
            # Anchor offset is carried by C# (old cylinder centre = base +
            # (j*0.14-0.14, h/2, -((j%2)*0.12-0.06))); geometry is mesh-local.
            ob = build_reed(name, h, i * 3 + j, coll, mat_reed)
            total += report(ob, "S65_LAKE_TRIS")

    print(f"S65_LAKE_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S65_LAKE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

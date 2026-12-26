"""S66 / B4d (2026-12-24) south gate post / name pylon / lamp head real-model kit.

Product: one collection `south_gate_real_s66`, exported (--no-tex) to
assets/art/models/site/south_gate_real_s66.glb. Three meshes keep the original
semantic node names / local anchors (node origin = old BoxMesh centre):

  SouthGate_PostL      : old Box 0.82 x 3.30 x 0.82 @ (-8.0, 1.65, 1.5)
                         -> local AABB x/z +/-0.41, y +/-1.65
                         dressed-stone shaft: beveled blocks + recessed joints
  SouthGate_NamePylon  : old Box 1.70 x 4.90 x 1.70 @ (6.20, 2.45, 0)
                         -> local AABB x/z +/-0.85, y +/-2.45
                         stone monolith with beveled arris + raised front/back
                         border frame (front recess 1 cm; Label3D stays in front)
  SouthGate_PostL_Lamp : old Box 0.46 x 0.12 x 0.46 @ (-8.0, 3.60, 1.5)
                         -> local AABB x/z +/-0.23, y +/-0.06
                         lantern head (rim + tapered body + lid), single slot

Existing S29 stone caps/bases (site_south_gate_stone.glb) and the S28 iron
panel are untouched. Zero colliders (C# keeps SouthGate_PostL_Collider /
SouthGate_NamePylon_Collider via StaticBox); zero interaction. Runtime C#
overrides the fallback materials with the shared GeometryKit
SouthGatePostStoneSmooth / SouthGateGraniteSmooth / GatePostLampGlow instances
(the lamp keeps layer 32 + CastShadow Off; P1a 4227 reads its MaterialOverride).

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py then
applies +Y Up. Objects sit at the kit origin; CampusSpike pins the old node
positions with AdoptKitMesh.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_south_gate_real_s66.py -- \
        --out art/src/site/south_gate_real_s66.blend
    blender.exe -b art/src/site/south_gate_real_s66.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only south_gate_real_s66 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

UV_WORLD_SCALE = 1.0 / 0.55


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


def box_bounds(gx0, gx1, gy0, gy1, gz0, gz1, bevel=0.008, segs=2):
    """Axis-aligned Godot box (extents in Godot local coords) -> Blender mesh."""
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


def tapered_box(x0b, x1b, z0b, z1b, x0t, x1t, z0t, z1t, y0, y1, bevel=0.006):
    """Frustum box: bottom rectangle at y0, top rectangle at y1 (Godot coords)."""
    bm = bmesh.new()
    pts = [
        (x0b, y0, z0b), (x1b, y0, z0b), (x1b, y0, z1b), (x0b, y0, z1b),
        (x0t, y1, z0t), (x1t, y1, z0t), (x1t, y1, z1t), (x0t, y1, z1t),
    ]
    vs = [bm.verts.new(bvec(*p)) for p in pts]
    for quad in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1),
                 (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)):
        bm.faces.new([vs[i] for i in quad])
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bevel_bm(bm, bevel, 2)
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me)
    bm.free()
    return me


def smooth_shade(me, angle_deg=40.0):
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


def assign_box_uv_meters(me):
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        n = poly.normal
        ngx, ngy, ngz = abs(n.x), abs(n.z), abs(n.y)
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if ngx >= ngy and ngx >= ngz:
                u, v = gz, gy
            elif ngy >= ngx and ngy >= ngz:
                u, v = gx, gz
            else:
                u, v = gx, gy
            uv.data[li].uv = (u * UV_WORLD_SCALE, v * UV_WORLD_SCALE)


def assemble(name, parts, mat, coll, bevel_angle=40.0):
    bm = bmesh.new()
    for m in parts:
        bm.from_mesh(m)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    for m in parts:
        bpy.data.meshes.remove(m)
    smooth_shade(out, bevel_angle)
    assign_box_uv_meters(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
    coll.objects.link(ob)
    return ob


def make_material(name, rgb, rough=0.85, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


def build_post_l(coll, mat):
    """Dressed stone shaft: 5 beveled blocks + 4 recessed joint cores."""
    parts = []
    hx = 0.41
    segments = [(-1.65, -0.95), (-0.91, -0.25), (-0.21, 0.45),
                (0.49, 1.15), (1.19, 1.65)]
    for (y0, y1) in segments:
        parts.append(box_bounds(-hx, hx, y0, y1, -hx, hx, bevel=0.022, segs=2))
    for k in range(len(segments) - 1):
        y0 = segments[k][1]
        y1 = segments[k + 1][0]
        jx = hx - 0.020
        parts.append(box_bounds(-jx, jx, y0, y1, -jx, jx, bevel=0.004, segs=1))
    return assemble("SouthGate_PostL", parts, mat, coll, 38.0)


def build_name_pylon(coll, mat):
    parts = []
    hx = 0.85
    hz = 0.84          # core depth; raised frame reaches the exact old 0.85
    hy = 2.45
    parts.append(box_bounds(-hx, hx, -hy, hy, -hz, hz, bevel=0.040, segs=2))
    fw = 0.16          # border frame width
    ft = 0.010         # frame thickness (0.84 -> 0.85)
    for sgn in (1.0, -1.0):
        z0 = hz if sgn > 0 else -hz - ft
        z1 = hz + ft if sgn > 0 else -hz
        # top/bottom bars span the full width; side bars fit between them
        parts.append(box_bounds(-hx, hx, hy - fw, hy, z0, z1, bevel=0.006, segs=1))
        parts.append(box_bounds(-hx, hx, -hy, -hy + fw, z0, z1, bevel=0.006, segs=1))
        parts.append(box_bounds(-hx, -hx + fw, -hy + fw, hy - fw, z0, z1,
                                bevel=0.006, segs=1))
        parts.append(box_bounds(hx - fw, hx, -hy + fw, hy - fw, z0, z1,
                                bevel=0.006, segs=1))
    return assemble("SouthGate_NamePylon", parts, mat, coll, 38.0)


def build_lamp(coll, mat):
    """Lantern head within the old 0.46 x 0.12 x 0.46 envelope."""
    parts = []
    # bottom rim plate (-0.06..-0.04)
    parts.append(box_bounds(-0.23, 0.23, -0.06, -0.04, -0.23, 0.23,
                            bevel=0.008, segs=2))
    # tapered glowing body (-0.04..0.04)
    parts.append(tapered_box(-0.185, 0.185, -0.185, 0.185,
                             0.212, 0.212, -0.212, 0.212,
                             -0.04, 0.04, bevel=0.008))
    # top lid (0.04..0.06)
    parts.append(box_bounds(-0.23, 0.23, 0.04, 0.06, -0.23, 0.23,
                            bevel=0.008, segs=2))
    return assemble("SouthGate_PostL_Lamp", parts, mat, coll, 42.0)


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

    coll = bpy.data.collections.new("south_gate_real_s66")
    scene.collection.children.link(coll)

    mat_post = make_material("SouthGatePostStoneSmooth", (0.45, 0.46, 0.47), rough=0.94)
    mat_pylon = make_material("SouthGateGraniteSmooth", (0.47, 0.48, 0.49), rough=0.92)
    mat_lamp = make_material("GatePostLampGlow", (1.0, 0.886, 0.682), rough=0.5)

    total = 0
    total += report(build_post_l(coll, mat_post), "S66_SOUTHGATE_TRIS")
    total += report(build_name_pylon(coll, mat_pylon), "S66_SOUTHGATE_TRIS")
    total += report(build_lamp(coll, mat_lamp), "S66_SOUTHGATE_TRIS")
    print(f"S66_SOUTHGATE_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S66_SOUTHGATE_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

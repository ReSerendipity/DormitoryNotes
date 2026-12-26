"""S71 / B5e (2026-12-24) wing night-glow pane real-model kit.

Product: one collection `wing_glow_pane_s71`, exported (--no-tex) to
assets/art/models/teach/wing_glow_pane_s71.glb. Single mesh `WGlowTPane`
(1.26 x 0.012 x 1.36 Godot units) replaces the nine per-pane BoxMesh
primitives `WGlowT_W0..W8` in BuildTeachingFacadeProps.

The pane keeps its exact old box envelope; the face gets a shallow recessed
panel + 2 mm bevel so it reads as a glazed light panel rather than a raw box.
Runtime C# keeps the node names WGlowT_W*, the parent group, the shared
WindowGlow material and the DayNightLighting / VisualMeshBatcher prefix rules
unchanged. Zero colliders, zero interaction.

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py applies
+Y Up.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_wing_glow_pane_s71.py -- \
        --out art/src/teach/wing_glow_pane_s71.blend
    blender.exe -b art/src/teach/wing_glow_pane_s71.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/teach --only wing_glow_pane_s71 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

PANE = (1.26, 0.012, 1.36)  # Godot x, y, z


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
            uv.data[li].uv = (0.5 + co.x * 0.4, 0.5 + (-co.y) * 0.4)


def make_material(name, rgb, rough=0.9):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    return mat


def build_pane(mat, coll):
    sx, sy, sz = PANE
    hx, hz, hy = sx * 0.5, sz * 0.5, sy * 0.5
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        c = v.co
        v.co = bvec((c.x + 0.5) * sx - hx, (c.y + 0.5) * sy - hy,
                    (c.z + 0.5) * sz - hz)
    bevel_bm(bm, 0.002, 1)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new("WGlowTPane")
    bm.to_mesh(out)
    bm.free()
    smooth_shade(out, 30.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new("WGlowTPane", out)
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

    coll = bpy.data.collections.new("wing_glow_pane_s71")
    scene.collection.children.link(coll)
    mat = make_material("WindowGlowLit", (1.0, 0.93, 0.78), 0.55)

    total = report(build_pane(mat, coll), "S71_GLOW_TRIS")
    print(f"S71_GLOW_TRIS_TOTAL {total} meshes={len(coll.objects)}")
    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S71_GLOW_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

"""S72 / B6 (2026-12-24) facade leftover real-model kit.

Product: one collection `facade_residual_s72`, exported (--no-tex) to
assets/art/models/teach/facade_residual_s72.glb. Three meshes:

  * GlowPaneTeach (1.74 x 1.44 x 0.012 Godot units) replaces the main-block
    night-glow panes WGlowT_0..13 and the dusk subset DuskPane_<i>.
  * GlowPaneDorm (1.42 x 1.26 x 0.012 Godot units) replaces WGlowD_0/1.
  * Canteen_RoofTrim (15.6 x 0.6 x 11.6 Godot units) replaces the code box
    Canteen_RoofTrim.

Each mesh keeps its exact old box envelope; faces get a shallow bevel so they
read as modelled panels rather than raw boxes. Runtime C# keeps node names,
parents, shared materials and the DayNightLighting / VisualMeshBatcher prefix
rules unchanged. Zero colliders, zero interaction.

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py applies
+Y Up.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_facade_residual_s72.py -- \
        --out art/src/teach/facade_residual_s72.blend
    blender.exe -b art/src/teach/facade_residual_s72.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/teach --only facade_residual_s72 --no-tex
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

PANES = {
    "GlowPaneTeach": (1.74, 1.44, 0.012),
    "GlowPaneDorm": (1.42, 1.26, 0.012),
}
TRIM = (15.6, 0.6, 11.6)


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


def build_box(mat, coll, name, dims, bevel):
    sx, sy, sz = dims
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        c = v.co
        v.co = bvec(c.x * sx, c.y * sy, c.z * sz)
    bevel_bm(bm, bevel, 1)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    out = bpy.data.meshes.new(name)
    bm.to_mesh(out)
    bm.free()
    smooth_shade(out, 30.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new(name, out)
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

    coll = bpy.data.collections.new("facade_residual_s72")
    scene.collection.children.link(coll)

    mat_teach = make_material("WindowGlowLit", (1.0, 0.93, 0.78), 0.55)
    mat_dorm = make_material("WindowGlowDorm", (1.0, 0.86, 0.66), 0.55)
    mat_trim = make_material("RoofTrim", (0.54, 0.50, 0.45), 0.92)

    total = 0
    total += report(build_box(mat_teach, coll, "GlowPaneTeach",
                              PANES["GlowPaneTeach"], 0.002), "S72_GLOW_TRIS")
    total += report(build_box(mat_dorm, coll, "GlowPaneDorm",
                              PANES["GlowPaneDorm"], 0.002), "S72_GLOW_TRIS")
    total += report(build_box(mat_trim, coll, "Canteen_RoofTrim", TRIM, 0.012),
                    "S72_TRIM_TRIS")
    print(f"S72_TOTAL_TRIS {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S72_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

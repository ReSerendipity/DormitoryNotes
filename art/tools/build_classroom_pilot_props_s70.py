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


def lathe_bm(profile, segments):
    """Solid of revolution around the Godot Y axis (Blender Z).

    profile: list of (radius, godot_y) from one axial pole to the other; a radius
    <= 1e-6 becomes a single pole vertex. Produces a closed manifold surface.
    """
    bm = bmesh.new()
    rings = []
    for r, gy in profile:
        if r <= 1e-6:
            rings.append(([bm.verts.new((0.0, 0.0, gy))], True))
        else:
            vs = []
            for i in range(segments):
                th = 2.0 * math.pi * i / segments
                # Godot (r cos, gy, r sin) -> Blender (r cos, -r sin, gy)
                vs.append(bm.verts.new((r * math.cos(th), -r * math.sin(th), gy)))
            rings.append((vs, False))
    for k in range(len(rings) - 1):
        a, apole = rings[k]
        b, bpole = rings[k + 1]
        if apole and bpole:
            continue
        if apole:
            p = a[0]
            for i in range(segments):
                bm.faces.new((p, b[i], b[(i + 1) % segments]))
        elif bpole:
            p = b[0]
            for i in range(segments):
                bm.faces.new((a[i], a[(i + 1) % segments], p))
        else:
            for i in range(segments):
                j = (i + 1) % segments
                bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    return bm


def mesh_from_bm(bm, name):
    me = bpy.data.meshes.new(name)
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
            uv.data[li].uv = (0.5 + co.x * 8.0, 0.5 + co.z * 8.0)


def make_material(name, rgb, rough=0.9):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    return mat


# V5b：微锥实心杯 -> 带卷边杯口 + 内壁 + 内收底足的空心杯（旋成体）。
# 轮廓 (r, godot_y)：底心 -> 底面 -> 底足外扩 -> 外壁微锥 -> 杯口外沿 ->
# 卷边翻卷 -> 内唇 -> 内壁 -> 内底角 -> 内底心。最大半径 0.040、y +-0.060。
CUP_PROFILE = [
    (0.000, -0.060),
    (0.026, -0.060),
    (0.033, -0.046),
    (0.039, -0.010),
    (0.040, 0.035),
    (0.040, 0.053),
    (0.034, 0.060),
    (0.029, 0.048),
    (0.023, -0.010),
    (0.000, -0.052),
]
CUP_SEGMENTS = 20


def build_cup(mat, coll):
    out = mesh_from_bm(lathe_bm(CUP_PROFILE, CUP_SEGMENTS), "ClassroomTeacherCup")
    # clamp AABB to the old envelope（旋成体已按包络建模，此处仅消除浮点尾差）
    clamp_aabb(out, (CUP_D, CUP_D, CUP_H))
    smooth_shade(out, 40.0)
    assign_planar_uv(out)
    out.materials.append(mat)
    ob = bpy.data.objects.new("ClassroomTeacherCup", out)
    coll.objects.link(ob)
    return ob


# V5b：微锥杆 -> 底托（外扩箍）+ 杆身 + 防滑握把锥套 + 伞尖（收分尖顶）。
# 轮廓 (r, godot_y)：底心 -> 底托外沿 -> 杆身 -> 握把锥套 -> 杆身上段 ->
# 伞尖底座 -> 伞尖。最大半径 0.0175、y +-0.460。
SHAFT_PROFILE = [
    (0.0000, -0.460),
    (0.0145, -0.460),
    (0.0175, -0.435),
    (0.0125, -0.400),
    (0.0125, -0.250),
    (0.0175, -0.190),
    (0.0130, -0.150),
    (0.0120, 0.050),
    (0.0080, 0.380),
    (0.0000, 0.460),
]
SHAFT_SEGMENTS = 14


def build_shaft(mat, coll):
    out = mesh_from_bm(lathe_bm(SHAFT_PROFILE, SHAFT_SEGMENTS), "ClassroomUmbrellaShaft")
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

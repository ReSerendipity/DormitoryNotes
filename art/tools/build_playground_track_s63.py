"""S63 / B4a (2026-12-23) playground track + field (17 visible code boxes) real-model kit.
V3c (2026-12-25): vertex-colour zones + painted markings.

Product: one collection `playground_track_s63`, exported (--no-tex) to
assets/art/models/site/playground_track_s63.glb. 17 meshes with the original
semantic names / anchors:

  Track_North / Track_South : 18 x 0.08 x 3.6  @ (0, 0.02, +/-13)
  Track_West  / Track_East  : 3.6 x 0.08 x 14  @ (-/+15, 0.02, 0)
  Field                    : 26.4 x 0.08 x 22.4 @ (0, 0.03, 0)
  TrackArc_<c>_<s> (x12)   : 3.6 x 0.08 x 3.1 local @ (6, 0.02, 0) under pivot
                              TrackArcP_<c>_<s> at (+/-9, 0, +/-7), yaw -angle,
                              angles [105,135,165]/[15,45,75]/[195,225,255]/[285,315,345]

Every slab keeps the EXACT old envelope (rim at the extremes, recessed inner
panel).  V3c adds, still inside the old boxes:
  * COLOR_0 vertex-colour zones (runtime material is a white-base shared Solid
    with VertexColorUseAsAlbedo, so red lanes / green turf / white paint all come
    from the baked colours);
  * 4 lanes per straight + 5 white lane/edge lines, alternate lane shading;
  * white finish lines on the two long straights;
  * full pitch markings on the field (touchlines, halfway line, centre circle +
    spot, penalty/goal areas, penalty spots, corner arcs) and mowing stripes.

Zero colliders, zero interaction, same node/mesh names, same surfaces.

Coordinate convention: Godot (x,y,z) -> Blender (x,-z,y); export_kit.py then
applies +Y Up. Object yaw about Godot +Y == Blender rotation about +Z.

Usage (Blender 5.3):
    blender.exe -b --factory-startup -P art/tools/build_playground_track_s63.py -- \
        --out art/src/site/playground_track_s63.blend
    blender.exe -b art/src/site/playground_track_s63.blend -P art/tools/export_kit.py -- \
        --out assets/art/models/site --only playground_track_s63 --no-tex \
        --vertex-color-mode ACTIVE

NOTE (V3c): COLOR_0 must be exported with ACTIVE — Blender 5.3's MATERIAL mode
writes an all-white COLOR_0 for Color Attribute nodes, and the runtime material
is white-based, so the track/turf would turn white. export_kit.py's default
AUTO now forces ACTIVE whenever the target includes playground_track_s63;
passing --vertex-color-mode ACTIVE explicitly as above keeps it fool-proof.
"""
from __future__ import annotations

import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

# Original anchors (Playground-local, metres)
STRAIGHTS = [
    ("Track_North", (18.0, 0.08, 3.6), (0.0, 0.02, 13.0)),
    ("Track_South", (18.0, 0.08, 3.6), (0.0, 0.02, -13.0)),
    ("Track_West", (3.6, 0.08, 14.0), (-15.0, 0.02, 0.0)),
    ("Track_East", (3.6, 0.08, 14.0), (15.0, 0.02, 0.0)),
]
FIELD_SIZE = (26.4, 0.08, 22.4)
FIELD_POS = (0.0, 0.03, 0.0)
ARC_SIZE = (3.6, 0.08, 3.1)
ARC_LOCAL = (6.0, 0.02, 0.0)
ARC_CENTERS = [(-9.0, 7.0), (9.0, 7.0), (-9.0, -7.0), (9.0, -7.0)]
ARC_ANGLES = [[105.0, 135.0, 165.0], [15.0, 45.0, 75.0],
              [195.0, 225.0, 255.0], [285.0, 315.0, 345.0]]

RIM = 0.18          # perimeter rim width (track slabs)
RIM_FIELD = 0.25    # perimeter rim width (field)
RIM_ARC = RIM * 0.9
PANEL_DROP = 0.01   # inner panel top below rim top
BEVEL = 0.008

# Vertex-colour palette (linear; matches the old shared material factors).
RED = (0.40, 0.17, 0.14)
RED_DK = (0.335, 0.140, 0.112)
RED_RIM = (0.30, 0.125, 0.10)
WHITE = (1.0, 1.0, 1.0)
GREEN = (0.150, 0.345, 0.120)
GREEN_DK = (0.125, 0.300, 0.100)
GREEN_RIM = (0.100, 0.250, 0.082)

LANES = 4
LINE_W = 0.06
LINE_H = 0.010      # sits on the recessed panel, top flush with the rim


def parse_args() -> argparse.Namespace:
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    return ap.parse_args(argv)


def _b(x, y, z):
    """Godot local (x,y,z) -> Blender (x,-z,y)."""
    return (x, -z, y)


class Acc:
    """Accumulates duplicated-vertex quads with per-vertex colours.

    `want` (optional godot-space direction) flips a quad when its winding would
    face the wrong way; keeps every face front-facing under backface culling
    without relying on recalc_face_normals over isolated faces.
    """

    def __init__(self):
        self.verts: list[Vector] = []
        self.faces: list[tuple] = []
        self.cols: list[tuple] = []

    def _v(self, co, col) -> int:
        self.verts.append(Vector(_b(*co)))
        self.cols.append(col)
        return len(self.verts) - 1

    def quad(self, a, b, c, d, col, want=None):
        if want is not None:
            va, vb, vc = Vector(_b(*a)), Vector(_b(*b)), Vector(_b(*c))
            if (vb - va).cross(vc - va).dot(Vector(_b(*want))) < 0:
                a, b, c, d = a, d, c, b
        i0 = self._v(a, col)
        i1 = self._v(b, col)
        i2 = self._v(c, col)
        i3 = self._v(d, col)
        self.faces.append((i0, i1, i2, i3))

    def tri(self, a, b, c, col, want=None):
        if want is not None:
            va, vb, vc = Vector(_b(*a)), Vector(_b(*b)), Vector(_b(*c))
            if (vb - va).cross(vc - va).dot(Vector(_b(*want))) < 0:
                a, b, c = a, c, b
        i0 = self._v(a, col)
        i1 = self._v(b, col)
        i2 = self._v(c, col)
        self.faces.append((i0, i1, i2))

    def box(self, center, size, col, col_top=None):
        cx, cy, cz = center
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        p = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
             (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]
        pts = [(cx + x, cy + y, cz + z) for (x, y, z) in p]
        ct = col_top if col_top is not None else col
        f = [(0, 1, 2, 3, col), (4, 5, 6, 7, col), (0, 1, 5, 4, col),
             (1, 2, 6, 5, col), (2, 3, 7, 6, col), (3, 0, 4, 7, col)]
        wants = [(0, 0, -1), (0, 0, 1), (0, -1, 0), (1, 0, 0), (0, 1, 0), (-1, 0, 0)]
        for (a, b, c, d, cc), w in zip(f, wants):
            self.quad(pts[a], pts[b], pts[c], pts[d], cc, want=w)

    def box_y(self, center, size, col_bottom, col_top):
        """Box whose +Y face uses col_top and the rest col_bottom."""
        cx, cy, cz = center
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        p = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
             (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]
        pts = [(cx + x, cy + y, cz + z) for (x, y, z) in p]
        faces = [(0, 1, 2, 3, col_bottom), (4, 5, 6, 7, col_bottom),
                 (0, 1, 5, 4, col_bottom), (1, 2, 6, 5, col_bottom),
                 (2, 3, 7, 6, col_top), (3, 0, 4, 7, col_bottom)]
        wants = [(0, 0, -1), (0, 0, 1), (0, -1, 0), (1, 0, 0), (0, 1, 0), (-1, 0, 0)]
        for (a, b, c, d, cc), w in zip(faces, wants):
            self.quad(pts[a], pts[b], pts[c], pts[d], cc, want=w)


def _axis_pt(axis, u, w, y):
    """(along-length, across-width, height) -> Godot-local (x,y,z)."""
    return (u, y, w) if axis == "x" else (w, y, u)


def rim_frame(acc, axis, length, width, sy, rim, col):
    """Perimeter rim, full slab height, envelope = length x sy x width."""
    hl, hw = length * 0.5, width * 0.5
    y0, y1 = -sy * 0.5, sy * 0.5
    acc.box_y(_axis_pt(axis, 0.0, hw - rim * 0.5, 0.0),
              (length, sy, rim) if axis == "x" else (rim, sy, length), col, col)
    acc.box_y(_axis_pt(axis, 0.0, -hw + rim * 0.5, 0.0),
              (length, sy, rim) if axis == "x" else (rim, sy, length), col, col)
    acc.box_y(_axis_pt(axis, hl - rim * 0.5, 0.0, 0.0),
              (rim, sy, width - 2 * rim) if axis == "x" else (width - 2 * rim, sy, rim),
              col, col)
    acc.box_y(_axis_pt(axis, -hl + rim * 0.5, 0.0, 0.0),
              (rim, sy, width - 2 * rim) if axis == "x" else (width - 2 * rim, sy, rim),
              col, col)
    return y0, y1


def banded_panel(acc, axis, length, width, sy, rim, lanes,
                 col_a, col_b, col_side):
    """Recessed panel whose top is split into `lanes` alternating-colour bands."""
    hl, hw = length * 0.5, width * 0.5
    y0, y1 = -sy * 0.5, sy * 0.5 - PANEL_DROP
    u0, u1 = -hl + rim, hl - rim
    w0, w1 = -hw + rim, hw - rim
    for i in range(lanes):
        a = w0 + (w1 - w0) * i / lanes
        b = w0 + (w1 - w0) * (i + 1) / lanes
        col = col_a if i % 2 == 0 else col_b
        acc.quad(_axis_pt(axis, u0, a, y1), _axis_pt(axis, u1, a, y1),
                 _axis_pt(axis, u1, b, y1), _axis_pt(axis, u0, b, y1), col,
                 want=(0, 1, 0))
    w0dir = (0, 0, -1) if axis == "x" else (-1, 0, 0)
    w1dir = (0, 0, 1) if axis == "x" else (1, 0, 0)
    u0dir = (-1, 0, 0) if axis == "x" else (0, 0, -1)
    u1dir = (1, 0, 0) if axis == "x" else (0, 0, 1)
    acc.quad(_axis_pt(axis, u0, w0, y1), _axis_pt(axis, u1, w0, y1),
             _axis_pt(axis, u1, w0, y0), _axis_pt(axis, u0, w0, y0), col_side,
             want=w0dir)
    acc.quad(_axis_pt(axis, u0, w1, y1), _axis_pt(axis, u1, w1, y1),
             _axis_pt(axis, u1, w1, y0), _axis_pt(axis, u0, w1, y0), col_side,
             want=w1dir)
    acc.quad(_axis_pt(axis, u0, w0, y1), _axis_pt(axis, u0, w1, y1),
             _axis_pt(axis, u0, w1, y0), _axis_pt(axis, u0, w0, y0), col_side,
             want=u0dir)
    acc.quad(_axis_pt(axis, u1, w0, y1), _axis_pt(axis, u1, w1, y1),
             _axis_pt(axis, u1, w1, y0), _axis_pt(axis, u1, w0, y0), col_side,
             want=u1dir)
    acc.quad(_axis_pt(axis, u0, w0, y0), _axis_pt(axis, u1, w0, y0),
             _axis_pt(axis, u1, w1, y0), _axis_pt(axis, u0, w1, y0), col_side,
             want=(0, -1, 0))
    return u0, u1, w0, w1


def line(acc, axis, u_center, u_len, w_center, y0, y1, col, width=LINE_W):
    size = (u_len, y1 - y0, width) if axis == "x" else (width, y1 - y0, u_len)
    acc.box(_axis_pt(axis, u_center, w_center, (y0 + y1) * 0.5), size, col)


def pitch_markings(acc, y0, y1):
    """White pitch paint for the field panel (Godot field-local coords)."""
    hx, hz = 13.2, 11.2
    inset = 0.30
    bx, bz = hx - inset, hz - inset          # touchline centre
    lw = 0.12

    def strip(center, size):
        acc.box(center, size, WHITE)

    # touchlines
    strip((bx, (y0 + y1) * 0.5, 0.0), (lw, y1 - y0, bz * 2))
    strip((-bx, (y0 + y1) * 0.5, 0.0), (lw, y1 - y0, bz * 2))
    strip((0.0, (y0 + y1) * 0.5, bz), (bx * 2 + lw, y1 - y0, lw))
    strip((0.0, (y0 + y1) * 0.5, -bz), (bx * 2 + lw, y1 - y0, lw))
    # halfway line
    strip((0.0, (y0 + y1) * 0.5, 0.0), (lw, y1 - y0, bz * 2))

    # centre circle + spot
    ring(acc, (0.0, 0.0), 2.20, 2.32, y0, y1, 40, WHITE)
    disc(acc, (0.0, 0.0), 0.15, y0, y1, 16, WHITE)

    for s in (1.0, -1.0):
        gx = s * bx                     # goal line
        # penalty area: depth 4.0, half-width 5.0
        px = gx - s * 4.0
        strip((px, (y0 + y1) * 0.5, 0.0), (lw, y1 - y0, 10.0))
        strip((s * (abs(gx) - 2.0), (y0 + y1) * 0.5, 5.0), (4.0, y1 - y0, lw))
        strip((s * (abs(gx) - 2.0), (y0 + y1) * 0.5, -5.0), (4.0, y1 - y0, lw))
        # goal area: depth 1.8, half-width 3.3
        hx2 = gx - s * 1.8
        strip((hx2, (y0 + y1) * 0.5, 0.0), (lw, y1 - y0, 6.6))
        strip((s * (abs(gx) - 0.9), (y0 + y1) * 0.5, 3.3), (1.8, y1 - y0, lw))
        strip((s * (abs(gx) - 0.9), (y0 + y1) * 0.5, -3.3), (1.8, y1 - y0, lw))
        # penalty spot
        disc(acc, (s * (abs(gx) - 2.6), 0.0), 0.15, y0, y1, 12, WHITE)

    # corner arcs: centre at each touchline corner, quarter circle into the pitch
    for sx in (1.0, -1.0):
        for sz in (1.0, -1.0):
            if sx > 0 and sz > 0:
                a0, a1 = 180.0, 270.0
            elif sx < 0 and sz > 0:
                a0, a1 = 270.0, 360.0
            elif sx > 0 and sz < 0:
                a0, a1 = 90.0, 180.0
            else:
                a0, a1 = 0.0, 90.0
            ring(acc, (sx * bx, sz * bz), 0.60, 0.72, y0, y1, 12, WHITE,
                 a0=a0, a1=a1)


def ring(acc, center, r_in, r_out, y0, y1, segs, col, a0=0.0, a1=360.0):
    """Annulus wall with top/bottom rings (no internal caps)."""
    cx, cz = center
    span = math.radians(a1 - a0)
    for i in range(segs):
        t0 = math.radians(a0) + span * i / segs
        t1 = math.radians(a0) + span * (i + 1) / segs
        c0, s0 = math.cos(t0), math.sin(t0)
        c1, s1 = math.cos(t1), math.sin(t1)
        ri0 = (cx + r_in * c0, y1, cz + r_in * s0)
        ro0 = (cx + r_out * c0, y1, cz + r_out * s0)
        ro1 = (cx + r_out * c1, y1, cz + r_out * s1)
        ri1 = (cx + r_in * c1, y1, cz + r_in * s1)
        bi0 = (cx + r_in * c0, y0, cz + r_in * s0)
        bo0 = (cx + r_out * c0, y0, cz + r_out * s0)
        bo1 = (cx + r_out * c1, y0, cz + r_out * s1)
        bi1 = (cx + r_in * c1, y0, cz + r_in * s1)
        acc.quad(ri0, ro0, ro1, ri1, col, want=(0, 1, 0))   # top
        acc.quad(bo0, bo1, ro1, ro0, col, want=(math.cos((t0 + t1) * 0.5), 0.0,
                                                 math.sin((t0 + t1) * 0.5)))  # outer wall
        acc.quad(bi1, bi0, ri0, ri1, col, want=(-math.cos((t0 + t1) * 0.5), 0.0,
                                                -math.sin((t0 + t1) * 0.5)))  # inner wall
        acc.quad(bi0, bi1, bo1, bo0, col, want=(0, -1, 0))   # bottom


def disc(acc, center, r, y0, y1, segs, col):
    cx, cz = center
    for i in range(segs):
        t0 = 2 * math.pi * i / segs
        t1 = 2 * math.pi * (i + 1) / segs
        p0 = (cx + r * math.cos(t0), y1, cz + r * math.sin(t0))
        p1 = (cx + r * math.cos(t1), y1, cz + r * math.sin(t1))
        q0 = (cx + r * math.cos(t0), y0, cz + r * math.sin(t0))
        q1 = (cx + r * math.cos(t1), y0, cz + r * math.sin(t1))
        c0 = (cx, y1, cz)
        cc0 = (cx, y0, cz)
        rm = (math.cos((t0 + t1) * 0.5), 0.0, math.sin((t0 + t1) * 0.5))
        acc.tri(c0, p0, p1, col, want=(0, 1, 0))
        acc.quad(p0, q0, q1, p1, col, want=rm)
        acc.tri(cc0, q1, q0, col, want=(0, -1, 0))


def marked_straight(acc, axis, length, width, sy, rim, lanes, finish_u=None):
    y0, y1 = rim_frame(acc, axis, length, width, sy, rim, RED_RIM)
    u0, u1, w0, w1 = banded_panel(acc, axis, length, width, sy, rim, lanes,
                                  RED, RED_DK, RED_RIM)
    yt = sy * 0.5 - PANEL_DROP
    # lane divider lines + inner edge lines
    for i in range(1, lanes):
        w = w0 + (w1 - w0) * i / lanes
        line(acc, axis, 0.0, u1 - u0, w, yt, y1, WHITE)
    for w in (w0 + 0.05, w1 - 0.05):
        line(acc, axis, 0.0, u1 - u0, w, yt, y1, WHITE)
    if finish_u is not None:
        acc.box(_axis_pt(axis, finish_u, 0.0, (yt + y1) * 0.5),
                (0.15, y1 - yt, w1 - w0) if axis == "x" else (w1 - w0, y1 - yt, 0.15),
                WHITE)


def build_mesh(name, acc, mat, coll, obj_loc, yaw_deg=0.0):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in acc.verts], [], acc.faces)
    me.validate()
    me.update()

    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()

    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active
    for poly in me.polygons:
        loops = list(poly.loop_indices)
        n = poly.normal
        ngx, ngy, ngz = abs(n.x), abs(n.z), abs(n.y)
        for li in loops:
            co = me.vertices[me.loops[li].vertex_index].co
            gx, gy, gz = co.x, co.z, -co.y
            if ngx >= ngy and ngx >= ngz:
                u, v = gz, gy
            elif ngy >= ngx and ngy >= ngz:
                u, v = gx, gz
            else:
                u, v = gx, gy
            uv.data[li].uv = (u * (1.0 / 0.55), v * (1.0 / 0.55))

    ca = me.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='POINT')
    for i, c in enumerate(acc.cols):
        ca.data[i].color = (c[0], c[1], c[2], 1.0)
    try:
        me.color_attributes.active_color = ca
        me.color_attributes.render_color_index = 0
    except Exception:
        pass

    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    ob.location = Vector(_b(*obj_loc))
    ob.rotation_euler = (0.0, 0.0, math.radians(yaw_deg))
    coll.objects.link(ob)
    return ob


def make_material(name, rgb, rough=0.94):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    vc = nt.nodes.new("ShaderNodeVertexColor")
    vc.layer_name = "Col"
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = 0.0
    nt.links.new(vc.outputs["Color"], bsdf.inputs["Base Color"])
    out.location = (300, 0)
    bsdf.location = (60, 0)
    vc.location = (-220, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def godot_rot_y(vec, yaw_deg):
    a = math.radians(yaw_deg)
    x, y, z = vec
    return (math.cos(a) * x + math.sin(a) * z, y, -math.sin(a) * x + math.cos(a) * z)


def _report(ob) -> int:
    ob.data.calc_loop_triangles()
    tris = len(ob.data.loop_triangles)
    loc = ob.location
    xs = [v.co.x for v in ob.data.vertices]
    ys = [v.co.z for v in ob.data.vertices]
    zs = [-v.co.y for v in ob.data.vertices]
    yaw = math.degrees(ob.rotation_euler.z)
    print(f"S63_TRACK_TRIS {ob.name} {tris} "
          f"anchor=({loc.x:.4f},{loc.z:.4f},{-loc.y:.4f}) yaw={yaw:.1f} "
          f"local_aabb=({min(xs):.4f}..{max(xs):.4f}, {min(ys):.4f}..{max(ys):.4f}, "
          f"{min(zs):.4f}..{max(zs):.4f})")
    return tris


def main() -> int:
    args = parse_args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0

    coll = bpy.data.collections.new("playground_track_s63")
    scene.collection.children.link(coll)

    mat_track = make_material("TrackRed", RED)
    mat_field = make_material("FieldGreen", GREEN)

    total = 0
    for name, size, pos in STRAIGHTS:
        axis = "x" if size[0] > size[2] else "z"
        acc = Acc()
        finish = size[0] * 0.5 - 0.30 if axis == "x" else None
        marked_straight(acc, axis, size[0] if axis == "x" else size[2],
                        size[2] if axis == "x" else size[0], size[1], RIM, LANES,
                        finish_u=finish)
        ob = build_mesh(name, acc, mat_track, coll, pos)
        total += _report(ob)

    acc = Acc()
    y0, y1 = rim_frame(acc, "x", FIELD_SIZE[0], FIELD_SIZE[2], FIELD_SIZE[1],
                       RIM_FIELD, GREEN_RIM)
    banded_panel(acc, "x", FIELD_SIZE[0], FIELD_SIZE[2], FIELD_SIZE[1],
                 RIM_FIELD, 8, GREEN, GREEN_DK, GREEN_RIM)
    pitch_markings(acc, FIELD_SIZE[1] * 0.5 - PANEL_DROP, FIELD_SIZE[1] * 0.5)
    ob = build_mesh("Field", acc, mat_field, coll, FIELD_POS)
    total += _report(ob)

    for c, center in enumerate(ARC_CENTERS):
        for s, ang in enumerate(ARC_ANGLES[c]):
            name = f"TrackArc_{c}_{s}"
            acc = Acc()
            marked_straight(acc, "z", ARC_SIZE[2], ARC_SIZE[0], ARC_SIZE[1],
                            RIM_ARC, LANES)
            off = godot_rot_y(ARC_LOCAL, -ang)
            obj_loc = (center[0] + off[0], off[1], center[1] + off[2])
            ob = build_mesh(name, acc, mat_track, coll, obj_loc, yaw_deg=-ang)
            total += _report(ob)

    print(f"S63_TRACK_TRIS_TOTAL {total} meshes={len(coll.objects)}")

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
    print("S63_PLAYGROUND_SAVED", os.path.abspath(args.out))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

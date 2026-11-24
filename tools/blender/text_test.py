import bpy, math, os, sys
from mathutils import Euler

bpy.ops.wm.read_factory_settings(use_empty=True)
font = r"C:\Windows\Fonts\STZHONGS.TTF"

curve = bpy.data.curves.new("t", 'FONT')
curve.body = "实"
curve.size = 0.46
curve.align_x = 'CENTER'
curve.align_y = 'CENTER'
curve.extrude = 0.06
curve.resolution_u = 4
curve.font = bpy.data.fonts.load(font, check_existing=True)
ob = bpy.data.objects.new("t", curve)
bpy.context.collection.objects.link(ob)
bpy.context.view_layer.objects.active = ob
ob.select_set(True)
bpy.ops.object.convert(target='MESH')
print("VERTS", len(ob.data.vertices), "POLYS", len(ob.data.polygons))
ob.rotation_euler = Euler((math.radians(90), 0, 0), 'XYZ')
print("DIM", tuple(round(x, 3) for x in ob.dimensions), "LOC", tuple(ob.location))

# panel
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -0.43, 3.93))
panel = bpy.context.active_object
panel.scale = (4.3, 0.14, 0.72)
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
before = len(panel.data.polygons)

ob.location = (0, -0.505, 3.93)
bpy.context.view_layer.update()
mod = panel.modifiers.new("c", 'BOOLEAN')
mod.object = ob
mod.operation = 'DIFFERENCE'
mod.solver = 'EXACT'
bpy.context.view_layer.objects.active = panel
bpy.ops.object.modifier_apply(modifier=mod.name)
print("PANEL POLYS before/after", before, len(panel.data.polygons))
print("GLYPH BBOX world", [tuple(round(c, 3) for c in (ob.matrix_world @ v.co)) for v in ob.data.vertices][:3])

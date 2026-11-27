extends SceneTree
# M7BS 调研（一次性）：把 v2 身体的主色按部位分开——每个主色的顶点 y 范围 + 平均位置。
# 用法：godot --headless --path . --script tools/probe_v2_parts.gd

func _initialize() -> void:
	var packed := load("res://assets/art/tuanjie_avatar_v2_uni.glb") as PackedScene
	var model := packed.instantiate() as Node3D
	root.add_child(model)
	for mesh in model.find_children("*", "MeshInstance3D", true, false):
		var mi := mesh as MeshInstance3D
		if mi.mesh == null:
			continue
		for s in mi.mesh.get_surface_count():
			var mat := mi.get_active_material(s) as BaseMaterial3D
			if mat == null or mat.resource_name != "tripo_tex_material":
				continue
			var arrays := mi.mesh.surface_get_arrays(s)
			var verts: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
			var colors: PackedColorArray = arrays[Mesh.ARRAY_COLOR]
			var groups := {}
			for i in verts.size():
				var c := colors[i]
				var key := "%d,%d,%d" % [int(c.r * 32), int(c.g * 32), int(c.b * 32)]
				if not groups.has(key):
					groups[key] = {"n": 0, "ymin": 1e9, "ymax": -1e9, "x": 0.0, "y": 0.0, "z": 0.0}
				var g: Dictionary = groups[key]
				g["n"] = int(g["n"]) + 1
				g["ymin"] = minf(float(g["ymin"]), verts[i].y)
				g["ymax"] = maxf(float(g["ymax"]), verts[i].y)
				g["x"] = float(g["x"]) + verts[i].x
				g["y"] = float(g["y"]) + verts[i].y
				g["z"] = float(g["z"]) + verts[i].z
				groups[key] = g
			var keys := groups.keys()
			keys.sort_custom(func(a, b): return int(groups[a]["n"]) > int(groups[b]["n"]))
			for i in mini(10, keys.size()):
				var k: String = keys[i]
				var g: Dictionary = groups[k]
				var n := int(g["n"])
				var parts := k.split(",")
				var col := Color(int(parts[0]) / 32.0, int(parts[1]) / 32.0, int(parts[2]) / 32.0)
				print("#%02x%02x%02x n=%d y=[%.2f,%.2f] mean=(%.2f,%.2f,%.2f)" % [
					int(col.r * 255), int(col.g * 255), int(col.b * 255), n,
					float(g["ymin"]), float(g["ymax"]),
					float(g["x"]) / n, float(g["y"]) / n, float(g["z"]) / n])
	quit()

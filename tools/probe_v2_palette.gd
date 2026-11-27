extends SceneTree
# M7BS 调研（一次性）：v2 校服资产的材质/顶点色构成——配色变体要知道「校服色」存在哪里。
# 用法：godot --headless --path . --script tools/probe_v2_palette.gd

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
			var name := "(null)" if mat == null else mat.resource_name
			var arrays := mi.mesh.surface_get_arrays(s)
			var colors: PackedColorArray = arrays[Mesh.ARRAY_COLOR]
			print("mesh=", mi.name, " surf=", s, " mat=", name, " verts=", (arrays[Mesh.ARRAY_VERTEX] as PackedVector3Array).size(), " colors=", colors.size())
			if colors.size() == 0:
				continue
			var buckets := {}
			for c in colors:
				# 量化到 1/32，数主色；顶点色是线性空间，打印时换算到 sRGB 便于对照
				var q := Color(snappedf(c.r, 0.03125), snappedf(c.g, 0.03125), snappedf(c.b, 0.03125))
				var key := "%d,%d,%d" % [int(q.r * 32), int(q.g * 32), int(q.b * 32)]
				buckets[key] = int(buckets.get(key, 0)) + 1
			var keys := buckets.keys()
			keys.sort_custom(func(a, b): return buckets[a] > buckets[b])
			var line := "  palette:"
			for i in mini(8, keys.size()):
				var k: String = keys[i]
				var parts := k.split(",")
				var col := Color(int(parts[0]) / 32.0, int(parts[1]) / 32.0, int(parts[2]) / 32.0)
				line += " #%02x%02x%02x x%d" % [int(col.r * 255), int(col.g * 255), int(col.b * 255), buckets[k]]
			print(line)
	quit()

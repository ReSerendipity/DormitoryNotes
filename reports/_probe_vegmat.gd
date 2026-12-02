extends SceneTree

func _init() -> void:
	var dirs = ["res://assets/art/models/veg/"]
	var names = ["veg_tree_campus_a", "veg_tree_campus_b", "veg_tree_pine", "veg_tree_dead",
		"veg_tree_bush", "veg_flower_card", "veg_grass_tuft", "veg_rock_a"]
	for n in names:
		var packed: PackedScene = load(dirs[0] + n + ".glb")
		if packed == null:
			print("MISS ", n)
			continue
		var inst := packed.instantiate()
		for m in inst.find_children("*", "MeshInstance3D", true, false):
			var mi := m as MeshInstance3D
			var mats := []
			for i in mi.mesh.get_surface_count():
				var mat := mi.mesh.surface_get_material(i)
				mats.append("%s(%s)" % [mat.resource_name if mat else "<null>", mat.get_class() if mat else "-"])
			print("SURF ", n, " node=", mi.name, " surfaces=", mi.mesh.get_surface_count(), " ", mats)
		inst.free()
	quit()

extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	for nm in ["Vis_Tree_00", "Vis_Tree_01", "Vis_Tree_03"]:
		var n := scene.find_child(nm, true, false)
		if n == null:
			print("NO ", nm)
			continue
		var mi := _first_mesh(n)
		if mi == null:
			print("NOMESH ", nm)
			continue
		for i in mi.mesh.get_surface_count():
			var mat := mi.mesh.surface_get_material(i)
			var tex := ""
			if mat is StandardMaterial3D and mat.albedo_texture != null:
				tex = mat.albedo_texture.resource_path
			print("RT ", nm, " surf", i, " name=", mat.resource_name if mat else "<null>",
				" albedo=", tex, " alpha=", mat.albedo_color if mat is StandardMaterial3D else "")
	quit()


func _first_mesh(n: Node) -> MeshInstance3D:
	if n is MeshInstance3D:
		return n
	for c in n.get_children():
		var r := _first_mesh(c)
		if r != null:
			return r
	return null

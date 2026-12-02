extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var lib: Node3D = scene.find_child("Library", true, false)
	var p := Vector3(-40.0, 1.0, -59.5)
	print("---- meshes within 12m of ", p, " (excluding Library) ----")
	for n in scene.find_children("*", "MeshInstance3D", true, false):
		var m: MeshInstance3D = n
		if lib != null and lib.is_ancestor_of(m):
			continue
		var aabb: AABB = m.global_transform * m.get_aabb()
		var d: float = aabb.get_center().distance_to(p)
		if d < 12.0:
			print("NEAR ", m.get_path(), " center=", aabb.get_center().snapped(Vector3(0.01,0.01,0.01)),
				" size=", aabb.size.snapped(Vector3(0.01,0.01,0.01)))
	print("---- done ----")
	quit()

extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var vol := AABB(Vector3(8.8, 0.8, -4.5), Vector3(2.2, 3.0, 3.5))
	for m in scene.find_children("*", "MeshInstance3D", true, false):
		var mi: MeshInstance3D = m
		var aabb: AABB = mi.global_transform * mi.get_aabb()
		if aabb.intersects(vol):
			var path := str(mi.get_path()).replace("/root/", "")
			print("SLAB ", path, " aabb=", aabb)
	quit()

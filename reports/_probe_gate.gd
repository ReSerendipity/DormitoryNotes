extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	for m in scene.find_children("*", "MeshInstance3D", true, false):
		var mi: MeshInstance3D = m
		var path := str(mi.get_path()).replace("/root/", "")
		if path.find("Gate") < 0 and path.find("gate") < 0:
			continue
		var aabb: AABB = mi.global_transform * mi.get_aabb()
		if aabb.position.z < 40.0:
			continue
		print("GATE ", path, " aabb=", aabb)
	quit()

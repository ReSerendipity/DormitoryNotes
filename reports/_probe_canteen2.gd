extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var vol := AABB(Vector3(11.2, 0.0, -49.8), Vector3(13.6, 4.0, 9.6))
	var hits := {}
	for m in scene.find_children("*", "MeshInstance3D", true, false):
		var mi: MeshInstance3D = m
		var aabb: AABB = mi.global_transform * mi.get_aabb()
		if aabb.intersects(vol):
			var path := str(mi.get_path()).replace("/root/", "")
			var key := path.get_slice("/", 0) + "/" + path.get_slice("/", 1) + "/" + path.get_slice("/", 2)
			if not hits.has(key):
				hits[key] = aabb
	for k in hits:
		print("INVOL ", k, " aabb=", hits[k])
	quit()

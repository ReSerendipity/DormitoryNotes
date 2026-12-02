extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var pts := [Vector3(-40.0, 2.0, -59.95), Vector3(-33.7, 2.35, -59.95), Vector3(-40.0, 2.0, -66.5)]
	for p in pts:
		print("---- point ", p)
		for n in scene.find_children("*", "MeshInstance3D", true, false):
			var m: MeshInstance3D = n
			var aabb: AABB = m.global_transform * m.get_aabb()
			if aabb.has_point(p):
				print("   HIT ", m.get_path(), " size=", aabb.size.snapped(Vector3(0.01,0.01,0.01)))
	quit()

extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var lib: Node3D = scene.find_child("Library", true, false)
	var sites := {
		"west(-52,-60)": Rect2(-58.6, -68.6, 13.2, 16.2),
		"north(-40,-44)": Rect2(-46.6, -52.6, 13.2, 16.2),
		"northwest(-46,-46)": Rect2(-52.6, -54.6, 13.2, 16.2),
	}
	for key in sites:
		var r: Rect2 = sites[key]
		print("==== site ", key, " rect ", r)
		var hits := {}
		for n in scene.find_children("*", "MeshInstance3D", true, false):
			var m: MeshInstance3D = n
			if lib != null and lib.is_ancestor_of(m):
				continue
			var aabb: AABB = m.global_transform * m.get_aabb()
			if aabb.position.y > 6.0:
				continue
			var c := aabb.get_center()
			if r.has_point(Vector2(c.x, c.z)):
				var root2 := m.get_path().get_concatenated_names()
				hits[str(m.get_path())] = true
		var keys := hits.keys()
		keys.sort()
		for k in keys:
			print("   ", k)
	quit()

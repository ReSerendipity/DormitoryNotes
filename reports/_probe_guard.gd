extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	for c in [Vector2(12.0, -3.0), Vector2(12.0, 3.0), Vector2(6.0, 3.0), Vector2(18.0, 3.0),
			Vector2(6.0, -9.0), Vector2(18.0, -9.0)]:
		var r := Rect2(c.x - 2.2, c.y - 2.2, 4.4, 4.4)
		var hits := []
		for n in scene.find_children("*", "MeshInstance3D", true, false):
			var m: MeshInstance3D = n
			var aabb: AABB = m.global_transform * m.get_aabb()
			if aabb.position.y > 6.0:
				continue
			var cc := aabb.get_center()
			if r.has_point(Vector2(cc.x, cc.z)):
				var p := str(m.get_path())
				hits.append(p.get_slice("/", 2) + "/" + p.get_slice("/", 3) + "/" + p.get_slice("/", 4))
		hits.sort()
		print("GUARD ", c, " hits=", hits.size(), " -> ", hits)
	quit()

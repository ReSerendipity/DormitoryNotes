extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var lib: Node3D = scene.find_child("Library", true, false)
	var centers := [
		Vector2(-52.0, -54.0), Vector2(34.0, -60.0), Vector2(34.0, -44.0),
		Vector2(-52.0, -88.0), Vector2(-52.0, -102.0), Vector2(30.0, -88.0),
		Vector2(44.0, -60.0), Vector2(44.0, -44.0),
	]
	for c in centers:
		var r := Rect2(c.x - 6.6, c.y - 8.6, 13.2, 17.2)
		var hits := {}
		for n in scene.find_children("*", "MeshInstance3D", true, false):
			var m: MeshInstance3D = n
			if lib != null and lib.is_ancestor_of(m):
				continue
			var aabb: AABB = m.global_transform * m.get_aabb()
			if aabb.position.y > 8.0:
				continue
			var cc := aabb.get_center()
			if r.has_point(Vector2(cc.x, cc.z)):
				var p := str(m.get_path())
				var short := p.get_slice("/", 3) + "/" + p.get_slice("/", 4)
				hits[short] = int(hits.get(short, 0)) + 1
		var keys := hits.keys()
		keys.sort()
		print("SITE ", c, " hits=", hits.size(), " -> ", keys)
	quit()

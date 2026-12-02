extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var lib: Node3D = scene.find_child("Library", true, false)
	print("LIB global=", lib.global_position)
	var counts := {}
	for c in lib.get_children():
		var k := String(c.name).split("_")[0]
		counts[k] = int(counts.get(k, 0)) + 1
	print("LIBCHILD ", counts)
	for c in lib.get_children():
		if c is MeshInstance3D:
			var m: MeshInstance3D = c
			var aabb: AABB = m.global_transform * m.get_aabb()
			print("MESH ", c.name, " gpos=", m.global_position.snapped(Vector3(0.01,0.01,0.01)),
				" aabb=", aabb.position.snapped(Vector3(0.01,0.01,0.01)), "..", aabb.end.snapped(Vector3(0.01,0.01,0.01)))
		elif c is Label3D:
			print("LABEL ", c.name, " gpos=", (c as Node3D).global_position.snapped(Vector3(0.01,0.01,0.01)))
	quit()

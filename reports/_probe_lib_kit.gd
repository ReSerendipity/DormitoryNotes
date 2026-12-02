extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var lib: Node3D = scene.find_child("Library", true, false)
	var n := 0
	for c in lib.get_children():
		if c.name.begins_with("LibKit_"):
			n += 1
			if n <= 60:
				var p: Vector3 = (c as Node3D).global_position
				print("LIBKIT ", c.name, " global=", p, " yaw=", (c as Node3D).rotation_degrees.y)
	print("LIBKIT total=", n)
	var counts := {}
	for c in lib.get_children():
		var k := String(c.name).split("_")[0]
		counts[k] = int(counts.get(k, 0)) + 1
	print("LIBCHILD ", counts)
	quit()

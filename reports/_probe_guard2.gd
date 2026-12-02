extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var list := []
	for n in scene.find_children("*", "Node3D", true, false):
		var p: Vector3 = n.global_position
		if absf(p.x - 12.0) < 6.0 and absf(p.z + 3.0) < 6.0 and p.y < 6.0:
			list.append("%s @%s" % [str(n.get_path()).replace("Main/Campus/", ""), p])
	list.sort()
	for s in list:
		print("NEAR ", s)
	quit()

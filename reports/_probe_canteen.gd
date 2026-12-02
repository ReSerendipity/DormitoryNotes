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
		if p.x > 11.0 and p.x < 25.0 and p.z > -50.0 and p.z < -40.0:
			list.append("%s @%s" % [str(n.get_path()).replace("/root/", ""), p])
	list.sort()
	for s in list:
		print("INCANTEEN ", s)
	quit()

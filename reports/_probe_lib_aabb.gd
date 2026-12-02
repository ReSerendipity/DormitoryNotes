extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var lib: Node3D = scene.find_child("Library", true, false)
	for nm in ["LibKit_ShellSlab", "LibKit_ShellWest", "LibKit_WinB_2", "LibKit_ShelfDouble_W1"]:
		var n: Node3D = lib.find_child(nm, true, false)
		if n == null:
			print("AABB ", nm, " missing")
			continue
		var box := AABB()
		var first := true
		for m in n.find_children("*", "MeshInstance3D", true, false):
			var mi := m as MeshInstance3D
			if mi.mesh == null:
				continue
			var bb: AABB = mi.global_transform * mi.get_aabb()
			box = bb if first else box.merge(bb)
			first = false
		print("AABB ", nm, " ", box)
	quit()

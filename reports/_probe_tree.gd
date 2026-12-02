extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	for nm in ["TreeV2_Plane_00", "TreeV2_Plane_01", "TreeV2_Plane_02"]:
		var n: Node3D = scene.find_child(nm, true, false)
		if n == null:
			print("TREE ", nm, " MISSING")
			continue
		var mi: MeshInstance3D = null
		for c in n.find_children("*", "MeshInstance3D", true, false):
			mi = c
			break
		var aabb := AABB()
		if mi != null:
			aabb = mi.global_transform * mi.get_aabb()
		print("TREE ", nm, " pos=", n.global_position, " aabb=", aabb, " parent=", n.get_parent().name)
	quit()

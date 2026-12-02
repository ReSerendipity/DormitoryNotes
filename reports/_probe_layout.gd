extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	for path in ["Campus/Playground", "Campus/Ground", "Campus/OutsideRing", "Campus/Walls"]:
		var n := scene.find_child("Playground", true, false) as Node3D if path.ends_with("Playground") else null
		if n != null:
			print("Playground found at ", n.global_position)
	var pg := scene.find_child("Playground", true, false) as Node3D
	if pg != null:
		var aabb := AABB()
		var first := true
		for c in pg.find_children("*", "MeshInstance3D", true, false):
			var m: MeshInstance3D = c
			var b: AABB = m.global_transform * m.get_aabb()
			aabb = b if first else aabb.merge(b)
			first = false
		print("Playground AABB ", aabb.position.snapped(Vector3(0.1,0.1,0.1)), " .. ", aabb.end.snapped(Vector3(0.1,0.1,0.1)))
	# 各主要建筑 AABB（按可信前缀）
	for key in ["TeachingBuilding", "TeachingBuilding2", "TeachingBuilding3", "Canteen", "Dormitory", "Library", "Vis_TeachFacade", "Gatehouse"]:
		var node := scene.find_child(key, true, false) as Node3D
		if node == null:
			print(key, " MISSING")
			continue
		var aabb2 := AABB()
		var first2 := true
		for c in node.find_children("*", "MeshInstance3D", true, false):
			var m2: MeshInstance3D = c
			var b2: AABB = m2.global_transform * m2.get_aabb()
			aabb2 = b2 if first2 else aabb2.merge(b2)
			first2 = false
		print(key, " pos=", node.global_position.snapped(Vector3(0.1,0.1,0.1)), " aabb=", aabb2.position.snapped(Vector3(0.1,0.1,0.1)), " .. ", aabb2.end.snapped(Vector3(0.1,0.1,0.1)))
	quit()

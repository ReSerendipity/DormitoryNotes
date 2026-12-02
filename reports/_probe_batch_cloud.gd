extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	for nm in ["Batch__3", "Batch__5", "Batch__6", "Batch__7"]:
		var m := scene.find_child(nm, true, false) as MeshInstance3D
		if m == null:
			print("MISSING ", nm)
			continue
		var arr := m.mesh.surface_get_arrays(0)
		var verts: PackedVector3Array = arr[Mesh.ARRAY_VERTEX]
		var gx := m.global_transform
		var minv := Vector3(1e9, 1e9, 1e9)
		var maxv := Vector3(-1e9, -1e9, -1e9)
		var inlib := 0
		var zs := {}
		for v in verts:
			var w: Vector3 = gx * v
			minv = minv.min(w)
			maxv = maxv.max(w)
			if w.x > -46.0 and w.x < -34.0 and w.y > 0.5 and w.y < 7.0 and w.z > -68.0 and w.z < -52.0:
				inlib += 1
				var k := int(floor(w.z * 2.0)) / 2.0
				zs[k] = int(zs.get(k, 0)) + 1
		print(nm, " verts=", verts.size(), " world=(", minv.snapped(Vector3(0.1,0.1,0.1)), " .. ", maxv.snapped(Vector3(0.1,0.1,0.1)), ") inLib=", inlib)
		if inlib > 0:
			var keys := zs.keys()
			keys.sort()
			for k in keys:
				print("    z≈", k, " count=", zs[k])
	quit()

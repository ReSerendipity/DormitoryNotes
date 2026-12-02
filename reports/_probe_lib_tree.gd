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
	_dump(lib, 0)
	quit()

func _dump(n: Node, depth: int) -> void:
	for c in n.get_children():
		var nm := String(c.name)
		if c is MeshInstance3D:
			var m: MeshInstance3D = c
			var aabb: AABB = m.global_transform * m.get_aabb()
			var shadow := ""
			if m.material_override != null:
				shadow = " override=" + String(m.material_override.resource_name)
			print("  ".repeat(depth), "MESH ", nm, " gpos=", m.global_position.snapped(Vector3(0.01,0.01,0.01)),
				" aabb=", aabb.position.snapped(Vector3(0.01,0.01,0.01)), "..", aabb.end.snapped(Vector3(0.01,0.01,0.01)), shadow)
		elif c is Node3D:
			print("  ".repeat(depth), "NODE ", nm, " gpos=", (c as Node3D).global_position.snapped(Vector3(0.01,0.01,0.01)))
		_dump(c, depth + 1)

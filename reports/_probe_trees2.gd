extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var trees: Node3D = scene.find_child("Vis_Trees", true, false)
	if trees == null:
		print("NO Vis_Trees")
		quit()
		return
	for c in trees.get_children():
		var n3 := c as Node3D
		var p = n3.global_position if n3 != null else Vector3.ZERO
		print("VTREE ", c.name, " ", c.get_class(), " @", p)
	quit()

extends SceneTree

func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	await process_frame
	await process_frame
	var lib: Node3D = scene.find_child("Library", true, false)
	if lib == null:
		print("PROBE Lib node not found")
		quit()
		return
	var plinth: Node3D = lib.find_child("Plinth", true, false)
	var win: Node3D = lib.find_child("LibWin_F_0", true, false)
	print("PROBE lib_pos=", lib.position, " lib_global=", lib.global_position)
	if plinth != null:
		print("PROBE plinth_pos=", plinth.position, " plinth_global=", plinth.global_position)
	if win != null:
		print("PROBE win_pos=", win.position, " win_global=", win.global_position)
	quit()

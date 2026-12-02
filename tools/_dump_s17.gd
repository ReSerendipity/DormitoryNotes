extends SceneTree

# S17 诊断：加载主场景，打印路灯/湖岸/标线/电线杆的节点树与关键数值。
# 用法：godot --headless --path . -s res://tools/_dump_s17.gd

func _initialize() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var main := packed.instantiate()
	root.add_child(main)
	await process_frame
	await process_frame

	var campus := main.get_node_or_null("Campus")
	if campus == null:
		print("DUMP no campus")
		quit()
		return

	print("DUMP campus_children=", campus.get_child_count())

	for pat in ["Lamp_00", "Lamp_06"]:
		var lamp := campus.get_node_or_null(pat)
		print("=== ", pat, " type=", (lamp.get_class() if lamp else "null"), " children=", lamp.get_child_count())
		if lamp:
			for c in lamp.get_children():
				var mat := ""
				if c is MeshInstance3D and c.material_override:
					mat = c.material_override.get_class() + "/" + str(c.material_override.resource_name)
				var aabb := ""
				if c is MeshInstance3D and c.mesh:
					aabb = str(c.mesh.get_aabb().size)
				print("    child ", c.name, " ", c.get_class(), " mo=", mat, " mesh_size=", aabb)

	print("=== lake")
	var lake := campus.get_node_or_null("Lake")
	if lake:
		for c in lake.get_children():
			print("    ", c.name, " ", c.get_class(),
				" aabb=", (str((c as MeshInstance3D).mesh.get_aabb()) if c is MeshInstance3D and c.mesh else "-"))
		var banks := lake.get_node_or_null("ShoreBanks")
		if banks:
			print("    banks children=", banks.get_child_count(), " first=", banks.get_child(0).name)

	var marks := campus.get_node_or_null("Vis_RoadMarkings")
	if marks:
		for c in marks.get_children():
			print("    mark ", c.name, " ", c.get_class(),
				" scale=", c.scale,
				" aabb=", (str((c as MeshInstance3D).mesh.get_aabb().size) if c is MeshInstance3D and c.mesh else "-"),
				" mo=", (str(c.material_override.resource_name) if c is MeshInstance3D and c.material_override else "null"))

	var poles := campus.get_node_or_null("UtilityPoles")
	if poles:
		print("    poles=", poles.get_child_count(), " first=", poles.get_child(0).name,
			" pos=", poles.get_child(0).global_position)

	quit()

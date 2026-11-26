extends SceneTree
# 打印团结 v2 资产导入后的每个 surface 材质实参，确认
# 1) 第二面（背包）材质是否为 ORMMaterial3D / 基色是否真的近黑
# 2) COLOR_0 是否存在
#
# godot --headless --path . --script res://tools/inspect_mat.gd

func _init():
	var packed = load("res://assets/art/tuanjie_avatar_v2_uni.glb")
	if packed == null:
		print("INSPECT_MAT 载入失败")
		quit()
	var model = packed.instantiate()
	get_root().add_child(model)
	for mi in model.find_children("*", "MeshInstance3D", true, false):
		var mesh: Mesh = mi.mesh
		print("INSPECT_MAT mesh=", mi.name, " surfaces=", mesh.get_surface_count())
		for i in range(mesh.get_surface_count()):
			var m = mi.get_active_material(i)
			var cls := "null"
			if m != null:
				cls = m.get_class()
			print("  surface ", i, " material=", cls, " res_name=", (m.resource_name if m != null else ""))
			if m is BaseMaterial3D:
				print("    albedo=", m.albedo_color, " rough=", m.roughness, " vcol=", m.vertex_color_use_as_albedo)
			if m is StandardMaterial3D:
				print("    metallic=", m.metallic)
			var arr = mesh.surface_get_arrays(i)
			var has_col = arr[Mesh.ARRAY_COLOR] != null and arr[Mesh.ARRAY_COLOR].size() > 0
			print("    verts=", arr[Mesh.ARRAY_VERTEX].size(), " has_color=", has_col)
			if has_col:
				var c0 = arr[Mesh.ARRAY_COLOR][0]
				var c1 = arr[Mesh.ARRAY_COLOR][arr[Mesh.ARRAY_COLOR].size() / 2]
				print("    color[0]=", c0, " color[mid]=", c1)
	quit()

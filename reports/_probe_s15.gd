extends SceneTree

# S15 现场探针：打印场地四节点的实例数、材质类型/贴图/着色器，以及首件的世界包围盒。
func _init() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	for _i in 3:
		await process_frame
	for nm in ["Ground", "MainRoad", "Path_Teaching", "Vis_WetForecourt",
			"Site_CurbLine", "Site_DrainGrates"]:
		var n := scene.find_child(nm, true, false)
		if n == null:
			print("NO ", nm)
			continue
		if n is MultiMeshInstance3D:
			var mmi := n as MultiMeshInstance3D
			var mat := mmi.material_override
			var kind := "null"
			var tex := ""
			var sh := ""
			var rough := 0.0
			if mat is StandardMaterial3D:
				kind = "Standard"
				rough = mat.roughness
				if mat.albedo_texture != null:
					tex = mat.albedo_texture.resource_path
			elif mat is ShaderMaterial:
				kind = "Shader"
				if mat.shader != null:
					sh = mat.shader.resource_path
				var at = mat.get_shader_parameter("albedo_tex")
				if at != null:
					tex = at.resource_path
			print("MM ", nm, " count=", mmi.multimesh.instance_count,
				" use_colors=", mmi.multimesh.use_colors,
				" aabb=", mmi.multimesh.custom_aabb,
				" pos=", mmi.global_position,
				" mat=", kind, " name=", mat.resource_name if mat else "<null>",
				" rough=", rough, " tex=", tex, " shader=", sh)
			if mmi.multimesh.instance_count > 0:
				var t := mmi.multimesh.get_instance_transform(0)
				print("   inst0 origin=", t.origin, " basis_x=", t.basis.x, " color=",
					mmi.multimesh.get_instance_color(0))
		elif n is MeshInstance3D:
			var mi := n as MeshInstance3D
			print("MI ", nm, " mesh=", mi.mesh, " mat_override=", mi.material_override)
		else:
			print("OTHER ", nm, " ", n.get_class())
	quit()

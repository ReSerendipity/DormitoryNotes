extends SceneTree
# 诊断用：把团结 v2 资产放到中性光下拍 正面/背面/左侧/上半身特写，用来分辨
# 「白色蓬起的那块」到底是外套还是内置背包，并核对顶点色分区是否合理。
#
# godot --windowed --resolution 900x1100 --path . --script res://tools/inspect_uni.gd

func _init():
	var path := "res://assets/art/tuanjie_avatar_v2_uni.glb"
	for a in OS.get_cmdline_user_args():
		if a.begins_with("--model="):
			path = "res://" + a.substr(8)

	var root3d = Node3D.new()
	root3d.name = "InspectRoot"
	get_root().add_child(root3d)

	var env = WorldEnvironment.new()
	var e = Environment.new()
	e.background_mode = Environment.BG_COLOR
	e.background_color = Color(0.16, 0.17, 0.19)
	e.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	e.ambient_light_color = Color(0.62, 0.64, 0.68)
	e.ambient_light_energy = 1.0
	env.environment = e
	root3d.add_child(env)

	var dl = DirectionalLight3D.new()
	dl.rotation_degrees = Vector3(-28, -32, 0)
	dl.light_energy = 1.25
	dl.shadow_enabled = true
	root3d.add_child(dl)

	var cam = Camera3D.new()
	cam.fov = 38
	root3d.add_child(cam)

	var plane = MeshInstance3D.new()
	var pm = PlaneMesh.new()
	pm.size = Vector2(8, 8)
	var pmat = StandardMaterial3D.new()
	pmat.albedo_color = Color(0.30, 0.30, 0.29)
	pmat.roughness = 0.95
	pm.material = pmat
	plane.mesh = pm
	root3d.add_child(plane)

	var model = load(path).instantiate()
	model.name = "Avatar"
	model.rotation_degrees = Vector3(0, 180, 0)
	root3d.add_child(model)
	# 与 PlayerAvatar.TryLoadCharacterModel 同口径：启用 COLOR_0 顶点色 + 中性粗糙度，
	# 否则看到的只是贴图原色（白外套），判断不了配色效果。
	for mi in model.find_children("*", "MeshInstance3D", true, false):
		var mesh: Mesh = mi.mesh
		if mesh == null:
			continue
		for i in range(mesh.get_surface_count()):
			var mat = mi.get_active_material(i)
			if mat is BaseMaterial3D:
				var copy: BaseMaterial3D = mat.duplicate()
				copy.vertex_color_use_as_albedo = true
				copy.roughness = 0.86
				if mat.resource_name == "face_skin":
					# M7BF：与 PlayerAvatar 同口径——头/颈面片去掉连续镜面反光。
					copy.roughness = 0.95
					if copy is StandardMaterial3D:
						(copy as StandardMaterial3D).metallic_specular = 0.06
				if mat.resource_name == "face_line":
					copy.roughness = 0.62
				if mat.resource_name == "pack_shell":
					# M7BE：背包背面那块「浅灰卡片」是平直面 + 低粗糙 + 高光共同读出来的，
					# 素材里本来就没有 basecolor 贴图。这里与 PlayerAvatar.cs 的 pack_shell
					# 分支保持同一组数值：贴图置空、底色压黑、粗糙拉高、镜面压到 0.05。
					copy.albedo_texture = null
					copy.albedo_color = Color(0.012, 0.013, 0.016)
					copy.roughness = 0.92
					if copy is StandardMaterial3D:
						(copy as StandardMaterial3D).metallic_specular = 0.05
				if mat.resource_name == "head_skin":
					# M7BG：写实头单独一槽，与 PlayerAvatar.cs 同口径（粗糙 0.78 / 镜面 0.16）。
					copy.roughness = 0.78
					if copy is StandardMaterial3D:
						(copy as StandardMaterial3D).metallic_specular = 0.16
				mi.set_surface_override_material(i, copy)
	var ap = null
	for c in model.get_children():
		if c is AnimationPlayer:
			ap = c
	if ap != null and ap.get_animation_list().size() > 0:
		var anim = ap.get_animation(ap.get_animation_list()[0])
		for i in range(anim.get_track_count() - 1, -1, -1):
			if anim.track_get_type(i) == Animation.TYPE_POSITION_3D and str(anim.track_get_path(i)).ends_with(":Hips"):
				anim.remove_track(i)
		ap.play(ap.get_animation_list()[0])
		ap.seek(0.0, true)
		ap.pause()

	# 全身四视角：yaw 180 = 背面（与运行时同向），0 = 正面
	var views = [
		{"name": "back", "pos": Vector3(0, 1.05, -3.1), "look": Vector3(0, 0.95, 0)},
		{"name": "front", "pos": Vector3(0, 1.05, 3.1), "look": Vector3(0, 0.95, 0)},
		{"name": "side", "pos": Vector3(3.0, 1.05, 0), "look": Vector3(0, 0.95, 0)},
		{"name": "backclose", "pos": Vector3(0, 1.30, -1.45), "look": Vector3(0, 1.20, 0)},
	]
	for v in views:
		cam.look_at_from_position(v["pos"], v["look"])
		for i in range(3):
			await process_frame
		var img = get_root().get_viewport().get_texture().get_image()
		var out = "res://reports/inspect-uni-%s.png" % v["name"]
		img.save_png(out)
		print("INSPECT_SAVED ", out)
	quit()

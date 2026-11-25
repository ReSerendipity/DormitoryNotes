extends SceneTree

func _init():
	var root3d = Node3D.new()
	root3d.name = "LineupRoot"
	get_root().add_child(root3d)

	var env = WorldEnvironment.new()
	var e = Environment.new()
	e.background_mode = Environment.BG_COLOR
	e.background_color = Color(0.10, 0.11, 0.13)
	e.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	e.ambient_light_color = Color(0.55, 0.58, 0.64)
	e.ambient_light_energy = 0.9
	env.environment = e
	root3d.add_child(env)

	var dl = DirectionalLight3D.new()
	dl.rotation_degrees = Vector3(-30, -35, 0)
	dl.light_energy = 1.1
	dl.shadow_enabled = true
	root3d.add_child(dl)

	var cam = Camera3D.new()
	cam.fov = 40
	root3d.add_child(cam)
	cam.look_at_from_position(Vector3(0, 1.00, 3.40), Vector3(0, 0.88, 0))

	var plane = MeshInstance3D.new()
	var pm = PlaneMesh.new()
	pm.size = Vector2(8, 8)
	var pmat = StandardMaterial3D.new()
	pmat.albedo_color = Color(0.34, 0.33, 0.31)
	pmat.roughness = 0.95
	pm.material = pmat
	plane.mesh = pm
	root3d.add_child(plane)

	var mvp = load("res://assets/art/avatar_mvp.glb").instantiate()
	mvp.name = "MvpAvatar"
	mvp.position = Vector3(-0.55, 0, 0)
	mvp.rotation_degrees = Vector3(0, 180, 0)
	root3d.add_child(mvp)

	var ai = load("res://assets/art/avatar_ai.glb").instantiate()
	ai.name = "AiAvatar"
	ai.position = Vector3(0.55, 0, 0)
	ai.rotation_degrees = Vector3(0, 180, 0)
	ai.scale = Vector3.ONE * 1.0863
	root3d.add_child(ai)
	var found = null
	for c in ai.get_children():
		if c is AnimationPlayer:
			found = c
	if found != null and found.get_animation_list().size() > 0:
		# 与运行时 PlayerAvatar.StripRootMotion 同口径：删掉 Hips 位移轨（M7AU）
		var anim = found.get_animation(found.get_animation_list()[0])
		for i in range(anim.get_track_count() - 1, -1, -1):
			if anim.track_get_type(i) == Animation.TYPE_POSITION_3D and str(anim.track_get_path(i)).ends_with(":Hips"):
				anim.remove_track(i)
		found.play(found.get_animation_list()[0])
		found.seek(0.0, true)
		found.pause()

	# 1.7m 标尺：两根，放在两个模型外侧
	for x in [-0.95, 0.95]:
		var ruler = MeshInstance3D.new()
		var bm = BoxMesh.new()
		bm.size = Vector3(0.03, 1.7, 0.03)
		var rmat = StandardMaterial3D.new()
		rmat.albedo_color = Color(0.95, 0.55, 0.15)
		rmat.emission_enabled = true
		rmat.emission = Color(0.9, 0.4, 0.05)
		bm.material = rmat
		ruler.mesh = bm
		ruler.position = Vector3(x, 0.85, 0)
		root3d.add_child(ruler)

	for i in range(4):
		await process_frame
	var img = get_root().get_viewport().get_texture().get_image()
	img.save_png("res://reports/m7au-avatar-lineup-t0.png")
	print("LINEUP_SAVED t0 ", img.get_size())
	if found != null and found.get_animation_list().size() > 0:
		found.play(found.get_animation_list()[0])
		found.seek(0.6, true)
		found.pause()
	for i in range(3):
		await process_frame
	var img2 = get_root().get_viewport().get_texture().get_image()
	img2.save_png("res://reports/m7au-avatar-lineup-t06.png")
	print("LINEUP_SAVED t06 ", img2.get_size())
	quit()





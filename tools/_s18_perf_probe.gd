extends SceneTree

# S18 性能口径（GDScript 版，用于「迁移前」基线工作树——那边没有 --p1perf）
# 与 src/P1SiteShot.cs 的 PerfMode() 同口径：同一机位（21:30 夜景主楼前）、预热 60 帧、
# 采样 240 帧整帧均值，再读一次 draw call / 三角面 / 显存。
# 用法：godot --path <项目根> -s res://tools/_s18_perf_probe.gd

func _initialize() -> void:
	var main: Node = (load("res://src/Main.tscn") as PackedScene).instantiate()
	root.add_child(main)
	for i in 90:
		await process_frame

	var tm := main.get_node_or_null("TimeManager")
	if tm != null:
		var cur := int(tm.get("CurrentTime"))
		if tm.has_method("AdvanceMinutes"):
			tm.call("AdvanceMinutes", 1290 - cur)

	var player := main.get_node_or_null("Player")
	if player == null:
		print("P1PERF_NO_PLAYER")
		quit(1)
		return
	var cam := player.get_node_or_null("Camera3D") as Camera3D
	if cam == null:
		print("P1PERF_NO_CAM")
		quit(1)
		return
	# 与 Shoot() 一致：相机提到眼高 1.45、玩家可视子树隐藏（只留相机）
	for c in player.get_children():
		if c is Node3D and c != cam and not (c is Light3D):
			(c as Node3D).visible = false
	cam.top_level = true
	cam.global_position = Vector3(-14.0, 1.65, -30.0)
	cam.rotation = Vector3(0.09, 0.0, 0.0)
	var hud := root.find_child("HUDCanvas", true, false)
	if hud is CanvasLayer:
		(hud as CanvasLayer).visible = false

	# 归因开关：--perf-noshadow 关掉所有平行光阴影，用来分离「主 pass / 阴影 pass」成本。
	var args := OS.get_cmdline_user_args()
	if args.has("--perf-noshadow"):
		var n := 0
		for sun in _collect_suns(root):
			if sun.shadow_enabled:
				sun.shadow_enabled = false
				n += 1
		print("P1PERF_AB noshadow=%d" % n)

	for i in 60:
		await process_frame

	var samples := 240
	var t0 := Time.get_ticks_usec()
	for i in samples:
		await process_frame
	var sum := (Time.get_ticks_usec() - t0) / 1000000.0

	var dc := int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
	var prim := int(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME))
	var vram := Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED) / (1024.0 * 1024.0)
	print("P1PERF frame_ms=%.2f dc=%d prim=%d vram_mb=%.0f samples=%d" % [sum / samples * 1000.0, dc, prim, vram, samples])
	quit(0)


func _collect_suns(node: Node) -> Array:
	var out := []
	if node is DirectionalLight3D:
		out.append(node)
	for c in node.get_children():
		out.append_array(_collect_suns(c))
	return out

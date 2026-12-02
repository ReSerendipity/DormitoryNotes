extends SceneTree
## S08 勘察：FBX 节点树 / 骨骼 / 动画轨道 / 网格数组。
## 用法：godot --headless --path . --script tools/probe_student_rig.gd -- <资源路径> [...]

func _init() -> void:
	var argv := OS.get_cmdline_user_args()
	if argv.is_empty():
		push_error("usage: -- <resource> [...]")
		quit(1)
		return
	for path in argv:
		print("=== ", path)
		var ps: PackedScene = load(path)
		if ps == null:
			print("  LOAD_FAIL")
			continue
		var root := ps.instantiate()
		_dump(root, 0)
		for sk in _find(root, "Skeleton3D"):
			print("  SKELETON ", sk.name, " bones=", sk.get_bone_count())
			for i in sk.get_bone_count():
				var rst: Transform3D = sk.get_bone_rest(i)
				print("    BONE ", i, " '", sk.get_bone_name(i), "'",
					" parent=", sk.get_bone_parent(i),
					" rest_pos=", rst.origin,
					" rest_rot=", rst.basis.get_rotation_quaternion())
			print("    skeleton_path=", sk.get_path())
		for ap in _find(root, "AnimationPlayer"):
			print("  ANIMPLAYER ", ap.name, " path=", ap.get_path())
			for clip in ap.get_animation_list():
				var a: Animation = ap.get_animation(clip)
				if clip != "walk" and clip != "idle":
					continue
				print("    CLIP ", clip, " len=", a.length, " tracks=", a.get_track_count(),
					" loop=", a.loop_mode)
				for t in a.get_track_count():
					print("      TRACK ", t, " type=", a.track_get_type(t),
						" path=", a.track_get_path(t))
		root.free()
	quit(0)

func _find(node: Node, type: String) -> Array:
	var out := []
	if node.is_class(type):
		out.append(node)
	for c in node.get_children():
		out.append_array(_find(c, type))
	return out

func _dump(node: Node, depth: int) -> void:
	var extra := ""
	if node is MeshInstance3D:
		var mi := node as MeshInstance3D
		var m := mi.mesh
		if m:
			var st := m.surface_get_arrays(0)
			var kinds := []
			for k in st.size():
				kinds.append(str(typeof(st[k])))
			extra = " aabb=" + str(m.get_aabb()) + " arrays=" + str(kinds)
		extra += " skel=" + str(mi.skeleton)
	print("  ".repeat(depth), node.name, " [", node.get_class(), "]", extra)
	for c in node.get_children():
		_dump(c, depth + 1)

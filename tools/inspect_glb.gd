extends SceneTree

func _init() -> void:
	var args := OS.get_cmdline_user_args()
	var path := "res://assets/art/tuanjie_avatar_v2_texwalk.glb"
	for a in args:
		if a.begins_with("res://"):
			path = a
	var packed: PackedScene = load(path)
	if packed == null:
		print("LOAD_FAIL ", path)
		quit(1)
		return
	var root: Node = packed.instantiate()
	get_root().add_child(root)
	print("TARGET ", path)
	var skels := 0
	var anims := 0
	var meshes := 0
	var stack: Array = [root]
	while stack.size() > 0:
		var n: Node = stack.pop_back()
		for c in n.get_children():
			stack.append(c)
		if n is Skeleton3D:
			skels += 1
			print("SKEL ", n.name, " bones=", n.get_bone_count())
		if n is AnimationPlayer:
			anims += 1
			for clip in n.get_animation_list():
				var a: Animation = n.get_animation(clip)
				print("ANIM ", clip, " len=", a.length, " tracks=", a.get_track_count())
		if n is MeshInstance3D and n.mesh != null:
			meshes += 1
			var mesh: Mesh = n.mesh
			print("MESH ", n.name, " surfs=", mesh.get_surface_count(), " aabb=", mesh.get_aabb().size)
			for i in range(mesh.get_surface_count()):
				var mat: Material = mesh.surface_get_material(i)
				if mat is StandardMaterial3D:
					var sm: StandardMaterial3D = mat
					print("  MAT", i, " albedo_tex=", sm.albedo_texture != null, " normal=", sm.normal_texture != null, " metallic=", sm.metallic, " rough=", sm.roughness, " vertexcolor=", sm.vertex_color_use_as_albedo)
	print("SUMMARY skels=", skels, " anims=", anims, " meshes=", meshes)
	quit(0)

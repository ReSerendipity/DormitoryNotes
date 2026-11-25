extends SceneTree

func _init():
	var packed = load("res://assets/art/avatar_ai.glb")
	var root = packed.instantiate()
	get_root().add_child(root)
	var ap = null
	var stack = [root]
	while stack.size() > 0:
		var n = stack.pop_back()
		for c in n.get_children():
			stack.append(c)
		if n is AnimationPlayer and ap == null:
			ap = n
	if ap == null:
		print("NO_ANIM")
		quit()
		return
	var name = ap.get_animation_list()[0]
	var anim = ap.get_animation(name)
	print("ANIM ", name, " length=", anim.length, " tracks=", anim.get_track_count())
	for i in range(anim.get_track_count()):
		var t = anim.track_get_type(i)
		var p = anim.track_get_path(i)
		var keys = anim.track_get_key_count(i)
		var tname = ["VALUE","POSITION","ROTATION","SCALE","METHOD","BEZIER","BLEND"][t] if t < 7 else str(t)
		print("TRACK ", i, " ", tname, " ", p, " keys=", keys)
		if (t == 1 or t == 3) and keys > 0:
			print("   k0=", anim.track_get_key_value(i, 0), " @", anim.track_get_key_time(i, 0))
			var mid = 0
			for k in range(keys):
				if abs(anim.track_get_key_time(i, k) - 0.6) < 0.2:
					mid = k
					break
			print("   k@0.6=", anim.track_get_key_value(i, mid), " @", anim.track_get_key_time(i, mid))
			print("   kLast=", anim.track_get_key_value(i, keys - 1), " @", anim.track_get_key_time(i, keys - 1))
	quit()

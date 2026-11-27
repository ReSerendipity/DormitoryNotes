extends SceneTree
# M7BR 调研（一次性）：手臂骨绕局部 X/Y/Z 各转一次，看肘、手往哪走，定收臂用哪个轴、什么符号。
# 每个轴单独测：先恢复快照姿态，再只转一根骨，量完再恢复——不会像早期 probe_axes 那样逐帧累加。
# 用法：godot --headless --path . --script tools/probe_arm_axes.gd -- <骨名> <X|Y|Z> <角度>

var bone_name := "LeftArm"
var axis_name := "X"
var angle_deg := 30.0

var frame := 0
var model: Node3D
var skel: Skeleton3D
var ap: AnimationPlayer
var snapshot: Array[Quaternion] = []
var watched := ["LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm", "RightHand"]
var baseline := {}

func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() >= 1:
		bone_name = args[0]
	if args.size() >= 2:
		axis_name = args[1].to_upper()
	if args.size() >= 3:
		angle_deg = float(args[2])
	var packed := load("res://assets/art/tuanjie_avatar_v2_uni.glb") as PackedScene
	model = packed.instantiate() as Node3D
	model.scale = Vector3.ONE * 1.07
	model.rotation_degrees = Vector3(0, 180, 0)
	root.add_child(model)

func _world(bone: String) -> Vector3:
	var idx := skel.find_bone(bone)
	return skel.global_transform * skel.get_bone_global_pose(idx).origin

func _snap() -> void:
	snapshot.clear()
	for i in skel.get_bone_count():
		snapshot.append(skel.get_bone_pose_rotation(i))

func _restore() -> void:
	for i in skel.get_bone_count():
		skel.set_bone_pose_rotation(i, snapshot[i])

func _process(_delta: float) -> bool:
	frame += 1
	if frame == 3:
		skel = model.find_children("*", "Skeleton3D", true, false)[0] as Skeleton3D
		ap = model.find_children("*", "AnimationPlayer", true, false)[0] as AnimationPlayer
		ap.play(ap.get_animation_list()[0])
		ap.seek(0.25, true)
		ap.stop()
		_snap()
		for b in watched:
			baseline[b] = _world(b)
	elif frame == 6:
		var axis := Vector3.RIGHT
		if axis_name == "Y":
			axis = Vector3.UP
		elif axis_name == "Z":
			axis = Vector3.BACK
		var idx := skel.find_bone(bone_name)
		_restore()
		var q := skel.get_bone_pose_rotation(idx)
		skel.set_bone_pose_rotation(idx, q * Quaternion(axis, deg_to_rad(angle_deg)))
	elif frame == 9:
		var out := bone_name + " " + axis_name + " " + str(angle_deg) + "deg:"
		for b in watched:
			out += " " + b + " d=" + str((_world(b) - baseline[b]).snapped(Vector3.ONE * 0.001))
		print(out)
		quit()
	return false

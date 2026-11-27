extends SceneTree
# M7BP 调研（一次性）：逐骨绕局部 X 旋转 +40°，看膝/踝/趾往哪走，定符号。
# 用法：godot --headless --path . --script tools/probe_axes.gd -- <骨名> <角度>

var bone_name := "LeftUpLeg"
var angle_deg := 40.0
var frame := 0
var model: Node3D
var skel: Skeleton3D
var ap: AnimationPlayer
var tweaker: Node
var before := {}

func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() >= 1:
		bone_name = args[0]
	if args.size() >= 2:
		angle_deg = float(args[1])
	var packed := load("res://assets/art/tuanjie_avatar_v2_uni.glb") as PackedScene
	model = packed.instantiate() as Node3D
	model.scale = Vector3.ONE * 1.07
	model.rotation_degrees = Vector3(0, 180, 0)
	root.add_child(model)

func _process(_delta: float) -> bool:
	frame += 1
	if frame == 3:
		skel = model.find_children("*", "Skeleton3D", true, false)[0] as Skeleton3D
		ap = model.find_children("*", "AnimationPlayer", true, false)[0] as AnimationPlayer
		ap.play(ap.get_animation_list()[0])
		ap.seek(0.0, true)
		ap.stop()
		for b in ["LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase", "RightUpLeg", "RightLeg", "RightFoot"]:
			before[b] = skel.global_transform * skel.get_bone_global_pose(skel.find_bone(b)).origin
	elif frame == 5:
		tweaker = load("res://tools/tweaker.gd").new()
		tweaker.skel = skel
		tweaker.bone = skel.find_bone(bone_name)
		tweaker.angle = deg_to_rad(angle_deg)
		tweaker.process_priority = 1000
		root.add_child(tweaker)
	elif frame == 9:
		var out := bone_name + " " + str(angle_deg) + "deg:"
		for b in before.keys():
			var now: Vector3 = skel.global_transform * skel.get_bone_global_pose(skel.find_bone(b)).origin
			out += " " + b + " d=" + str((now - before[b]).snapped(Vector3.ONE * 0.001))
		print(out)
		quit()
	return false

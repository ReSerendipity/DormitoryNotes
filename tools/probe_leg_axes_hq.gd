extends SceneTree
# HQ 腿部轴向探针：左右大腿分别绕局部 X 正转 20°，看脚踝世界位移方向。
# 用法：godot --headless --path . --script tools/probe_leg_axes_hq.gd

const GLB := "res://assets/art/models/avatar/ai_hero_v4_hq.glb"
const BONES := ["Left_UpperLeg", "Right_UpperLeg", "Left_LowerLeg", "Right_LowerLeg", "Left_Foot", "Right_Foot"]
var frame := 0
var model: Node3D
var skel: Skeleton3D

func _initialize() -> void:
	var packed := load(GLB) as PackedScene
	model = packed.instantiate() as Node3D
	model.scale = Vector3.ONE * 1.07
	model.rotation_degrees = Vector3(0, 180, 0)
	root.add_child(model)

func foot_world() -> Dictionary:
	var out := {}
	for b in BONES:
		var idx := skel.find_bone(b)
		out[b] = skel.global_transform * skel.get_bone_global_pose(idx).origin
	return out

func _process(_delta: float) -> bool:
	frame += 1
	if frame == 3:
		skel = model.find_children("*", "Skeleton3D", true, false)[0] as Skeleton3D
		print("BONES_OK ", skel.find_bone("Left_UpperLeg"), " ", skel.find_bone("Right_UpperLeg"))
		var names: Array[String] = []
		for i in skel.get_bone_count():
			names.append(skel.get_bone_name(i))
		print("ALL_BONES ", ", ".join(names))
	elif frame == 5:
		var base := foot_world()
		for probe in [["Left_UpperLeg", 1.0], ["Right_UpperLeg", 1.0], ["Left_LowerLeg", 1.0], ["Right_LowerLeg", 1.0],
				["Left_UpperLeg", -1.0], ["Right_UpperLeg", -1.0]]:
			skel.reset_bone_poses()
			var idx := skel.find_bone(probe[0])
			var q := skel.get_bone_pose_rotation(idx)
			skel.set_bone_pose_rotation(idx, q * Quaternion(Vector3.RIGHT, deg_to_rad(20.0) * probe[1]))
			var now := foot_world()
			var sb := "%-10s %+.0fdeg:" % [probe[0], 20.0 * probe[1]]
			for b in ["Left_Foot", "Right_Foot"]:
				var d: Vector3 = now[b] - base[b]
				sb += " %s d=(%.3f, %.3f, %.3f)" % [b, d.x, d.y, d.z]
			print(sb)
		quit()
	return false

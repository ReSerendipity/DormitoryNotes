extends SceneTree
# M7BP 调研（一次性）：扫一遍步行循环，找「两脚踝都贴着地面」的定格帧。
# 用法：godot --headless --path . --script tools/probe_idle_frame.gd

var frame := 0
var model: Node3D
var skel: Skeleton3D
var ap: AnimationPlayer
var t := 0.0

func _initialize() -> void:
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
		ap.speed_scale = 0.0
		return false
	if frame > 3:
		if t > 2.0:
			quit()
			return false
		ap.seek(t, true)
		var fl: Vector3 = skel.global_transform * skel.get_bone_global_pose(skel.find_bone("LeftFoot")).origin
		var fr: Vector3 = skel.global_transform * skel.get_bone_global_pose(skel.find_bone("RightFoot")).origin
		print("t=%.2f ankleL=%.3f ankleR=%.3f diff=%.3f" % [t, fl.y, fr.y, abs(fl.y - fr.y)])
		t += 0.05
	return false

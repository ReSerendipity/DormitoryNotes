extends SceneTree
## M7BO：量 AI 主角步行 clip 的「步幅 / 周期 / 隐含地速」。
##
## 目的：`PlayerAvatar.UpdateAiWalk` 现在的 SpeedScale 是 `0.85 + speed*0.12` 的经验映射，
## 与真实位移无关，走起来脚会打滑。要按「速度 × 周期 / 步幅」反解播放速率，先得把
## 步幅（单脚在一个周期里相对髋部的前后行程）与参考地速量出来。
##
## 用法：
##   godot --headless --path . --script tools/probe_stride.gd [-- glb相对路径]
##
## 输出：每条动画的长度、每只脚沿前向/侧向的行程、按 2×步幅/周期 估算的隐含地速。
## 注意：AnimationPlayer 只有在场景进树、跑过一帧之后才会把姿态写进骨骼，
## 所以采样放在 _process 里逐帧推进，不在 _initialize 里一气呵成。

const SAMPLES := 96

var _anim: AnimationPlayer
var _skel: Skeleton3D
var _hips: int = -1
var _feet: Array[int] = []
var _anim_names: PackedStringArray
var _anim_index := 0
var _sample := 0
var _track: Dictionary = {}
var _printed_header := false


func _initialize() -> void:
	var rel := "res://assets/art/tuanjie_avatar_v2_texwalk.glb"
	var args := OS.get_cmdline_user_args()
	if args.size() > 0:
		rel = args[0]
	var packed := load(rel) as PackedScene
	if packed == null:
		push_error("load failed: " + rel)
		quit(2)
		return
	var root := packed.instantiate()
	get_root().add_child(root)

	for node in root.find_children("*", "AnimationPlayer", true, false):
		_anim = node as AnimationPlayer
		if _anim != null:
			break
	for node in root.find_children("*", "Skeleton3D", true, false):
		_skel = node as Skeleton3D
		if _skel != null:
			break
	if _anim == null or _skel == null:
		push_error("no AnimationPlayer/Skeleton3D in " + rel)
		quit(3)
		return

	print("PROBE_STRIDE glb=%s bones=%d anims=%d" % [rel, _skel.get_bone_count(), _anim.get_animation_list().size()])
	for i in _skel.get_bone_count():
		var bn := _skel.get_bone_name(i)
		var low := bn.to_lower()
		if low.contains("foot") or low.contains("toe") or low.contains("ankle") \
				or low.contains("shin") or low.contains("calf") or low.contains("thigh") \
				or low.contains("hip") or low.contains("pelvis"):
			var parent := _skel.get_bone_parent(i)
			print("  bone[%d] %s parent=%s" % [i, bn, "<root>" if parent < 0 else _skel.get_bone_name(parent)])

	for i in _skel.get_bone_count():
		var low := _skel.get_bone_name(i).to_lower()
		if low.contains("hips") or low.contains("pelvis"):
			_hips = i
		if low.contains("foot") or low.contains("toe"):
			_feet.append(i)
	if _hips < 0 or _feet.is_empty():
		push_error("no hips/foot bone")
		quit(4)
		return
	print("PROBE_STRIDE hips=%s feet=%s" % [_skel.get_bone_name(_hips), _feet.map(func(i): return _skel.get_bone_name(i))])
	for i in _skel.get_bone_count():
		var low := _skel.get_bone_name(i).to_lower()
		if low == "hips" or low.contains("upleg") or low == "leftleg" or low == "rightleg" \
				or low == "leftfoot" or low == "rightfoot" or low.contains("spine"):
			print("PROBE_STRIDE rest[%d] %s origin=%s" % [i, _skel.get_bone_name(i), _skel.get_bone_global_rest(i).origin])

	_anim_names = _anim.get_animation_list()
	for n in _anim_names:
		var a := _anim.get_animation(n)
		print("PROBE_STRIDE anim=%s length=%.3f loop=%d tracks=%d" % [n, a.length, a.loop_mode, a.get_track_count()])
		for ti in a.get_track_count():
			var p := str(a.track_get_path(ti))
			if p.ends_with(":Hips") or p.ends_with(":Root"):
				if a.track_get_type(ti) == Animation.TYPE_POSITION_3D:
					var lo := Vector3(INF, INF, INF)
					var hi := Vector3(-INF, -INF, -INF)
					for k in a.track_get_key_count(ti):
						var v: Vector3 = a.track_get_key_value(ti, k)
						lo = Vector3(min(lo.x, v.x), min(lo.y, v.y), min(lo.z, v.z))
						hi = Vector3(max(hi.x, v.x), max(hi.y, v.y), max(hi.z, v.z))
					print("PROBE_STRIDE track=%s range=%s..%s span=%.4f,%.4f,%.4f keys=%d first=%s last=%s" %
						[p, lo, hi, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z, a.track_get_key_count(ti),
						 a.track_get_key_value(ti, 0), a.track_get_key_value(ti, a.track_get_key_count(ti) - 1)])
				else:
					print("PROBE_STRIDE track=%s type=%d" % [p, a.track_get_type(ti)])
	_start_anim(0)


func _process(_delta: float) -> bool:
	if _anim == null or _anim_index >= _anim_names.size():
		return true
	var anim_name := _anim_names[_anim_index]
	var length: float = _anim.get_animation(anim_name).length
	if length <= 0.001:
		_anim_index += 1
		_start_anim(_anim_index)
		return false

	var t: float = length * float(_sample) / float(SAMPLES)
	_anim.seek(t, true)
	_skel.force_update_all_bone_transforms()
	var hip_local: Vector3 = _skel.get_bone_global_pose(_hips).origin
	if _sample == 0:
		var f0: Vector3 = _skel.get_bone_global_pose(_feet[0]).origin
		print("PROBE_STRIDE t=0 hips=%s foot=%s skelRot=%s" % [hip_local, f0, _skel.global_transform.basis.get_euler()])
	for f in _feet:
		var foot_local: Vector3 = _skel.get_bone_global_pose(f).origin
		var d: Vector3 = foot_local - hip_local
		var rec: Dictionary = _track[f]
		rec["fwd_min"] = min(rec["fwd_min"], d.z)
		rec["fwd_max"] = max(rec["fwd_max"], d.z)
		rec["lat_min"] = min(rec["lat_min"], d.x)
		rec["lat_max"] = max(rec["lat_max"], d.x)
		rec["y_min"] = min(rec["y_min"], d.y)
		rec["y_max"] = max(rec["y_max"], d.y)
		rec["abs_min"] = min(rec["abs_min"], foot_local.y)
		rec["abs_max"] = max(rec["abs_max"], foot_local.y)

	_sample += 1
	if _sample <= SAMPLES:
		return false

	var strides: Array[float] = []
	for f in _feet:
		var rec: Dictionary = _track[f]
		var fwd: float = rec["fwd_max"] - rec["fwd_min"]
		var lat: float = rec["lat_max"] - rec["lat_min"]
		var vy: float = rec["y_max"] - rec["y_min"]
		strides.append(max(fwd, vy))
		print("PROBE_STRIDE anim=%s len=%.3fs bone=%s relRangeX=%.3f relRangeY=%.3f relRangeZ=%.3f absY=%.3f..%.3f" %
			[anim_name, length, _skel.get_bone_name(f), lat, vy, fwd, rec["abs_min"], rec["abs_max"]])
	var step: float = 0.0
	for v in strides:
		step = max(step, v)
	var cycle_dist := step * 2.0
	var implied := cycle_dist / length
	print("PROBE_STRIDE anim=%s step=%.3f cycle_dist=%.3f implied_speed=%.3f m/s (ratio walk4=%.2f sprint6.5=%.2f)" %
		[anim_name, step, cycle_dist, implied,
		 4.0 / max(implied, 0.001), 6.5 / max(implied, 0.001)])
	_anim_index += 1
	_start_anim(_anim_index)
	return _anim_index >= _anim_names.size()


func _start_anim(index: int) -> void:
	if index >= _anim_names.size():
		return
	_track.clear()
	for f in _feet:
		_track[f] = {"fwd_min": INF, "fwd_max": -INF, "lat_min": INF, "lat_max": -INF, "y_min": INF, "y_max": -INF, "abs_min": INF, "abs_max": -INF}
	_sample = 0
	_anim.play(_anim_names[index])
	_anim.seek(0.0, true)

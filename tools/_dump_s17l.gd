extends SceneTree

# S17 复检 L：K2 机位（-14,1.65,-84 / yaw -24 / pitch 4.58°）对 4 个像素打世界射线，
# 定位驳岸上那圈「黑方块」和湖面那块「白片」到底是什么节点。
# 用法：godot --headless --path . -s res://tools/_dump_s17l.gd

const CAM_POS := Vector3(-18.7, 1.65, -89.3)
const YAW_DEG := -50.0
const PITCH_DEG := -6.88
const FOV_V := 75.0
const VP := Vector2(1920.0, 1080.0)
const PIXELS := [
	Vector2(195.0, 705.0),
	Vector2(322.0, 705.0),
	Vector2(1095.0, 592.0),
]

func _walk(n: Node, out: Array) -> void:
	out.append(n)
	for c in n.get_children():
		_walk(c, out)

func _aabb_hit(origin: Vector3, dir: Vector3, a: AABB) -> float:
	var tmin := -INF
	var tmax := INF
	for i in 3:
		var o: float = origin[i]
		var d: float = dir[i]
		if absf(d) < 1e-6:
			if o < a.position[i] or o > a.end[i]:
				return -1.0
			continue
		var t1 := (a.position[i] - o) / d
		var t2 := (a.end[i] - o) / d
		if t1 > t2:
			var tmp := t1
			t1 = t2
			t2 = tmp
		tmin = maxf(tmin, t1)
		tmax = minf(tmax, t2)
		if tmin > tmax:
			return -1.0
	return tmin if tmax > 0.0 else -1.0

func _initialize() -> void:
	var packed: PackedScene = load("res://src/Main.tscn")
	var main: Node = packed.instantiate()
	root.add_child(main)
	await process_frame
	await process_frame

	var all: Array = []
	_walk(main, all)
	var basis := Basis.from_euler(Vector3(deg_to_rad(PITCH_DEG), deg_to_rad(YAW_DEG), 0.0))

	for pix in PIXELS:
		var aspect := VP.x / VP.y
		var tan_v := tan(deg_to_rad(FOV_V) * 0.5)
		var ndc := Vector2(pix.x / VP.x * 2.0 - 1.0, 1.0 - pix.y / VP.y * 2.0)
		var dir_cam := Vector3(ndc.x * aspect * tan_v, ndc.y * tan_v, -1.0).normalized()
		var d := (basis * dir_cam).normalized()
		var hits: Array = []
		for n in all:
			if n is MeshInstance3D and (n as MeshInstance3D).mesh != null:
				var mi := n as MeshInstance3D
				var a: AABB = mi.mesh.get_aabb()
				var inv := mi.global_transform.affine_inverse()
				var t := _aabb_hit(inv * CAM_POS, inv.basis * d, a)
				if t >= 0.0:
					hits.append([t, str(mi.get_path()), a.size])
			elif n is MultiMeshInstance3D and (n as MultiMeshInstance3D).multimesh != null:
				var mm := (n as MultiMeshInstance3D).multimesh
				if mm.mesh == null:
					continue
				var a2: AABB = mm.mesh.get_aabb()
				for i in mm.instance_count:
					var xf: Transform3D = (n as Node3D).global_transform * mm.get_instance_transform(i)
					var inv2 := xf.affine_inverse()
					var t2 := _aabb_hit(inv2 * CAM_POS, inv2.basis * d, a2)
					if t2 >= 0.0:
						hits.append([t2, "%s#%d" % [str((n as Node).get_path()), i], a2.size])
		hits.sort_custom(func(a, b): return a[0] < b[0])
		print("DUMPL pix=", pix)
		for k in mini(4, hits.size()):
			print("    t=%.2f  %s  size=%s" % [hits[k][0], hits[k][1], str(hits[k][2])])
	quit()

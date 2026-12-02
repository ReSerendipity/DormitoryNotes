extends SceneTree

# S17 复检 H：从 K2 机位对像素 (960,640) 做世界射线，对全部 mesh/multimesh 做 AABB 求交，
# 打印最近命中（定位湖心黑块到底是什么）。
# 用法：godot --headless --path . -s res://tools/_dump_s17h.gd

const CAM_POS := Vector3(-6.0, 1.65, -82.5)
const PITCH_DEG := 5.7
const FOV_V := 75.0
const VP := Vector2(1920.0, 1080.0)
const PIX := Vector2(960.0, 645.0)

func _walk(node: Node, out: Array) -> void:
	out.append(node)
	for c in node.get_children():
		_walk(c, out)

func _ray() -> Array:
	var aspect := VP.x / VP.y
	var tan_v := tan(deg_to_rad(FOV_V) * 0.5)
	var ndc := Vector2(PIX.x / VP.x * 2.0 - 1.0, 1.0 - PIX.y / VP.y * 2.0)
	var dir_cam := Vector3(ndc.x * aspect * tan_v, ndc.y * tan_v, -1.0).normalized()
	var basis := Basis.from_euler(Vector3(deg_to_rad(PITCH_DEG), 0.0, 0.0))
	return [CAM_POS, (basis * dir_cam).normalized()]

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
	var main := packed.instantiate()
	root.add_child(main)
	await process_frame
	await process_frame

	var all: Array = []
	_walk(main, all)
	var r := _ray()
	var o: Vector3 = r[0]
	var d: Vector3 = r[1]
	print("DUMP ray o=", o, " d=", d)
	var hits: Array = []
	for n in all:
		if n is MeshInstance3D and (n as MeshInstance3D).mesh != null:
			var mi := n as MeshInstance3D
			var a: AABB = mi.mesh.get_aabb()
			var inv := mi.global_transform.affine_inverse()
			var lo := inv * o
			var ld := (inv.basis * d)
			var t := _aabb_hit(lo, ld, a)
			if t >= 0.0:
				hits.append([t, mi.get_path(), a.size])
		elif n is MultiMeshInstance3D and (n as MultiMeshInstance3D).multimesh != null:
			var mm := (n as MultiMeshInstance3D).multimesh
			var a2: AABB = mm.mesh.get_aabb()
			for i in mm.instance_count:
				var xf: Transform3D = (n as Node3D).global_transform * mm.get_instance_transform(i)
				var inv2 := xf.affine_inverse()
				var t2 := _aabb_hit(inv2 * o, inv2.basis * d, a2)
				if t2 >= 0.0:
					hits.append([t2, (n as Node).get_path(), a2.size, i])
	hits.sort_custom(func(x, y): return x[0] < y[0])
	for h in hits.slice(0, 12):
		var p: Vector3 = o + d * float(h[0])
		print("    t=", snappedf(h[0], 0.01), " ", h[1], " size=", h[2], " at=", p.snapped(Vector3(0.01, 0.01, 0.01)),
			("" if h.size() < 4 else " inst=" + str(h[3])))
	quit()

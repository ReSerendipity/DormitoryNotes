extends SceneTree
func _init():
    for path in ["res://assets/art/models/dorm/dorm_bed_quilt.glb", "res://assets/art/models/dorm/dorm_door_frame.glb", "res://assets/art/models/dorm/dorm_bed_single.glb"]:
        print("=== ", path)
        var p = load(path)
        var n = p.instantiate()
        print_tree(n)
        n.free()
    quit()
func print_tree(n, depth=0):
    print("  ".repeat(depth), n.name, " ", n.get_class(), " xf=", n.transform)
    for c in n.get_children():
        print_tree(c, depth+1)

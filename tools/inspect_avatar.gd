extends SceneTree
func _init():
    var packed = load("res://assets/art/avatar_mvp.glb")
    if packed == null:
        print("LOAD_FAIL")
        quit()
        return
    var root = packed.instantiate()
    get_root().add_child(root)
    print("ROOT ", root.name, " pos=", root.position, " rot=", root.rotation_degrees)
    var stack = [root]
    while stack.size() > 0:
        var n = stack.pop_back()
        for c in n.get_children():
            stack.append(c)
        if n is MeshInstance3D and n.mesh != null:
            var aabb = n.mesh.get_aabb()
            var xf = n.global_transform
            var center = xf * aabb.get_center()
            var mname = ""
            if n.mesh.get_surface_count() > 0 and n.mesh.surface_get_material(0) != null:
                mname = n.mesh.surface_get_material(0).resource_name
            print("MESH ", n.name, " mat=", mname, " center=", center, " size=", aabb.size, " scale=", n.global_transform.basis.get_scale())
    quit()

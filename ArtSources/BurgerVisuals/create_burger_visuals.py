import math
import os
import random

import bpy
from mathutils import Vector


OUT_DIR = os.path.dirname(os.path.abspath(__file__))
UNITY_FBX = os.path.abspath(os.path.join(OUT_DIR, "../../beach-cafe/Assets/BeachRestaurant/Models/Supplies/Burger Ingredient Visuals.fbx"))
BLEND_FILE = os.path.join(OUT_DIR, "BurgerIngredientVisuals.blend")
RENDER_FILE = os.path.join(OUT_DIR, "BurgerIngredientVisuals.png")


def material(name, color, roughness=0.43):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = roughness
    return mat


def surface_mesh(name, profile, segments, mat, wave=0.0, phases=(0.0, 0.0), base_material=None, top_material=None):
    # profile is a sequence of (vertical coordinate, radius) from bottom to top.
    vertices = []
    rings = []
    for y, radius in profile:
        ring = []
        if radius == 0:
            ring.append(len(vertices))
            vertices.append((0, 0, y))
            rings.append(ring)
            continue
        for i in range(segments):
            angle = 2 * math.pi * i / segments
            variation = wave * (0.58 * math.sin(3 * angle + phases[0]) + 0.30 * math.sin(7 * angle + phases[1]) + 0.12 * math.sin(11 * angle))
            r = radius * (1 + variation)
            ring.append(len(vertices))
            vertices.append((r * math.cos(angle), r * math.sin(angle), y))
        rings.append(ring)

    faces = []
    face_materials = []
    for ring_index, (ring_a, ring_b) in enumerate(zip(rings, rings[1:])):
        material = mat
        if ring_index == 0 and base_material:
            material = base_material
        elif ring_index == len(rings) - 2 and len(ring_b) == 1 and top_material:
            material = top_material
        material_index = 0
        if base_material and material == base_material:
            material_index = 1
        if top_material and material == top_material:
            material_index = 2 if base_material else 1
        if len(ring_a) == 1:
            for i in range(segments):
                faces.append((ring_a[0], ring_b[(i + 1) % segments], ring_b[i]))
                face_materials.append(material_index)
        elif len(ring_b) == 1:
            for i in range(segments):
                faces.append((ring_a[i], ring_a[(i + 1) % segments], ring_b[0]))
                face_materials.append(material_index)
        else:
            for i in range(segments):
                j = (i + 1) % segments
                faces.append((ring_a[i], ring_a[j], ring_b[j], ring_b[i]))
                face_materials.append(material_index)

    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(mat)
    if base_material:
        mesh.materials.append(base_material)
    if top_material:
        mesh.materials.append(top_material)
    mesh.update()
    for polygon, material_index in zip(mesh.polygons, face_materials):
        polygon.material_index = material_index
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for polygon in mesh.polygons:
        polygon.use_smooth = len(polygon.vertices) == 4
    return obj


def height_at_radius(profile, radius):
    upper = [(r, y) for y, r in profile if r > 0 and y >= -0.28]
    upper.sort(key=lambda pair: pair[0], reverse=True)
    if radius >= upper[0][0]:
        return upper[0][1]
    for (r0, y0), (r1, y1) in zip(upper, upper[1:]):
        if r0 >= radius >= r1:
            t = (radius - r1) / max(1e-5, r0 - r1)
            return y1 + (y0 - y1) * t
    return upper[-1][1]


def sesame_mesh(name, profile, count, seed_material):
    random.seed(231)
    vertices = []
    faces = []
    segments = 8
    rings = 5
    for _ in range(count):
        radius = random.uniform(0.06, 0.35)
        angle = random.uniform(0, 2 * math.pi)
        x, z = radius * math.cos(angle), radius * math.sin(angle)
        height = height_at_radius(profile, radius) + 0.009

        r0, r1 = max(0.0, radius - 0.04), radius + 0.04
        slope = (height_at_radius(profile, r1) - height_at_radius(profile, r0)) / max(0.001, r1 - r0)
        normal = Vector((-slope * math.cos(angle), -slope * math.sin(angle), 1.0)).normalized()
        tangent = Vector((-math.sin(angle), math.cos(angle), 0.0)).normalized()
        spin = random.uniform(0, 2 * math.pi)
        major = (tangent * math.cos(spin) + normal.cross(tangent) * math.sin(spin)).normalized()
        minor = normal.cross(major).normalized()
        length = random.uniform(0.018, 0.025)
        width = random.uniform(0.008, 0.012)
        thickness = random.uniform(0.012, 0.016)
        center = Vector((x, z, height))
        base = len(vertices)
        vertices.append(tuple(center + normal * thickness))
        for j in range(1, rings):
            phi = math.pi * j / rings
            for i in range(segments):
                theta = 2 * math.pi * i / segments
                point = center + major * (math.sin(phi) * math.cos(theta) * length)
                point += minor * (math.sin(phi) * math.sin(theta) * width)
                point += normal * (math.cos(phi) * thickness)
                vertices.append(tuple(point))
        bottom = len(vertices)
        vertices.append(tuple(center - normal * thickness))
        first_ring = base + 1
        for i in range(segments):
            faces.append((base, first_ring + i, first_ring + (i + 1) % segments))
        for j in range(rings - 2):
            ring_a = first_ring + j * segments
            ring_b = ring_a + segments
            for i in range(segments):
                nxt = (i + 1) % segments
                faces.append((ring_a + i, ring_b + i, ring_b + nxt, ring_a + nxt))
        last_ring = first_ring + (rings - 2) * segments
        for i in range(segments):
            faces.append((last_ring + i, bottom, last_ring + (i + 1) % segments))

    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(seed_material)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    return obj


def seasoning_mesh(name, mat):
    random.seed(417)
    verts, faces = [], []
    for _ in range(32):
        angle = random.uniform(0, 2 * math.pi)
        radius = random.uniform(0.08, 0.40)
        center = Vector((radius * math.cos(angle), radius * math.sin(angle), 0.489))
        size = random.uniform(0.007, 0.014)
        base = len(verts)
        verts.extend([
            tuple(center + Vector((size, 0, 0))), tuple(center + Vector((-size, 0.002, 0))),
            tuple(center + Vector((0, size, 0))), tuple(center + Vector((0, -size, 0)))
        ])
        faces.extend([(base, base + 2, base + 1), (base, base + 1, base + 3), (base, base + 3, base + 2), (base + 1, base + 2, base + 3)])
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(mat)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def point_camera(camera, point):
    camera.rotation_euler = (Vector(point) - camera.location).to_track_quat("-Z", "Y").to_euler()


def build():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

    crust = material("Golden Bun Crust", (0.78, 0.40, 0.12), 0.4)
    crumb = material("Soft Cut Crumb", (0.94, 0.75, 0.48), 0.52)
    sesame = material("Sesame Seeds", (0.98, 0.88, 0.67), 0.31)
    patty_mat = material("Raw Patty", (0.48, 0.19, 0.11), 0.48)
    seasoning = material("Patty Seasoning", (0.18, 0.085, 0.04), 0.6)

    top_profile = [(-0.50, 0.0), (-0.50, 0.40), (-0.47, 0.47), (-0.40, 0.50), (-0.28, 0.49), (-0.10, 0.43), (0.10, 0.34), (0.28, 0.23), (0.42, 0.11), (0.48, 0.035), (0.50, 0.0)]
    bottom_profile = [(-0.48, 0.0), (-0.48, 0.41), (-0.44, 0.48), (-0.35, 0.50), (0.13, 0.49), (0.27, 0.43), (0.30, 0.0)]
    patty_profile = [(-0.47, 0.0), (-0.47, 0.42), (-0.42, 0.48), (-0.33, 0.50), (0.28, 0.50), (0.40, 0.47), (0.48, 0.40), (0.48, 0.0)]

    top = surface_mesh("TopBunVisual", top_profile, 72, crust, base_material=crumb)
    top.location.x = 1.1
    bottom = surface_mesh("BottomBunVisual", bottom_profile, 72, crust, wave=0.008, phases=(0.4, 1.3), top_material=crumb)
    bottom.location.x = -1.1
    patty = surface_mesh("PattyVisual", patty_profile, 88, patty_mat, wave=0.035, phases=(1.2, 0.3))
    patty.location.x = 0

    seeds = sesame_mesh("SesameSeedsVisual", top_profile, 22, sesame)
    seeds.location.x = 1.1
    specks = seasoning_mesh("PattySeasoningVisual", seasoning)

    # Gentle studio presentation for source review.
    scene = bpy.context.scene
    scene.world.color = (0.17, 0.19, 0.20)
    bpy.ops.object.camera_add(location=(2.65, -3.2, 2.45))
    camera = bpy.context.object
    camera.name = "Ingredient Review Camera"
    point_camera(camera, (0, 0, 0.02))
    camera.data.lens = 58
    scene.camera = camera
    for name, location, power, size, color in [
        ("Key Light", (0.0, -2.0, 3.2), 320, 2.0, (1.0, 0.84, 0.66)),
        ("Fill Light", (-2.0, -0.3, 1.5), 220, 1.6, (0.74, 0.86, 1.0)),
        ("Rim Light", (1.3, 1.4, 2.0), 260, 1.0, (1.0, 0.58, 0.32)),
    ]:
        bpy.ops.object.light_add(type="AREA", location=location)
        light = bpy.context.object
        light.name = name
        light.data.energy = power
        light.data.shape = "DISK"
        light.data.size = size
        light.data.color = color
        point_camera(light, (0, 0, 0))

    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"
    scene.display.shading.show_shadows = True
    scene.display.shading.background_type = "WORLD"
    scene.render.resolution_x = 1200
    scene.render.resolution_y = 760
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = RENDER_FILE

    # Save the source with the three body meshes centered at their own pivots.
    bpy.ops.object.select_all(action="DESELECT")
    export_objects = [top, bottom, patty, seeds, specks]
    for obj in export_objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = top
    os.makedirs(os.path.dirname(UNITY_FBX), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=UNITY_FBX,
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        path_mode="AUTO",
    )
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_FILE)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build()


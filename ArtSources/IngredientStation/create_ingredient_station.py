import math
import os

import bpy
from mathutils import Vector


OUT_DIR = os.path.dirname(os.path.abspath(__file__))
UNITY_MODEL = os.path.abspath(os.path.join(OUT_DIR, "../../beach-cafe/Assets/BeachRestaurant/Models/Supplies/Ingredient Stock Station.fbx"))
BLEND_FILE = os.path.join(OUT_DIR, "IngredientStockStation.blend")
RENDER_FILE = os.path.join(OUT_DIR, "IngredientStockStation.png")

COLORS = {
    "Teal Enamel": (0.055, 0.38, 0.39, 1.0),
    "Deep Teal": (0.025, 0.15, 0.16, 1.0),
    "Stainless Steel": (0.62, 0.70, 0.72, 1.0),
    "Dark Metal": (0.075, 0.095, 0.10, 1.0),
    "Warm Cream": (0.98, 0.86, 0.63, 1.0),
    "Coral": (0.96, 0.24, 0.16, 1.0),
    "Bun Gold": (0.90, 0.56, 0.22, 1.0),
    "Patty Brown": (0.34, 0.13, 0.065, 1.0),
    "Fries Yellow": (1.0, 0.67, 0.12, 1.0),
    "Cup Blue": (0.05, 0.48, 0.82, 1.0),
}


def make_material(name, color, metallic=0.0, roughness=0.4):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    principled = mat.node_tree.nodes.get("Principled BSDF")
    principled.inputs["Base Color"].default_value = color
    principled.inputs["Metallic"].default_value = metallic
    principled.inputs["Roughness"].default_value = roughness
    return mat


def bevel_box(name, dimensions, location, material, bevel=0.01, segments=3, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    if bevel > 0:
        mod = obj.modifiers.new("Soft manufactured edges", "BEVEL")
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = "ANGLE"
        norm = obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
        norm.keep_sharp = True
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
        bpy.ops.object.modifier_apply(modifier=norm.name)
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def cylinder(name, radius, depth, location, material, axis="Z", vertices=32, bevel=0.002):
    rotation = (math.pi / 2, 0, 0) if axis == "Y" else (0, 0, 0)
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(material)
    for face in obj.data.polygons:
        face.use_smooth = len(face.vertices) == 4
    if bevel > 0:
        mod = obj.modifiers.new("Button edge glint", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
        norm = obj.modifiers.new("Button normals", "WEIGHTED_NORMAL")
        bpy.ops.object.modifier_apply(modifier=norm.name)
    return obj


def add_text(name, body, location, size, material, rotation=(math.pi / 2, 0, 0), align="CENTER"):
    curve = bpy.data.curves.new(name, "FONT")
    curve.body = body
    curve.align_x = align
    curve.align_y = "CENTER"
    curve.size = size
    curve.extrude = 0.0007
    curve.bevel_depth = 0.0002
    curve.bevel_resolution = 2
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = rotation
    curve.materials.append(material)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target="MESH")
    obj.select_set(False)
    return obj


def build_asset():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for collection in (bpy.data.materials, bpy.data.meshes, bpy.data.curves, bpy.data.cameras, bpy.data.lights):
        for datablock in list(collection):
            if datablock.users == 0:
                collection.remove(datablock)

    materials = {
        "enamel": make_material("Enamel Teal", COLORS["Teal Enamel"], 0.18, 0.32),
        "deep": make_material("Deep Teal", COLORS["Deep Teal"], 0.22, 0.34),
        "steel": make_material("Brushed Stainless", COLORS["Stainless Steel"], 0.76, 0.25),
        "dark": make_material("Rubber and Recesses", COLORS["Dark Metal"], 0.12, 0.55),
        "cream": make_material("Warm Cream Lettering", COLORS["Warm Cream"], 0.02, 0.38),
        "coral": make_material("Coral Accent", COLORS["Coral"], 0.08, 0.3),
        "bun": make_material("Bun Button", COLORS["Bun Gold"], 0.04, 0.31),
        "patty": make_material("Patty Button", COLORS["Patty Brown"], 0.04, 0.34),
        "fries": make_material("Fries Button", COLORS["Fries Yellow"], 0.04, 0.32),
        "cup": make_material("Cup Button", COLORS["Cup Blue"], 0.08, 0.3),
    }

    # Main shell and cleanable top trim.
    bevel_box("Cabinet Shell", (0.66, 0.34, 0.69), (0, 0, 0.35), materials["enamel"], 0.022, 5)
    bevel_box("Kick Plate", (0.61, 0.30, 0.075), (0, 0.006, 0.055), materials["deep"], 0.014, 4)
    bevel_box("Stainless Top", (0.68, 0.36, 0.038), (0, 0, 0.704), materials["steel"], 0.012, 4)
    bevel_box("Front Control Panel", (0.602, 0.022, 0.50), (0, -0.173, 0.397), materials["deep"], 0.012, 4)
    bevel_box("Control Panel Inset", (0.556, 0.012, 0.456), (0, -0.190, 0.396), materials["enamel"], 0.008, 3)

    # Header plaque, tiny indicator lamp and the machine identity.
    bevel_box("Stock Label Plaque", (0.43, 0.012, 0.076), (0, -0.201, 0.595), materials["steel"], 0.009, 3)
    add_text("Stock Header", "FRESH STOCK", (0, -0.209, 0.595), 0.029, materials["deep"])
    cylinder("Power Lamp Bezel", 0.012, 0.018, (0.248, -0.202, 0.594), materials["dark"], "Y")
    cylinder("Power Lamp", 0.0065, 0.020, (0.248, -0.213, 0.594), materials["coral"], "Y", 24, 0.001)

    # Five clear controls, individually named for Unity XR interaction setup.
    button_data = [
        ("BottomBunButton", "BOTTOM", materials["bun"]),
        ("TopBunButton", "TOP", materials["bun"]),
        ("PattyButton", "PATTY", materials["patty"]),
        ("FriesButton", "FRIES", materials["fries"]),
        ("CupButton", "CUP", materials["cup"]),
    ]
    button_x = [-0.235, -0.1175, 0, 0.1175, 0.235]
    for x, (button_name, label, cap_material) in zip(button_x, button_data):
        cylinder(button_name + " Ring", 0.037, 0.018, (x, -0.205, 0.445), materials["steel"], "Y", 40, 0.002)
        cap = cylinder(button_name, 0.027, 0.026, (x, -0.220, 0.445), cap_material, "Y", 40, 0.002)
        cap["dispenses"] = label
        bevel_box(button_name + " Label Backer", (0.105, 0.008, 0.044), (x, -0.202, 0.355), materials["deep"], 0.005, 2)
        add_text(button_name + " Label", label, (x, -0.208, 0.355), 0.012, materials["cream"])

    # Side-facing service vents and four feet make the cabinet read as an appliance.
    for x_sign in (-1, 1):
        side_x = x_sign * 0.336
        for row in range(5):
            bevel_box("Cooling Vent", (0.006, 0.112, 0.009), (side_x, 0.025, 0.23 + row * 0.022), materials["dark"], 0.003, 2)
        for y in (-0.115, 0.115):
            bevel_box("Rubber Foot", (0.065, 0.055, 0.035), (x_sign * 0.245, y, 0.005), materials["dark"], 0.008, 3)

    # Projecting, lipped pickup shelf. Its top is the item spawn surface in Unity.
    bevel_box("Output Shelf", (0.64, 0.18, 0.035), (0, -0.264, 0.620), materials["steel"], 0.009, 3)
    bevel_box("Output Shelf Grip", (0.34, 0.015, 0.009), (0, -0.352, 0.641), materials["dark"], 0.004, 2)
    bevel_box("Output Left Lip", (0.018, 0.15, 0.055), (-0.311, -0.268, 0.662), materials["steel"], 0.006, 3)
    bevel_box("Output Right Lip", (0.018, 0.15, 0.055), (0.311, -0.268, 0.662), materials["steel"], 0.006, 3)
    bevel_box("Shelf Back Stop", (0.60, 0.014, 0.045), (0, -0.170, 0.664), materials["steel"], 0.005, 3)
    add_text("Shelf Caption", "PICKUP", (0, -0.363, 0.687), 0.016, materials["deep"])

    # Small side badge and a seam at the access door carry detail around the reverse.
    bevel_box("Side Service Badge", (0.012, 0.12, 0.08), (0.337, 0.065, 0.51), materials["steel"], 0.006, 3)
    bevel_box("Door Seam", (0.006, 0.012, 0.20), (0.0, -0.179, 0.17), materials["deep"], 0.002, 2)

    # Clean studio camera and lights are saved in the editable source, not exported.
    world = bpy.context.scene.world
    if world:
        world.color = (0.23, 0.26, 0.27)
    bpy.ops.object.camera_add(location=(1.03, -1.72, 1.15))
    camera = bpy.context.object
    camera.name = "Review Camera"
    direction = Vector((0, -0.035, 0.36)) - camera.location
    camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    camera.data.lens = 58
    bpy.context.scene.camera = camera
    for name, location, power, size, color in [
        ("Key Softbox", (0.2, -1.2, 1.9), 190, 1.1, (1.0, 0.83, 0.67)),
        ("Front Fill", (-1.3, -0.8, 0.8), 125, 1.4, (0.72, 0.88, 1.0)),
        ("Rim Light", (0.7, 0.7, 1.35), 220, 0.8, (1.0, 0.55, 0.34)),
    ]:
        bpy.ops.object.light_add(type="AREA", location=location)
        light = bpy.context.object
        light.name = name
        light.data.energy = power
        light.data.shape = "DISK"
        light.data.size = size
        light.data.color = color
        light.rotation_euler = (Vector((0, 0, 0.33)) - light.location).to_track_quat("-Z", "Y").to_euler()

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"
    scene.display.shading.show_shadows = True
    scene.display.shading.background_type = "WORLD"
    scene.world.color = (0.13, 0.16, 0.18)
    scene.render.resolution_x = 1100
    scene.render.resolution_y = 760
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = RENDER_FILE
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.resolution_percentage = 100

    # Select only authored mesh parts for the runtime FBX. Preserve semantic names.
    bpy.ops.object.select_all(action="DESELECT")
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH":
            obj.select_set(True)
    bpy.context.view_layer.objects.active = next(obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    os.makedirs(os.path.dirname(UNITY_MODEL), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=UNITY_MODEL,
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
    scene.render.filepath = RENDER_FILE
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build_asset()


from pathlib import Path
import math
import bpy
import bmesh

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'ArtSources/SodaCup/SodaCup.blend'
OUTPUT = ROOT / 'ArtSources/SodaCup/SodaCupSeparated.blend'
EXPORT = ROOT / 'beach-cafe/Assets/BeachRestaurant/Models/SodaCup/SodaCupSeparated.fbx'
SCALE = 0.28 / (2.6139 + 3.6073)
LID_HEIGHT = (0.3284 + 3.6073) * SCALE


def build():
    bpy.ops.wm.open_mainfile(filepath=str(SOURCE))
    original = bpy.data.objects['Sodacup']
    materials = list(original.data.materials)
    lid_mesh = original.data.copy()
    lid = bpy.data.objects.new('CupLid', lid_mesh)
    bpy.context.collection.objects.link(lid)
    geometry = bmesh.new()
    geometry.from_mesh(lid_mesh)
    bmesh.ops.delete(geometry, geom=[face for face in geometry.faces if face.material_index == 0], context='FACES')
    bmesh.ops.delete(geometry, geom=[vertex for vertex in geometry.verts if not vertex.link_faces], context='VERTS')
    boundary = [edge for edge in geometry.edges if edge.is_boundary]
    if boundary:
        bmesh.ops.bridge_loops(geometry, edges=boundary)
    bmesh.ops.recalc_face_normals(geometry, faces=list(geometry.faces))
    for vertex in geometry.verts:
        vertex.co.x *= SCALE
        vertex.co.y *= SCALE
        vertex.co.z = (vertex.co.z + 3.6073) * SCALE - LID_HEIGHT
    geometry.to_mesh(lid_mesh)
    geometry.free()
    lid.location.z = LID_HEIGHT
    bpy.data.objects.remove(original, do_unlink=True)

    profile = [(0, 0), (.0415, 0), (.044, .001), (.0448, .003),
               (.0600, .1815), (.0601, .1830), (.0596, .1837),
               (.0588, .1840), (.0580, .1837), (.0577, .1828),
               (.0577, .1815), (.0425, .004), (.0415, .003), (0, .003)]
    vertices = []
    rings = []
    segments = 90
    for radius, height in profile:
        ring = []
        for step in range(1 if radius == 0 else segments):
            angle = 2 * math.pi * step / segments
            ring.append(len(vertices))
            vertices.append((radius * math.cos(angle), radius * math.sin(angle), height))
        rings.append(ring)
    faces = []
    for lower, upper in zip(rings, rings[1:]):
        for step in range(segments):
            following = (step + 1) % segments
            if len(lower) == 1:
                faces.append((lower[0], upper[following], upper[step]))
            elif len(upper) == 1:
                faces.append((lower[step], lower[following], upper[0]))
            else:
                faces.append((lower[step], lower[following], upper[following], upper[step]))
    mesh = bpy.data.meshes.new('CupBodyMesh')
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(materials[0])
    mesh.materials.append(materials[1])
    cup = bpy.data.objects.new('CupBody', mesh)
    bpy.context.collection.objects.link(cup)
    for polygon in mesh.polygons:
        polygon.use_smooth = True
        polygon.material_index = 1 if polygon.index >= 5 * segments else 0
    geometry = bmesh.new()
    geometry.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(geometry, faces=list(geometry.faces))
    geometry.to_mesh(mesh)
    geometry.free()
    for obj in (cup, lid):
        geometry = bmesh.new()
        geometry.from_mesh(obj.data)
        if obj == cup:
            assert not [edge for edge in geometry.edges if not edge.is_manifold], obj.name
        print(obj.name, 'triangles', sum(len(face.verts) - 2 for face in geometry.faces))
        geometry.free()
    bpy.ops.object.select_all(action='DESELECT')
    cup.select_set(True)
    lid.select_set(True)
    bpy.context.view_layer.objects.active = cup
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT))
    with bpy.context.temp_override(selected_objects=[cup, lid], active_object=cup):
        bpy.ops.export_scene.fbx(filepath=str(EXPORT), use_selection=True, object_types={'MESH'},
                                 axis_forward='-Z', axis_up='Y', bake_anim=False, add_leaf_bones=False)
    lid.location = (.16, 0, 0)
    scene = bpy.context.scene
    scene.world.color = (.25, .25, .25)
    camera_data = bpy.data.cameras.new('Review Camera')
    camera = bpy.data.objects.new('Review Camera', camera_data)
    scene.collection.objects.link(camera)
    camera.location = (.43, -.65, .53)
    from mathutils import Vector
    camera.rotation_euler = (Vector((.08, 0, .09)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera_data.type = 'ORTHO'
    camera_data.ortho_scale = .37
    scene.camera = camera
    for name, position, power, size in [('Key', (.2, -.3, .6), 35, .4), ('Fill', (-.3, .1, .4), 20, .4)]:
        light_data = bpy.data.lights.new(name, 'AREA')
        light_data.energy = power
        light_data.shape = 'DISK'
        light_data.size = size
        light = bpy.data.objects.new(name, light_data)
        scene.collection.objects.link(light)
        light.location = position
        light.rotation_euler = (Vector((.08, 0, .08)) - light.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.resolution_x = 1000
    scene.render.resolution_y = 800
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(OUTPUT.with_suffix('.png'))
    bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    build()

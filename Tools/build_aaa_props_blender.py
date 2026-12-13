import bpy
import bmesh
import math
import os
import sys
from mathutils import Vector, Matrix, Euler

OUTPUT_DIR = r"C:\Users\avina\Desktop\cGames\Horror\Assets\Models\AAA"
QA_DIR = r"C:\Users\avina\.gemini\antigravity\brain\4a6ea3ed-f5c3-45fb-9bcd-4d8cf0e1165f"
os.makedirs(OUTPUT_DIR, exist_ok=True)
os.makedirs(QA_DIR, exist_ok=True)

TEX_SIZE = 1024


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0
    return scene


def set_cycles_render(scene, samples=16):
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = samples
    scene.cycles.use_denoising = False
    scene.render.bake.margin = 16
    scene.render.bake.use_clear = True


def set_eevee_qa_render(scene, res_x=720, res_y=480):
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.resolution_percentage = 100
    try:
        scene.view_settings.view_transform = 'AgX'
    except Exception:
        scene.view_settings.view_transform = 'Standard'
    scene.render.image_settings.media_type = 'IMAGE'
    scene.render.image_settings.file_format = 'PNG'


def ensure_uv_map(obj):
    if not obj.data.uv_layers:
        obj.data.uv_layers.new(name="UVMap")
    obj.data.uv_layers[0].name = "UVMap"
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60.0), island_margin=0.025, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')


def apply_bevel_and_normals(obj, width=0.0025, segments=2):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bev = obj.modifiers.new(name="Bevel", type='BEVEL')
    bev.width = width
    bev.segments = segments
    bev.limit_method = 'ANGLE'
    bev.angle_limit = math.radians(32.0)
    bev.miter_outer = 'MITER_ARC'
    bev.harden_normals = True
    bev.use_clamp_overlap = True
    bpy.ops.object.modifier_apply(modifier=bev.name)

    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35.0))
    except Exception:
        bpy.ops.object.shade_smooth()

    wn = obj.modifiers.new(name="WeightedNormal", type='WEIGHTED_NORMAL')
    wn.keep_sharp = True
    bpy.ops.object.modifier_apply(modifier=wn.name)

    tri = obj.modifiers.new(name="Triangulate_Ngons", type='TRIANGULATE')
    tri.quad_method = 'BEAUTY'
    tri.ngon_method = 'BEAUTY'
    tri.min_vertices = 5
    bpy.ops.object.modifier_apply(modifier=tri.name)


def build_weathered_pbr_material(name, base_rgb, rust_rgb, metallic_val=0.85, rough_base=0.45, rust_amount=0.32):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()

    out = nodes.new('ShaderNodeOutputMaterial')
    out.location = (600, 0)
    bsdf = nodes.new('ShaderNodeBsdfPrincipled')
    bsdf.location = (300, 0)
    links.new(bsdf.outputs['BSDF'], out.inputs['Surface'])

    tex_coord = nodes.new('ShaderNodeTexCoord')
    tex_coord.location = (-900, 0)

    noise1 = nodes.new('ShaderNodeTexNoise')
    noise1.location = (-680, 120)
    noise1.inputs['Scale'].default_value = 24.0
    noise1.inputs['Detail'].default_value = 10.0
    noise1.inputs['Roughness'].default_value = 0.72
    links.new(tex_coord.outputs['Object'], noise1.inputs['Vector'])

    noise2 = nodes.new('ShaderNodeTexNoise')
    noise2.location = (-680, -140)
    noise2.inputs['Scale'].default_value = 32.0
    noise2.inputs['Detail'].default_value = 6.0
    links.new(tex_coord.outputs['Object'], noise2.inputs['Vector'])

    ramp_wear = nodes.new('ShaderNodeValToRGB')
    ramp_wear.location = (-400, 220)
    ramp_wear.color_ramp.elements[0].position = 0.50
    ramp_wear.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1.0)
    ramp_wear.color_ramp.elements[1].position = 0.74
    ramp_wear.color_ramp.elements[1].color = (rust_amount, rust_amount, rust_amount, 1.0)
    links.new(noise1.outputs['Fac'], ramp_wear.inputs['Fac'])

    mix_col = nodes.new('ShaderNodeMix')
    mix_col.data_type = 'RGBA'
    mix_col.location = (-100, 180)
    mix_col.inputs['A'].default_value = (*base_rgb, 1.0)
    mix_col.inputs['B'].default_value = (*rust_rgb, 1.0)
    links.new(ramp_wear.outputs['Color'], mix_col.inputs['Factor'])
    links.new(mix_col.outputs['Result'], bsdf.inputs['Base Color'])

    math_met = nodes.new('ShaderNodeMath')
    math_met.operation = 'MULTIPLY_ADD'
    math_met.location = (-100, 0)
    math_met.inputs[1].default_value = -metallic_val * 0.85
    math_met.inputs[2].default_value = metallic_val
    links.new(ramp_wear.outputs['Color'], math_met.inputs[0])
    links.new(math_met.outputs['Value'], bsdf.inputs['Metallic'])

    math_rough = nodes.new('ShaderNodeMath')
    math_rough.operation = 'MULTIPLY_ADD'
    math_rough.location = (-100, -180)
    math_rough.inputs[1].default_value = 0.35
    math_rough.inputs[2].default_value = rough_base
    links.new(noise2.outputs['Fac'], math_rough.inputs[0])
    links.new(math_rough.outputs['Value'], bsdf.inputs['Roughness'])

    bump = nodes.new('ShaderNodeBump')
    bump.location = (80, -260)
    bump.inputs['Strength'].default_value = 0.14
    bump.inputs['Distance'].default_value = 0.008
    links.new(noise2.outputs['Fac'], bump.inputs['Height'])
    links.new(bump.outputs['Normal'], bsdf.inputs['Normal'])

    return mat


def bake_and_pack_textures(obj, asset_name, scene):
    set_cycles_render(scene, samples=16)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    def new_img(suffix, colorspace='sRGB'):
        img = bpy.data.images.new(f"{asset_name}_{suffix}", width=TEX_SIZE, height=TEX_SIZE, alpha=True)
        img.colorspace_settings.name = colorspace
        img.generated_color = (0.5, 0.5, 0.5, 1.0)
        return img

    img_albedo = new_img("Albedo", 'sRGB')
    img_normal = new_img("Normal", 'Non-Color')
    img_rough = new_img("Roughness", 'Non-Color')
    img_met = new_img("Metallic", 'Non-Color')
    img_ao = new_img("AO", 'Non-Color')

    def setup_bake_target(mat, img):
        nodes = mat.node_tree.nodes
        tex = None
        for n in nodes:
            if n.type == 'TEX_IMAGE' and n.label == 'BAKE_TARGET':
                tex = n
                break
        if tex is None:
            tex = nodes.new('ShaderNodeTexImage')
            tex.label = 'BAKE_TARGET'
            tex.location = (600, -300)
        tex.image = img
        for n in nodes:
            n.select = False
        tex.select = True
        nodes.active = tex

    def bake_via_emission(img, input_name):
        saved_links = []
        for mat in obj.data.materials:
            nodes = mat.node_tree.nodes
            links = mat.node_tree.links
            out = next(n for n in nodes if n.type == 'OUTPUT_MATERIAL')
            bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
            setup_bake_target(mat, img)

            emis = nodes.new('ShaderNodeEmission')
            emis.label = 'TEMP_EMIS'
            inp = bsdf.inputs[input_name]
            if inp.is_linked:
                links.new(inp.links[0].from_socket, emis.inputs['Color'])
            else:
                val = inp.default_value
                if isinstance(val, (int, float)):
                    emis.inputs['Color'].default_value = (val, val, val, 1.0)
                else:
                    emis.inputs['Color'].default_value = val
            old_surf = out.inputs['Surface'].links[0].from_socket
            saved_links.append((mat, out, old_surf, emis))
            links.new(emis.outputs['Emission'], out.inputs['Surface'])

        bpy.ops.object.bake(type='EMIT')

        for mat, out, old_surf, emis in saved_links:
            links = mat.node_tree.links
            nodes = mat.node_tree.nodes
            links.new(old_surf, out.inputs['Surface'])
            nodes.remove(emis)

    bake_via_emission(img_albedo, 'Base Color')
    bake_via_emission(img_met, 'Metallic')

    for mat in obj.data.materials:
        setup_bake_target(mat, img_rough)
    bpy.ops.object.bake(type='ROUGHNESS')

    for mat in obj.data.materials:
        setup_bake_target(mat, img_normal)
    bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT')

    for mat in obj.data.materials:
        setup_bake_target(mat, img_ao)
    bpy.ops.object.bake(type='AO')

    albedo_path = os.path.join(OUTPUT_DIR, f"{asset_name}_Albedo.png")
    normal_path = os.path.join(OUTPUT_DIR, f"{asset_name}_Normal.png")
    ao_path = os.path.join(OUTPUT_DIR, f"{asset_name}_AO.png")
    ms_path = os.path.join(OUTPUT_DIR, f"{asset_name}_MetallicSmoothness.png")

    for img, path in [(img_albedo, albedo_path), (img_normal, normal_path), (img_ao, ao_path)]:
        img.filepath_raw = path
        img.file_format = 'PNG'
        img.save()

    n_px = TEX_SIZE * TEX_SIZE
    met_px = list(img_met.pixels)
    rgh_px = list(img_rough.pixels)
    ms_px = [0.0] * (n_px * 4)
    for i in range(n_px):
        m_val = met_px[i * 4]
        s_val = 1.0 - rgh_px[i * 4]
        ms_px[i * 4] = m_val
        ms_px[i * 4 + 1] = m_val
        ms_px[i * 4 + 2] = m_val
        ms_px[i * 4 + 3] = max(0.05, min(0.95, s_val))

    img_ms = bpy.data.images.new(f"{asset_name}_MetallicSmoothness", width=TEX_SIZE, height=TEX_SIZE, alpha=True)
    img_ms.pixels = ms_px
    img_ms.filepath_raw = ms_path
    img_ms.file_format = 'PNG'
    img_ms.save()

    clean_mat = bpy.data.materials.new(name=f"M_{asset_name}")
    clean_mat.use_nodes = True
    cnodes = clean_mat.node_tree.nodes
    clinks = clean_mat.node_tree.links
    cnodes.clear()
    cout = cnodes.new('ShaderNodeOutputMaterial')
    cbsdf = cnodes.new('ShaderNodeBsdfPrincipled')
    clinks.new(cbsdf.outputs['BSDF'], cout.inputs['Surface'])

    t_alb = cnodes.new('ShaderNodeTexImage')
    t_alb.image = img_albedo
    clinks.new(t_alb.outputs['Color'], cbsdf.inputs['Base Color'])

    t_met = cnodes.new('ShaderNodeTexImage')
    t_met.image = img_met
    clinks.new(t_met.outputs['Color'], cbsdf.inputs['Metallic'])

    t_rgh = cnodes.new('ShaderNodeTexImage')
    t_rgh.image = img_rough
    clinks.new(t_rgh.outputs['Color'], cbsdf.inputs['Roughness'])

    t_nrm = cnodes.new('ShaderNodeTexImage')
    t_nrm.image = img_normal
    nrm_node = cnodes.new('ShaderNodeNormalMap')
    clinks.new(t_nrm.outputs['Color'], nrm_node.inputs['Color'])
    clinks.new(nrm_node.outputs['Normal'], cbsdf.inputs['Normal'])

    obj.data.materials.clear()
    obj.data.materials.append(clean_mat)


def mesh_audit(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.edges.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
    zero_area = sum(1 for f in bm.faces if f.calc_area() < 1e-8)
    ngons = sum(1 for f in bm.faces if len(f.verts) > 4)
    tris = sum(max(1, len(f.verts) - 2) for f in bm.faces)
    bm.free()

    unapplied_scale = any(abs(s - 1.0) > 1e-4 for s in obj.scale)
    unapplied_rot = any(abs(r) > 1e-4 for r in obj.rotation_euler)

    print(f"[AUDIT] {obj.name}: tris={tris}, non_manifold={non_manifold}, zero_area={zero_area}, ngons={ngons}, unapplied_scale={unapplied_scale}, unapplied_rot={unapplied_rot}")
    if zero_area > 0 or unapplied_scale or unapplied_rot:
        raise RuntimeError(f"Mesh audit failed for {obj.name}")
    return tris


def anchor_bottom_center_and_apply(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    verts = [v.co for v in obj.data.vertices]
    min_x = min(v.x for v in verts)
    max_x = max(v.x for v in verts)
    min_y = min(v.y for v in verts)
    max_y = max(v.y for v in verts)
    min_z = min(v.z for v in verts)

    offset = Vector((-(min_x + max_x) * 0.5, -(min_y + max_y) * 0.5, -min_z))
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.translate(bm, verts=bm.verts, vec=offset)
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def add_box(bm, center, size, mat_idx=0):
    cx, cy, cz = center
    sx, sy, sz = size
    ret = bmesh.ops.create_cube(bm, size=1.0)
    verts = ret['verts']
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=verts)
    bmesh.ops.translate(bm, vec=(cx, cy, cz), verts=verts)
    for f in bm.faces:
        if all(v in verts for v in f.verts):
            f.material_index = mat_idx
    return verts


def add_cylinder(bm, center, radius, depth, segs=24, rot_euler=(0, 0, 0), mat_idx=0):
    ret = bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segs,
        radius1=radius,
        radius2=radius,
        depth=depth,
    )
    verts = ret['verts']
    rot_mat = Euler(rot_euler, 'XYZ').to_matrix()
    bmesh.ops.rotate(bm, verts=verts, cent=(0, 0, 0), matrix=rot_mat)
    bmesh.ops.translate(bm, vec=center, verts=verts)
    for f in bm.faces:
        if all(v in verts for v in f.verts):
            f.material_index = mat_idx
    return verts


def add_chain_link(bm, center, radius_major=0.055, radius_minor=0.012, rot_euler=(0, 0, 0), mat_idx=1):
    segs_ring = 20
    segs_tube = 10
    rings = []
    rot_mat = Euler(rot_euler, 'XYZ').to_matrix()
    for i in range(segs_ring):
        t = (i / segs_ring) * 2.0 * math.pi
        px = math.cos(t) * radius_major
        pz = math.sin(t) * (radius_major * 0.55)
        tang = Vector((-math.sin(t) * radius_major, 0.0, math.cos(t) * radius_major * 0.55)).normalized()
        up = Vector((0.0, 1.0, 0.0))
        norm = tang.cross(up).normalized()
        ring = []
        for j in range(segs_tube):
            u = (j / segs_tube) * 2.0 * math.pi
            local_pt = Vector((px, 0.0, pz)) + norm * (math.cos(u) * radius_minor) + up * (math.sin(u) * radius_minor)
            world_pt = rot_mat @ local_pt + Vector(center)
            ring.append(bm.verts.new(world_pt))
        rings.append(ring)

    for i in range(segs_ring):
        r1 = rings[i]
        r2 = rings[(i + 1) % segs_ring]
        for j in range(segs_tube):
            jn = (j + 1) % segs_tube
            f = bm.faces.new((r1[j], r1[jn], r2[jn], r2[j]))
            f.material_index = mat_idx


def export_asset_with_lods_and_qa(obj, asset_name, scene):
    mesh_audit(obj)

    lod1 = obj.copy()
    lod1.data = obj.data.copy()
    lod1.name = f"{asset_name}_LOD1"
    scene.collection.objects.link(lod1)
    dec1 = lod1.modifiers.new("Decimate", 'DECIMATE')
    dec1.ratio = 0.5
    bpy.context.view_layer.objects.active = lod1
    bpy.ops.object.modifier_apply(modifier=dec1.name)

    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    lod1.select_set(True)

    fbx_path = os.path.join(OUTPUT_DIR, f"{asset_name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        use_tspace=True,
        path_mode='COPY',
        embed_textures=True,
    )
    print(f"[EXPORTED] {fbx_path}")

    bpy.data.objects.remove(lod1, do_unlink=True)

    set_eevee_qa_render(scene, 720, 480)
    world = bpy.data.worlds.new("QAWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs['Color'].default_value = (0.08, 0.09, 0.11, 1.0)
        bg.inputs['Strength'].default_value = 1.2

    for lname, loc, rot, energy in [
        ("KeyLight", (3.5, -4.0, 4.5), (math.radians(52), 0, math.radians(38)), 450),
        ("FillLight", (-4.0, -3.0, 2.5), (math.radians(65), 0, math.radians(-50)), 180),
        ("RimLight", (0.0, 4.5, 4.0), (math.radians(-50), 0, 0), 300),
    ]:
        ldata = bpy.data.lights.new(lname, type='AREA')
        ldata.energy = energy
        ldata.size = 2.5
        lobj = bpy.data.objects.new(lname, ldata)
        lobj.location = loc
        lobj.rotation_euler = rot
        scene.collection.objects.link(lobj)

    cam_data = bpy.data.cameras.new("QACam")
    cam_obj = bpy.data.objects.new("QACam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    dims = obj.dimensions
    max_d = max(dims.x, dims.y, dims.z, 1.0)
    center = Vector((0, 0, dims.z * 0.5))

    def look_at(cam, eye, target):
        cam.location = eye
        direction = Vector(target) - Vector(eye)
        cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()

    views = [
        ("hero", Vector((max_d * 1.15, -max_d * 1.40, dims.z * 0.85)), center),
        ("front", Vector((0, -max_d * 1.55, dims.z * 0.5)), center),
        ("side", Vector((max_d * 1.55, 0, dims.z * 0.5)), center),
    ]
    for vname, eye, tgt in views:
        look_at(cam_obj, eye, tgt)
        p = os.path.join(QA_DIR, f"{asset_name}_qa_{vname}.png")
        scene.render.filepath = p
        bpy.ops.render.render(write_still=True)
        print(f"[QA RENDER] {p}")


def create_house_board():
    scene = clear_scene()
    mesh = bpy.data.meshes.new("SM_HouseBoard_Sign_Mesh")
    obj = bpy.data.objects.new("SM_HouseBoard_Sign", mesh)
    scene.collection.objects.link(obj)

    mat_steel = build_weathered_pbr_material("Steel_Frame", (0.12, 0.13, 0.15), (0.35, 0.16, 0.08), metallic_val=0.88, rough_base=0.42, rust_amount=0.35)
    mat_panel = build_weathered_pbr_material("Backing_Wood", (0.09, 0.09, 0.10), (0.14, 0.12, 0.10), metallic_val=0.10, rough_base=0.68, rust_amount=0.22)
    obj.data.materials.append(mat_steel)
    obj.data.materials.append(mat_panel)

    bm = bmesh.new()
    W, H, D = 2.80, 0.85, 0.14
    frame_t = 0.055

    add_box(bm, (0, 0, H * 0.5 - frame_t * 0.5), (W, D, frame_t), 0)
    add_box(bm, (0, 0, -H * 0.5 + frame_t * 0.5), (W, D, frame_t), 0)
    add_box(bm, (-W * 0.5 + frame_t * 0.5, 0, 0), (frame_t, D, H - frame_t * 2), 0)
    add_box(bm, (W * 0.5 - frame_t * 0.5, 0, 0), (frame_t, D, H - frame_t * 2), 0)

    for sx in (-1, 1):
        for sz in (-1, 1):
            gx = sx * (W * 0.5 - 0.09)
            gz = sz * (H * 0.5 - 0.09)
            add_box(bm, (gx, -D * 0.45, gz), (0.14, 0.025, 0.14), 0)
            add_cylinder(bm, (gx, -D * 0.52, gz), 0.014, 0.02, segs=12, rot_euler=(math.pi * 0.5, 0, 0), mat_idx=0)

    add_box(bm, (0, 0.01, 0), (W - frame_t * 2 + 0.01, 0.045, H - frame_t * 2 + 0.01), 1)

    for mx in (-0.95, 0.95):
        add_box(bm, (mx, 0.08, -H * 0.5 - 0.18), (0.07, 0.07, 0.42), 0)
        add_box(bm, (mx, 0.18, -H * 0.5 - 0.36), (0.18, 0.24, 0.03), 0)

    for lx in (-0.78, 0.78):
        add_cylinder(bm, (lx, -0.14, H * 0.5 + 0.04), 0.014, 0.30, segs=12, rot_euler=(math.pi * 0.5, 0, 0), mat_idx=0)
        add_box(bm, (lx, -0.30, H * 0.5 - 0.01), (0.20, 0.14, 0.08), 0)

    bm.to_mesh(mesh)
    bm.free()

    anchor_bottom_center_and_apply(obj)
    apply_bevel_and_normals(obj, width=0.004, segments=2)
    ensure_uv_map(obj)
    bake_and_pack_textures(obj, "SM_HouseBoard_Sign", scene)
    export_asset_with_lods_and_qa(obj, "SM_HouseBoard_Sign", scene)


def create_zombie_chain_gate():
    scene = clear_scene()
    mesh = bpy.data.meshes.new("SM_ZombieChain_Gate_Mesh")
    obj = bpy.data.objects.new("SM_ZombieChain_Gate", mesh)
    scene.collection.objects.link(obj)

    mat_iron = build_weathered_pbr_material("Quarantine_Iron", (0.11, 0.12, 0.13), (0.42, 0.18, 0.07), metallic_val=0.88, rough_base=0.48, rust_amount=0.45)
    mat_chain = build_weathered_pbr_material("Forged_Chain", (0.18, 0.19, 0.21), (0.48, 0.20, 0.09), metallic_val=0.92, rough_base=0.38, rust_amount=0.32)
    mat_hazard = build_weathered_pbr_material("Hazard_Plate", (0.55, 0.18, 0.07), (0.22, 0.11, 0.06), metallic_val=0.25, rough_base=0.58, rust_amount=0.40)

    obj.data.materials.append(mat_iron)
    obj.data.materials.append(mat_chain)
    obj.data.materials.append(mat_hazard)

    bm = bmesh.new()
    W, H = 4.20, 2.40

    for sx in (-1, 1):
        add_box(bm, (sx * (W * 0.5 - 0.10), 0, H * 0.5), (0.20, 0.22, H), 0)
        add_box(bm, (sx * (W * 0.5 - 0.10), 0, H + 0.04), (0.25, 0.26, 0.08), 0)

    for rz in (0.18, H * 0.50, H - 0.22):
        add_box(bm, (0, 0, rz), (W - 0.42, 0.07, 0.085), 0)

    num_bars = 15
    for i in range(num_bars):
        bx = -W * 0.5 + 0.36 + i * ((W - 0.72) / (num_bars - 1))
        add_cylinder(bm, (bx, 0, H * 0.5 + 0.05), 0.022, H - 0.18, segs=12, rot_euler=(0, 0, 0), mat_idx=0)

    add_box(bm, (0, 0.035, H * 0.5), (W * 0.75, 0.03, 0.06), 0)
    add_box(bm, (0, -0.045, H * 0.68), (0.95, 0.025, 0.32), 2)

    num_links = 16
    for i in range(num_links):
        cx = -0.78 + i * (1.56 / (num_links - 1))
        cz = H * 0.48 + math.sin(i * 0.5) * 0.035
        rot_x = 0.0 if (i % 2 == 0) else math.pi * 0.5
        add_chain_link(bm, (cx, -0.075, cz), radius_major=0.07, radius_minor=0.015, rot_euler=(rot_x, 0, 0), mat_idx=1)

    add_box(bm, (0, -0.095, H * 0.39), (0.14, 0.055, 0.16), 1)
    add_chain_link(bm, (0, -0.095, H * 0.48), radius_major=0.05, radius_minor=0.013, rot_euler=(0, 0, math.pi * 0.5), mat_idx=1)

    bm.to_mesh(mesh)
    bm.free()

    anchor_bottom_center_and_apply(obj)
    apply_bevel_and_normals(obj, width=0.003, segments=2)
    ensure_uv_map(obj)
    bake_and_pack_textures(obj, "SM_ZombieChain_Gate", scene)
    export_asset_with_lods_and_qa(obj, "SM_ZombieChain_Gate", scene)


def create_hide_locker():
    scene = clear_scene()
    mesh = bpy.data.meshes.new("SM_HideLocker_Mesh")
    obj = bpy.data.objects.new("SM_HideLocker", mesh)
    scene.collection.objects.link(obj)

    mat_locker = build_weathered_pbr_material("Locker_Paint", (0.14, 0.18, 0.16), (0.34, 0.18, 0.10), metallic_val=0.72, rough_base=0.46, rust_amount=0.30)
    mat_trim = build_weathered_pbr_material("Locker_Steel", (0.22, 0.23, 0.25), (0.35, 0.18, 0.09), metallic_val=0.90, rough_base=0.35, rust_amount=0.22)
    obj.data.materials.append(mat_locker)
    obj.data.materials.append(mat_trim)

    bm = bmesh.new()
    W, H, D = 0.95, 2.15, 0.72
    t = 0.032

    add_box(bm, (-W * 0.5 + t * 0.5, 0, H * 0.5), (t, D, H), 0)
    add_box(bm, (W * 0.5 - t * 0.5, 0, H * 0.5), (t, D, H), 0)
    add_box(bm, (0, D * 0.5 - t * 0.5, H * 0.5), (W - t * 2, t, H), 0)
    add_box(bm, (0, 0, H - t * 0.5), (W, D, t), 0)
    add_box(bm, (0, 0, t * 0.5), (W, D, t), 0)
    add_box(bm, (0, 0.04, H - 0.36), (W - t * 2, D - 0.08, 0.024), 0)

    hinge_x = -W * 0.5 + t * 0.5
    hinge_y = -D * 0.5 + t * 0.5
    door_w = W - t * 2
    door_h = H - t * 2.2
    door_verts = add_box(bm, (door_w * 0.5, 0, H * 0.5), (door_w, 0.028, door_h), 0)

    for lz in (1.78, 1.72, 1.66, 1.60, 0.42, 0.36, 0.30, 0.24):
        slat_v = add_box(bm, (door_w * 0.5, -0.018, lz), (door_w * 0.55, 0.016, 0.022), 1)
        bmesh.ops.rotate(bm, verts=slat_v, cent=(door_w * 0.5, -0.018, lz), matrix=Matrix.Rotation(math.radians(-22), 3, 'X'))
        door_verts.extend(slat_v)

    handle_v = add_box(bm, (door_w - 0.09, -0.028, H * 0.50), (0.04, 0.032, 0.18), 1)
    door_verts.extend(handle_v)

    bmesh.ops.translate(bm, verts=door_verts, vec=(hinge_x, hinge_y, 0))
    bmesh.ops.rotate(bm, verts=door_verts, cent=(hinge_x, hinge_y, 0), matrix=Matrix.Rotation(math.radians(-74.0), 3, 'Z'))

    for hz in (0.35, H * 0.5, H - 0.35):
        add_cylinder(bm, (hinge_x - 0.01, hinge_y - 0.01, hz), 0.014, 0.075, segs=12, rot_euler=(0, 0, 0), mat_idx=1)

    bm.to_mesh(mesh)
    bm.free()

    anchor_bottom_center_and_apply(obj)
    apply_bevel_and_normals(obj, width=0.0025, segments=2)
    ensure_uv_map(obj)
    bake_and_pack_textures(obj, "SM_HideLocker", scene)
    export_asset_with_lods_and_qa(obj, "SM_HideLocker", scene)


if __name__ == "__main__":
    create_house_board()
    create_zombie_chain_gate()
    create_hide_locker()
    print("=== ALL 3D HIGH PROPS BUILT, BAKED, AUDITED & EXPORTED ===")

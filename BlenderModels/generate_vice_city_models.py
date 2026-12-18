import math
import os
import bpy
from mathutils import Euler, Vector

ROOT_DIR = r"c:\Users\prann\Downloads\JVL_City_Windows_Release"
BLEND_DIR = os.path.join(ROOT_DIR, "BlenderModels", "blend")
FBX_DIR = os.path.join(ROOT_DIR, "ViceCityUnityProject", "Assets", "Models")


def ensure_dirs():
    os.makedirs(BLEND_DIR, exist_ok=True)
    os.makedirs(FBX_DIR, exist_ok=True)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0


def ensure_object_mode():
    obj = bpy.context.active_object
    if obj is not None and obj.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')


def make_material(
    name,
    color=(0.8, 0.8, 0.8, 1.0),
    metallic=0.0,
    roughness=0.5,
    emission_color=None,
    emission_strength=0.0,
):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    if not mat.use_nodes:
        mat.use_nodes = True
    mat.diffuse_color = (color[0], color[1], color[2], color[3] if len(color) > 3 else 1.0)
    mat.metallic = metallic
    mat.roughness = roughness
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf is not None:
        if "Base Color" in bsdf.inputs:
            bsdf.inputs["Base Color"].default_value = (
                color[0],
                color[1],
                color[2],
                color[3] if len(color) > 3 else 1.0,
            )
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = metallic
        if "Roughness" in bsdf.inputs:
            bsdf.inputs["Roughness"].default_value = roughness
        if emission_color is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (
                emission_color[0],
                emission_color[1],
                emission_color[2],
                1.0,
            )
        if "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def assign_material(obj, mat):
    if obj.data is None:
        return
    if len(obj.data.materials) == 0:
        obj.data.materials.append(mat)
    else:
        obj.data.materials[0] = mat


def select_only(objs):
    ensure_object_mode()
    bpy.ops.object.select_all(action='DESELECT')
    if not isinstance(objs, (list, tuple)):
        objs = [objs]
    for o in objs:
        o.select_set(True)
    if objs:
        bpy.context.view_layer.objects.active = objs[0]


def apply_transform(obj, location=False, rotation=True, scale=True):
    select_only(obj)
    bpy.ops.object.transform_apply(location=location, rotation=rotation, scale=scale)


def join_objects(objs, new_name, parent=None):
    if not objs:
        return None
    select_only(objs)
    bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = new_name
    apply_transform(joined, location=True, rotation=True, scale=True)
    if parent is not None:
        joined.parent = parent
    return joined


def add_empty(name, location=(0.0, 0.0, 0.0), parent=None):
    ensure_object_mode()
    bpy.ops.object.empty_add(type='PLAIN_AXES', location=location)
    emp = bpy.context.active_object
    emp.name = name
    emp.empty_display_size = 0.2
    if parent is not None:
        emp.parent = parent
    return emp


def add_box(name, size, location=(0.0, 0.0, 0.0), rotation=(0.0, 0.0, 0.0), mat=None, parent=None):
    ensure_object_mode()
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location, rotation=rotation)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    apply_transform(obj, location=False, rotation=True, scale=True)
    if mat is not None:
        assign_material(obj, mat)
    if parent is not None:
        obj.parent = parent
    return obj


def add_cylinder(
    name,
    radius,
    depth,
    vertices=16,
    location=(0.0, 0.0, 0.0),
    rotation=(0.0, 0.0, 0.0),
    scale=(1.0, 1.0, 1.0),
    mat=None,
    parent=None,
):
    ensure_object_mode()
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=vertices,
        radius=radius,
        depth=depth,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    apply_transform(obj, location=False, rotation=True, scale=True)
    if mat is not None:
        assign_material(obj, mat)
    if parent is not None:
        obj.parent = parent
    return obj


def add_cone(
    name,
    radius1,
    radius2,
    depth,
    vertices=16,
    location=(0.0, 0.0, 0.0),
    rotation=(0.0, 0.0, 0.0),
    scale=(1.0, 1.0, 1.0),
    mat=None,
    parent=None,
):
    ensure_object_mode()
    bpy.ops.mesh.primitive_cone_add(
        vertices=vertices,
        radius1=radius1,
        radius2=radius2,
        depth=depth,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    apply_transform(obj, location=False, rotation=True, scale=True)
    if mat is not None:
        assign_material(obj, mat)
    if parent is not None:
        obj.parent = parent
    return obj


def add_sphere(
    name,
    radius,
    segments=16,
    ring_count=12,
    location=(0.0, 0.0, 0.0),
    rotation=(0.0, 0.0, 0.0),
    scale=(1.0, 1.0, 1.0),
    mat=None,
    parent=None,
):
    ensure_object_mode()
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments,
        ring_count=ring_count,
        radius=radius,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    apply_transform(obj, location=False, rotation=True, scale=True)
    if mat is not None:
        assign_material(obj, mat)
    if parent is not None:
        obj.parent = parent
    return obj


def shift_mesh_z(obj, dz):
    for v in obj.data.vertices:
        v.co.z += dz


def shift_mesh_xyz(obj, dx, dy, dz):
    for v in obj.data.vertices:
        v.co.x += dx
        v.co.y += dy
        v.co.z += dz


def save_and_export(model_name):
    ensure_object_mode()
    blend_path = os.path.join(BLEND_DIR, f"{model_name}.blend")
    fbx_path = os.path.join(FBX_DIR, f"{model_name}.fbx")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=False,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        bake_space_transform=True,
        object_types={'MESH', 'EMPTY'},
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
    )
    print(f"[EXPORTED] {model_name} -> {fbx_path}")


# ---------------------------------------------------------
# 1. HUMAN CHARACTERS (MainCharacter_Tommy & NPC_Character)
# Facing -Y forward, +Z up, feet at Z = 0
# ---------------------------------------------------------
def build_humanoid(is_tommy=True):
    reset_scene()
    root_name = "TommyRoot" if is_tommy else "NPCRoot"
    root = add_empty(root_name, (0.0, 0.0, 0.0))

    mat_skin = make_material("Mat_Skin", (0.85, 0.62, 0.46, 1.0), roughness=0.65)
    mat_hair = make_material("Mat_HairDark", (0.08, 0.06, 0.05, 1.0), roughness=0.75)
    mat_shades = make_material("Mat_Sunglasses", (0.04, 0.04, 0.05, 1.0), metallic=0.7, roughness=0.12)
    mat_gold = make_material("Mat_Gold", (0.98, 0.78, 0.22, 1.0), metallic=0.95, roughness=0.2)
    mat_white = make_material("Mat_White", (0.92, 0.93, 0.96, 1.0), roughness=0.45)

    if is_tommy:
        mat_shirt = make_material("Mat_TommyShirt", (0.06, 0.78, 0.85, 1.0), roughness=0.5)
        mat_pants = make_material("Mat_Denim", (0.14, 0.25, 0.48, 1.0), roughness=0.75)
        mat_shoe = mat_white
    else:
        mat_shirt = make_material("Mat_SuitMain", (0.82, 0.22, 0.42, 1.0), roughness=0.55)
        mat_pants = make_material("Mat_SuitMain", (0.82, 0.22, 0.42, 1.0), roughness=0.55)
        mat_white = make_material("Mat_ShirtInner", (0.94, 0.94, 0.96, 1.0), roughness=0.5)
        mat_shoe = make_material("Mat_GripDark", (0.07, 0.07, 0.08, 1.0), roughness=0.4)

    # Hips (Z = 0.88 .. 1.00)
    hips_parts = [
        add_box("HipsBase", (0.34, 0.21, 0.14), (0.0, 0.0, 0.92), mat=mat_pants),
        add_box("Belt", (0.355, 0.225, 0.045), (0.0, 0.0, 0.975), mat=mat_hair),
        add_box("BeltBuckle", (0.07, 0.03, 0.05), (0.0, -0.115, 0.975), mat=mat_gold),
    ]
    hips = join_objects(hips_parts, "Hips", parent=root)
    shift_mesh_xyz(hips, 0.0, 0.0, -0.92)
    hips.location = (0.0, 0.0, 0.92)

    # Torso (Z = 0.99 .. 1.50)
    torso_parts = [
        add_box("ChestJacket", (0.40, 0.24, 0.50), (0.0, 0.0, 1.24), mat=mat_shirt),
        add_box("InnerVNeck", (0.14, 0.248, 0.42), (0.0, -0.005, 1.25), mat=mat_white),
        add_box("CollarL", (0.08, 0.255, 0.10), (-0.09, -0.004, 1.46), rotation=(0.0, 0.25, 0.0), mat=mat_shirt),
        add_box("CollarR", (0.08, 0.255, 0.10), (0.09, -0.004, 1.46), rotation=(0.0, -0.25, 0.0), mat=mat_shirt),
        add_cylinder(
            "GoldChain",
            0.09,
            0.025,
            vertices=14,
            location=(0.0, -0.04, 1.46),
            rotation=(math.radians(20), 0.0, 0.0),
            mat=mat_gold,
        ),
    ]
    if is_tommy:
        # Hawaiian shirt palm accent stripes
        torso_parts.append(add_box("StripeL", (0.05, 0.246, 0.12), (-0.13, 0.0, 1.18), mat=mat_white))
        torso_parts.append(add_box("StripeR", (0.05, 0.246, 0.12), (0.13, 0.0, 1.32), mat=mat_gold))
    torso = join_objects(torso_parts, "Torso", parent=root)
    shift_mesh_xyz(torso, 0.0, 0.0, -1.00)
    torso.location = (0.0, 0.0, 1.00)

    # Head with pivot at neck (0, 0, 1.50)
    head_parts = [
        add_cylinder("Neck", 0.065, 0.10, vertices=12, location=(0.0, 0.0, 1.52), mat=mat_skin),
        add_box("Skull", (0.21, 0.22, 0.24), (0.0, 0.0, 1.66), mat=mat_skin),
        add_box("Jaw", (0.17, 0.19, 0.08), (0.0, -0.015, 1.55), mat=mat_skin),
        add_box("Nose", (0.035, 0.05, 0.06), (0.0, -0.115, 1.65), mat=mat_skin),
        add_box("HairTop", (0.225, 0.245, 0.09), (0.0, 0.01, 1.77), mat=mat_hair),
        add_box("HairBack", (0.22, 0.07, 0.18), (0.0, 0.095, 1.68), mat=mat_hair),
        add_box("HairSideL", (0.035, 0.16, 0.11), (-0.105, 0.02, 1.70), mat=mat_hair),
        add_box("HairSideR", (0.035, 0.16, 0.11), (0.105, 0.02, 1.70), mat=mat_hair),
        add_box("ShadeL", (0.075, 0.03, 0.045), (-0.048, -0.112, 1.68), mat=mat_shades),
        add_box("ShadeR", (0.075, 0.03, 0.045), (0.048, -0.112, 1.68), mat=mat_shades),
        add_box("ShadeBridge", (0.20, 0.025, 0.015), (0.0, -0.114, 1.69), mat=mat_gold),
    ]
    head = join_objects(head_parts, "Head", parent=root)
    # Move head origin to neck pivot (0, 0, 1.50) by shifting mesh vertices
    shift_mesh_xyz(head, 0.0, 0.0, -1.50)
    head.location = (0.0, 0.0, 1.50)

    # Arms: pivot at shoulder (±0.26, 0.0, 1.44), mesh hangs down -Z
    for side_name, sign_x in (("Arm_L", -1.0), ("Arm_R", 1.0)):
        sx = sign_x * 0.26
        sz = 1.44
        sleeve = add_box(f"{side_name}_Sleeve", (0.12, 0.12, 0.24), (sx, 0.0, sz - 0.10), mat=mat_shirt)
        forearm = add_box(f"{side_name}_Forearm", (0.10, 0.10, 0.26), (sx, 0.0, sz - 0.34), mat=mat_skin)
        hand = add_box(f"{side_name}_Hand", (0.09, 0.10, 0.10), (sx, -0.01, sz - 0.50), mat=mat_skin)
        parts = [sleeve, forearm, hand]
        if side_name == "Arm_L":
            watch = add_cylinder(
                "GoldWatch", 0.058, 0.03, vertices=12, location=(sx, 0.0, sz - 0.43), mat=mat_gold
            )
            parts.append(watch)
        arm = join_objects(parts, side_name, parent=root)
        shift_mesh_xyz(arm, -sx, 0.0, -sz)
        arm.location = (sx, 0.0, sz)

    # Legs: pivot at hip (±0.10, 0.0, 0.88), feet end exactly at Z = 0.0
    for side_name, sign_x in (("Leg_L", -1.0), ("Leg_R", 1.0)):
        lx = sign_x * 0.10
        lz = 0.88
        thigh = add_box(f"{side_name}_Thigh", (0.15, 0.16, 0.42), (lx, 0.0, 0.67), mat=mat_pants)
        shin = add_box(f"{side_name}_Shin", (0.135, 0.145, 0.38), (lx, 0.0, 0.29), mat=mat_pants)
        shoe = add_box(f"{side_name}_Shoe", (0.145, 0.25, 0.10), (lx, -0.045, 0.05), mat=mat_shoe)
        sole = add_box(f"{side_name}_Sole", (0.15, 0.26, 0.025), (lx, -0.045, 0.0125), mat=mat_gold if is_tommy else mat_shoe)
        leg = join_objects([thigh, shin, shoe, sole], side_name, parent=root)
        shift_mesh_xyz(leg, -lx, 0.0, -lz)
        leg.location = (lx, 0.0, lz)

    save_and_export("MainCharacter_Tommy" if is_tommy else "NPC_Character")


# ---------------------------------------------------------
# 2. VEHICLES (ViceCheetah_Car & ViceCruiser_Car)
# Facing -Y forward, +Z up, tires resting at Z = 0
# ---------------------------------------------------------
def create_car_wheel(name, x, y, radius, width, mat_tire, mat_chrome, parent):
    tire = add_cylinder(
        f"{name}_Tire",
        radius=radius,
        depth=width,
        vertices=20,
        location=(x, y, radius),
        rotation=(0.0, math.radians(90.0), 0.0),
        mat=mat_tire,
    )
    rim_outer = add_cylinder(
        f"{name}_Rim",
        radius=radius * 0.62,
        depth=width + 0.02,
        vertices=16,
        location=(x, y, radius),
        rotation=(0.0, math.radians(90.0), 0.0),
        mat=mat_chrome,
    )
    hub = add_cylinder(
        f"{name}_Hub",
        radius=radius * 0.22,
        depth=width + 0.04,
        vertices=12,
        location=(x, y, radius),
        rotation=(0.0, math.radians(90.0), 0.0),
        mat=mat_tire,
    )
    wheel = join_objects([tire, rim_outer, hub], name, parent=parent)
    shift_mesh_xyz(wheel, -x, -y, -radius)
    wheel.location = (x, y, radius)
    return wheel


def build_vice_cheetah():
    reset_scene()
    root = add_empty("CheetahRoot", (0.0, 0.0, 0.0))

    mat_body = make_material("Mat_CarBody", (0.96, 0.96, 0.98, 1.0), metallic=0.65, roughness=0.22)
    mat_glass = make_material("Mat_CarGlass", (0.07, 0.12, 0.18, 1.0), metallic=0.85, roughness=0.08)
    mat_chrome = make_material("Mat_Chrome", (0.85, 0.88, 0.92, 1.0), metallic=0.95, roughness=0.15)
    mat_tire = make_material("Mat_Tire", (0.06, 0.06, 0.07, 1.0), roughness=0.85)
    mat_head = make_material(
        "Mat_Headlight", (1.0, 0.95, 0.78, 1.0), roughness=0.1, emission_color=(1.0, 0.95, 0.78), emission_strength=3.5
    )
    mat_tail = make_material(
        "Mat_Taillight", (1.0, 0.08, 0.16, 1.0), roughness=0.15, emission_color=(1.0, 0.08, 0.16), emission_strength=4.0
    )

    body_parts = [
        # Lower sleek wedge chassis
        add_box("LowerChassis", (1.96, 4.35, 0.44), (0.0, 0.0, 0.44), mat=mat_body),
        # Sloped front nose
        add_box("FrontHood", (1.90, 1.55, 0.24), (0.0, -1.35, 0.66), rotation=(math.radians(8.0), 0.0, 0.0), mat=mat_body),
        # Rear engine deck
        add_box("RearDeck", (1.92, 1.25, 0.28), (0.0, 1.48, 0.74), mat=mat_body),
        # Cabin roof & pillars
        add_box("CabinRoof", (1.58, 1.45, 0.34), (0.0, 0.12, 1.02), mat=mat_body),
        # Windshield & side windows
        add_box("Windshield", (1.52, 0.92, 0.30), (0.0, -0.45, 0.92), rotation=(math.radians(32.0), 0.0, 0.0), mat=mat_glass),
        add_box("SideGlass", (1.62, 1.28, 0.26), (0.0, 0.12, 0.94), mat=mat_glass),
        add_box("RearGlass", (1.48, 0.72, 0.24), (0.0, 0.72, 0.93), rotation=(math.radians(-24.0), 0.0, 0.0), mat=mat_glass),
        # Ferrari Testarossa-style 80s side strakes
        add_box("SideIntakeL1", (0.10, 1.15, 0.05), (-0.98, 0.25, 0.56), mat=mat_tire),
        add_box("SideIntakeL2", (0.10, 1.15, 0.05), (-0.98, 0.25, 0.45), mat=mat_tire),
        add_box("SideIntakeR1", (0.10, 1.15, 0.05), (0.98, 0.25, 0.56), mat=mat_tire),
        add_box("SideIntakeR2", (0.10, 1.15, 0.05), (0.98, 0.25, 0.45), mat=mat_tire),
        # Rear wing spoiler
        add_box("WingBlade", (1.94, 0.34, 0.06), (0.0, 1.98, 1.06), mat=mat_body),
        add_box("WingPylonL", (0.08, 0.22, 0.22), (-0.68, 1.96, 0.94), mat=mat_chrome),
        add_box("WingPylonR", (0.08, 0.22, 0.22), (0.68, 1.96, 0.94), mat=mat_chrome),
        # Chrome bumpers & twin exhausts
        add_box("FrontBumper", (2.00, 0.14, 0.12), (0.0, -2.18, 0.30), mat=mat_chrome),
        add_box("RearBumper", (2.00, 0.14, 0.12), (0.0, 2.18, 0.30), mat=mat_chrome),
        add_cylinder("ExhaustL", 0.055, 0.24, vertices=12, location=(-0.55, 2.15, 0.22), rotation=(math.radians(90), 0, 0), mat=mat_chrome),
        add_cylinder("ExhaustR", 0.055, 0.24, vertices=12, location=(0.55, 2.15, 0.22), rotation=(math.radians(90), 0, 0), mat=mat_chrome),
        # Glowing 80s headlights & wide taillight strip
        add_box("HeadlightL", (0.34, 0.08, 0.13), (-0.65, -2.16, 0.54), mat=mat_head),
        add_box("HeadlightR", (0.34, 0.08, 0.13), (0.65, -2.16, 0.54), mat=mat_head),
        add_box("TaillightStrip", (1.80, 0.08, 0.14), (0.0, 2.17, 0.62), mat=mat_tail),
    ]
    join_objects(body_parts, "Body", parent=root)

    wheel_r = 0.35
    create_car_wheel("Wheel_FL", -1.02, -1.36, wheel_r, 0.28, mat_tire, mat_chrome, root)
    create_car_wheel("Wheel_FR", 1.02, -1.36, wheel_r, 0.28, mat_tire, mat_chrome, root)
    create_car_wheel("Wheel_RL", -1.02, 1.38, wheel_r, 0.32, mat_tire, mat_chrome, root)
    create_car_wheel("Wheel_RR", 1.02, 1.38, wheel_r, 0.32, mat_tire, mat_chrome, root)

    save_and_export("ViceCheetah_Car")


def build_vice_cruiser():
    reset_scene()
    root = add_empty("CruiserRoot", (0.0, 0.0, 0.0))

    mat_body = make_material("Mat_CarBody", (0.12, 0.22, 0.42, 1.0), metallic=0.5, roughness=0.28)
    mat_white = make_material("Mat_White", (0.94, 0.95, 0.97, 1.0), roughness=0.3)
    mat_glass = make_material("Mat_CarGlass", (0.07, 0.12, 0.18, 1.0), metallic=0.8, roughness=0.1)
    mat_chrome = make_material("Mat_Chrome", (0.85, 0.88, 0.92, 1.0), metallic=0.95, roughness=0.15)
    mat_tire = make_material("Mat_Tire", (0.06, 0.06, 0.07, 1.0), roughness=0.85)
    mat_head = make_material(
        "Mat_Headlight", (1.0, 0.95, 0.8, 1.0), roughness=0.1, emission_color=(1.0, 0.95, 0.8), emission_strength=3.2
    )
    mat_tail = make_material(
        "Mat_Taillight", (1.0, 0.08, 0.16, 1.0), roughness=0.15, emission_color=(1.0, 0.08, 0.16), emission_strength=3.6
    )
    mat_siren_r = make_material(
        "Mat_SirenRed", (1.0, 0.06, 0.1, 1.0), roughness=0.1, emission_color=(1.0, 0.06, 0.1), emission_strength=5.5
    )
    mat_siren_b = make_material(
        "Mat_SirenBlue", (0.1, 0.45, 1.0, 1.0), roughness=0.1, emission_color=(0.1, 0.45, 1.0), emission_strength=5.5
    )

    body_parts = [
        add_box("LowerSedan", (1.96, 4.55, 0.52), (0.0, 0.0, 0.52), mat=mat_body),
        add_box("DoorStripeL", (0.04, 2.10, 0.48), (-0.985, 0.0, 0.54), mat=mat_white),
        add_box("DoorStripeR", (0.04, 2.10, 0.48), (0.985, 0.0, 0.54), mat=mat_white),
        add_box("Cabin", (1.68, 2.10, 0.52), (0.0, 0.10, 1.02), mat=mat_white),
        add_box("Windshield", (1.58, 0.72, 0.44), (0.0, -0.78, 0.96), rotation=(math.radians(24), 0, 0), mat=mat_glass),
        add_box("SideGlass", (1.72, 1.65, 0.34), (0.0, 0.10, 0.99), mat=mat_glass),
        add_box("RearWindow", (1.56, 0.65, 0.40), (0.0, 0.98, 0.96), rotation=(math.radians(-22), 0, 0), mat=mat_glass),
        add_box("ChromeGrille", (1.10, 0.08, 0.24), (0.0, -2.28, 0.54), mat=mat_chrome),
        add_box("FrontBumper", (2.02, 0.16, 0.16), (0.0, -2.32, 0.34), mat=mat_chrome),
        add_box("RearBumper", (2.02, 0.16, 0.16), (0.0, 2.32, 0.34), mat=mat_chrome),
        add_box("HeadlightL", (0.34, 0.08, 0.16), (-0.74, -2.27, 0.58), mat=mat_head),
        add_box("HeadlightR", (0.34, 0.08, 0.16), (0.74, -2.27, 0.58), mat=mat_head),
        add_box("TaillightL", (0.46, 0.08, 0.16), (-0.70, 2.27, 0.58), mat=mat_tail),
        add_box("TaillightR", (0.46, 0.08, 0.16), (0.70, 2.27, 0.58), mat=mat_tail),
    ]
    join_objects(body_parts, "Body", parent=root)

    # Toggleable Police Lightbar
    lightbar_parts = [
        add_box("BarBase", (1.24, 0.26, 0.08), (0.0, 0.05, 1.32), mat=mat_chrome),
        add_box("BeaconRed", (0.48, 0.22, 0.12), (-0.36, 0.05, 1.38), mat=mat_siren_r),
        add_box("BeaconBlue", (0.48, 0.22, 0.12), (0.36, 0.05, 1.38), mat=mat_siren_b),
    ]
    join_objects(lightbar_parts, "PoliceLightbar", parent=root)

    wheel_r = 0.34
    create_car_wheel("Wheel_FL", -1.02, -1.42, wheel_r, 0.26, mat_tire, mat_chrome, root)
    create_car_wheel("Wheel_FR", 1.02, -1.42, wheel_r, 0.26, mat_tire, mat_chrome, root)
    create_car_wheel("Wheel_RL", -1.02, 1.42, wheel_r, 0.26, mat_tire, mat_chrome, root)
    create_car_wheel("Wheel_RR", 1.02, 1.42, wheel_r, 0.26, mat_tire, mat_chrome, root)

    save_and_export("ViceCruiser_Car")


# ---------------------------------------------------------
# 3. ARCHITECTURE & ENVIRONMENT (ArtDecoHotel, MiamiSkyscraper, PalmTree, StreetLampNeon)
# ---------------------------------------------------------
def build_art_deco_hotel():
    reset_scene()
    root = add_empty("ArtDecoHotelRoot", (0.0, 0.0, 0.0))

    mat_stucco = make_material("Mat_StuccoPastel", (0.96, 0.80, 0.84, 1.0), roughness=0.75)
    mat_trim = make_material("Mat_TrimWhite", (0.96, 0.96, 0.98, 1.0), roughness=0.45)
    mat_neon_pink = make_material(
        "Mat_NeonPink", (1.0, 0.18, 0.62, 1.0), roughness=0.1, emission_color=(1.0, 0.18, 0.62), emission_strength=4.5
    )
    mat_neon_cyan = make_material(
        "Mat_NeonCyan", (0.0, 0.94, 1.0, 1.0), roughness=0.1, emission_color=(0.0, 0.94, 1.0), emission_strength=4.2
    )
    mat_win = make_material(
        "Mat_WindowWarm", (1.0, 0.80, 0.42, 1.0), roughness=0.15, emission_color=(1.0, 0.78, 0.36), emission_strength=1.8
    )

    parts = [
        # Main 3-story mass (14m x 11m x 10.5m)
        add_box("MainBlock", (14.0, 11.0, 10.5), (0.0, 0.0, 5.25), mat=mat_stucco),
        # Central Art Deco stepped tower
        add_box("CenterTower", (4.4, 11.5, 13.0), (0.0, -0.1, 6.5), mat=mat_trim),
        add_box("SpireStep", (2.6, 11.2, 2.2), (0.0, -0.1, 13.8), mat=mat_stucco),
        # Porch canopy & columns (-Y front facade)
        add_box("PorchRoof", (12.6, 2.6, 0.45), (0.0, -6.5, 3.3), mat=mat_trim),
        add_box("PorchNeon", (12.8, 2.75, 0.18), (0.0, -6.5, 3.55), mat=mat_neon_cyan),
        add_cylinder("ColL1", 0.24, 3.2, vertices=12, location=(-5.2, -7.2, 1.6), mat=mat_trim),
        add_cylinder("ColL2", 0.24, 3.2, vertices=12, location=(-2.4, -7.2, 1.6), mat=mat_trim),
        add_cylinder("ColR1", 0.24, 3.2, vertices=12, location=(2.4, -7.2, 1.6), mat=mat_trim),
        add_cylinder("ColR2", 0.24, 3.2, vertices=12, location=(5.2, -7.2, 1.6), mat=mat_trim),
        # Lobby glass doors
        add_box("LobbyGlass", (3.8, 0.2, 2.8), (0.0, -5.85, 1.4), mat=mat_win),
        # Vertical neon sign blades
        add_box("NeonBladePink", (0.28, 1.2, 8.2), (0.0, -6.4, 9.2), mat=mat_neon_pink),
        add_box("NeonRoofTrim", (14.2, 11.2, 0.25), (0.0, 0.0, 10.6), mat=mat_neon_pink),
        # Horizontal eyebrow awnings
        add_box("Eyebrow2", (13.6, 0.85, 0.20), (0.0, -5.8, 6.2), mat=mat_neon_cyan),
        add_box("Eyebrow3", (13.6, 0.85, 0.20), (0.0, -5.8, 9.0), mat=mat_neon_cyan),
    ]

    # Lit front & side Art Deco windows
    for floor_z in (5.0, 7.8):
        for wx in (-5.0, -3.2, 3.2, 5.0):
            parts.append(add_box(f"WinF_{wx}_{floor_z}", (1.3, 0.18, 1.6), (wx, -5.52, floor_z), mat=mat_win))
        for side_x in (-7.02, 7.02):
            for wy in (-3.0, 0.0, 3.0):
                parts.append(add_box(f"WinS_{side_x}_{wy}_{floor_z}", (0.18, 1.4, 1.6), (side_x, wy, floor_z), mat=mat_win))

    join_objects(parts, "HotelMesh", parent=root)
    save_and_export("ArtDecoHotel")


def build_miami_skyscraper():
    reset_scene()
    root = add_empty("SkyscraperRoot", (0.0, 0.0, 0.0))

    mat_concrete = make_material("Mat_TrimWhite", (0.85, 0.86, 0.90, 1.0), roughness=0.55)
    mat_win_cyan = make_material(
        "Mat_WindowCyan", (0.16, 0.72, 0.90, 1.0), metallic=0.65, roughness=0.15, emission_color=(0.12, 0.65, 0.88), emission_strength=1.25
    )
    mat_neon_pink = make_material(
        "Mat_NeonPink", (1.0, 0.18, 0.62, 1.0), roughness=0.1, emission_color=(1.0, 0.18, 0.62), emission_strength=4.5
    )
    mat_neon_cyan = make_material(
        "Mat_NeonCyan", (0.0, 0.94, 1.0, 1.0), roughness=0.1, emission_color=(0.0, 0.94, 1.0), emission_strength=4.2
    )

    parts = [
        add_box("Podium", (16.5, 16.5, 4.5), (0.0, 0.0, 2.25), mat=mat_concrete),
        add_box("PodiumBand", (16.7, 16.7, 0.35), (0.0, 0.0, 4.55), mat=mat_neon_cyan),
        add_box("ShaftCore", (13.6, 13.6, 26.0), (0.0, 0.0, 17.5), mat=mat_concrete),
        add_box("CrownTier", (10.5, 10.5, 3.5), (0.0, 0.0, 32.25), mat=mat_concrete),
        add_box("CrownNeon", (10.8, 10.8, 0.45), (0.0, 0.0, 34.0), mat=mat_neon_pink),
        add_cylinder("Antenna", 0.18, 5.0, vertices=8, location=(0.0, 0.0, 36.5), mat=mat_neon_cyan),
    ]
    # Glass curtain window bands
    for band_z in range(7, 30, 4):
        parts.append(add_box(f"GlassBand_{band_z}", (13.85, 13.85, 2.2), (0.0, 0.0, float(band_z)), mat=mat_win_cyan))

    join_objects(parts, "SkyscraperMesh", parent=root)
    save_and_export("MiamiSkyscraper")


def build_palm_tree():
    reset_scene()
    root = add_empty("PalmTreeRoot", (0.0, 0.0, 0.0))

    mat_bark = make_material("Mat_Bark", (0.42, 0.30, 0.20, 1.0), roughness=0.9)
    mat_leaf = make_material("Mat_PalmLeaf", (0.14, 0.58, 0.22, 1.0), roughness=0.65)
    mat_coconut = make_material("Mat_GripDark", (0.28, 0.18, 0.10, 1.0), roughness=0.8)

    parts = []
    # Gently curved 7-segment trunk up to Z ~ 8.4m
    seg_count = 7
    cur_x = 0.0
    cur_z = 0.0
    for i in range(seg_count):
        t = i / float(seg_count)
        seg_h = 1.25
        next_x = math.sin(t * 1.4) * 0.65
        lean_y = -math.atan2(next_x - cur_x, seg_h)
        r_bot = 0.28 - i * 0.022
        r_top = 0.26 - i * 0.022
        parts.append(
            add_cone(
                f"Trunk_{i}",
                radius1=r_bot,
                radius2=r_top,
                depth=seg_h + 0.08,
                vertices=10,
                location=((cur_x + next_x) * 0.5, 0.0, cur_z + seg_h * 0.5),
                rotation=(0.0, lean_y, 0.0),
                mat=mat_bark,
            )
        )
        cur_x = next_x
        cur_z += seg_h

    crown_pos = (cur_x, 0.0, cur_z)
    # Coconuts
    for a in (0.0, 2.1, 4.2):
        parts.append(
            add_sphere(
                f"Coconut_{a:.1f}",
                0.18,
                segments=10,
                ring_count=8,
                location=(crown_pos[0] + math.cos(a) * 0.24, math.sin(a) * 0.24, crown_pos[2] - 0.18),
                mat=mat_coconut,
            )
        )

    # 8 arched tropical palm fronds
    for f in range(8):
        ang = f * (2.0 * math.pi / 8.0)
        dx = math.cos(ang)
        dy = math.sin(ang)
        # Inner frond blade
        parts.append(
            add_box(
                f"FrondIn_{f}",
                (1.8, 0.55, 0.06),
                location=(crown_pos[0] + dx * 0.95, crown_pos[1] + dy * 0.95, crown_pos[2] + 0.25),
                rotation=(0.0, math.radians(-16.0), ang),
                mat=mat_leaf,
            )
        )
        # Drooping outer frond tip
        parts.append(
            add_box(
                f"FrondOut_{f}",
                (1.6, 0.40, 0.05),
                location=(crown_pos[0] + dx * 2.35, crown_pos[1] + dy * 2.35, crown_pos[2] - 0.18),
                rotation=(0.0, math.radians(24.0), ang),
                mat=mat_leaf,
            )
        )

    join_objects(parts, "PalmTreeMesh", parent=root)
    save_and_export("PalmTree")


def build_street_lamp():
    reset_scene()
    root = add_empty("StreetLampRoot", (0.0, 0.0, 0.0))

    mat_chrome = make_material("Mat_Chrome", (0.78, 0.82, 0.88, 1.0), metallic=0.9, roughness=0.2)
    mat_pink = make_material(
        "Mat_NeonPink", (1.0, 0.18, 0.62, 1.0), roughness=0.1, emission_color=(1.0, 0.18, 0.62), emission_strength=4.5
    )
    mat_cyan = make_material(
        "Mat_NeonCyan", (0.0, 0.94, 1.0, 1.0), roughness=0.1, emission_color=(0.0, 0.94, 1.0), emission_strength=4.5
    )

    parts = [
        add_cylinder("Base", 0.24, 0.6, vertices=12, location=(0.0, 0.0, 0.3), mat=mat_chrome),
        add_cylinder("Pole", 0.09, 6.2, vertices=12, location=(0.0, 0.0, 3.1), mat=mat_chrome),
        add_box("CrossArm", (2.2, 0.12, 0.12), (0.0, 0.0, 6.1), mat=mat_chrome),
        add_box("LampHeadL", (0.46, 0.24, 0.12), (-1.05, 0.0, 5.98), mat=mat_cyan),
        add_box("LampHeadR", (0.46, 0.24, 0.12), (1.05, 0.0, 5.98), mat=mat_pink),
        add_cylinder("PoleRing", 0.12, 0.9, vertices=12, location=(0.0, 0.0, 3.6), mat=mat_pink),
    ]
    join_objects(parts, "StreetLampMesh", parent=root)
    save_and_export("StreetLampNeon")


# ---------------------------------------------------------
# 4. WEAPONS & MISSION PROPS (Weapon_Pistol, Weapon_SMG, BriefcasePickup)
# ---------------------------------------------------------
def build_pistol():
    reset_scene()
    root = add_empty("PistolRoot", (0.0, 0.0, 0.0))

    mat_chrome = make_material("Mat_Chrome", (0.85, 0.88, 0.92, 1.0), metallic=0.95, roughness=0.18)
    mat_grip = make_material("Mat_GripDark", (0.08, 0.08, 0.09, 1.0), roughness=0.65)

    parts = [
        add_box("Slide", (0.045, 0.24, 0.05), (0.0, -0.06, 0.06), mat=mat_chrome),
        add_box("Frame", (0.040, 0.20, 0.03), (0.0, -0.04, 0.025), mat=mat_chrome),
        add_box("Grip", (0.042, 0.06, 0.12), (0.0, 0.02, -0.04), rotation=(math.radians(16), 0, 0), mat=mat_grip),
    ]
    join_objects(parts, "PistolMesh", parent=root)
    save_and_export("Weapon_Pistol")


def build_smg():
    reset_scene()
    root = add_empty("SMGRoot", (0.0, 0.0, 0.0))

    mat_gun = make_material("Mat_GunMetal", (0.14, 0.15, 0.18, 1.0), metallic=0.85, roughness=0.35)
    mat_cyan = make_material(
        "Mat_NeonCyan", (0.0, 0.94, 1.0, 1.0), roughness=0.1, emission_color=(0.0, 0.94, 1.0), emission_strength=3.5
    )

    parts = [
        add_box("Receiver", (0.065, 0.26, 0.085), (0.0, -0.04, 0.05), mat=mat_gun),
        add_cylinder("Barrel", 0.022, 0.16, vertices=12, location=(0.0, -0.24, 0.055), rotation=(math.radians(90), 0, 0), mat=mat_gun),
        add_box("GripMag", (0.048, 0.065, 0.18), (0.0, 0.02, -0.07), rotation=(math.radians(10), 0, 0), mat=mat_gun),
        add_box("ExtMag", (0.038, 0.045, 0.16), (0.0, -0.10, -0.06), mat=mat_gun),
        add_box("NeonStripe", (0.068, 0.18, 0.018), (0.0, -0.04, 0.06), mat=mat_cyan),
    ]
    join_objects(parts, "SMGMesh", parent=root)
    save_and_export("Weapon_SMG")


def build_briefcase():
    reset_scene()
    root = add_empty("BriefcaseRoot", (0.0, 0.0, 0.0))

    mat_case = make_material("Mat_BriefcaseGold", (0.28, 0.18, 0.10, 1.0), roughness=0.45)
    mat_gold = make_material(
        "Mat_Gold", (1.0, 0.80, 0.20, 1.0), metallic=0.95, roughness=0.18, emission_color=(1.0, 0.78, 0.16), emission_strength=1.4
    )

    parts = [
        add_box("CaseBody", (0.56, 0.18, 0.40), (0.0, 0.0, 0.20), mat=mat_case),
        add_box("Handle", (0.18, 0.05, 0.06), (0.0, 0.0, 0.43), mat=mat_gold),
        add_box("LatchL", (0.06, 0.195, 0.07), (-0.15, 0.0, 0.34), mat=mat_gold),
        add_box("LatchR", (0.06, 0.195, 0.07), (0.15, 0.0, 0.34), mat=mat_gold),
        add_box("Rim", (0.575, 0.03, 0.415), (0.0, 0.0, 0.20), mat=mat_gold),
    ]
    join_objects(parts, "BriefcaseMesh", parent=root)
    save_and_export("BriefcasePickup")


def build_shotgun():
    reset_scene()
    root = add_empty("ShotgunRoot", (0.0, 0.0, 0.0))

    mat_gun = make_material("Mat_GunMetal", (0.16, 0.17, 0.20, 1.0), metallic=0.85, roughness=0.3)
    mat_wood = make_material("Mat_Bark", (0.45, 0.25, 0.14, 1.0), roughness=0.7)

    parts = [
        add_box("Receiver", (0.055, 0.24, 0.08), (0.0, -0.02, 0.04), mat=mat_gun),
        add_cylinder("Barrel", 0.018, 0.56, vertices=12, location=(0.0, -0.40, 0.058), rotation=(math.radians(90), 0, 0), mat=mat_gun),
        add_cylinder("MagTube", 0.015, 0.46, vertices=12, location=(0.0, -0.35, 0.024), rotation=(math.radians(90), 0, 0), mat=mat_gun),
        add_box("PumpForend", (0.048, 0.18, 0.052), (0.0, -0.30, 0.022), mat=mat_wood),
        add_box("Stock", (0.048, 0.28, 0.095), (0.0, 0.22, 0.005), rotation=(math.radians(-10), 0, 0), mat=mat_wood),
    ]
    join_objects(parts, "ShotgunMesh", parent=root)
    save_and_export("Weapon_Shotgun")


def build_assault_rifle():
    reset_scene()
    root = add_empty("AssaultRifleRoot", (0.0, 0.0, 0.0))

    mat_gun = make_material("Mat_GunMetal", (0.12, 0.13, 0.16, 1.0), metallic=0.88, roughness=0.32)
    mat_chrome = make_material("Mat_Chrome", (0.82, 0.85, 0.90, 1.0), metallic=0.95, roughness=0.18)

    parts = [
        add_box("UpperLower", (0.055, 0.28, 0.09), (0.0, -0.04, 0.04), mat=mat_gun),
        add_box("CarryHandle", (0.036, 0.18, 0.042), (0.0, -0.03, 0.105), mat=mat_gun),
        add_box("Handguard", (0.052, 0.24, 0.062), (0.0, -0.28, 0.048), mat=mat_gun),
        add_cylinder("Barrel", 0.014, 0.24, vertices=10, location=(0.0, -0.49, 0.052), rotation=(math.radians(90), 0, 0), mat=mat_chrome),
        add_box("PistolGrip", (0.04, 0.055, 0.12), (0.0, 0.04, -0.05), rotation=(math.radians(18), 0, 0), mat=mat_gun),
        add_box("CurvedMag", (0.034, 0.068, 0.20), (0.0, -0.08, -0.08), rotation=(math.radians(-14), 0, 0), mat=mat_chrome),
        add_box("ButtStock", (0.046, 0.24, 0.10), (0.0, 0.21, 0.03), mat=mat_gun),
    ]
    join_objects(parts, "AssaultRifleMesh", parent=root)
    save_and_export("Weapon_AssaultRifle")


def build_pine_tree():
    reset_scene()
    root = add_empty("PineTreeRoot", (0.0, 0.0, 0.0))

    mat_bark = make_material("Mat_Bark", (0.36, 0.24, 0.15, 1.0), roughness=0.9)
    mat_pine = make_material("Mat_PineLeaf", (0.08, 0.34, 0.16, 1.0), roughness=0.75)

    parts = [
        add_cone("Trunk", radius1=0.34, radius2=0.12, depth=4.5, vertices=10, location=(0.0, 0.0, 2.25), mat=mat_bark),
        add_cone("Tier1", radius1=2.6, radius2=0.45, depth=3.2, vertices=12, location=(0.0, 0.0, 4.0), mat=mat_pine),
        add_cone("Tier2", radius1=2.1, radius2=0.35, depth=2.9, vertices=12, location=(0.0, 0.0, 5.8), mat=mat_pine),
        add_cone("Tier3", radius1=1.55, radius2=0.25, depth=2.5, vertices=12, location=(0.0, 0.0, 7.4), mat=mat_pine),
        add_cone("Tier4", radius1=1.0, radius2=0.04, depth=2.2, vertices=12, location=(0.0, 0.0, 9.0), mat=mat_pine),
    ]
    join_objects(parts, "PineTreeMesh", parent=root)
    save_and_export("PineTree")


# ---------------------------------------------------------
# 5. ENTERABLE WALK-IN BUILDINGS (Open 4.8m x 4.0m front doorway at -Y)
# ---------------------------------------------------------
def create_walkin_shell(w, d, h, wall_t, door_w, door_h, mat_wall, mat_floor, mat_roof, mat_trim):
    parts = []
    # Floor at Z = 0..0.08 (walkable with zero step lip)
    parts.append(add_box("Floor", (w, d, 0.08), (0.0, 0.0, 0.04), mat=mat_floor))
    # Roof at Z = h-0.35 .. h
    parts.append(add_box("Roof", (w + 0.4, d + 0.4, 0.4), (0.0, 0.0, h - 0.2), mat=mat_roof))
    # Back wall (+Y)
    parts.append(add_box("BackWall", (w, wall_t, h), (0.0, d * 0.5 - wall_t * 0.5, h * 0.5), mat=mat_wall))
    # Left & Right walls
    parts.append(add_box("LeftWall", (wall_t, d, h), (-w * 0.5 + wall_t * 0.5, 0.0, h * 0.5), mat=mat_wall))
    parts.append(add_box("RightWall", (wall_t, d, h), (w * 0.5 - wall_t * 0.5, 0.0, h * 0.5), mat=mat_wall))
    # Front wall (-Y) split around 4.8m doorway
    side_w = (w - door_w) * 0.5
    front_y = -d * 0.5 + wall_t * 0.5
    parts.append(add_box("FrontWallL", (side_w, wall_t, h), (-door_w * 0.5 - side_w * 0.5, front_y, h * 0.5), mat=mat_wall))
    parts.append(add_box("FrontWallR", (side_w, wall_t, h), (door_w * 0.5 + side_w * 0.5, front_y, h * 0.5), mat=mat_wall))
    # Door header above 4.0m
    header_h = h - door_h
    if header_h > 0.1:
        parts.append(add_box("DoorHeader", (door_w, wall_t, header_h), (0.0, front_y, door_h + header_h * 0.5), mat=mat_trim))
    return parts


def build_gun_shop():
    reset_scene()
    root = add_empty("GunShopRoot", (0.0, 0.0, 0.0))

    mat_wall = make_material("Mat_StuccoCream", (0.86, 0.82, 0.74, 1.0), roughness=0.7)
    mat_floor = make_material("Mat_Asphalt", (0.18, 0.18, 0.22, 1.0), roughness=0.75)
    mat_trim = make_material("Mat_TrimWhite", (0.94, 0.94, 0.96, 1.0), roughness=0.45)
    mat_neon_gold = make_material(
        "Mat_NeonGold", (1.0, 0.80, 0.16, 1.0), roughness=0.1, emission_color=(1.0, 0.78, 0.14), emission_strength=4.5
    )
    mat_neon_pink = make_material(
        "Mat_NeonPink", (1.0, 0.18, 0.62, 1.0), roughness=0.1, emission_color=(1.0, 0.18, 0.62), emission_strength=4.5
    )
    mat_gun = make_material("Mat_GunMetal", (0.16, 0.18, 0.22, 1.0), metallic=0.85, roughness=0.3)

    w, d, h = 18.0, 14.0, 6.0
    parts = create_walkin_shell(w, d, h, 0.45, 4.8, 4.0, mat_wall, mat_floor, mat_trim, mat_trim)
    # Exterior neon sign canopy & glowing blades
    parts.extend([
        add_box("FrontCanopy", (18.4, 2.2, 0.35), (0.0, -d * 0.5 - 0.9, 4.2), mat=mat_trim),
        add_box("NeonSignStrip", (18.6, 2.3, 0.22), (0.0, -d * 0.5 - 0.9, 4.45), mat=mat_neon_gold),
        add_box("RoofSignFrame", (7.5, 0.6, 2.2), (0.0, -d * 0.5 + 0.6, h + 1.1), mat=mat_gun),
        add_box("RoofNeonBlade", (7.1, 0.7, 1.6), (0.0, -d * 0.5 + 0.6, h + 1.1), mat=mat_neon_pink),
        # Interior weapon counter & wall racks
        add_box("GunCounter", (8.0, 1.1, 1.05), (0.0, 2.6, 0.58), mat=mat_gun),
        add_box("CounterNeon", (8.1, 1.15, 0.12), (0.0, 2.6, 1.12), mat=mat_neon_gold),
        add_box("WallRackL", (4.2, 0.25, 2.4), (-4.0, d * 0.5 - 0.65, 2.3), mat=mat_gun),
        add_box("WallRackR", (4.2, 0.25, 2.4), (4.0, d * 0.5 - 0.65, 2.3), mat=mat_gun),
        add_box("RackGun1", (1.6, 0.15, 0.25), (-4.2, d * 0.5 - 0.82, 2.7), mat=mat_neon_gold),
        add_box("RackGun2", (1.6, 0.15, 0.25), (-4.2, d * 0.5 - 0.82, 2.0), mat=mat_neon_gold),
        add_box("RackGun3", (1.6, 0.15, 0.25), (4.2, d * 0.5 - 0.82, 2.7), mat=mat_neon_gold),
        add_box("RackGun4", (1.6, 0.15, 0.25), (4.2, d * 0.5 - 0.82, 2.0), mat=mat_neon_gold),
    ])
    join_objects(parts, "GunShopMesh", parent=root)
    save_and_export("ViceGunShop_Building")


def build_supermarket():
    reset_scene()
    root = add_empty("SupermarketRoot", (0.0, 0.0, 0.0))

    mat_wall = make_material("Mat_StuccoMint", (0.72, 0.94, 0.88, 1.0), roughness=0.7)
    mat_floor = make_material("Mat_TrimWhite", (0.88, 0.90, 0.94, 1.0), roughness=0.4)
    mat_neon_cyan = make_material(
        "Mat_NeonCyan", (0.0, 0.94, 1.0, 1.0), roughness=0.1, emission_color=(0.0, 0.94, 1.0), emission_strength=4.2
    )
    mat_neon_pink = make_material(
        "Mat_NeonPink", (1.0, 0.18, 0.62, 1.0), roughness=0.1, emission_color=(1.0, 0.18, 0.62), emission_strength=4.5
    )
    mat_shelf = make_material("Mat_Chrome", (0.75, 0.78, 0.82, 1.0), metallic=0.8, roughness=0.25)
    mat_goods = make_material("Mat_NeonGold", (0.98, 0.72, 0.22, 1.0), roughness=0.4)

    w, d, h = 20.0, 16.0, 6.0
    parts = create_walkin_shell(w, d, h, 0.45, 5.2, 4.0, mat_wall, mat_floor, mat_floor, mat_floor)
    parts.extend([
        add_box("MartCanopy", (20.4, 2.4, 0.4), (0.0, -d * 0.5 - 1.0, 4.2), mat=mat_floor),
        add_box("MartNeon1", (20.6, 2.5, 0.22), (0.0, -d * 0.5 - 1.0, 4.46), mat=mat_neon_cyan),
        add_box("RoofBillboard", (9.2, 0.5, 2.2), (0.0, -d * 0.5 + 0.5, h + 1.1), mat=mat_neon_pink),
        # Checkout counter inside left-front
        add_box("Checkout", (3.8, 1.1, 1.05), (-5.2, -3.2, 0.58), mat=mat_shelf),
        add_box("Register", (0.6, 0.5, 0.45), (-5.2, -3.2, 1.32), mat=mat_neon_pink),
    ])
    # 3 stocked grocery aisles
    for ax in (-3.5, 0.5, 4.5):
        parts.append(add_box(f"AisleBase_{ax}", (0.9, 7.0, 1.85), (ax, 2.0, 1.0), mat=mat_shelf))
        parts.append(add_box(f"AisleItems_{ax}", (1.05, 6.6, 0.42), (ax, 2.0, 1.55), mat=mat_goods))
        parts.append(add_box(f"AisleTop_{ax}", (1.05, 6.6, 0.35), (ax, 2.0, 0.95), mat=mat_neon_cyan))

    join_objects(parts, "SupermarketMesh", parent=root)
    save_and_export("ViceSupermarket_Building")


def build_tommy_home():
    reset_scene()
    root = add_empty("TommyHomeRoot", (0.0, 0.0, 0.0))

    mat_wall = make_material("Mat_StuccoPink", (0.96, 0.78, 0.84, 1.0), roughness=0.7)
    mat_trim = make_material("Mat_TrimWhite", (0.96, 0.96, 0.98, 1.0), roughness=0.4)
    mat_floor = make_material("Mat_StuccoCream", (0.90, 0.85, 0.75, 1.0), roughness=0.55)
    mat_neon_cyan = make_material(
        "Mat_NeonCyan", (0.0, 0.94, 1.0, 1.0), roughness=0.1, emission_color=(0.0, 0.94, 1.0), emission_strength=3.8
    )
    mat_gold = make_material("Mat_Gold", (0.98, 0.78, 0.22, 1.0), metallic=0.9, roughness=0.2)
    mat_sofa = make_material("Mat_TommyShirt", (0.08, 0.76, 0.84, 1.0), roughness=0.6)

    w, d, h = 20.0, 16.0, 6.5
    parts = create_walkin_shell(w, d, h, 0.45, 4.8, 4.0, mat_wall, mat_floor, mat_trim, mat_trim)
    parts.extend([
        # Villa front porch & pillars
        add_box("PorchDeck", (14.0, 3.2, 0.08), (0.0, -d * 0.5 - 1.5, 0.04), mat=mat_trim),
        add_box("PorchRoof", (14.2, 3.4, 0.35), (0.0, -d * 0.5 - 1.5, 4.3), mat=mat_trim),
        add_box("VillaNeon", (14.4, 3.5, 0.16), (0.0, -d * 0.5 - 1.5, 4.52), mat=mat_neon_cyan),
        add_cylinder("PorchColL", 0.26, 4.1, vertices=12, location=(-4.6, -d * 0.5 - 2.6, 2.1), mat=mat_trim),
        add_cylinder("PorchColR", 0.26, 4.1, vertices=12, location=(4.6, -d * 0.5 - 2.6, 2.1), mat=mat_trim),
        # Upper Art Deco villa parapet
        add_box("UpperCrown", (8.0, 8.0, 2.2), (0.0, 1.0, h + 1.1), mat=mat_wall),
        # Living room furniture
        add_box("Sofa", (3.6, 1.2, 0.85), (-4.2, 2.5, 0.48), mat=mat_sofa),
        add_box("CoffeeTable", (2.0, 1.0, 0.45), (-4.2, 0.2, 0.28), mat=mat_gold),
        add_box("TVConsole", (2.4, 0.6, 1.1), (-4.2, -2.5, 0.62), mat=mat_trim),
        # Bedroom suite
        add_box("BedFrame", (3.0, 3.4, 0.65), (4.8, 4.2, 0.38), mat=mat_trim),
        add_box("BedSpread", (2.8, 2.8, 0.35), (4.8, 4.3, 0.68), mat=mat_sofa),
    ])
    join_objects(parts, "TommyHomeMesh", parent=root)
    save_and_export("TommyHome_Mansion")


def build_vice_bank():
    reset_scene()
    root = add_empty("ViceBankRoot", (0.0, 0.0, 0.0))

    mat_marble = make_material("Mat_BankMarble", (0.92, 0.90, 0.86, 1.0), roughness=0.35)
    mat_dark = make_material("Mat_GunMetal", (0.16, 0.18, 0.22, 1.0), metallic=0.85, roughness=0.3)
    mat_chrome = make_material("Mat_Chrome", (0.82, 0.86, 0.92, 1.0), metallic=0.95, roughness=0.16)
    mat_gold = make_material(
        "Mat_Gold", (1.0, 0.80, 0.20, 1.0), metallic=0.95, roughness=0.18, emission_color=(1.0, 0.78, 0.16), emission_strength=1.2
    )
    mat_neon_gold = make_material(
        "Mat_NeonGold", (1.0, 0.80, 0.16, 1.0), roughness=0.1, emission_color=(1.0, 0.78, 0.14), emission_strength=4.5
    )

    w, d, h = 24.0, 22.0, 8.5
    parts = create_walkin_shell(w, d, h, 0.55, 5.4, 4.4, mat_marble, mat_marble, mat_marble, mat_gold)

    # Front grand portico + columns
    parts.extend([
        add_box("PorticoRoof", (18.0, 3.8, 0.7), (0.0, -d * 0.5 - 1.8, 6.8), mat=mat_marble),
        add_box("BankNeonTrim", (18.2, 3.9, 0.28), (0.0, -d * 0.5 - 1.8, 7.2), mat=mat_neon_gold),
        add_cylinder("BankCol1", 0.48, 6.5, vertices=14, location=(-7.2, -d * 0.5 - 3.0, 3.25), mat=mat_marble),
        add_cylinder("BankCol2", 0.48, 6.5, vertices=14, location=(-3.8, -d * 0.5 - 3.0, 3.25), mat=mat_marble),
        add_cylinder("BankCol3", 0.48, 6.5, vertices=14, location=(3.8, -d * 0.5 - 3.0, 3.25), mat=mat_marble),
        add_cylinder("BankCol4", 0.48, 6.5, vertices=14, location=(7.2, -d * 0.5 - 3.0, 3.25), mat=mat_marble),
        # Teller desks inside lobby
        add_box("TellerDeskL", (5.2, 1.2, 1.15), (-6.2, -1.8, 0.62), mat=mat_dark),
        add_box("TellerDeskR", (5.2, 1.2, 1.15), (6.2, -1.8, 0.62), mat=mat_dark),
        # Rear Steel Vault Room (Y = +4.5 .. +10.4) with 3.4m wide x 3.6m tall vault opening
        add_box("VaultSideL", (10.3, 0.55, 5.2), (-6.85, 4.5, 2.6), mat=mat_dark),
        add_box("VaultSideR", (10.3, 0.55, 5.2), (6.85, 4.5, 2.6), mat=mat_dark),
        add_box("VaultHeader", (3.6, 0.55, 1.6), (0.0, 4.5, 4.4), mat=mat_dark),
        add_box("VaultCeiling", (23.0, 6.2, 0.4), (0.0, 7.4, 5.2), mat=mat_dark),
        # Gold bullion stacks inside rear vault
        add_box("GoldStackL", (1.8, 1.2, 0.8), (-3.8, 8.4, 0.48), mat=mat_gold),
        add_box("GoldStackR", (1.8, 1.2, 0.8), (3.8, 8.4, 0.48), mat=mat_gold),
    ])
    join_objects(parts, "BankStructure", parent=root)

    # Separate hinged VaultDoor child object (pivot at left hinge (-1.7, 4.5, 0.08))
    hinge_x, hinge_y, hinge_z = -1.7, 4.5, 0.08
    door_slab = add_box("VaultDoorSlab", (3.4, 0.36, 3.55), (0.0, 4.5, 1.86), mat=mat_chrome)
    door_wheel = add_cylinder(
        "VaultWheel",
        0.55,
        0.22,
        vertices=14,
        location=(0.35, 4.26, 1.85),
        rotation=(math.radians(90), 0, 0),
        mat=mat_gold,
    )
    vault_door = join_objects([door_slab, door_wheel], "VaultDoor", parent=root)
    shift_mesh_xyz(vault_door, -hinge_x, -hinge_y, -hinge_z)
    vault_door.location = (hinge_x, hinge_y, hinge_z)

    save_and_export("ViceBank_Building")


# ---------------------------------------------------------
# 6. MASTER SHOWCASE .BLEND (ViceCity_AllAssets.blend)
# ---------------------------------------------------------
def build_master_showcase(model_names_offsets):
    reset_scene()
    mat_floor = make_material("Mat_Asphalt", (0.12, 0.12, 0.16, 1.0), roughness=0.8)
    add_box("ShowcaseFloor", (150.0, 90.0, 0.2), (0.0, 10.0, -0.1), mat=mat_floor)

    for model_name, (ox, oy, oz) in model_names_offsets:
        blend_path = os.path.join(BLEND_DIR, f"{model_name}.blend")
        with bpy.data.libraries.load(blend_path, link=False) as (data_from, data_to):
            data_to.objects = list(data_from.objects)
        imported = [o for o in data_to.objects if o is not None]
        for o in imported:
            bpy.context.collection.objects.link(o)
        for o in imported:
            if o.parent is None:
                o.location = (ox, oy, oz)

    bpy.ops.object.light_add(type='SUN', location=(25.0, -35.0, 45.0), rotation=(math.radians(55), 0.0, math.radians(35)))
    sun = bpy.context.active_object
    sun.data.energy = 3.2
    sun.data.color = (1.0, 0.82, 0.72)

    bpy.ops.object.camera_add(location=(0.0, -68.0, 26.0), rotation=(math.radians(72), 0.0, 0.0))
    bpy.context.scene.camera = bpy.context.active_object

    showcase_path = os.path.join(BLEND_DIR, "ViceCity_AllAssets.blend")
    bpy.ops.wm.save_as_mainfile(filepath=showcase_path)
    print(f"[SHOWCASE SAVED] {showcase_path}")


def main():
    ensure_dirs()
    build_humanoid(is_tommy=True)
    build_humanoid(is_tommy=False)
    build_vice_cheetah()
    build_vice_cruiser()
    build_art_deco_hotel()
    build_miami_skyscraper()
    build_palm_tree()
    build_pine_tree()
    build_street_lamp()
    build_pistol()
    build_smg()
    build_shotgun()
    build_assault_rifle()
    build_briefcase()
    build_gun_shop()
    build_supermarket()
    build_tommy_home()
    build_vice_bank()

    showcase_layout = [
        ("MainCharacter_Tommy", (-20.0, -14.0, 0.0)),
        ("NPC_Character", (-17.5, -14.0, 0.0)),
        ("Weapon_Pistol", (-15.0, -14.0, 1.0)),
        ("Weapon_SMG", (-13.5, -14.0, 1.0)),
        ("Weapon_Shotgun", (-11.5, -14.0, 1.0)),
        ("Weapon_AssaultRifle", (-9.5, -14.0, 1.0)),
        ("BriefcasePickup", (-7.0, -14.0, 0.0)),
        ("ViceCheetah_Car", (-2.0, -14.0, 0.0)),
        ("ViceCruiser_Car", (4.0, -14.0, 0.0)),
        ("StreetLampNeon", (10.0, -14.0, 0.0)),
        ("PalmTree", (15.0, -12.0, 0.0)),
        ("PineTree", (21.0, -12.0, 0.0)),
        ("ArtDecoHotel", (-40.0, 10.0, 0.0)),
        ("ViceGunShop_Building", (-18.0, 12.0, 0.0)),
        ("ViceSupermarket_Building", (6.0, 12.0, 0.0)),
        ("TommyHome_Mansion", (32.0, 12.0, 0.0)),
        ("ViceBank_Building", (-12.0, 38.0, 0.0)),
        ("MiamiSkyscraper", (28.0, 38.0, 0.0)),
    ]
    build_master_showcase(showcase_layout)
    print("ALL_BLENDER_MODELS_COMPLETE")


if __name__ == "__main__":
    main()

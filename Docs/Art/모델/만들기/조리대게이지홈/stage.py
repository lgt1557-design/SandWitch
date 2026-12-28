# 게이지 홈 작업의 바탕: 게임의 조리대(몸통·통·뚜껑)와 게임 카메라를 Blender에 그대로 세운다. 저장소 맨 위에서 실행한다.
# 자리(넝쿨과 같다): 게임 카메라의 바닥 자리가 원점, x = 화면 오른쪽, y = 카메라 앞, z = 높이.
import math, os, re, struct
import bpy
import numpy as np
from mathutils import Matrix, Vector

PROPS = "Assets/_Project/Art/Props/"
INK = PROPS + "Counter_Ink/"
EYE, LOOK = Vector((0, 0, 2.75)), Vector((0, math.cos(math.radians(18.9)), -math.sin(math.radians(18.9))))
RIGHT = Vector((1, 0, 0))
UP = RIGHT.cross(LOOK)
TAN = math.tan(math.radians(17.5)) / 540
SUN = Vector((0.2868, -0.4967, 0.8192)).normalized()
_a = 2 * math.asin(0.12186935)
# 조리대 모형(Unity) → 위의 자리
GAME = Matrix(((-1, 0, 0, 0), (0, 0, -1, -12.75), (0, 1, 0, 0), (0, 0, 0, 1))) @ Matrix.Translation((0, 0.018504448, -16.558945)) @ Matrix.Rotation(_a, 4, "X")


def ray(x, y):
    return LOOK + RIGHT * ((x - 960) * TAN) + UP * ((540 - y) * TAN)


def pixel(p):
    q = Vector(p) - EYE
    d = q.dot(LOOK)
    return 960 + q.dot(RIGHT) / d / TAN, 540 - q.dot(UP) / d / TAN


def unity_mesh(path):
    """Unity의 .asset 모형 → 점, 방향, UV, 면(재질 칸마다)"""
    t = open(path, encoding="utf8").read()
    vd = t[t.index("m_VertexData:"):]
    n = int(re.search(r"m_VertexCount: (\d+)", vd)[1])
    raw = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", vd)[1]), "<f4").reshape(n, -1)
    ch = re.findall(r"- stream: \d+\s+offset: (\d+)\s+format: \d+\s+dimension: (\d+)", vd)
    uv = int(ch[4][0]) // 4
    ib = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", t)[1]), "<u2")
    subs = [(int(a) // 2, int(b)) for a, b in re.findall(r"firstByte: (\d+)\s+indexCount: (\d+)", t)]
    return raw[:, :3], raw[:, 3:6], raw[:, uv:uv + 2], [ib[a:a + b].reshape(-1, 3)[:, ::-1] for a, b in subs]   # 왼손 좌표라 면의 방향을 뒤집는다


def material(name, image=None, colour=None, lit=(1.62, 1.36, 1.2), shade=(0.507, 0.233, 0.214), edge=0.7, tile=(1, 1), shadow=0.85):
    """게임의 Toon Prop 흉내. lit은 HDR 값 그대로, shade와 colour는 선형 값"""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    n, l = t.nodes.new, t.links.new
    diff, rgb = n("ShaderNodeBsdfDiffuse"), n("ShaderNodeShaderToRGB")
    diff.inputs[0].default_value = (1, 1, 1, 1)
    l(diff.outputs[0], rgb.inputs[0])
    geo, dot, own, cast = n("ShaderNodeNewGeometry"), n("ShaderNodeVectorMath"), n("ShaderNodeMath"), n("ShaderNodeMath")
    dot.operation, dot.inputs[1].default_value = "DOT_PRODUCT", SUN
    l(geo.outputs["Normal"], dot.inputs[0])
    own.operation, own.inputs[1].default_value = "GREATER_THAN", edge
    l(dot.outputs["Value"], own.inputs[0])
    cast.operation, cast.inputs[1].default_value = "GREATER_THAN", 0.35       # 해의 빛이 닿는가 = 드리운 그림자
    l(rgb.outputs[0], cast.inputs[0])
    soft, both = n("ShaderNodeMapRange"), n("ShaderNodeMath")
    soft.inputs[3].default_value = 1 - shadow
    l(cast.outputs[0], soft.inputs[0])
    both.operation = "MULTIPLY"
    l(own.outputs[0], both.inputs[0])
    l(soft.outputs[0], both.inputs[1])
    tint, mul = n("ShaderNodeMix"), n("ShaderNodeMix")
    tint.data_type = mul.data_type = "RGBA"
    mul.blend_type, mul.inputs[0].default_value = "MULTIPLY", 1
    tint.inputs[6].default_value, tint.inputs[7].default_value = (*shade, 1), (*lit, 1)
    l(both.outputs[0], tint.inputs[0])
    if image:
        tex, uv, mp = n("ShaderNodeTexImage"), n("ShaderNodeUVMap"), n("ShaderNodeMapping")
        tex.image = image
        mp.inputs["Scale"].default_value = (*tile, 1)
        l(uv.outputs[0], mp.inputs[0])
        l(mp.outputs[0], tex.inputs[0])
        l(tex.outputs[0], mul.inputs[6])
    else:
        mul.inputs[6].default_value = (*colour, 1)
    l(tint.outputs[2], mul.inputs[7])
    e, o = n("ShaderNodeEmission"), n("ShaderNodeOutputMaterial")
    l(mul.outputs[2], e.inputs[0])
    l(e.outputs[0], o.inputs[0])
    return m


def flat(name, colour, back=False):
    """빛을 받지 않는 한 가지 색(선형 값)"""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.use_backface_culling = back
    m.use_backface_culling_shadow = back
    t = m.node_tree
    t.nodes.clear()
    e, o = t.nodes.new("ShaderNodeEmission"), t.nodes.new("ShaderNodeOutputMaterial")
    e.inputs[0].default_value = (*colour, 1)
    t.links.new(e.outputs[0], o.inputs[0])
    return m


def put(name, verts, faces, mats, uvs=None, normals=None, slots=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(int(i) for i in f) for f in faces])
    if uvs is not None:
        layer = me.uv_layers.new(name="UVMap")
        for loop in me.loops:
            layer.data[loop.index].uv = uvs[loop.vertex_index]
    for m in mats:
        me.materials.append(m)
    if slots is not None:
        me.polygons.foreach_set("material_index", slots)
    if normals is not None:
        me.polygons.foreach_set("use_smooth", [True] * len(faces))
        me.normals_split_custom_set_from_vertices([tuple(v) for v in normals])
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


INK_LINE = (0.0116, 0.0065, 0.0044)


def outline(ob, px=1.6):
    """게임의 외곽선: 화면에서 px만큼 부풀려 뒤집은 껍데기"""
    me = ob.data
    n = {}
    for loop in me.loops:                                  # 게임과 같이 점의 방향을 쓴다
        n.setdefault(loop.vertex_index, Vector())
        n[loop.vertex_index] += loop.normal
    w = ob.matrix_world
    verts = []
    for v in me.vertices:
        p = w @ v.co
        q = w.to_3x3() @ n.get(v.index, Vector((0, 0, 1)))
        s = Vector((q.dot(RIGHT), q.dot(UP)))
        d = (p - EYE).dot(LOOK)
        if s.length > 1e-4:
            s.normalize()
            p = p + (RIGHT * s.x + UP * s.y) * (px * TAN * d)
        verts.append(p + (p - EYE).normalized() * 0.004)
    mat = bpy.data.materials.get("InkLine") or flat("InkLine", INK_LINE, True)
    ink = put(ob.name + "_ink", verts, [tuple(reversed(f.vertices)) for f in me.polygons], [mat])
    ink.visible_shadow = False
    return ink


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    cam = bpy.data.objects.new("GameCamera", bpy.data.cameras.new("GameCamera"))
    cam.data.sensor_fit, cam.data.angle = "VERTICAL", math.radians(35)
    cam.location, cam.rotation_euler = EYE, LOOK.to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(cam)
    sc.camera = cam
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.angle = math.pi, 0
    sun.rotation_euler = SUN.to_track_quat("Z", "Y").to_euler()
    sc.collection.objects.link(sun)
    sc.render.engine = "BLENDER_EEVEE"
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
    sc.render.film_transparent = True
    sc.world = bpy.data.worlds.new("W")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0
    return sc


def wood():
    tile = {"Frame": (1 / 1.4, 1 / 0.385), "Board": (1 / 3.1, 1 / 0.95), "Lid": (1 / 0.9, 4), "Tray": (1 / 0.9, 4)}
    img = lambda k: bpy.data.images.load(os.path.abspath(INK + f"T_CounterInk_{k}.png"))
    mats = {k: material("M_" + k, img(k), tile=v) for k, v in tile.items() if k != "Board"}
    mats["Board"] = material("M_Board", img("Board"), tile=tile["Board"], lit=(1.62 * .196, 1.36 * .116, 1.2 * .116), shade=(0.507 * .196, 0.233 * .116, 0.214 * .116))
    mats["Inside"] = material("M_Inside", colour=(0.0363, 0.0152, 0.0085))
    return mats


def bins():
    """통이 놓인 자리: 조리대 모형 파일에서 읽는다. {키: (Unity 자리, 회전)}"""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.abspath(PROPS + "Counter_Meat/Prop_Counter_Meat.fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    at = {o.name: o.matrix_world.copy() for o in new if o.name.startswith(("Bin_", "Lid_"))}
    for o in new:
        bpy.data.objects.remove(o)
    return at


def counter(mats, body=INK + "Counter_Ink_Body.asset", ink=True):
    v, n, uv, subs = unity_mesh(body)
    turn = GAME.to_3x3()
    ob = put("Body", [GAME @ Vector(map(float, p)) for p in v], [f for s in subs for f in s], [mats["Frame"], mats["Board"], mats["Inside"]], uv,
             [turn @ Vector(map(float, q)) for q in n], [i for i, s in enumerate(subs) for _ in s])
    if ink:
        outline(ob)
    return ob

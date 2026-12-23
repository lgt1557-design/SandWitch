# 3D 숲 조각 (2026-12-24): 나무줄기 3종, 잎 덩어리, 덤불, 돌, 풀, 고사리, 꽃, 버섯.
# 그림체: 마녀·조리대와 같게. 적은 색, 큼직한 모양, 단순한 무늬. 명암과 외곽선은 Unity의 Sandwich/Toon Prop이 한다.
# 실행: blender --background --factory-startup --python forest.py -- <Unity에 넣을 폴더> <.blend 저장 경로>
import bpy, bmesh, math, random, sys
import numpy as np
from mathutils import Vector, Matrix, noise

OUT, BLEND = sys.argv[sys.argv.index("--") + 1:][:2]
random.seed(11)
bpy.ops.wm.read_factory_settings(use_empty=True)
R = random.uniform

# ---------- 색: 칸마다 한 색 (위로 갈수록 아주 조금 밝다) ----------
SWATCH = ["3F7A32", "5E9B3A", "8FBF4A", "A9A58F", "6FAA3E", "F4EFE0", "D8483C", "E9C24A", "F2A7B8", "7A4A2C", "1C130E", "D9B27C"]
DARK, MID, LIGHT, STONE, GRASS, WHITE, RED, YELLOW, PINK, BROWN, INK, WOOD = range(12)


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def save_image(name, a):
    h, w = a.shape[:2]
    img = bpy.data.images.new(name, w, h)
    px = np.ones((h, w, 4), dtype=np.float32)
    px[..., :3] = np.clip(a, 0, 1)
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw = f"{OUT}/{name}.png"
    img.file_format = "PNG"
    img.save()
    return img


def palette():
    a = np.zeros((64, len(SWATCH) * 16, 3))
    v = np.linspace(0, 1, 64)[:, None, None]
    for i, h in enumerate(SWATCH):
        a[:, i * 16:(i + 1) * 16] = rgb(h) * (0.93 + 0.12 * v)
    return save_image("T_Forest_Palette", a)


def ink(a, strokes, colour, wide=1.0, shift=0.0):
    """끝이 가늘어지는 펜 선을 긋는다. 선 = (가로 자리, 아래 끝, 길이, 굵기, 휨, 휨의 위상). 네 방향으로 이어진다."""
    h, w = a.shape[:2]
    v, u = np.mgrid[0:h, 0:w]
    u, v = (u + 0.5) / w, (v + 0.5) / h
    for (u0, v0, length, thick, bend, phase) in strokes:
        t = ((v - v0) % 1) / length
        at = u0 + shift + bend * np.sin(t * 4.2 + phase)
        du = np.abs((u - at + 0.5) % 1 - 0.5)
        a[(t < 1) & (du < thick * wide * np.sin(np.pi * np.clip(t, 0, 1)) ** 0.7)] = colour


def bark():
    # 셀 셰이딩: 단색 바탕 + 선 옆의 그늘 한 단 + 검은 펜 선 (사용자, 2026-12-24)
    a = np.tile(rgb("9A7450"), (1024, 512, 1))
    rnd = random.Random(21)
    long = [((k + rnd.uniform(-0.25, 0.25)) / 9, rnd.random(), rnd.uniform(0.35, 0.7), rnd.uniform(0.0075, 0.012), rnd.uniform(0.012, 0.03), rnd.uniform(0, 6)) for k in range(9)]
    short = [(rnd.random(), rnd.random(), rnd.uniform(0.07, 0.18), rnd.uniform(0.005, 0.008), rnd.uniform(0.004, 0.012), rnd.uniform(0, 6)) for _ in range(16)]
    ink(a, long, rgb("7C5A3C"), 2.6, 0.016)
    ink(a, long + short, rgb(SWATCH[INK]))
    # 옹이는 두지 않는다: 고리는 과녁, 그늘은 단추처럼 보였다 (사용자, 2026-12-24)
    return save_image("T_Forest_Bark", a)


def stone():
    # 돌: 단색 + 짧은 금 몇 개
    a = np.tile(rgb("B4AF9C"), (512, 512, 1))
    rnd = random.Random(4)
    cracks = [(rnd.random(), rnd.random(), rnd.uniform(0.12, 0.28), rnd.uniform(0.007, 0.011), rnd.uniform(0.02, 0.05), rnd.uniform(0, 6)) for _ in range(9)]
    ink(a, cracks, rgb("918B78"), 2.4, 0.02)
    ink(a, cracks, rgb(SWATCH[INK]))
    return save_image("T_Forest_Stone", a)


def dirt():
    # 흙바닥: 밝은 얼룩과 잔돌만 (어두운 얼룩은 그림자처럼 보여서 뺐다). 이어 붙여도 티가 안 나게 모두 되풀이되는 물결로 만든다.
    n = 1024
    y, x = np.mgrid[0:n, 0:n] / n
    rnd = np.random.default_rng(5)

    def waves(low, high, count):
        z = np.zeros((n, n))
        for _ in range(count):
            fx, fy = rnd.integers(low, high) * rnd.choice([-1, 1]), rnd.integers(low, high)
            z += np.sin(2 * math.pi * (fx * x + fy * y) + rnd.uniform(0, 6.28))
        return z / math.sqrt(count)

    a = np.tile(rgb("D9B271"), (n, n, 1))
    big, small = waves(1, 5, 10), waves(5, 13, 12)
    a[big + 0.45 * small > 1.0] = rgb("E0BA7B")
    for _ in range(70):
        cx, cy, r = rnd.uniform(0, 1), rnd.uniform(0, 1), rnd.uniform(0.0025, 0.007)
        dx, dy = (x - cx + 0.5) % 1 - 0.5, (y - cy + 0.5) % 1 - 0.5
        a[(dx / 1.5) ** 2 + (dy + r * 0.45) ** 2 < r * r] = rgb("B08A55")
        a[(dx / 1.4) ** 2 + dy ** 2 < r * r * 0.8] = rgb("EAD2A2")
    return save_image("T_Forest_Dirt", a)


IMG = {"Leaf": palette(), "Bark": bark(), "Stone": stone()}
dirt()
MAT = {}
for k, img in IMG.items():
    m = bpy.data.materials.new("M_Forest_" + k)
    m.use_nodes = True
    t = m.node_tree.nodes.new("ShaderNodeTexImage")
    t.image = img
    m.node_tree.links.new(t.outputs[0], m.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    MAT[k] = m


class Part:
    """꼭짓점·면·UV·법선을 모아 물체 하나로 만든다."""

    def __init__(self):
        self.v, self.f, self.uv, self.n = [], [], [], []

    def add(self, verts, faces, uvs, normals):
        o = len(self.v)
        self.v += [Vector(p) for p in verts]
        self.uv += uvs
        self.n += [Vector(n).normalized() for n in normals]
        self.f += [tuple(i + o for i in f) for f in faces]

    def build(self, name, mat, custom=True):
        me = bpy.data.meshes.new(name)
        me.from_pydata(self.v, [], self.f)
        uv = me.uv_layers.new(name="UVMap")
        for loop in me.loops:
            uv.data[loop.index].uv = self.uv[loop.vertex_index]
        me.materials.append(MAT[mat])
        for p in me.polygons:
            p.use_smooth = True
        if custom:
            me.normals_split_custom_set_from_vertices(self.n)
        ob = bpy.data.objects.new(name, me)
        bpy.context.collection.objects.link(ob)
        me.calc_loop_triangles()
        print("TRIS", name, len(me.loop_triangles))
        return ob


def sw(i, v):
    return ((i + 0.5) / len(SWATCH), 0.05 + 0.9 * max(0, min(1, v)))


def ico(sub):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1)
    v = [p.co.copy() for p in bm.verts]
    f = [tuple(x.index for x in q.verts) for q in bm.faces]
    bm.free()
    return v, f


# ---------- 나무줄기 ----------
def tube(part, pts, rad, seg, flare=0.0, lobes=5, phase=0.0, vscale=0.45, closed_tip=False):
    pts = [Vector(p) for p in pts]
    verts, faces, uvs, nor = [], [], [], []
    length = 0
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        x = d.cross(Vector((0, 1, 0))).normalized()
        y = d.cross(x).normalized()
        if i:
            length += (p - pts[i - 1]).length
        for s in range(seg + 1):
            a = s / seg * 2 * math.pi
            root = flare * math.exp(-length / 0.24) * (0.45 + 0.55 * math.cos(lobes * a + phase)) if flare else 0
            r = rad[i] * (1 + max(root, -0.1) + 0.05 * math.sin(3 * a + length * 2.2))
            q = x * math.cos(a) + y * math.sin(a)
            verts.append(p + q * r)
            uvs.append((s / seg, length * vscale))
            nor.append(q)
    w = seg + 1
    for i in range(len(pts) - 1):
        for s in range(seg):
            faces.append((i * w + s, i * w + s + 1, (i + 1) * w + s + 1, (i + 1) * w + s))
    part.add(verts, faces, uvs, nor)


def curve(p0, p1, p2, n):
    p0, p1, p2 = map(Vector, (p0, p1, p2))
    return [p0 * (1 - t) ** 2 + p1 * 2 * t * (1 - t) + p2 * t * t for t in (i / (n - 1) for i in range(n))]


def heights(n, top):
    return [top * (i / (n - 1)) ** 1.6 - 0.06 for i in range(n)]


def fix_faces(ob, ref):
    """면이 안쪽을 보면 뒤집는다 (법선과 비교)."""
    me = ob.data
    s = sum(p.normal.dot(sum((ref[i] for i in p.vertices), Vector())) for p in me.polygons)
    if s < 0:
        me.flip_normals()
        me.normals_split_custom_set_from_vertices(ref)


def trunk(name, girth, bend, flare, lobes, branches):
    p = Part()
    zs = heights(14, 3.6)
    pts = [(bend[0] * math.sin(z * 0.8), bend[1] * math.sin(z * 0.6 + 0.4), z) for z in zs]
    rad = [girth * (1 - 0.09 * max(z, 0)) for z in zs]
    tube(p, pts, rad, 20, flare, lobes, R(0, 6))
    for (z, side, out, up, r) in branches:
        i = min(range(14), key=lambda k: abs(zs[k] - z))
        c = Vector(pts[i])
        d = Vector((math.cos(side), math.sin(side), 0))
        tube(p, curve(c, c + d * out * 0.6 + Vector((0, 0, up * 0.2)), c + d * out + Vector((0, 0, up)), 7),
             [r * (1 - 0.1 * k) for k in range(7)], 10)
    ob = p.build(name, "Bark")
    fix_faces(ob, p.n)
    return ob


trunk("Env_Trunk_A", 0.24, (0.07, 0.03), 1.5, 5, [(1.75, 0.3, 0.75, 0.75, 0.085), (2.1, 3.0, 0.7, 0.6, 0.07)])
trunk("Env_Trunk_B", 0.20, (-0.20, 0.06), 1.7, 4, [(1.35, 2.7, 0.8, 0.95, 0.09), (2.0, 0.2, 0.6, 0.6, 0.06)])
trunk("Env_Trunk_C", 0.145, (0.10, -0.05), 1.4, 4, [(1.95, 0.6, 0.55, 0.65, 0.05)])


# ---------- 잎 ----------
def leaf(part, at, out, tip, size, colour, normal):
    """두툼한 잎 한 장: 뿌리, 끝, 양옆, 위 등줄기, 아래."""
    side = out.cross(tip).normalized()
    w, th = size * 0.33, size * 0.10
    v = [at - tip * size * 0.45, at + tip * size * 0.55 - out * size * 0.10, at + side * w, at - side * w,
         at + out * th, at - out * th]
    f = [(0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)]
    c = (v[0] + v[1] + v[2] + v[3]) / 4
    if (v[2] - v[0]).cross(v[4] - v[0]).dot((v[0] + v[2] + v[4]) / 3 - c) < 0:
        f = [t[::-1] for t in f]
    bumped = [(normal + (p - at) / size * 0.12).normalized() for p in v]
    part.add(v, f, [sw(colour, 0.2), sw(colour, 0.9), sw(colour, 0.5), sw(colour, 0.5), sw(colour, 0.7), sw(colour, 0)], bumped)


def clump(name, seed, lobes, leaves, size, sub, squash=0.8, floor=None):
    """뭉게구름처럼 여러 덩어리를 합친 잎 뭉치. 지름 약 1. 명암은 잎 한 장이 아니라 덩어리째로 진다(단순하게)."""
    rnd = random.Random(seed)
    p = Part()
    balls = [(Vector((0, 0, 0.02)), 0.33)]
    for k in range(lobes):
        a = k / lobes * 2 * math.pi + rnd.uniform(-0.3, 0.3)
        far = rnd.uniform(0.22, 0.32)
        balls.append((Vector((math.cos(a) * far, math.sin(a) * far, rnd.uniform(-0.14, 0.16))), rnd.uniform(0.19, 0.26)))
    balls.append((Vector((rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1), 0.24)), 0.22))
    flat = lambda q: Vector((q.x, q.y, q.z * squash))
    shade = lambda n, at: (n * 0.75 + at.normalized() * 0.5).normalized()
    v, f = ico(sub)
    for c, r in balls:
        p.add([flat(c + n * r) for n in v], f, [sw(MID, 0.35 + n.z * 0.4) for n in v], [shade(n, c + n * r) for n in v])
    golden = math.pi * (3 - math.sqrt(5))
    for c, r in balls:
        count = round(leaves * (r / 0.24) ** 2)
        for i in range(count):
            z = 1 - 2 * (i + 0.5) / count
            a = i * golden + rnd.uniform(-0.3, 0.3)
            q = math.sqrt(1 - z * z)
            n = Vector((q * math.cos(a), q * math.sin(a), z))
            at = c + n * r
            if any((at - c2).length < r2 * 0.92 for c2, r2 in balls if c2 is not c) or (floor is not None and at.z < floor):
                continue
            down = Vector((n.x * 0.8 + rnd.uniform(-0.4, 0.4), n.y * 0.8 + rnd.uniform(-0.4, 0.4), -0.8))
            tip = (down - n * down.dot(n)).normalized()
            lift = rnd.uniform(0.35, 0.75)             # 끝이 바깥으로 들려 가장자리가 잎 모양이 된다
            tip, out = (tip + n * lift).normalized(), (n - tip * lift).normalized()
            leaf(p, flat(at), out, tip, size * rnd.uniform(0.85, 1.2), LIGHT if n.z * 0.7 + at.z * 1.5 > 0.62 else MID, shade(n, at))
    return p.build(name, "Leaf")


clump("Env_Leaves_A", 1, 6, 30, 0.17, 2, 0.75)
clump("Env_Leaves_B", 4, 5, 30, 0.17, 2, 0.75)
clump("Env_Leaves_Far", 7, 5, 9, 0.26, 1, 0.75)
clump("Env_Bush_A", 2, 6, 24, 0.19, 2, 0.85, -0.2)
clump("Env_Bush_B", 5, 5, 24, 0.19, 2, 0.85, -0.2)


# ---------- 돌: 평평하게 깎은 덩어리 ----------
def rock(name, seed, sub, cuts):
    rnd = random.Random(seed)
    v, f = ico(sub)
    pts = [q * 0.5 for q in v]
    for _ in range(cuts):
        n = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0.3, 0.8))).normalized()
        d = rnd.uniform(0.33, 0.43)
        pts = [q - n * max(0, q.dot(n) - d) for q in pts]
    p = Part()
    p.add(pts, f, [(q.x * 0.9 + q.z * 0.35 + 0.5, q.y * 0.9 + q.z * 0.6 + 0.5) for q in pts], v)
    ob = p.build(name, "Stone", custom=False)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(28))
    ob.select_set(False)
    return ob


rock("Env_Rock_A", 3, 3, 9)
rock("Env_Rock_B", 8, 3, 8)


# ---------- 풀, 고사리, 꽃, 버섯 ----------
def blade(part, base, direction, length, width, droop, colour, steps=4):
    """세모 단면의 휜 잎."""
    d = Vector((direction[0], direction[1], 0)).normalized()
    side = Vector((-d.y, d.x, 0))
    verts, uvs, nor = [], [], []
    for i in range(steps + 1):
        t = i / steps
        c = Vector(base) + d * length * (0.25 * t + droop * t * t) + Vector((0, 0, length * (t - droop * 0.8 * t * t)))
        w = width * (0.55 + 1.2 * t) * (1 - t) ** 0.7 if t < 1 else 0.0
        up = (Vector((0, 0, 1)) - d * 0.4).normalized()
        verts += [c + side * w, c - side * w, c + up * w * 0.35]
        uvs += [sw(colour, t)] * 3
        nor += [Vector((0, 0, 1)) + side * 0.35, Vector((0, 0, 1)) - side * 0.35, Vector((0, 0, 1))]
    faces = []
    for i in range(steps):
        a, b = i * 3, i * 3 + 3
        faces += [(a, a + 2, b + 2, b), (a + 2, a + 1, b + 1, b + 2), (a + 1, a, b, b + 1)]
    o = [verts[i] for i in faces[0]]
    if (o[1] - o[0]).cross(o[2] - o[0]).dot(side + Vector((0, 0, 0.5))) < 0:
        faces = [q[::-1] for q in faces]
    part.add(verts, faces, uvs, nor)


def tuft(part, count, length, width, spread, colours):
    for i in range(count):
        a = i / count * 2 * math.pi + R(-0.3, 0.3)
        blade(part, (math.cos(a) * 0.03, math.sin(a) * 0.03, -0.01), (math.cos(a), math.sin(a)), length * R(0.7, 1.15),
              width, R(*spread), colours[i % len(colours)])


p = Part()
tuft(p, 9, 0.22, 0.016, (0.25, 0.55), [GRASS, GRASS, LIGHT])
p.build("Env_Grass", "Leaf")

p = Part()
tuft(p, 8, 0.52, 0.055, (0.5, 0.75), [MID, LIGHT])
p.build("Env_Fern", "Leaf")


def ball(part, at, r, colour, squash=1.0, sub=2):
    v, f = ico(sub)
    part.add([Vector(at) + Vector((q.x * r, q.y * r, q.z * r * squash)) for q in v], f, [sw(colour, 0.5 + q.z * 0.4) for q in v], v)


p = Part()
tuft(p, 6, 0.13, 0.014, (0.3, 0.5), [GRASS])
for (x, y, h) in ((0.03, 0.0, 0.20), (-0.06, 0.04, 0.16), (0.01, -0.07, 0.14)):
    blade(p, (x, y, 0), (0.1, 0.02), h, 0.006, 0.02, GRASS, 2)
    for k in range(5):
        a = k / 5 * 2 * math.pi
        ball(p, (x + math.cos(a) * 0.026, y + math.sin(a) * 0.026, h), 0.02, WHITE, 0.45, 1)
    ball(p, (x, y, h + 0.007), 0.015, YELLOW, 0.7, 1)
p.build("Env_Flower", "Leaf")

p = Part()
for (x, y, s) in ((0, 0, 1.0), (0.10, 0.03, 0.65), (-0.07, 0.06, 0.5)):
    ball(p, (x, y, 0.05 * s), 0.028 * s, WHITE, 2.2)
    ball(p, (x, y, 0.115 * s), 0.075 * s, RED, 0.62)
    for a in (0.4, 2.3, 4.4):
        ball(p, (x + math.cos(a) * 0.045 * s, y + math.sin(a) * 0.045 * s, 0.148 * s), 0.013 * s, WHITE, 0.6, 1)
p.build("Env_Mushroom", "Leaf")

# ---------- 연못 소품 ----------
UP = Vector((0, 0, 1))


def sliver(part, a, b, width, colour, z):
    """바닥에 붙은 가는 선 (잎맥, 나이테 금)."""
    a, b = Vector((a[0], a[1], z)), Vector((b[0], b[1], z))
    side = (b - a).normalized().cross(UP) * width
    m = a.lerp(b, 0.4)
    part.add([a, m + side, b, m - side], [(0, 1, 2, 3)], [sw(colour, 0.5)] * 4, [UP] * 4)


def lily(name, r, notch, veins):
    p = Part()
    n = 22
    ang = [notch + (2 * math.pi - 2 * notch) * i / n for i in range(n + 1)]
    ring = lambda k, z: [Vector((math.cos(a) * r * k, math.sin(a) * r * k, z)) for a in ang]
    top, rim, low = ring(0.86, 0.012), ring(1.0, 0.026), ring(0.97, 0.0)
    v = [Vector((r * 0.12, 0, 0.012))] + top + rim + low
    m = n + 1
    f = [(0, 1 + i, 2 + i) for i in range(n)]
    f += [(1 + i, 1 + m + i, 2 + m + i, 2 + i) for i in range(n)]
    f += [(1 + m + i, 1 + 2 * m + i, 2 + 2 * m + i, 2 + m + i) for i in range(n)]
    out = [Vector((math.cos(a), math.sin(a), 0.3)) for a in ang]
    p.add(v, f, [sw(GRASS, 0.5)] * (1 + m) + [sw(LIGHT, 0.7)] * m + [sw(DARK, 0.3)] * m, [UP] * (1 + 2 * m) + out)
    for k in range(veins):
        a = notch + (2 * math.pi - 2 * notch) * (k + 0.5) / veins
        sliver(p, (r * 0.16 + math.cos(a) * r * 0.08, math.sin(a) * r * 0.08), (math.cos(a) * r * 0.8, math.sin(a) * r * 0.8), r * 0.022, INK, 0.0155)
    return p.build(name, "Leaf")


lily("Env_Lily_A", 0.21, 0.24, 7)
lily("Env_Lily_B", 0.14, 0.30, 5)

p = Part()
for (count, length, tilt, colour) in ((8, 0.125, 0.25, PINK), (6, 0.105, 0.75, WHITE)):
    for k in range(count):
        a = (k + 0.5 * (colour == WHITE)) / count * 2 * math.pi
        d = Vector((math.cos(a), math.sin(a), 0))
        tip = (d * (1 - tilt * 0.6) + UP * (tilt + 0.25)).normalized()
        out = (UP - d * tilt).normalized()
        leaf(p, d * 0.02 + tip * length * 0.45 + UP * 0.025, (out - tip * out.dot(tip)).normalized(), tip, length * 1.05, colour, (d + UP * 0.6).normalized())
ball(p, (0, 0, 0.05), 0.026, YELLOW, 0.8)
p.build("Env_Lotus", "Leaf")

p = Part()
for (x, y, h) in ((0, 0, 0.66), (0.09, 0.03, 0.54), (-0.08, 0.05, 0.58), (0.03, -0.08, 0.44)):
    blade(p, (x, y, -0.02), (x + 0.02, y + 0.01), h, 0.009, 0.03, GRASS, 3)
    ball(p, (x * 1.25 + 0.012, y * 1.25, h * 0.93), 0.026, BROWN, 3.0)
    ball(p, (x * 1.25 + 0.012, y * 1.25, h * 0.93 + 0.085), 0.008, WOOD, 2.6, 1)
tuft(p, 9, 0.52, 0.02, (0.08, 0.3), [MID, GRASS, LIGHT])
p.build("Env_Cattail", "Leaf")

bpy.ops.wm.save_as_mainfile(filepath=BLEND)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=f"{OUT}/Env_Forest.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF", use_mesh_modifiers=False,
                         add_leaf_bones=False, bake_anim=False)
print("DONE")

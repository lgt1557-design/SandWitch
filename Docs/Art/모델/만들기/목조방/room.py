# 목조 방 (2026-12-25): 튜토리얼과 1라운드 시작의 배경. 시안 Docs/Art/시안/목조건물/2_문오른쪽_게임화면.png
# 창 없이 막힌 나무 방에 문 하나. 게임 카메라가 고정이라 보이는 면만 만든다.
# 지붕(세모)과 뒤쪽(플레이어가 선 쪽)은 2026-12-26에 더했다. 눈뜨는 장면처럼 카메라가 움직일 때만 보인다. 시안 Docs/Art/시안/목조건물/지붕_뒤쪽_하늘_시안.html
# 벽은 짧은 널빤지를 벽돌처럼 이음이 엇갈리게 쌓았다(사용자, 2026-12-25. 못과 ㄴㄱ자 이음은 뺌).
# 벽과 바닥은 널빤지마다 따로 떨어진 물건이다: 1라운드의 75~100%에 위에서부터 하나씩 떨어지고 100%에 모두 무너진다.
# 자리: x = 화면 오른쪽(s), y = 카메라 앞(d), z = 높이. 게임 카메라의 바닥 자리가 원점이라, Unity에서는
#       ForestBuilder의 Eye(-19.9, 0, -12.75)에 회전 없이 놓으면 맞는다. 문만 따로 원점이 경첩 아래에 있다.
# 실행: blender --background --factory-startup --python room.py -- <질감·fbx 폴더> <.blend 저장 경로> <확인 그림.png>
import bpy, bmesh, math, random, sys
import numpy as np
from mathutils import Vector

OUT, BLEND, SHOT = sys.argv[sys.argv.index("--") + 1:][:3]
bpy.ops.wm.read_factory_settings(use_empty=True)
rnd = random.Random(12)
R = rnd.uniform

# ---------- 크기 (m) ----------
BACK, HALF, NEAR, TOP = 8.2, 3.95, 4.0, 2.95      # 뒷벽까지, 방 너비의 절반, 앞쪽 끝(화면 밖), 벽 높이
BEAM = (2.24, 2.48)                                # 들보의 아래, 위
DOOR_S, DOOR_W, DOOR_H, FRAME = 2.4, 1.14, 2.04, 0.21

# ---------- 질감: 한 장에 나무 줄을 쌓는다. 가로가 결 방향(6m마다 되풀이), 줄마다 색이 다르다 ----------
N, ROWS = 2048, 16
WALL, FLOOR, POST, DOOR, IRON, SHINE, INK = [0, 1, 2, 3, 4], [5, 6, 7], [8, 9, 10], [11, 12, 13], 14, 14.5, 15
TONE = {"wall": ("D8A557", "BE8B42"), "floor": ("C9924E", "AF7A3C"), "post": ("6F3A20", "532613"), "door": ("9A5426", "7C3F1A")}
SHIFT = (1.0, 0.95, 1.03, 0.975, 0.925)      # 벽 널빤지 다섯 가지의 밝기. 이웃한 널빤지가 구분되게
hexa = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def texture():
    a = np.zeros((N, N, 3))
    tall = N // ROWS
    v, u = np.mgrid[0:tall, 0:N]
    u, v = (u + 0.5) / N, (v + 0.5) / tall

    def grain(rows, tone, longs, shorts, thin=1.0):
        for row in rows:
            cell = np.tile(hexa(TONE[tone][0]) * (SHIFT[row] if tone == "wall" else 1), (tall, N, 1))
            # 선 = (시작, 높이, 길이, 굵기의 절반, 휨). 긴 선 몇 개에 짧은 선을 섞는다.
            lines = [(rnd.random(), R(0.14, 0.86), R(0.12, 0.24), R(0.013, 0.018) * thin, R(-0.05, 0.05)) for _ in range(longs)]
            lines += [(rnd.random(), R(0.12, 0.88), R(0.035, 0.07), R(0.010, 0.013) * thin, 0.0) for _ in range(shorts)]
            for colour, wide, shift in ((TONE[tone][1], 2.3, 1.6), ("1C130E", 1.0, 0.0)):   # 그늘 한 단, 그 위에 펜 선
                for (u0, v0, length, thick, bend) in lines:
                    t = ((u - u0) % 1) / length
                    at = v0 - shift * thick + bend * np.sin(t * math.pi)
                    cell[(t < 1) & (np.abs(v - at) < thick * wide * np.sin(math.pi * np.clip(t, 0, 1)) ** 0.7)] = hexa(colour)
            a[row * tall:(row + 1) * tall] = cell

    grain(WALL, "wall", 2, 2)
    grain(FLOOR, "floor", 2, 2, 0.6)
    grain(POST, "post", 3, 3, 1.1)
    grain(DOOR, "door", 3, 3)
    a[14 * tall:14 * tall + tall // 2] = hexa("4A4644")
    a[14 * tall + tall // 2:15 * tall] = hexa("77716C")
    a[15 * tall:] = hexa("1C130E")
    img = bpy.data.images.new("T_Room_Wood", N, N)
    px = np.ones((N, N, 4), np.float32)
    px[..., :3] = a
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw, img.file_format = OUT + "/T_Room_Wood.png", "PNG"
    img.save()
    return img


IMG = texture()
MAT = bpy.data.materials.new("M_Room_Wood")


def uv_at(row, along, across):
    """along = 결 방향 자리(m), across = 널빤지 폭에서의 자리(0~1)"""
    if row in (IRON, SHINE):
        return (0.5, ((14.25 if row == IRON else 14.75)) / ROWS)
    if row == INK:
        return (0.5, 15.5 / ROWS)
    return (along / 6.0, (row + 0.05 + 0.9 * across) / ROWS)


LEAN = [-math.inf]      # 이보다 앞쪽(카메라 쪽)은 여기서와 같은 만큼만 벌린다. None이면 벌리지 않는다


def upright(p):
    """카메라가 19도 내려다봐서 똑바로 선 기둥도 화면에서는 아래로 모인다. 게임 카메라에서 곧게 보이게 가로 자리를 미리 벌려 둔다."""
    if LEAN[0] is None:
        return Vector(p)
    far = lambda z: 0.9461 * max(p.y, LEAN[0]) + 0.3239 * (2.75 - z)
    return Vector((p.x * far(p.z) / far(1.2), p.y, p.z))


class Part:
    def __init__(self):
        self.v, self.f, self.uv, self.n = [], [], [], []

    def quad(self, pts, uvs, normal):
        pts = [Vector(p) for p in pts]
        if (pts[1] - pts[0]).cross(pts[2] - pts[0]).dot(Vector(normal)) < 0:
            pts, uvs = pts[::-1], uvs[::-1]
        o = len(self.v)
        self.v += pts
        self.uv += uvs
        self.n += [Vector(normal)] * len(pts)
        self.f.append(tuple(range(o, o + len(pts))))

    def box(self, lo, hi, axis, row, bevel=0.012):
        """모서리를 살짝 깎은 각재. 법선을 모서리에서 이어 외곽선이 끊기지 않는다."""
        lo, hi = Vector(lo), Vector(hi)
        size, shift = hi - lo, R(0, 4)
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        for q in bm.verts:
            q.co = Vector(((q.co[i] + 0.5) * size[i] + lo[i]) for i in range(3))
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(size) * 0.3), segments=1, affect="EDGES", profile=0.5)
        bm.normal_update()
        for face in bm.faces:
            k = max(range(3), key=lambda i: abs(face.normal[i]))
            cross = next(i for i in (0, 1, 2) if i != axis and i != k) if k != axis else (axis + 1) % 3
            o = len(self.v)
            for q in face.verts:
                big = max(q.link_faces, key=lambda g: g.calc_area())
                same = [g for g in q.link_faces if g.calc_area() > 0.9 * big.calc_area()]
                self.v.append(q.co.copy())
                self.uv.append(uv_at(row, q.co[axis] + shift, (q.co[cross] - lo[cross]) / size[cross]))
                self.n.append(face.normal.copy() if face.calc_area() > 4 * bevel * min(size) * 0.5 else sum((g.normal for g in q.link_faces), Vector()).normalized())
            self.f.append(tuple(range(o, o + len(face.verts))))
        bm.free()

    def build(self, name, pivot=(0, 0, 0)):
        pivot = upright(Vector(pivot))
        me = bpy.data.meshes.new(name)
        me.from_pydata([upright(p) - pivot for p in self.v], [], self.f)
        uv = me.uv_layers.new(name="UVMap")
        for loop in me.loops:
            uv.data[loop.index].uv = self.uv[loop.vertex_index]
        me.materials.append(MAT)
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        me.normals_split_custom_set_from_vertices(self.n)
        ob = bpy.data.objects.new(name, me)
        ob.location = pivot
        bpy.context.collection.objects.link(ob)
        me.calc_loop_triangles()
        print("TRIS", name, len(me.loop_triangles))
        return ob


BOARDS, CUT = [0], random.Random(5)      # 널빤지 번호, 자르는 자리 (모습을 정하는 rnd와 따로 둔다)


def seams(lo, hi, step, wobble):
    count = round((hi - lo) / step)
    return [lo] + [lo + (hi - lo) * i / count + R(-wobble, wobble) for i in range(1, count)] + [hi]


def planks(part, place, cuts, a0, a1, rows, normal, name=None, split=None):
    """널빤지를 나란히 깐다. 사이 틈으로 뒤의 검은 판이 보여 펜으로 그은 이음 선이 된다(굵기가 조금씩 다르다).
    place(결 방향, 가로지르는 방향, 뒤로) → 자리.
    name을 주면 널빤지마다 따로 떼어 만든다(바닥. 1라운드가 끝나면 하나씩 꺼진다).
    떨어지며 돌 때 보이도록 뒷면도 있고, 뒤의 검은 판이 살짝 커서 떨어져 나온 널빤지의 테두리가 된다."""
    steps = 10
    gap = [[0.0 if i in (0, len(cuts) - 1) else R(0.0025, 0.0065) for _ in range(steps + 1)] for i in range(len(cuts))]
    last = None
    for i in range(len(cuts) - 1):
        row = rnd.choice([r for r in rows if r != last])
        last, shift = row, R(0, 4)
        ends = [0, *split(i), steps] if split else [0, steps]
        if name:
            part = Part()
        for k in range(steps):
            b0, b1 = a0 + (a1 - a0) * k / steps, a0 + (a1 - a0) * (k + 1) / steps
            # 검은 판도 널빤지와 같은 칸으로 나눈다. 한 장으로 두면 upright가 비튼 벽에서 앞으로 튀어나온다
            e0, e1 = (b0 - 0.006 if k in ends else b0, b1 + 0.006 if k + 1 in ends else b1) if name else (b0, b1)
            for deep in (0.01, 0.02) if name else (0.01,):
                part.quad([place(e0, cuts[i], deep), place(e1, cuts[i], deep), place(e1, cuts[i + 1], deep), place(e0, cuts[i + 1], deep)], [uv_at(INK, 0, 0)] * 4, normal if deep < 0.015 else tuple(-q for q in normal))
            low, high = (cuts[i] + gap[i][k], cuts[i] + gap[i][k + 1]), (cuts[i + 1] - gap[i + 1][k], cuts[i + 1] - gap[i + 1][k + 1])
            part.quad([place(b0, low[0], 0), place(b1, low[1], 0), place(b1, high[1], 0), place(b0, high[0], 0)],
                      [uv_at(row, b0 + shift, 0), uv_at(row, b1 + shift, 0), uv_at(row, b1 + shift, 1), uv_at(row, b0 + shift, 1)], normal)
            if name:
                part.quad([place(b0, low[0], 0.03), place(b1, low[1], 0.03), place(b1, high[1], 0.03), place(b0, high[0], 0.03)],
                          [uv_at(row, b0 + shift, 0), uv_at(row, b1 + shift, 0), uv_at(row, b1 + shift, 1), uv_at(row, b0 + shift, 1)], tuple(-q for q in normal))
                if k + 1 in ends:
                    began = max(q for q in ends if q <= k)
                    middle = a0 + (a1 - a0) * (began + k + 1) / 2 / steps
                    BOARDS[0] += 1
                    part.build(f"{name}_{BOARDS[0]:03d}", place(middle, (cuts[i] + cuts[i + 1]) / 2, 0))
                    part = Part()


THICK = 0.045      # 널빤지 두께


def stacked(place, cuts, a0, a1, length, normal, along, name):
    """널빤지를 벽돌처럼 쌓는다. 줄마다 이음이 반 장씩 엇갈린다."""
    count = max(1, round((a1 - a0) / length))
    last = None
    for i in range(len(cuts) - 1):
        half = 0.5 * (i % 2)
        joints = [a0 + (a1 - a0) * (k + half) / count + CUT.uniform(-0.07, 0.07) for k in range(count + 1)]
        joints = [a0] + [q for q in joints if a0 + 0.25 < q < a1 - 0.25] + [a1]
        for j in range(len(joints) - 1):
            row = CUT.choice([r for r in WALL if r != last])
            last = row
            board(place, cuts[i], cuts[i + 1], joints[j], joints[j + 1], row, Vector(normal), Vector(along), name)


def board(place, c0, c1, b0, b1, row, normal, along, name):
    """두께가 있는 널빤지 한 장. 가운데 두께의 검은 판이 조금 커서 이음 선이 되고, 떨어져 나오면 테두리가 된다."""
    p, g, shift, up = Part(), CUT.uniform(0.0035, 0.006), CUT.uniform(0, 4), Vector((0, 0, 1))
    lo, hi, s, e, out = c0 + g, c1 - g, b0 + g, b1 - g, g + 0.003
    steps = max(1, math.ceil((e - s) / 0.45))
    for k in range(steps):
        q0, q1 = s + (e - s) * k / steps, s + (e - s) * (k + 1) / steps
        uv = [uv_at(row, q0 + shift, 0), uv_at(row, q1 + shift, 0), uv_at(row, q1 + shift, 1), uv_at(row, q0 + shift, 1)]
        for deep, way in ((0, 1), (THICK, -1)):
            p.quad([place(q0, lo, deep), place(q1, lo, deep), place(q1, hi, deep), place(q0, hi, deep)], uv, normal * way)
        for at, way in ((lo, -1), (hi, 1)):
            p.quad([place(q0, at, 0), place(q1, at, 0), place(q1, at, THICK), place(q0, at, THICK)], uv, up * way)
        i0, i1 = q0 - (out if k == 0 else 0), q1 + (out if k == steps - 1 else 0)
        for deep, way in ((0.012, 1), (THICK - 0.012, -1)):
            p.quad([place(i0, lo - out, deep), place(i1, lo - out, deep), place(i1, hi + out, deep), place(i0, hi + out, deep)], [uv_at(INK, 0, 0)] * 4, normal * way)
    for q, way in ((s, -1), (e, 1)):
        p.quad([place(q, lo, 0), place(q, hi, 0), place(q, hi, THICK), place(q, lo, THICK)], [uv_at(row, shift, 0.3), uv_at(row, shift, 0.7), uv_at(row, shift + 0.05, 0.7), uv_at(row, shift + 0.05, 0.3)], along * way)
    BOARDS[0] += 1
    p.build(f"{name}_{BOARDS[0]:03d}", place((b0 + b1) / 2, (c0 + c1) / 2, 0))


# ---------- 벽과 바닥 ----------
levels = seams(0, TOP, 0.245, 0.012)      # 세 벽의 이음이 모서리에서 만난다
left, right = DOOR_S - DOOR_W / 2, DOOR_S + DOOR_W / 2

back = lambda a, c, b: (a, BACK + b, c)
SIDE = 5.7      # 옆 벽은 여기부터. 더 앞은 화면 밖이다
stacked(back, levels, -HALF, left - FRAME / 2, 1.42, (0, -1, 0), (1, 0, 0), "Env_Room_WallBack")
stacked(back, levels, right + FRAME / 2, HALF, 1.42, (0, -1, 0), (1, 0, 0), "Env_Room_WallBack")
above = [h for h in levels if h > DOOR_H + 0.1]
stacked(back, [DOOR_H] + above, left - FRAME / 2, right + FRAME / 2, 1.42, (0, -1, 0), (1, 0, 0), "Env_Room_WallBack")
stacked(lambda a, c, b: (-HALF - b, a, c), levels, SIDE, BACK, 1.25, (1, 0, 0), (0, 1, 0), "Env_Room_WallLeft")
stacked(lambda a, c, b: (HALF + b, a, c), levels, SIDE, BACK, 1.25, (-1, 0, 0), (0, 1, 0), "Env_Room_WallRight")
floor_cuts = seams(-HALF, HALF, 0.42, 0.03)
planks(None, lambda a, c, b: (c, a, -b), floor_cuts, NEAR, BACK + 0.1, FLOOR, (0, 0, 1), "Env_Room_Floor")

# ---------- 기둥과 들보 ----------
for name, side in (("Left", -1), ("Right", 1)):
    p = Part()
    a, b = sorted((side * HALF, side * (HALF - 0.27)))
    p.box((a, BACK - 0.24, -0.02), (b, BACK + 0.02, BEAM[0] + 0.02), 2, POST[0])
    p.build("Env_Room_Post" + name)
    p = Part()
    p.box((min(side * HALF, side * (HALF - 0.16)), NEAR, BEAM[0]), (max(side * HALF, side * (HALF - 0.16)), BACK - 0.05, BEAM[1]), 1, POST[1])   # 옆 벽의 들보. 그림자는 끈다(문 옆 벽에 비스듬한 얼룩이 진다)
    p.build("Env_Room_SideBeam" + name)
p = Part()
p.box((-HALF, BACK - 0.2, BEAM[0]), (HALF, BACK + 0.02, BEAM[1]), 0, POST[2])
p.build("Env_Room_Beam")

# ---------- 문틀과 문 ----------
p = Part()
p.box((left - FRAME, BACK - 0.13, -0.02), (left, BACK + 0.1, BEAM[0] + 0.01), 2, POST[1])
p.box((right, BACK - 0.13, -0.02), (right + FRAME, BACK + 0.1, BEAM[0] + 0.01), 2, POST[0])
p.box((left - 0.01, BACK - 0.11, DOOR_H), (right + 0.01, BACK + 0.1, BEAM[0] + 0.01), 0, POST[2])
p.build("Env_Room_DoorFrame")

p = Part()
front = BACK - 0.02
p.box((left + 0.012, front + 0.008, 0.012), (right - 0.012, front + 0.06, DOOR_H - 0.012), 2, DOOR[0], 0.004)
planks(p, lambda a, c, b: (c, front + b * 0.4, a), seams(left + 0.014, right - 0.014, 0.28, 0.012), 0.014, DOOR_H - 0.014, DOOR, (0, -1, 0))


def strap(z):
    """화살촉 모양 끝의 쇠 경첩"""
    y0, y1, x = front - 0.022, front, left + 0.02
    top = [(x, 0.034), (x + 0.09, 0.034), (x + 0.12, 0.022), (x + 0.55, 0.013), (x + 0.57, 0.036), (x + 0.68, 0.0)]
    shape = [(q, z + h) for q, h in top] + [(q, z - h) for q, h in top[-2::-1]]
    centre = Vector((sum(q for q, _ in shape) / len(shape), 0, z))
    for i in range(len(shape) - 1, -1, -1):
        (xa, za), (xb, zb) = shape[i], shape[i - 1]
        out = Vector((zb - za, 0, xa - xb)).normalized()
        if out.dot(Vector((xa, 0, za)) - centre) < 0:
            out = -out
        p.quad([(xa, y0, za), (xb, y0, zb), (xb, y1, zb), (xa, y1, za)], [uv_at(IRON, 0, 0)] * 4, out)
    n = len(top)
    for i in range(n - 1):                    # 앞면: 위아래를 잇는 조각
        (xa, ha), (xb, hb) = top[i], top[i + 1]
        p.quad([(xa, y0, z - ha), (xb, y0, z - hb), (xb, y0, z + hb), (xa, y0, z + ha)] if hb else [(xa, y0, z - ha), (xb, y0, z), (xa, y0, z + ha)],
               [uv_at(IRON, 0, 0)] * (4 if hb else 3), (0, -1, 0))
    p.quad([(x + 0.14, y0 - 0.001, z + 0.004), (x + 0.42, y0 - 0.001, z + 0.003), (x + 0.42, y0 - 0.001, z + 0.008), (x + 0.14, y0 - 0.001, z + 0.013)], [uv_at(SHINE, 0, 0)] * 4, (0, -1, 0))
    p.box((left - 0.012, front - 0.04, z - 0.085), (left + 0.026, front + 0.005, z + 0.085), 2, IRON, 0.008)


strap(1.72)
strap(0.36)


def ring(cx, cz, big, small):
    seg, sec = 24, 8
    at = lambda i, j: Vector((math.cos(i / seg * math.tau), 0, math.sin(i / seg * math.tau)))
    y = front - 0.045
    for i in range(seg):
        for j in range(sec):
            pts, nor = [], []
            for (di, dj) in ((0, 0), (1, 0), (1, 1), (0, 1)):
                d, b = at(i + di, 0), (j + dj) / sec * math.tau
                n = d * math.cos(b) + Vector((0, -1, 0)) * math.sin(b)
                pts.append(Vector((cx, y, cz)) + d * big + n * small)
                nor.append(n)
            if (pts[1] - pts[0]).cross(pts[2] - pts[0]).dot(nor[0] + nor[2]) < 0:
                pts, nor = pts[::-1], nor[::-1]
            o = len(p.v)
            p.v += pts
            p.n += nor
            p.uv += [uv_at(SHINE if 4 <= i <= 8 and j in (1, 2) else IRON, 0, 0)] * 4
            p.f.append((o, o + 1, o + 2, o + 3))


ring(right - 0.17, 0.98, 0.078, 0.013)
p.box((right - 0.196, front - 0.06, 1.035), (right - 0.144, front + 0.005, 1.115), 2, IRON, 0.012)
p.build("Env_Room_Door", (left, front, 0))

# ---------- 뒤쪽과 지붕 ----------
# 이름에 "Wall"을 쓰지 않는다: RoomBoards가 그 이름만 하나씩 떨어뜨린다. 여기 것은 100%에 모두 함께 무너진다(사용자, 2026-12-26).
REAR, EAVE, RIDGE, REACH = -1.7, 2.955, 1.7, 4.2      # 뒤쪽 벽, 처마 높이, 처마에서 마룻대까지, 지붕의 절반 너비


def join(prefix):
    """안 보이는 뒤쪽 벽은 한 줄씩 한 덩어리로 묶어 조각 수를 줄인다."""
    lines = {}
    for ob in bpy.data.objects:
        if ob.name.startswith(prefix):
            lines.setdefault(round(ob.location.z, 2), []).append(ob)
    for line in lines.values():
        bpy.ops.object.select_all(action="DESELECT")
        for ob in line:
            ob.select_set(True)
        bpy.context.view_layer.objects.active = line[0]
        if len(line) > 1:
            bpy.ops.object.join()


def beam(a, b, wide, tall, row, name, up=(0, 0, 1)):
    """a에서 b까지 비스듬한 각재. up 쪽이 윗면이다"""
    a, b, up = Vector(a), Vector(b), Vector(up)
    x = (b - a).normalized()
    y = up.cross(x).normalized()
    z = x.cross(y)
    turn = lambda q: x * q.x + y * q.y + z * q.z
    p = Part()
    p.box((0, -wide / 2, -tall), ((b - a).length, wide / 2, 0), 0, row)
    p.v, p.n = [a + turn(q) for q in p.v], [turn(q) for q in p.n]
    p.build(name, (a + b) / 2)


LEAN[0] = NEAR
planks(None, lambda a, c, b: (c, a, -b), floor_cuts, REAR - 0.05, NEAR, FLOOR, (0, 0, 1), "Env_Room_FloorRear")
for name, side in (("Left", -1), ("Right", 1)):
    p = Part()
    a, b = sorted((side * (HALF + 0.12), side * (HALF - 0.16)))
    p.box((a, REAR, BEAM[0]), (b, NEAR, BEAM[1]), 1, POST[1])
    p.build("Env_Room_SideBeamRear" + name)
LEAN[0] = SIDE
for name, side in (("Left", -1), ("Right", 1)):
    stacked(lambda a, c, b: (side * (HALF + b), a, c), levels, REAR, SIDE, 1.25, (-side, 0, 0), (0, 1, 0), "Env_Room_Rear" + name)
    join("Env_Room_Rear" + name)
    p = Part()
    a, b = sorted((side * HALF, side * (HALF - 0.27)))
    p.box((a, REAR - 0.02, -0.02), (b, REAR + 0.24, BEAM[0] + 0.02), 2, POST[0])
    p.build("Env_Room_PostRear" + name)
p = Part()
p.box((-HALF, REAR - 0.02, BEAM[0]), (HALF, REAR + 0.2, BEAM[1]), 0, POST[2])
p.build("Env_Room_BeamRear")
stacked(lambda a, c, b: (a, REAR - b, c), levels, -HALF, HALF, 1.42, (0, 1, 0), (1, 0, 0), "Env_Room_RearBoard")
join("Env_Room_RearBoard")

LEAN[0] = None
slope, start, stop = math.hypot(REACH, RIDGE), REAR - 0.1, BACK + 0.15
for name, side in (("Left", -1), ("Right", 1)):
    along, down = Vector((-side * REACH, 0, RIDGE)) / slope, Vector((-side * RIDGE, 0, -REACH)) / slope
    # 한 줄을 세 토막으로, 이음은 줄마다 엇갈리게
    planks(None, lambda a, c, b: tuple(Vector((side * REACH, start + a, EAVE)) + along * c - down * b), seams(0, slope, 0.36, 0.02), 0, stop - start,
           WALL[2:], tuple(down), "Env_Room_Roof" + name, lambda i: ((3, 7), (2, 5), (4, 8), (3, 6))[i % 4])
    for i in range(7):
        y = REAR + 0.35 + i * 1.58
        beam((side * REACH, y, EAVE), (0, y, EAVE + RIDGE), 0.15, 0.17, POST[i % 3], f"Env_Room_RoofRafter{name}{i}", -down)
beam((0, start, EAVE + RIDGE - 0.02), (0, stop, EAVE + RIDGE - 0.02), 0.22, 0.3, POST[1], "Env_Room_RoofRidgeBeam")
for name, y, way in (("Back", BACK, 1), ("Rear", REAR, -1)):      # 앞뒤의 세모 벽
    steps = [EAVE - 0.01] + [EAVE + 0.245 * k for k in range(1, 7)]
    for k in range(6):
        wide = REACH * (1 - (steps[k] - EAVE) / RIDGE) - 0.02
        stacked(lambda a, c, b: (a, y + way * b, c), steps[k:k + 2], -wide, wide, 1.42, (0, -way, 0), (1, 0, 0), "Env_Room_Gable" + name)
    wide = REACH * (1 - (steps[6] - EAVE) / RIDGE) - 0.02
    stacked(lambda a, c, b: (a, y + way * b, c), [steps[6], EAVE + RIDGE], -wide, wide, 1.42, (0, -way, 0), (1, 0, 0), "Env_Room_Gable" + name)
join("Env_Room_GableRear")

# ---------- 저장 ----------
MAT.use_nodes = True
tex = MAT.node_tree.nodes.new("ShaderNodeTexImage")
tex.image = IMG
MAT.node_tree.links.new(tex.outputs[0], MAT.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
bpy.context.preferences.filepaths.save_version = 0      # .blend1 백업을 만들지 않는다
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=OUT + "/Env_Room.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF", use_mesh_modifiers=False,
                         add_leaf_bones=False, bake_anim=False)

# ---------- 확인 그림: 게임 카메라와 Toon Prop의 식을 그대로 흉내 낸다 ----------
SUN = Vector((0.2868, -0.4967, 0.8192)).normalized()
LIT, SHADE, EDGE, WIDTH = (1.0, 1.0, 1.0), (0.66, 0.58, 0.58), 0.15, 1.3
sc = bpy.context.scene
t = MAT.node_tree
t.nodes.clear()
new, link = t.nodes.new, t.links.new


def math_node(op, a, b):
    m = new("ShaderNodeMath")
    m.operation = op
    for i, q in enumerate((a, b)):
        if isinstance(q, (int, float)):
            m.inputs[i].default_value = q
        else:
            link(q, m.inputs[i])
    return m.outputs[0]


def mix(kind, f, a, b):
    m = new("ShaderNodeMix")
    m.data_type, m.blend_type = "RGBA", kind
    for i, q in ((0, f), (6, a), (7, b)):
        if hasattr(q, "is_output"):
            link(q, m.inputs[i])
        else:
            m.inputs[i].default_value = q
    return m.outputs[2]


tex = new("ShaderNodeTexImage")
tex.image = IMG
geo, dot = new("ShaderNodeNewGeometry"), new("ShaderNodeVectorMath")
dot.operation = "DOT_PRODUCT"
dot.inputs[1].default_value = SUN
link(geo.outputs["Normal"], dot.inputs[0])
diffuse, rgb = new("ShaderNodeBsdfDiffuse"), new("ShaderNodeShaderToRGB")
diffuse.inputs[0].default_value = (1, 1, 1, 1)
link(diffuse.outputs[0], rgb.inputs[0])
facing = math_node("GREATER_THAN", dot.outputs["Value"], EDGE)
clear = math_node("GREATER_THAN", rgb.outputs[0], 0.06)
lit = math_node("MULTIPLY", facing, math_node("ADD", math_node("MULTIPLY", clear, 0.8), 0.2))
colour = mix("MIX", lit, mix("MULTIPLY", 1.0, tex.outputs[0], (*SHADE, 1)), mix("MULTIPLY", 1.0, tex.outputs[0], (*LIT, 1)))
emit, out = new("ShaderNodeEmission"), new("ShaderNodeOutputMaterial")
link(colour, emit.inputs[0])
link(emit.outputs[0], out.inputs[0])

black = bpy.data.materials.new("Ink")
black.use_nodes = True
black.use_backface_culling = True
black.node_tree.nodes.clear()
e, o = black.node_tree.nodes.new("ShaderNodeEmission"), black.node_tree.nodes.new("ShaderNodeOutputMaterial")
e.inputs[0].default_value = (0.0116, 0.0065, 0.0044, 1)
black.node_tree.links.new(e.outputs[0], o.inputs[0])
for ob in list(sc.objects):
    above = any(k in ob.name for k in ("Roof", "Gable", "Rear"))      # 지붕과 뒤쪽은 그림자를 끈다. 켜면 방 전체가 그늘진다
    if above or any(k in ob.name for k in ("Wall", "Floor", "SideBeam")):
        ob.visible_shadow = False
    if above or any(k in ob.name for k in ("Wall", "Floor")):
        continue
    hull = ob.copy()                            # 외곽선: 뒤집은 껍데기를 화면에서 1.3픽셀만큼 부풀린다
    hull.data = ob.data.copy()
    hull.data.materials.clear()
    hull.data.materials.append(black)
    sc.collection.objects.link(hull)
    normals = {}
    for loop, n in zip(hull.data.loops, hull.data.corner_normals):
        normals[loop.vertex_index] = Vector(n.vector)
    for q in hull.data.vertices:
        q.co += normals[q.index] * (WIDTH * 8.6 / 1712.7)
    hull.data.flip_normals()
    hull.visible_shadow = False

sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.angle = math.pi, 0
sun.rotation_euler = SUN.to_track_quat("Z", "Y").to_euler()
sc.collection.objects.link(sun)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.sensor_fit = "VERTICAL"
cam.data.angle = math.radians(35)
cam.location = (0, 0, 2.75)
cam.rotation_euler = Vector((0, 0.9461, -0.3239)).to_track_quat("-Z", "Y").to_euler()
sc.collection.objects.link(cam)
sc.camera = cam
sc.render.engine = "BLENDER_EEVEE"
sc.view_settings.view_transform = "Standard"
sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
sc.render.filepath = SHOT
bpy.ops.render.render(write_still=True)
print("FOV", math.degrees(cam.data.angle_y), "DONE")

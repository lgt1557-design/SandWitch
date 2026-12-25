# 숲 조리대의 넝쿨 (2026-12-25 확정, 시안 Docs/Art/시안/숲조리대/B_넝쿨_숲화면.png): 조리대는 그대로 두고 그 표면에 넝쿨·잎·이끼를 붙인다.
# 넝쿨의 자리는 1920x1080 게임 화면의 픽셀로 적고(100픽셀 = 1), 마지막에 게임 카메라에서 쏜 선이 조리대에 닿는 자리로 옮긴다.
# 그래서 게임 카메라에서는 시안 그대로 보이고, 다른 각도에서 보면 납작하게 늘어나 보이는 것이 맞다.
# 원점: 게임 카메라의 바닥 자리(목조 방과 같다). Unity에서는 (-19.9, 0, -12.75)에 회전 없이 놓는다.
# 자라기: 점마다 UV2 = (자라기 시작하는 때, 걸리는 만큼), UV3 = 자라 나오는 자리의 x·y, UV4 = 그 자리의 z (Unity의 모델 좌표).
#         보이는 자리 = lerp(자라 나오는 자리, 원래 자리, saturate((자람 - 시작) / 걸림)). 자람 0 = 게이지 50%, 1 = 75%.
#         외곽선 굵기에도 같은 saturate 값을 곱한다. 안 그러면 아직 안 자란 넝쿨이 검은 실로 보인다.
# 껍질·버섯·풀은 숲/forest.py의 것을 그대로 쓴다. 조리대 모형은 counter_mesh.js가 뽑는다.
# 실행: blender --background --factory-startup --python vines.py -- <forest.py> <counter.json> <질감·fbx 폴더> <.blend 저장 경로> <확인 그림 폴더>
import ast, sys, math, random
import json, os
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

FOREST, COUNTER, OUT, BLEND, SHOT = sys.argv[sys.argv.index("--") + 1:][:5]
src = open(FOREST, encoding="utf8").read()
nodes = ast.parse(src).body
keep = [n for n in nodes if isinstance(n, (ast.Import, ast.ImportFrom, ast.FunctionDef, ast.ClassDef))
        or (isinstance(n, ast.Assign) and getattr(n.targets[0], "id", "") in ("SWATCH", "R"))
        or (isinstance(n, ast.Assign) and isinstance(n.targets[0], ast.Tuple) and getattr(n.targets[0].elts[0], "id", "") == "DARK")]
exec(compile(ast.Module(keep, []), FOREST, "exec"))
# 풋넝쿨: 껍질과 같은 펜 선에 바탕만 올리브 초록
green_bark = ast.get_source_segment(src, next(n for n in nodes if getattr(n, "name", "") == "bark"))
exec(green_bark.replace("def bark", "def vine_skin").replace("9A7450", "7C8C42").replace("7C5A3C", "5F6E30").replace("T_Forest_Bark", "T_Counter_Vine"))
SWATCH.append("12301A")                                  # 납작한 잎의 테두리로 까는 진초록
EDGE_GREEN = len(SWATCH) - 1
MAT = {}


class Grown(Part):
    """점마다 언제 어디서 자라 나오는지도 함께 모은다"""
    now = (0.0, 0.1, Vector())

    def __init__(self):
        super().__init__()
        self.grow = []

    def add(self, verts, faces, uvs, normals, grow=None):
        super().add(verts, faces, uvs, normals)
        self.grow += grow or [Grown.now] * len(verts)


SUN = Vector((0.2868, -0.4967, 0.8192)).normalized()
PX = 0.01
at = lambda x, y, d=0.0: Vector((x * PX, -d * PX, -y * PX))
clamp = lambda v: max(0.0, min(1.0, v))

# 가리면 안 되는 자리: 재료 칸, 샌드위치, 동물이 걸어와 앉는 도마 왼쪽
KEEP_OUT = [(372, 750, 1257, 845), (1291, 750, 1592, 845), (388, 854, 1287, 949), (1321, 854, 1526, 949), (432, 959, 1341, 1060), (1375, 959, 1484, 1060),
            (812, 598, 1104, 722), (0, 560, 390, 713)]
blocked = lambda x, y: any(a <= x <= c and b <= y <= d for a, b, c, d in KEEP_OUT)


def spline(pts, n=16):
    p = [2 * Vector(pts[0]) - Vector(pts[1])] + [Vector(q) for q in pts] + [2 * Vector(pts[-1]) - Vector(pts[-2])]
    out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]
        for k in range(n):
            t = k / n
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [p[-2]]


# 넝쿨 = (이름, 지나는 자리들, 굵기 처음→끝, 가닥들의 껍질(B 갈색, G 초록), 꼬이는 폭, 앞뒤, 자라기 시작·끝, 잎 종류, 잎 크기, 잎 간격, 끝 말림(0 없음, ±방향))
VINES = [
    ("L1", [(-40, 1130), (30, 1010), (22, 900), (48, 810), (52, 752), (130, 731), (240, 736), (370, 730), (500, 736), (640, 730), (738, 733)], 11, 4, "BBG", 13, 30, 0.0, 1.0, "ivy", 34, 62, 0),
    ("L2", [(-30, 990), (50, 930), (130, 944), (205, 908), (280, 922), (338, 896)], 8, 3, "BG", 7, 24, 0.12, 0.8, "heart", 30, 46, -1),
    ("L3", [(40, 1120), (110, 1046), (190, 1040), (262, 1010), (330, 1032), (392, 1010)], 9, 3, "BB", 8, 28, 0.08, 0.75, "oval", 28, 40, -1),
    ("L4", [(38, 850), (100, 806), (170, 818), (240, 786), (300, 800), (336, 782)], 7, 3, "B", 0, 22, 0.3, 0.95, "round", 21, 30, 1),
    ("L5", [(190, 736), (204, 768), (192, 800), (212, 836), (200, 866)], 4, 2.5, "G", 0, 34, 0.55, 1.0, "round", 17, 20, 0),
    ("L6", [(296, 915), (308, 950), (292, 980), (306, 1002)], 4, 2.5, "G", 0, 34, 0.7, 1.0, "oval", 18, 20, 0),
    ("L7", [(-20, 1080), (70, 1000), (96, 900), (84, 820), (112, 760)], 6, 3, "G", 0, 40, 0.2, 0.8, "heart", 24, 58, 0),
    ("R1", [(1965, 1130), (1890, 1010), (1900, 900), (1872, 810), (1868, 752), (1780, 731), (1650, 737), (1510, 730), (1380, 736), (1270, 730), (1176, 733)], 11, 4, "BBG", 13, 30, 0.0, 1.0, "ivy", 34, 62, 0),
    ("R2", [(1950, 985), (1870, 925), (1790, 942), (1710, 906), (1640, 922), (1572, 894)], 8, 3, "BG", 7, 24, 0.12, 0.8, "oval", 28, 42, 1),
    ("R3", [(1880, 1120), (1805, 1046), (1725, 1040), (1650, 1012), (1580, 1034), (1524, 1010)], 9, 3, "BB", 8, 28, 0.08, 0.75, "heart", 30, 46, 1),
    ("R4", [(1880, 850), (1820, 806), (1755, 818), (1690, 788), (1636, 802), (1618, 790)], 7, 3, "B", 0, 22, 0.3, 0.95, "round", 21, 30, 0),
    ("R5", [(1880, 760), (1850, 700), (1770, 668), (1680, 684), (1590, 654), (1500, 668)], 8, 3, "BG", 7, 16, 0.25, 1.0, "heart", 27, 44, 1),
    ("R6", [(1266, 734), (1274, 790), (1275, 840), (1300, 862), (1304, 925), (1318, 951), (1346, 955), (1358, 990), (1357, 1062)], 5, 3.5, "G", 0, 12, 0.86, 1.0, "", 0, 0, 0),
    ("R7", [(1732, 736), (1718, 768), (1732, 800), (1714, 838), (1726, 868)], 4, 2.5, "G", 0, 34, 0.55, 1.0, "round", 17, 20, 0),
    ("R8", [(1640, 918), (1626, 950), (1642, 980), (1630, 1006)], 4, 2.5, "G", 0, 34, 0.7, 1.0, "oval", 18, 20, 0),
    ("R9", [(1940, 1080), (1850, 1000), (1822, 900), (1836, 820), (1806, 760)], 6, 3, "G", 0, 40, 0.2, 0.8, "ivy", 26, 58, 0),
]
# 잎의 반쪽 윤곽: (줄기를 따라, 옆으로)
SHAPES = {"oval": [(0, 0), (0.12, 0.17), (0.32, 0.27), (0.55, 0.25), (0.78, 0.14), (1, 0)],
          "heart": [(0.06, 0), (-0.08, 0.20), (0.10, 0.42), (0.38, 0.40), (0.70, 0.19), (1, 0)],
          "round": [(0, 0), (0.08, 0.28), (0.32, 0.46), (0.64, 0.46), (0.90, 0.28), (1, 0)],
          "ivy": [(0.05, 0), (-0.10, 0.22), (0.16, 0.58), (0.36, 0.27), (0.62, 0.24), (1, 0)],
          "blade": [(0, 0), (0.05, 0.045), (0.3, 0.075), (0.6, 0.06), (0.85, 0.03), (1, 0)],
          "petal": [(0, 0), (0.25, 0.20), (0.5, 0.33), (0.75, 0.34), (0.95, 0.18), (1, 0)]}


def smooth(prof, n=2):
    """윤곽의 각을 둥글게 편다"""
    pts = spline([(t, w, 0) for t, w in prof], n)
    return [(q[0], max(0.0, q[1])) for q in pts]


ROUND = {k: v if k in ("ivy", "blade", "petal") else smooth(v) for k, v in SHAPES.items()}   # 담쟁이만 뾰족하게 둔다
DIM = {LIGHT: MID, MID: DARK, GRASS: MID, DARK: DARK, WHITE: STONE, PINK: PINK, YELLOW: YELLOW}


def leaf_flat(p, base, angle, s, kind, colour):
    """가운데에서 살짝 접힌 잎 한 장. 반쪽마다 색이 하나라 잎맥 선 없이도 잎으로 보인다. 뒤에 조금 큰 진초록을 깔아 테두리로 쓴다."""
    tip, side = Vector((math.cos(angle), 0, math.sin(angle))), Vector((-math.sin(angle), 0, math.cos(angle)))
    prof, line = (ROUND if s > 24 else SHAPES)[kind], 1.7 / s      # 작은 잎은 각이 보이지 않아 단순한 윤곽으로 충분하다
    s *= PX
    n, m0 = Vector((0.15, -0.7, 0.7)), len(prof)
    for part, grow, back in (("Flat", 0, 0), ("Flat", line, 0.012)):
        mid = [base + tip * s * (t + grow * (2 * t - 1) * 1.4) + Vector((0, back, 0)) for t, _ in prof]
        for k in (1, -1):
            rim = [m + side * k * s * (w + grow * (1.15 if 0 < i < m0 - 1 else 0.35)) for i, (m, (_, w)) in enumerate(zip(mid, prof))]
            c = EDGE_GREEN if back else colour if k * side.z >= 0 else DIM[colour]
            p[part].add(mid + rim, [(i, i + 1, m0 + 1 + i, m0 + i) for i in range(m0 - 1)], [sw(c, 0.5)] * (2 * m0), [n] * (2 * m0))


def fits(x, y, angle, s, wide=0.45):
    """잎이 가리면 안 되는 자리에 들어가지 않는가"""
    for t in (0, 0.3, 0.6, 1.08):
        for w in (-wide, 0, wide):
            if blocked(x + math.cos(angle) * s * t - math.sin(angle) * s * w, y - math.sin(angle) * s * t - math.cos(angle) * s * w):
                return False
    return True


def vine(p, spec, seed):
    name, pts, r0, r1, skins, amp, depth, start, stop, kind, size, gap, curl = spec
    rnd = random.Random(seed)
    pts = list(pts)
    if curl:                                            # 끝이 돌돌 말린 덩굴손
        (xa, ya), (xb, yb) = pts[-2:]
        a0, cx = math.atan2(yb - ya, xb - xa), None
        side = -curl if xb > xa else curl
        x, y, a = xb, yb, a0
        for i in range(9):
            a += side * (0.55 + 0.09 * i)
            step = 11 - 0.8 * i
            x, y = x + math.cos(a) * step, y + math.sin(a) * step
            pts.append((x, y))
    path = spline([at(x, y, depth) for x, y in pts], 8 if not curl else 5)
    total = len(path) - 1
    last = total
    reach = lambda i: start + (stop - start - 0.07) * i / total      # 넝쿨 끝이 이 자리에 닿는 때
    dist = [0]
    for i in range(total):
        dist.append(dist[-1] + (path[i + 1] - path[i]).length)
    way = [(path[min(i + 1, total)] - path[max(i - 1, 0)]).normalized() for i in range(total + 1)]
    for s, skin in enumerate(skins):                    # 가닥마다 나선으로 돌아 서로 꼬인다
        part, seg, w = p["Bark" if skin == "B" else "Vine"], 6, 7
        ph, thin = s / len(skins) * math.tau + seed, (1.0, 0.85, 0.62)[s] if len(skins) > 1 else 1.0
        verts, uvs, nor, faces, grow = [], [], [], [], []
        turn = 0.36
        for i in range(last + 1):
            t = i / total
            side = Vector((-way[i].z, 0, way[i].x))
            fade = 1 - 0.62 * t
            spin = dist[i] * 3.9 + ph
            wob = amp * fade * PX
            c = path[i] + side * wob * math.cos(spin) + Vector((0, -1, 0)) * wob * math.sin(spin) * 0.8
            c += side * PX * 1.8 * math.sin(dist[i] * 7 + ph * 3)
            r = (r0 + (r1 - r0) * t ** 0.7) * thin * PX
            r *= min(1.0, ((last - i) / 3) ** 0.6 if i < last else 0.02)
            for q in range(seg + 1):
                a = q / seg * math.tau
                n = side * math.cos(a) + Vector((0, 1, 0)) * math.sin(a)
                verts.append(c + n * r)
                uvs.append((q / seg * turn + ph, dist[i] * 0.32 + ph))
                nor.append(n)
                grow.append((reach(i), 0.07, path[i]))
        for i in range(last):
            faces += [(i * w + q, i * w + q + 1, (i + 1) * w + q + 1, (i + 1) * w + q) for q in range(seg)]
        part.add(verts, faces, uvs, nor, grow)
    if not kind:
        return
    d, flip, n = rnd.uniform(14, gap), 1, 0
    end = dist[-1] / PX - (55 if curl else 4)
    while d < end:                                      # 잎은 좌우로 번갈아 난다
        i = min(range(total + 1), key=lambda j: abs(dist[j] - d * PX))
        Grown.now = (min(0.9, reach(i) + 0.03), 0.1, path[i])
        x, y = path[i].x / PX, -path[i].z / PX
        head = math.atan2(way[i].z, way[i].x)
        s = size * rnd.uniform(0.72, 1.25)
        colour = rnd.choice((MID, MID, LIGHT, GRASS, DARK) if kind == "ivy" else (MID, LIGHT, GRASS) if kind != "round" else (LIGHT, GRASS, LIGHT, MID))
        for sign in (flip, -flip):
            a = head + sign * rnd.uniform(0.75, 1.25)
            if fits(x, y, a, s, 0.6 if kind == "ivy" else 0.45):
                leaf_flat(p, path[i] + Vector((0, -(amp + r0 + 4 + n % 5 * 1.5) * PX, 0)), a, s, kind, colour)
                n += 1
                break
        flip = -flip
        d += gap * rnd.uniform(0.7, 1.3)


def fern(p, x, y, angle, s, k, seed):
    """고사리: 휜 대 하나에 작은 잎이 짝지어 나고 끝으로 갈수록 작아진다"""
    rnd, bend = random.Random(seed), rnd_sign(seed) * 0.8
    px, py, a = x, y, angle
    count = 9
    for i in range(count):
        t = i / count
        nx, ny = px + math.cos(a) * s / count, py - math.sin(a) * s / count
        size = s * 0.34 * (1 - t) ** 0.8 * k + 3
        if t < k:
            for side in (1, -1):
                b = a + side * 1.05
                if fits(px, py, b, size):
                    leaf_flat(p, at(px, py, 62 + i * 0.6), b, size, "oval", GRASS if side > 0 else MID)
        px, py, a = nx, ny, a + bend / count
    leaf_flat(p, at(px, py, 70), a, s * 0.12 * k + 3, "oval", LIGHT)


rnd_sign = lambda seed: 1 if seed % 2 else -1


def cushion(p, x0, x1, y, seed, k, tones, big=14, depth=50, drop=9):
    """방석 이끼: 납작한 덩어리를 이어 붙인다. tones에서 색을 고른다. 위에 밝은 점을 얹는다."""
    rnd, mid = random.Random(seed), (x0 + x1) / 2
    x = x0
    while x < x1:
        edge = min(1, min(x - x0, x1 - x) / 30 + 0.4)
        r = big * rnd.uniform(0.55, 1.3) * edge
        for j, (dy, rr) in enumerate(((rnd.uniform(-4, 3), r), (rnd.uniform(0.7, 1.6) * drop * edge, r * rnd.uniform(0.55, 0.85)))):
            cx, cy = mid + (x - mid) * k, y + dy * k
            if blocked(cx, cy + rr) or blocked(cx + rr, cy) or blocked(cx - rr, cy):
                continue
            v, f = ico(1)
            tone = rnd.choice(tones)
            p["Leaf"].add([at(cx, cy, depth - 3 * j) + Vector((q.x * rr * 1.2, q.y * 6, q.z * rr * 0.85)) * PX * k for q in v], f, [sw(tone, 0.5 + 0.3 * q.z) for q in v],
                          [(q * 0.6 + Vector((0, -0.45, 0.45))).normalized() for q in v])
            if j == 0 and rnd.random() < 0.55 and k > 0.6:
                ball(p["Flat"], at(cx + rnd.uniform(-5, 5), cy - rr * 0.25, depth + 9), 2.6 * PX, LIGHT, 0.8, 1)
        x += r * rnd.uniform(1.1, 1.6)


def beard(p, x0, x1, y, long, seed, k):
    """늘어진 이끼: 가장자리에서 길이가 다른 가닥이 내려온다"""
    rnd, x = random.Random(seed), x0
    while x < x1:
        edge = min(1, min(x - x0, x1 - x) / 35 + 0.35)
        length, wide = long * rnd.uniform(0.45, 1.1) * edge * k, rnd.uniform(4.5, 7)
        c, lean, depth = rnd.choice((DARK, MID, MID, GRASS)), rnd.uniform(-5, 5), 46 + rnd.uniform(0, 6)
        for part, g, back in (("Flat", 0, 0), ("Flat", 1.6, 1.0)):
            rows = [(t, wide * (1 - t) ** 0.55 * (1 + 0.25 * math.sin(t * 9 + x))) for t in (0, 0.25, 0.5, 0.75, 0.93, 1)]
            verts = [at(x + lean * t * t + s * (w + g), y + (length + g) * t, depth - back) for t, w in rows for s in (-1, 1)]
            p[part].add(verts, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(5)], [sw(EDGE_GREEN if back else c, 0.7 - 0.5 * (i // 2) / 5) for i in range(12)], [Vector((0, -1, 0.3))] * 12)
        x += wide * 1.35


def sprouts(p, x, y, count, seed, k):
    """이끼에서 돋은 가는 싹: 끝에 노란 알이 달린다"""
    rnd = random.Random(seed)
    for i in range(count):
        dx, h, lean = (i - count / 2) * 7 + rnd.uniform(-2, 2), rnd.uniform(12, 22) * k, rnd.uniform(-5, 5)
        a, b = at(x + dx, y, 60), at(x + dx + lean, y - h, 60)
        for part, w, back in (("Flat", 1.1, 0), ("Flat", 2.4, 0.01)):
            v = [a + Vector((-w * PX, back, 0)), a + Vector((w * PX, back, 0)), b + Vector((w * PX, back, 0)), b + Vector((-w * PX, back, 0))]
            p[part].add(v, [(0, 1, 2, 3)], [sw(EDGE_GREEN if back else GRASS, 0.6)] * 4, [Vector((0, -1, 0.3))] * 4)
        ball(p["Leaf"], b, 3.3 * PX, YELLOW if i % 2 else LIGHT, 1.2, 1)


def flower(p, x, y, s, colour, k, spin):
    for i in range(5):
        leaf_flat(p, at(x, y, 72 + i * 0.4), spin + i * math.tau / 5, s * 0.55 * k, "petal", colour)
    ball(p["Flat"], at(x, y, 76), s * 0.14 * k * PX, YELLOW, 0.9, 1)


def grass(p, x, y, s, k, seed):
    rnd = random.Random(seed)
    for i in range(6):
        a = math.pi / 2 + (i - 2.5) * 0.24 + rnd.uniform(-0.08, 0.08)
        h = s * rnd.uniform(0.7, 1.15) * k
        if fits(x, y, a, h, 0.1):
            leaf_flat(p, at(x + (i - 2.5) * 4, y, 58 + i * 0.5), a, h, "blade", (GRASS, LIGHT, MID)[i % 3])


def mushroom(p, x, y, s, k, cap=RED):
    b, s = at(x, y, 80), s * PX * k
    ball(p["Leaf"], b + Vector((0, 0, 0.30 * s)), 0.22 * s, WHITE, 1.7, 1)
    ball(p["Leaf"], b + Vector((0, -0.05 * s, 0.85 * s)), 0.60 * s, cap, 0.62)
    if cap == RED:
        for dx, dz, r in ((-0.26, 0.98, 0.12), (0.18, 1.08, 0.10), (0.30, 0.82, 0.09)):
            ball(p["Leaf"], b + Vector((dx * s, -0.52 * s, dz * s)), r * s, WHITE, 0.8, 1)


def build():
    p = {k: Grown() for k in ("Bark", "Vine", "Leaf", "Flat")}
    for i, spec in enumerate(VINES):
        vine(p, spec, i + 3)

    def ready(t, takes, x, y, depth=50):
        """t까지 다 자란다. (x, y)에서 자라 나온다"""
        Grown.now = (t - takes, takes, at(x, y, depth))
    # 방석 이끼: 진한 것, 밝은 것, 섞인 것
    for t, x0, x1, y, seed, tones in ((.4, 0, 96, 722, 1, (DARK, MID, MID)), (.72, 268, 330, 724, 2, (LIGHT, GRASS)), (.38, 1800, 1930, 718, 3, (DARK, MID, MID)), (.72, 1590, 1660, 724, 4, (LIGHT, GRASS)),
                         (.6, 118, 196, 1040, 5, (MID, GRASS)), (.6, 1716, 1800, 1034, 6, (DARK, MID)), (1.0, 556, 606, 722, 7, (MID, GRASS)), (.93, 1408, 1462, 722, 8, (DARK, MID)), (.5, 0, 46, 900, 9, (LIGHT, GRASS)), (.5, 1880, 1925, 896, 10, (MID, GRASS))):
        ready(t, 0.16, (x0 + x1) / 2, y)
        cushion(p, x0, x1, y, seed, 1, tones)
    for t, x0, x1, y, long, seed in ((.78, 112, 176, 742, 46, 1), (.72, 1640, 1700, 742, 40, 2), (.62, 1760, 1830, 742, 56, 3), (.9, 236, 300, 846, 36, 4), (.92, 1748, 1806, 846, 42, 5), (.92, 60, 116, 950, 40, 6)):
        ready(t, 0.16, (x0 + x1) / 2, y)
        beard(p, x0, x1, y, long, seed, 1)
    for t, x, y, a, s, seed in ((.8, 118, 1078, 1.25, 84, 1), (.82, 1770, 1080, 1.9, 88, 2), (.86, 1838, 664, 1.75, 62, 3), (.86, 150, 902, 1.2, 60, 4)):
        ready(t, 0.16, x, y, 62)
        fern(p, x, y, a, s, 1, seed)
    for t, x, y, n, seed in ((.9, 300, 722, 4, 1), (.9, 1625, 720, 4, 2), (.9, 1760, 1024, 5, 3), (.9, 1432, 716, 3, 4)):
        ready(t, 0.16, x, y, 60)
        sprouts(p, x, y, n, seed, 1)
    for t, x, y, s, c, spin in ((.94, 262, 780, 24, WHITE, .3), (.96, 150, 1012, 22, PINK, .1), (.95, 1692, 772, 24, PINK, .5), (.97, 1662, 890, 22, WHITE, .2), (.97, 1700, 660, 22, WHITE, .7), (.98, 474, 722, 17, WHITE, .4), (.98, 1330, 720, 17, PINK, .2)):
        ready(t, 0.1, x, y, 72)
        flower(p, x, y, s, c, 1, spin)
    for t, x, y, s, seed in ((.86, 230, 1052, 40, 1), (.86, 1690, 1050, 42, 2), (.9, 1880, 688, 40, 3), (.95, 352, 951, 30, 4), (.95, 1562, 951, 30, 5)):
        ready(t, 0.16, x, y, 58)
        grass(p, x, y, s, 1, seed)
    for t, x, y, s, cap in ((.95, 124, 852, 26, RED), (.97, 146, 853, 17, RED), (.95, 1782, 950, 26, RED), (.97, 1762, 952, 17, BROWN), (.95, 270, 1056, 19, BROWN), (.97, 286, 1057, 14, BROWN)):
        ready(t, 0.1, x, y, 80)
        mushroom(p, x, y, s, 1, cap)
    return p


# ---------- 화면의 자리 → 조리대 표면 ----------
EYE, LOOK = Vector((0, 0, 2.75)), Vector((0, 0.9461, -0.3239)).normalized()
RIGHT = Vector((1, 0, 0))
UP = RIGHT.cross(LOOK)
TAN = math.tan(math.radians(17.5)) / 540                  # 1m 앞에서 1픽셀의 크기
FLAT = 0.4                                                # 앞으로 나온 정도를 줄여, 그림자가 넝쿨 바로 옆에 지게 한다
ray = lambda x, y: LOOK + RIGHT * ((x - 960) * TAN) + UP * ((540 - y) * TAN)
CELL, X0, Y0, NX, NY = 4, -240, 540, 600, 180


def surface():
    """화면 자리마다 조리대까지의 거리. 턱에서 잎이 찢어지지 않게 둘레에서 가장 가까운 값으로 고르고 편다(표면보다 뒤로 가지 않는다)."""
    d = json.load(open(COUNTER))
    tree = BVHTree.FromPolygons([Vector(v) for v in d["verts"]], d["faces"])
    far = np.full((NY, NX), np.nan)
    for j in range(NY):
        for i in range(NX):
            r = ray(X0 + i * CELL, Y0 + j * CELL)
            hit = tree.ray_cast(EYE, r.normalized())[0]
            if hit:
                far[j, i] = (hit - EYE).dot(LOOK)
    for j in range(NY - 2, -1, -1):                       # 조리대 뒤로 솟은 고사리는 뒤쪽 끝에 세운다
        far[j] = np.where(np.isnan(far[j]), far[j + 1], far[j])
    for j in range(1, NY):
        far[j] = np.where(np.isnan(far[j]), far[j - 1], far[j])
    n = 3
    around = lambda a: np.lib.stride_tricks.sliding_window_view(np.pad(a, n, mode="edge"), (2 * n + 1, 2 * n + 1))
    return around(around(far).min((2, 3))).mean((2, 3))


FAR = surface()


def settle(q):
    """그림 자리(x, 앞뒤, 높이) → 조리대 위의 실제 자리"""
    x, y, h = q.x / PX, -q.z / PX, max(0.6, -q.y / PX * FLAT)
    u, v = min(max((x - X0) / CELL, 0), NX - 1.001), min(max((y - Y0) / CELL, 0), NY - 1.001)
    i, j = int(u), int(v)
    fu, fv = u - i, v - j
    d = (FAR[j, i] * (1 - fu) + FAR[j, i + 1] * fu) * (1 - fv) + (FAR[j + 1, i] * (1 - fu) + FAR[j + 1, i + 1] * fu) * fv
    return EYE + ray(x, y) * float(d * (1 - h * TAN))


# ---------- 재질: 목조 방 확인 그림과 같은 Toon Prop 흉내 ----------
def toon(name, img, lit, shade):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    n, l = t.nodes.new, t.links.new
    tex, geo, dot, step = n("ShaderNodeTexImage"), n("ShaderNodeNewGeometry"), n("ShaderNodeVectorMath"), n("ShaderNodeMath")
    tex.image = img
    dot.operation, step.operation = "DOT_PRODUCT", "GREATER_THAN"
    dot.inputs[1].default_value, step.inputs[1].default_value = SUN, 0.15
    l(geo.outputs["Normal"], dot.inputs[0])
    l(dot.outputs["Value"], step.inputs[0])
    tint, mul = n("ShaderNodeMix"), n("ShaderNodeMix")
    tint.data_type = mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs[0].default_value = 1
    tint.inputs[6].default_value, tint.inputs[7].default_value = (*shade, 1), (*lit, 1)
    l(step.outputs[0], tint.inputs[0])
    l(tex.outputs[0], mul.inputs[6])
    l(tint.outputs[2], mul.inputs[7])
    e, o = n("ShaderNodeEmission"), n("ShaderNodeOutputMaterial")
    l(mul.outputs[2], e.inputs[0])
    l(e.outputs[0], o.inputs[0])
    return m


def line(name, c):
    m = bpy.data.materials.new(name)
    m.use_nodes = m.use_backface_culling = True
    t = m.node_tree
    t.nodes.clear()
    e, o = t.nodes.new("ShaderNodeEmission"), t.nodes.new("ShaderNodeOutputMaterial")
    e.inputs[0].default_value = (*c, 1)
    t.links.new(e.outputs[0], o.inputs[0])
    return m


bpy.ops.wm.read_factory_settings(use_empty=True)
WOOD_LIGHT, SHADE = (1.12, 1.06, 0.98), (0.62, 0.62, 0.66)
MAT["Bark"] = toon("Bark", bark(), WOOD_LIGHT, SHADE)
MAT["Vine"] = toon("Vine", vine_skin(), WOOD_LIGHT, SHADE)
PALETTE = ast.get_source_segment(src, next(n for n in nodes if getattr(n, "name", "") == "palette"))
exec(PALETTE.replace("T_Forest_Palette", "T_Counter_Vine_Leaf"))
LEAVES = palette()
MAT["Leaf"], MAT["Flat"] = (toon(n, LEAVES, (1.15, 1.1, 1.0), SHADE) for n in ("Leaf", "Flat"))
wood_line, leaf_line = (0.0116, 0.0065, 0.0044), (0.0086, 0.047, 0.0134)
INKS = {"Bark": line("InkBark", wood_line), "Vine": line("InkVine", wood_line), "Leaf": line("InkLeaf", leaf_line)}

parts = build()
for kind in ("Bark", "Vine"):                             # 껍질은 면의 방향을 법선에 맞춘다
    part = parts[kind]
    for n, f in enumerate(part.f):
        a, b, c, d = (part.v[i] for i in (f[0], f[1], f[2], f[-1]))
        way = (b - a).cross(c - a) + (c - a).cross(d - a)
        if way.dot(sum((part.n[i] for i in f), Vector())) < 0:
            part.f[n] = f[::-1]
part = parts["Flat"]                                      # 납작한 잎은 늘 카메라를 본다
for n, f in enumerate(part.f):
    a, b, c, d = (part.v[i] for i in (f[0], f[1], f[2], f[-1]))
    if len(f) == 4 and ((b - a).cross(c - a) + (c - a).cross(d - a)).y > 0:
        part.f[n] = f[::-1]


def model(name, g=None, ink=0.0):
    """g가 없으면 게임에 넣을 모델, 있으면 그만큼 자란 확인용. ink는 외곽선 껍데기의 굵기(픽셀)"""
    verts, faces, uvs, nor, mats, grow = [], [], [], [], [], []
    for slot, (kind, part) in enumerate(parts.items()):
        if ink and kind == "Flat":
            continue
        o = len(verts)
        for q, n, (t0, takes, root) in zip(part.v, part.n, part.grow):
            grown = 1 if g is None else clamp((g - t0) / takes)
            q = root.lerp(q, grown)
            if ink:
                flat = Vector((n.x, 0, n.z))
                q = q + flat.normalized() * ink * grown * PX if flat.length > 0.05 else q
            verts.append(settle(q))
        faces += [tuple(i + o for i in (f[::-1] if ink else f)) for f in part.f]
        mats += [slot] * len(part.f)
        uvs += part.uv
        nor += part.n
        grow += part.grow
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    layers = [me.uv_layers.new(name=n) for n in (("UVMap", "GrowTime", "GrowFromXY", "GrowFromZ") if g is None else ("UVMap",))]
    roots = [settle(r) for _, _, r in grow] if g is None else None
    for loop in me.loops:
        i = loop.vertex_index
        layers[0].data[loop.index].uv = uvs[i]
        if g is None:
            r = roots[i]                                  # FBX를 거치면 (x, y, z)가 Unity의 (-x, z, -y)가 된다
            layers[1].data[loop.index].uv = grow[i][:2]
            layers[2].data[loop.index].uv = (-r.x, r.z)
            layers[3].data[loop.index].uv = (-r.y, 0)
    for kind in parts:
        me.materials.append(INKS.get(kind, MAT[kind]) if ink else MAT[kind])
    me.polygons.foreach_set("material_index", mats)
    me.polygons.foreach_set("use_smooth", [True] * len(faces))
    me.normals_split_custom_set_from_vertices(nor)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


# ---------- 저장 ----------
game = model("Prop_Counter_Vines")
game.data.calc_loop_triangles()
count = {}
for tri in game.data.loop_triangles:
    count[tri.material_index] = count.get(tri.material_index, 0) + 1
print("TRIS", {k: count.get(i, 0) for i, k in enumerate(parts)}, "합", sum(count.values()))
box = [[f(v.co[i] for v in game.data.vertices) for f in (min, max)] for i in range(3)]
print("BOX", [[round(q, 3) for q in r] for r in box], "TIME", min(t for q in parts.values() for t, _, _ in q.grow), max(t + d for q in parts.values() for t, d, _ in q.grow))
for m, n in (("Bark", "M_Counter_Vine_Bark"), ("Vine", "M_Counter_Vine_Green"), ("Leaf", "M_Counter_Vine_Moss"), ("Flat", "M_Counter_Vine_Leaf")):
    MAT[m].name = n
bpy.ops.file.pack_all()
os.remove(OUT + "/T_Forest_Bark.png")                     # 게임에 이미 있는 숲의 껍질 그림을 그대로 쓴다
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
bpy.ops.object.select_all(action="DESELECT")
game.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT + "/Prop_Counter_Vines.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF", use_mesh_modifiers=False,
                         add_leaf_bones=False, bake_anim=False)

# ---------- 확인 그림: 실제 게임 카메라 ----------
game.hide_render = True
sc = bpy.context.scene
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.sensor_fit, cam.data.angle = "VERTICAL", math.radians(35)
cam.location, cam.rotation_euler = EYE, LOOK.to_track_quat("-Z", "Y").to_euler()
sc.collection.objects.link(cam)
sc.camera = cam
sc.render.engine = "BLENDER_EEVEE"
sc.view_settings.view_transform = "Standard"
sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
sc.render.film_transparent = True
for g in (0.35, 0.7, 1.0):
    made = [model("Look", g), model("Ink", g, 1.6)]
    sc.render.filepath = f"{SHOT}/grow_{round(g * 100):03d}.png"
    bpy.ops.render.render(write_still=True)
    for ob in made:
        bpy.data.objects.remove(ob)

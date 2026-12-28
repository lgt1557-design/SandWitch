# 배고픔 게이지 홈의 후보 A 깎은 홈, B 물약 시험관, C 쪼갠 통나무 (2026-12-28)
# 자리는 비스듬한 앞면 위의 (u 오른쪽, v 위쪽, w 앞으로 나온 정도, m). 원점은 홈의 한가운데.
# 조리대를 실제로 파지 않는다: 게임 카메라에서 본 모습은 그대로 두고, 카메라 쪽으로 당겨 조리대 표면 바로 앞에 납작하게 붙인다(넝쿨과 같은 방법).
from stage import *

ROOT2 = math.sqrt(0.5)
TURN = GAME.to_3x3()
U, V, W = TURN @ Vector((-1, 0, 0)), TURN @ Vector((0, ROOT2, -ROOT2)), TURN @ Vector((0, ROOT2, ROOT2))
Q = GAME @ Vector((1.224, 0.965, 0.082))                  # Q 통의 자리 = 비스듬한 면 위의 한 점


def on_slope(x, y):
    r = ray(x, y)
    return EYE + r * ((Q - EYE).dot(W) / r.dot(W))


CENTRE = on_slope(301, 900)
LIFT, SQUEEZE = 0.016, 0.12                               # 표면에서 띄우는 높이, 깊이를 줄이는 비율


def place(u, v, w, near=0.0):
    """near: 겹치는 것의 앞뒤를 정하려고 카메라 쪽으로 더 당기는 거리"""
    p = CENTRE + U * u + V * v + W * w
    r = p - EYE
    front = EYE + r * ((CENTRE + W * LIFT - EYE).dot(W) / r.dot(W))
    return front + (p - front) * SQUEEZE - r.normalized() * near


def pill(hw, hh, r, n=8, r2=None):
    """모서리가 둥근 네모. 반폭, 반높이, 위 모서리 r, 아래 모서리 r2. 시계 반대 방향"""
    r2 = r if r2 is None else r2
    out = []
    for cx, cy, rr, a0 in ((hw - r, hh - r, r, 0), (-hw + r, hh - r, r, 90), (-hw + r2, -hh + r2, r2, 180), (hw - r2, -hh + r2, r2, 270)):
        out += [(cx + rr * math.cos(math.radians(a0 + 90 * i / n)), cy + rr * math.sin(math.radians(a0 + 90 * i / n))) for i in range(n + 1)]
    return out


def wobble(poly, amount, seed, step=0.03):
    """손으로 깎은 것처럼 윤곽을 조금 흔든다"""
    import random
    rnd = random.Random(seed)
    a, b, c = (rnd.uniform(0, 6) for _ in range(3))
    dense = []
    for i, p in enumerate(poly):
        q = poly[(i + 1) % len(poly)]
        k = max(1, int(math.dist(p, q) / step))
        dense += [(p[0] + (q[0] - p[0]) * j / k, p[1] + (q[1] - p[1]) * j / k) for j in range(k)]
    out = []
    for u, v in dense:
        k = 1 + 0 * u
        s = math.sin(v * 31 + a) * .6 + math.sin(v * 73 + b + (u > 0) * 2) * .4
        out.append((u + (1 if u > 0 else -1) * amount * s, v + amount * .6 * math.sin(u * 60 + c) * k))
    return out


class Part3:
    """재질 이름마다 점과 면을 모은다"""
    def __init__(self, near=0.0):
        self.v, self.f, self.n, self.uv, self.mat, self.near = [], [], [], [], [], near

    def add(self, pts, faces, mat, normals=None, grain="v"):
        o = len(self.v)
        self.v += pts
        self.f += [tuple(i + o for i in f) for f in faces]
        self.mat += [mat] * len(faces)
        self.n += normals or [(0, 0, 1)] * len(pts)
        self.uv += [(p[1], p[0]) if grain == "v" else (p[0], p[1]) for p in pts]

    def plate(self, poly, w, mat, grain="v"):
        cu, cv = sum(p[0] for p in poly) / len(poly), sum(p[1] for p in poly) / len(poly)
        n = len(poly)
        self.add([(u, v, w) for u, v in poly] + [(cu, cv, w)], [(i, (i + 1) % n, n) for i in range(n)], mat, grain=grain)

    def band(self, a, wa, b, wb, mat, lean=None, grain="v"):
        """두 윤곽 사이를 잇는 띠. a가 바깥(또는 위), b가 안쪽(또는 아래)"""
        n = len(a)
        pts, nor = [], []
        for ring, w, other, ow in ((a, wa, b, wb), (b, wb, a, wa)):
            for i, (u, v) in enumerate(ring):
                pu, pv = ring[i - 1]
                qu, qv = ring[(i + 1) % n]
                t = Vector((qu - pu, qv - pv, 0)).normalized()
                out = Vector((t.y, -t.x, 0))
                d = Vector((b[i][0] - a[i][0], b[i][1] - a[i][1], wb - wa))
                m = t.cross(d)
                m = (-m if m.z < 0 else m).normalized() if abs(m.z) > 1e-6 else -out
                pts.append((u, v, w))
                nor.append(tuple(lean or m))
        self.add(pts, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], mat, nor, grain)

    def stroke(self, pts, width, w, mat):
        """양 끝이 가늘어지는 펜 선"""
        k = len(pts)
        v = []
        for i, (x, y) in enumerate(pts):
            a, b = pts[max(0, i - 1)], pts[min(k - 1, i + 1)]
            t = Vector((b[0] - a[0], b[1] - a[1])).normalized()
            h = width / 2 * max(0.08, math.sin(math.pi * (i + .15) / (k - .7)) ** .7)
            v += [(x - t.y * h, y + t.x * h, w), (x + t.y * h, y - t.x * h, w)]
        self.add(v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(k - 1)], mat)

    def build(self, name, mats):
        names = list(dict.fromkeys(self.mat))
        pts = [place(*p, self.near) for p in self.v]
        nor = [(U * n[0] + V * n[1] + W * n[2]).normalized() for n in self.n]
        faces = []
        for f in self.f:                                  # 면은 늘 카메라를 본다
            m = (pts[f[1]] - pts[f[0]]).cross(pts[f[2]] - pts[f[0]])
            faces.append(f if m.dot(pts[f[0]] - EYE) < 0 else f[::-1])
        ob = put(name, pts, faces, [mats[k] for k in names], self.uv, nor, [names.index(k) for k in self.mat])
        ob.visible_shadow = False
        return ob


def line_path(u0, v0, u1, v1, bend=0.0, n=9):
    return [(u0 + (u1 - u0) * i / n + bend * math.sin(math.pi * i / n) * (v1 != v0), v0 + (v1 - v0) * i / n + bend * math.sin(math.pi * i / n) * (v1 == v0)) for i in range(n + 1)]


def ring_ink(p, poly, w, width, mat="Ink"):
    """윤곽을 따라 도는 고른 굵기의 펜 선"""
    n = len(poly)
    v = []
    for i, (x, y) in enumerate(poly):
        a, b = poly[i - 1], poly[(i + 1) % n]
        t = Vector((b[0] - a[0], b[1] - a[1])).normalized()
        v += [(x - t.y * width / 2, y + t.x * width / 2, w), (x + t.y * width / 2, y - t.x * width / 2, w)]
    p.add(v, [(2 * i, 2 * i + 1, 2 * ((i + 1) % n) + 1, 2 * ((i + 1) % n)) for i in range(n)], mat)


# 후보마다: 액체의 반폭, 0%와 100%의 v, 액체가 놓이는 w
SPEC = {"A": dict(hw=0.066, low=-0.292, high=0.262, w=-0.022),
        "B": dict(hw=0.055, low=-0.288, high=0.170, w=-0.006),
        "C": dict(hw=0.062, low=-0.290, high=0.262, w=-0.016)}
MARKS = (0.30, 0.75)


def carved(p, hw, hh, r, depth, floor="Dark", shade="Darker", seed=0, amount=0.0):
    """나무를 파낸 홈: 벽, 바닥, 오른쪽과 위의 그늘"""
    top = wobble(pill(hw, hh, r), amount, seed) if amount else pill(hw, hh, r)
    k = 1 - 0.006 / hw
    low = [(u * k, v * (1 - 0.006 / hh)) for u, v in top]
    p.band(top, 0, low, -depth, "Wall")
    p.plate(low, -depth, floor)
    cast(p, low, -depth + 0.004, shade)
    return top


def cast(p, poly, w, mat, side=0.024, top=0.020):
    """오른쪽 벽과 위 벽이 바닥에 드리운 그늘: 윤곽을 왼쪽 아래로 옮긴 만큼이 빛을 받는다"""
    right = sorted((v, u) for u, v in poly if u > 0)
    left = sorted((v, u) for u, v in poly if u <= 0)
    edge = lambda side_, v: float(np.interp(v, [q[0] for q in side_], [q[1] for q in side_]))
    lo, hi = min(v for _, v in poly), max(v for _, v in poly)
    pts = []
    for i in range(61):
        v = lo + (hi - lo) * (1 - math.cos(math.pi * i / 60)) / 2
        a, b = edge(left, v), edge(right, v)
        pts += [(a if v + top >= hi else min(b, max(a, edge(right, v + top) - side)), v, w), (b, v, w)]
    p.add(pts, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(60)], mat)


def notch(p, u0, u1, v, w):
    """경계 눈금: 밝은 줄에 펜 선 테두리"""
    for g, m, dw in ((0.0042, "Ink", 0), (0, "Shine", .003)):
        p.add([(u0 - g, v - .0038 - g, w + dw), (u1 + g, v - .0038 - g, w + dw), (u1 + g, v + .0038 + g, w + dw), (u0 - g, v + .0038 + g, w + dw)], [(0, 1, 2, 3)], m)


def candidate_a():
    p, s = Part3(), SPEC["A"]
    hw, hh = 0.074, 0.300
    slot = carved(p, hw, hh, 0.072, 0.05, seed=3, amount=0.0012)
    big = [(u * (1 + 0.017 / hw), v * (1 + 0.017 / hh)) for u, v in slot]
    p.band(big, 0.0, slot, -0.010, "Cut")                 # 비스듬히 깎아 낸 밝은 테두리
    ring_ink(p, big, 0.002, 0.0055)
    ring_ink(p, slot, -0.006, 0.0040)
    for m in MARKS:                                       # 테두리에 새긴 눈금
        v = s["low"] + (s["high"] - s["low"]) * m
        notch(p, hw - 0.006, hw + 0.026, v, 0.012)
        notch(p, -hw - 0.026, -hw + 0.006, v, 0.012)
    for u0, v0, u1, v1, w in ((0.1, .20, .102, .10, .005), (0.098, -.12, .101, -.2, .004), (-.099, -.03, -.101, -.13, .005)):
        p.stroke(line_path(u0, v0, u1, v1, .002), w, 0.003, "Ink")
    return p, dict(at=(-0.132, -0.015), step=0.040, size=0.027)


def candidate_b():
    p, s = Part3(), SPEC["B"]
    bed = carved(p, 0.080, 0.308, 0.040, 0.03, seed=4, amount=0.001)
    ring_ink(p, bed, 0.002, 0.0055)
    tube = pill(0.060, 0.245, 0.030, r2=0.058)
    tube = [(u, v - 0.052) for u, v in tube]
    p.plate(tube, -0.020, "Glass")
    neck = [(u, v + 0.222) for u, v in pill(0.036, 0.034, 0.006)]
    p.plate(neck, -0.019, "Glass")
    ring_ink(p, tube, -0.0185, 0.0065)
    lip = [(u, v + 0.246) for u, v in pill(0.046, 0.011, 0.010)]
    p.plate(lip, 0.006, "GlassRim")
    ring_ink(p, lip, 0.007, 0.0050)
    cork = [(u, v + 0.279) for u, v in pill(0.034, 0.024, 0.008)]
    p.plate(cork, 0.004, "Cork")
    ring_ink(p, cork, 0.005, 0.0050)
    p.stroke(line_path(-.014, .285, .004, .283), .005, .008, "Ink")
    front = Part3()                                       # 액체보다 앞에 오는 유리
    front.stroke(line_path(-0.040, 0.150, -0.040, -0.190), 0.012, 0.010, "Shine")
    front.stroke(line_path(-0.040, -0.215, -0.038, -0.250), 0.010, 0.010, "Shine")
    for m in MARKS:
        v = s["low"] + (s["high"] - s["low"]) * m
        front.add([(0.018, v - .0055, .012), (0.060, v - .0055, .012), (0.060, v + .0055, .012), (0.018, v + .0055, .012)], [(0, 1, 2, 3)], "Ink")
        front.add([(0.021, v - .003, .013), (0.058, v - .003, .013), (0.058, v + .003, .013), (0.021, v + .003, .013)], [(0, 1, 2, 3)], "Shine")
    for v in (0.203,):                                     # 병을 붙잡는 나무 걸쇠
        bar = [(u, y + v) for u, y in pill(0.094, 0.013, 0.008)]
        front.plate(bar, 0.022, "Light", "u")
        ring_ink(front, bar, 0.023, 0.0055)
    p.front = front
    return p, dict(at=(-0.124, -0.06), step=0.040, size=0.027)


def candidate_c():
    p, s = Part3(), SPEC["C"]
    outer = wobble(pill(0.108, 0.318, 0.030), 0.0045, 8, 0.02)
    p.plate([(u - .014, v - .008) for u, v in outer], -0.004, "Cast")
    p.plate(outer, 0.004, "Bark")
    ring_ink(p, outer, 0.006, 0.0065)
    rim = wobble(pill(0.092, 0.308, 0.030), 0.003, 11, 0.02)
    p.plate(rim, 0.012, "Sap")
    ring_ink(p, rim, 0.014, 0.0035)
    slot = wobble(pill(0.069, 0.296, 0.045), 0.0015, 5)
    for u0, v0, u1, v1, w in ((.099, .22, .101, .12, .006), (.100, .02, .099, -.08, .006), (-.100, .08, -.099, -.02, .006), (-.099, -.16, -.101, -.24, .005), (.082, -.13, .081, -.24, .004), (-.081, .24, -.082, .16, .004)):
        p.stroke(line_path(u0, v0, u1, v1, .002), w, 0.018, "Ink")
    inside = Part3(0.012)
    k = [(u * .93, v * .985) for u, v in slot]
    inside.band(slot, 0.0, k, -0.04, "Wall")
    inside.plate(k, -0.04, "Dark")
    cast(inside, k, -0.036, "Darker")
    ring_ink(inside, slot, 0.004, 0.0045)
    p.inside = inside
    front = Part3(0.016)
    for m in MARKS:                                       # 경계마다 감은 노끈
        v = s["low"] + (s["high"] - s["low"]) * m
        front.plate([(u, y + v) for u, y in pill(0.116, 0.0165, 0.010)], 0.010, "Ink", "u")
        for dv in (-0.0068, 0.0068):
            front.plate([(u, y + v + dv) for u, y in pill(0.112, 0.0054, 0.005)], 0.020, "Rope", "u")
        for i in range(9):
            for dv in (-0.0068, 0.0068):
                front.stroke(line_path(-0.1 + i * 0.025, v + dv - .005, -0.093 + i * 0.025, v + dv + .005, n=4), .004, .030, "Ink")
    p.front = front
    return p, dict(at=(0.0, 0.03), step=0.040, size=0.027, inside=True)


def chevron(p, u, v, size, w, mat):
    for grow, m, dw in ((0.0055, "Ink", 0), (0, mat, 0.002)):
        t, s = size * .42 + grow, size + grow
        for k in (1, -1):
            p.add([(u, v - s * .62 - grow * .6, w + dw), (u + k * s, v + s * .38 - grow * .6, w + dw), (u + k * s, v + s * .38 + t + grow * .3, w + dw), (u, v - s * .62 + t + grow * .3, w + dw)], [(0, 1, 2, 3)], m)


def liquid(kind, level):
    """액체: 0%의 자리에서 위로 늘어나는 몸통 + 몸통 위 끝에 얹는 물결"""
    s, p = SPEC[kind], Part3(0.012 if kind == "C" else 0)
    hw, lo, w = s["hw"], s["low"], s["w"]
    top = lo + (s["high"] - lo) * level
    r = {"A": 0.062, "B": 0.053, "C": 0.040}[kind]        # 아래 모서리는 홈의 모양대로 둥글다
    n = 14
    row = lambda v: hw if v > lo + r else hw - r + math.sqrt(max(0, r * r - (lo + r - v) ** 2))
    vs = sorted({lo + r * (1 - math.cos(math.pi / 2 * i / n)) for i in range(n + 1)} | {top})
    vs = [v for v in vs if v <= top]
    for a, b, m, dw in ((-1, 1, "Fill", 0), (0.62, 1, "FillShade", .001), (-1, -0.80, "FillLight", .001)):
        pts = [(row(v) * k, v, w + dw) for v in vs for k in (a, b)]
        p.add(pts, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(vs) - 1)], m)
    if top > lo + 0.01:
        k, wide = 16, row(top)
        crest = [(-wide + 2 * wide * i / k, top + 0.0045 * math.sin(i / k * math.tau * 1.5)) for i in range(k + 1)]
        p.add([(u, top - 0.012, w + .002) for u, _ in crest] + [(u, v + .006, w + .002) for u, v in crest], [(i, i + 1, k + 2 + i, k + 1 + i) for i in range(k)], "Fill")
        p.add([(u, v + .001, w + .003) for u, v in crest] + [(u, v + .009, w + .003) for u, v in crest], [(i, i + 1, k + 2 + i, k + 1 + i) for i in range(k)], "Foam")
        for u, v, r0 in ((-.018, .33, .0065), (.012, .62, .0045), (.022, .22, .0045), (-.008, .85, .0035)):
            v = lo + (top - lo) * v
            if top - lo > .06:
                p.plate([(u + r0 * math.cos(i * .785), v + r0 * math.sin(i * .785)) for i in range(8)], w + .003, "Bubble")
    return p


srgb = lambda h: tuple(((int(h[i:i + 2], 16) / 255 + 0.055) / 1.055) ** 2.4 if int(h[i:i + 2], 16) > 10 else 0 for i in (0, 2, 4))
MOOD = {"hungry": (0.85, 0.28, 0.23), "normal": (0.91, 0.66, 0.23), "happy": (0.35, 0.7, 0.41)}      # WitchView의 색(화면 색)


def paints(woods, mood):
    lin = lambda c: ((c + .055) / 1.055) ** 2.4
    f = [lin(c) for c in MOOD[mood]]
    out = dict(Wall=flat("Wall", srgb("6B3A20")), Dark=flat("Dark", srgb("3A2015")), Darker=flat("Darker", srgb("28140D")), Cut=flat("Cut", srgb("DDA069")),
               Ink=flat("Ink", srgb("1C130E")), Glass=flat("Glass", srgb("4E6872")), GlassRim=flat("GlassRim", srgb("8FA9B3")), Cork=flat("Cork", srgb("D2A06A")),
               Shine=flat("Shine", srgb("F6F3E6")), Foam=flat("Foam", srgb("FFF9E8")), Bark=flat("Bark", srgb("7A5538")), Sap=flat("Sap", srgb("E6C48C")),
               Cast=flat("Cast", srgb("8A4526")), Rope=flat("Rope", srgb("EAD9AE")), Fill=flat("Fill", f), FillShade=flat("FillShade", [c * .66 for c in f]), FillLight=flat("FillLight", [min(1, c * 1.25 + .08) for c in f]),
               Bubble=flat("Bubble", [min(1, c * 1.2 + .22) for c in f]), Arrow=flat("Arrow", srgb("FFE08A")), Light=woods["Lid"])
    return out

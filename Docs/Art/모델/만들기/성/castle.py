# 영주의 성 배경과 의자의 시안 (2026-12-30). 나무방처럼 숲 자리에 그대로 끼울 수 있게, 게임 카메라에서 보이는 면만 만든다.
# 카메라·마녀·셰이더 흉내는 목조방/지붕하늘_시안/base2.py, 각재와 기둥 곧게 세우기는 목조방/room.py의 것을 읽어서 쓴다.
# 자리: x = 화면 오른쪽, y = 카메라 앞, z = 높이 (m). 방은 나무방처럼 .93배로 놓는다.
# 실행(저장소 맨 위에서): blender -b --factory-startup --python castle.py -- <A|B|C> <그림 폴더>
import sys, os, math, random
import numpy as np
KIND, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
ROOT = os.getcwd().replace("\\", "/") + "/"
MAKE = ROOT + "Docs/Art/모델/만들기/목조방/"
src = open(MAKE + "지붕하늘_시안/base2.py", encoding="utf8").read().replace("P='C:/SandWitch/SandWitch_Unity/'", f"P='{ROOT}'")
exec(src[:src.index("# ---- 숲 ----")])
ROOM = []
PARTS, STONES = [], []      # 게임용으로 뽑는 export.py가 읽는다: 크기를 줄이기 전의 조각들, 벽돌 한 장씩

STYLE = {
    # 붉은 연회장: 따뜻한 돌벽, 아치 창, 붉은 깃발과 융단
    "A": dict(wall=("D3C19A", "B09D77"), pillar=("EADFC4", "C4B797"), floor=("BBA680", "9C8763"), floor2=("AE9973", "907C5A"), cloth=("A93434", "7E2029"), seat=("B23A3A", "85222B"), frame=("DDAA3C", "AE7A25"), chair="royal"),
    # 푸른 알현실: 밝은 대리석, 바둑판 바닥, 푸른 휘장
    "B": dict(wall=("D3CFC4", "B3AFA6"), pillar=("ECE6D8", "C8C1B2"), floor=("E0D9CA", "C2BBAC"), floor2=("7F8AA0", "667086"), cloth=("35538C", "253C6B"), seat=("35538C", "253C6B"), frame=("E3B64A", "B4842C"), chair="wing"),
    # 벽난로 만찬실: 어두운 돌과 참나무 판벽, 벽난로, 초록 휘장
    "C": dict(wall=("9A9384", "7D776A"), pillar=("7A4A2C", "5B331D"), floor=("8A6440", "6E4D2E"), floor2=("80593A", "674527"), cloth=("3F6B4A", "2B4D35"), seat=("93333A", "6C2029"), frame=("6B3B21", "4D2714"), chair="carved"),
}[KIND]
rnd = random.Random(7)
R = rnd.uniform
BACK, HALF, NEAR = 10.0, 4.95, 3.6

# ---------- 질감: 줄마다 색 하나와 펜 선. 가로가 결 방향(6m마다 되풀이) ----------
NAMES = ["wall0", "wall1", "wall2", "pillar", "floor", "floorB", "cloth", "seat", "frame", "gold", "wood", "sky", "cloud", "iron", "fire", "flame", "ink", "wax", "soot", "cream"]
TONES = dict(pillar=STYLE["pillar"], floor=STYLE["floor"], floorB=STYLE["floor2"], cloth=STYLE["cloth"], seat=STYLE["seat"], frame=STYLE["frame"], gold=("E3B64A", "B4842C"), wood=("6F4327", "523018"),
             sky=("9FD3E8",) * 2, cloud=("E6F3F4",) * 2, iron=("4A4644", "353231"), fire=("F0842C",) * 2, flame=("FFD65C",) * 2, ink=("1C130E",) * 2, wax=("F4EFE0", "D3CBC0"), soot=("33281F",) * 2, cream=("F4EFE0", "D3CBC0"))
LINES = dict(wall0=(2, 3), wall1=(1, 4), wall2=(2, 2), pillar=(2, 4), floor=(2, 3), floorB=(2, 3), frame=(3, 3) if STYLE["chair"] == "carved" else (0, 0), wood=(3, 3))
hexa = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
TALL, N, ROWS = 128, 2048, len(NAMES)


def texture():
    a = np.zeros((TALL * ROWS, N, 3))
    v, u = np.mgrid[0:TALL, 0:N]
    u, v = (u + 0.5) / N, (v + 0.5) / TALL
    for row, name in enumerate(NAMES):
        base, dark = STYLE["wall"] if name.startswith("wall") else TONES[name]
        k = {"wall1": 0.955, "wall2": 1.035}.get(name, 1)
        cell = np.tile(np.clip(hexa(base) * k, 0, 1), (TALL, N, 1))
        longs, shorts = LINES.get(name, (0, 0)); flat_ = KIND == "C" and name in ("floor", "floorB", "pillar", "wood", "frame"); thin, curve = (.6, 0) if flat_ else (1, 1)      # 나무는 곧고 가는 결로
        marks = [(rnd.random(), R(.16, .84), R(.07, .15), R(.013, .018), R(-.06, .06)) for _ in range(longs)] + [(rnd.random(), R(.14, .86), R(.02, .045), R(.010, .014), R(-.05, .05)) for _ in range(shorts)]
        for colour, wide, shift in ((dark, 2.4, 1.6), ("1C130E", 1.0, 0)):
            for u0, v0, length, thick, bend in marks:
                thick, bend = thick * thin, bend * curve
                t = ((u - u0) % 1) / length
                at = v0 - shift * thick + bend * np.sin(t * math.pi)
                cell[(t < 1) & (np.abs(v - at) < thick * wide * np.sin(math.pi * np.clip(t, 0, 1)) ** .7)] = hexa(colour)
        a[row * TALL:(row + 1) * TALL] = cell
    img = bpy.data.images.new("T_Castle", N, TALL * ROWS)
    px = np.ones((TALL * ROWS, N, 4), np.float32)
    px[..., :3] = a
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw, img.file_format = f"{OUT}/T_Castle_{KIND}.png", "PNG"
    img.save()
    return img.filepath_raw


MAT = toon("Castle", texture())
GLOW = toon("CastleGlow", f"{OUT}/T_Castle_{KIND}.png", shadow=0, shade=(1, 1, 1))
uv_at = lambda row, along, across: (along / 6.0, (NAMES.index(row) + .04 + .92 * across) / ROWS)

room = open(MAKE + "room.py", encoding="utf8").read()
import bmesh
exec(room[room.index("LEAN = ["):room.index("BOARDS, CUT")])


def smooth(part, pts, normals, uvs):
    o = len(part.v)
    part.v += [Vector(q) for q in pts]; part.n += [Vector(q).normalized() for q in normals]; part.uv += uvs
    order = list(range(o, o + len(pts)))
    if (part.v[o + 1] - part.v[o]).cross(part.v[o + 2] - part.v[o]).dot(sum(part.n[o:], Vector())) < 0: order.reverse()
    part.f.append(tuple(order))


def tube(part, x, y, profile, row, seg=20, half=False):
    """(반지름, 높이)를 돌려 만든 기둥, 촛대, 구슬"""
    for (r0, z0), (r1, z1) in zip(profile, profile[1:]):
        for i in range(seg):
            a, b = (q / seg * math.tau for q in (i, i + 1))
            slope = Vector((z1 - z0, r0 - r1)).normalized() if (z1 - z0) or (r0 - r1) else Vector((1, 0))
            at = lambda t, r, z: (x + math.cos(t) * r, y + math.sin(t) * r, z)
            nn = lambda t: (math.cos(t) * slope.x, math.sin(t) * slope.x, slope.y)
            pts, ns = [at(a, r0, z0), at(b, r0, z0), at(b, r1, z1), at(a, r1, z1)], [nn(a), nn(b), nn(b), nn(a)]
            if r0 < 1e-6: pts, ns = pts[1:], ns[1:]
            elif r1 < 1e-6: pts, ns = pts[:3], ns[:3]
            smooth(part, pts, ns, [uv_at(row, z0 * 1.0 + x + .2 * i / seg, i / seg)] * len(pts))


def ball(part, x, y, z, r, row): tube(part, x, y, [(r * math.sin(k / 8 * math.pi), z - r * math.cos(k / 8 * math.pi)) for k in range(9)], row, 14)


def sheet(part, pts, y, row, shift=0.0, grain=True):
    """화면을 보는 판. pts는 볼록한 (x, z)"""
    zs = [q[1] for q in pts]; xs = [q[0] for q in pts]; h = max(zs) - min(zs) or 1; w = max(xs) - min(xs) or 1
    uv = [uv_at(row, (x if grain else z) + shift, (z - min(zs)) / h if grain else (x - min(xs)) / w) for x, z in pts]
    part.quad([(x, y, z) for x, z in pts], uv, (0, -1, 0))


def band(part, outer, inner, y0, y1, row, closed=False):
    """두 테두리 사이의 틀. y0이 앞면"""
    m = len(outer)
    for i in range(m if closed else m - 1):
        j = (i + 1) % m
        a, b, c, d = outer[i], outer[j], inner[j], inner[i]
        part.quad([(a[0], y0, a[1]), (b[0], y0, b[1]), (c[0], y0, c[1]), (d[0], y0, d[1])], [uv_at(row, i * .1, .1), uv_at(row, i * .1 + .1, .1), uv_at(row, i * .1 + .1, .9), uv_at(row, i * .1, .9)], (0, -1, 0))
        for p, q, way in ((a, b, 1), (d, c, -1)):
            n = Vector((q[1] - p[1], 0, p[0] - q[0]))
            mid = Vector(((a[0] + b[0] - c[0] - d[0]), 0, (a[1] + b[1] - c[1] - d[1])))
            if n.dot(mid) * way < 0: n = -n
            if n.length > 1e-6: part.quad([(p[0], y0, p[1]), (q[0], y0, q[1]), (q[0], y1, q[1]), (p[0], y1, p[1])], [uv_at(row, 0, .5)] * 4, n.normalized())


def arch(x, z0, z1, w, seg=14, point=1.0):
    """아래가 네모나고 위가 둥근 창의 테두리. 왼쪽 아래에서 시작한다"""
    r = w / 2; rise = r * point
    return [(x - r, z0)] + [(x - r * math.cos(k / seg * math.pi), z1 - rise + rise * math.sin(k / seg * math.pi)) for k in range(seg + 1)] + [(x + r, z0)]


def emit(part, name, outline=1.3, shadow=True, mat=None, lean=True, where=None):
    v, n, uv = [], [], []
    for f in part.f:
        for k in range(1, len(f) - 1):
            for q in (f[0], f[k], f[k + 1]):
                p = part.v[q]
                p = upright(p) if lean else p
                v.append(p); n.append(part.n[q]); uv.append(part.uv[q])
    v, n = np.array(v, float), np.array(n, float)
    PARTS.append((name, v, n, np.array(uv, float), outline, shadow, mat is not None, where))
    if where is None: v = v * .93 + np.array([0, 0, .1925])
    else:
        x, y, z, turn = where; c, s = math.cos(turn), math.sin(turn); M = np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
        v, n = v @ M.T + np.array([x, y, z]), n @ M.T
    ROOM.append(soup(name, v, n, uv, mat or MAT, shadow, outline).name)
    print("TRIS", name, len(v) // 3)


# ---------- 벽 ----------
def blocks(name, place, a0, a1, z0, z1, high, length, normal, rows=("wall0", "wall1", "wall2")):
    part = Part()
    count = round((z1 - z0) / high); last = None
    for i in range(count):
        lo, hi = z0 + (z1 - z0) * i / count, z0 + (z1 - z0) * (i + 1) / count
        cuts, at = [a0], a0 + length * (.5 if i % 2 else 1) * R(.85, 1.15)
        while at < a1 - .3: cuts.append(at); at += length * R(.8, 1.2)
        cuts.append(a1)
        for b0, b1 in zip(cuts, cuts[1:]):
            row = rnd.choice([q for q in rows if q != last]); last = row
            g, s = R(.005, .009), R(0, 6)
            STONES.append((name, place, b0, b1, lo, hi, g, row, s, normal))
            part.quad([place(b0, lo, .012), place(b1, lo, .012), place(b1, hi, .012), place(b0, hi, .012)], [uv_at("ink", 0, .5)] * 4, normal)      # 틈으로 보이는 검은 판. 돌마다 나눠야 기울인 옆 벽에서 앞으로 나오지 않는다
            part.quad([place(b0 + g, lo + g, 0), place(b1 - g, lo + g, 0), place(b1 - g, hi - g, 0), place(b0 + g, hi - g, 0)], [uv_at(row, b0 + s, 0), uv_at(row, b1 + s, 0), uv_at(row, b1 + s, 1), uv_at(row, b0 + s, 1)], normal)
    emit(part, name, 0, False)


TOP = 3.4
blocks("WallBack", lambda a, z, b: (a, BACK + b, z), -HALF, HALF, 0, TOP, .38, .95, (0, -1, 0))
blocks("WallLeft", lambda a, z, b: (-HALF - b, a, z), NEAR, BACK, 0, TOP, .38, .95, (1, 0, 0))
blocks("WallRight", lambda a, z, b: (HALF + b, a, z), NEAR, BACK, 0, TOP, .38, .95, (-1, 0, 0))

# ---------- 바닥 ----------
part = Part()
part.quad([(-HALF, NEAR, -.01), (HALF, NEAR, -.01), (HALF, BACK, -.01), (-HALF, BACK, -.01)], [uv_at("ink", 0, .5)] * 4, (0, 0, 1))
if KIND == "C":      # 마루
    step = HALF * 2 / 20
    for i in range(20):
        at = NEAR - R(0, 1.6)
        while at < BACK:
            end = min(at + R(1.7, 2.5), BACK); lo = max(at, NEAR); x0, x1, g, s = -HALF + step * i, -HALF + step * (i + 1), .006, R(0, 6)
            if end > lo: part.quad([(x0 + g, lo + g, 0), (x1 - g, lo + g, 0), (x1 - g, end - g, 0), (x0 + g, end - g, 0)], [uv_at("floor" if rnd.random() < .5 else "floorB", q + s, w) for q, w in ((lo, 0), (lo, 1), (end, 1), (end, 0))], (0, 0, 1))
            at = end
else:
    size = .9; nx, ny = 11, 8
    for i in range(nx):
        for j in range(ny):
            x0, y0, w, h, g, s = -HALF + 2 * HALF * i / nx, NEAR + (BACK - NEAR) * j / ny, 2 * HALF / nx, (BACK - NEAR) / ny, .007, R(0, 6)
            row = ("floor", "floorB")[(i + j) % 2] if KIND == "B" else rnd.choice(("floor", "floorB"))
            part.quad([(x0 + g, y0 + g, 0), (x0 + w - g, y0 + g, 0), (x0 + w - g, y0 + h - g, 0), (x0 + g, y0 + h - g, 0)], [uv_at(row, x0 + s, 0), uv_at(row, x0 + w + s, 0), uv_at(row, x0 + w + s, 1), uv_at(row, x0 + s, 1)], (0, 0, 1))
emit(part, "Floor", 0, False)


def carpet(x, w, y0, y1):
    part = Part()
    for a, b, row, z in ((x - w / 2 - .02, x + w / 2 + .02, "ink", .004), (x - w / 2, x + w / 2, "cloth", .008), (x - w / 2 + .08, x - w / 2 + .15, "gold", .012), (x + w / 2 - .15, x + w / 2 - .08, "gold", .012)):
        part.quad([(a, y0, z), (b, y0, z), (b, y1, z), (a, y1, z)], [uv_at(row, y0, 0), uv_at(row, y0, 1), uv_at(row, y1, 1), uv_at(row, y1, 0)], (0, 0, 1))
    emit(part, "Carpet", 0, False)


# ---------- 벽에 거는 것 ----------
def window(x, z0, z1, w):
    y, part = BACK, Part()
    frame, glass = Part(), Part()
    outer, inner = arch(x, z0 - .13, z1 + .13, w + .26, point=1.15), arch(x, z0, z1, w, point=1.15)
    band(frame, outer, inner, y - .10, y, "pillar")
    frame.box((x - w / 2 - .2, y - .17, z0 - .13), (x + w / 2 + .2, y, z0), 0, "pillar")
    sheet(glass, inner, y - .012, "sky")
    for cx, cz, cw in ((x - w * .12, z0 + .35, w * .5), (x + w * .2, z0 + (z1 - z0) * .58, w * .42)):
        sheet(glass, [(cx - cw / 2, cz), (cx + cw / 2, cz), (cx + cw * .38, cz + .09), (cx + cw * .1, cz + .15), (cx - cw * .28, cz + .1)], y - .016, "cloud")
    emit(glass, "Glass", 0, False, GLOW)
    lead = Part(); r, rise = w / 2, w / 2 * 1.15
    lead.box((x - .022, y - .05, z0), (x + .022, y - .02, z1), 2, "iron", .004)
    for z in np.arange(z0 + .4, z1 - rise * .4, .4):
        over = max(0, z - (z1 - rise)) / rise; half = r * math.sqrt(max(0, 1 - over * over))
        lead.box((x - half, y - .045, z - .014), (x + half, y - .02, z + .014), 0, "iron", .004)
    emit(frame, "WindowFrame", 1.3, False); emit(lead, "WindowLead", 0, False)


def crest(part, x, z, size, y):
    """포크와 숟가락을 엇갈린 영주의 문장"""
    for way in (-1, 1):
        c, s = math.cos(.62 * way), math.sin(.62 * way)
        put = lambda pts: [(x + (a * c + b * s) * size, z + (-a * s + b * c) * size) for a, b in pts]
        sheet(part, put([(-.045, -1), (.045, -1), (.045, .3), (-.045, .3)]), y - .002 * (way + 2), "gold")
        if way < 0: sheet(part, put([(.24 * math.cos(t / 14 * math.tau), .58 + .36 * math.sin(t / 14 * math.tau)) for t in range(14)]), y - .002, "gold")
        else:
            sheet(part, put([(-.2, .3), (-.08, .18), (.08, .18), (.2, .3), (.2, .46), (-.2, .46)]), y - .006, "gold")
            for a in (-.2, -.045, .11): sheet(part, put([(a, .44), (a + .09, .44), (a + .08, .95), (a + .01, .95)]), y - .006, "gold")


def banner(x, w, z0, z1, y=None):
    y = BACK - .06 if y is None else y; part, trim = Part(), Part(); tip = .28
    sheet(part, [(x - w / 2, z0 + tip), (x, z0), (x + w / 2, z0 + tip), (x + w / 2, z1), (x - w / 2, z1)], y, "cloth", R(0, 5), False)
    e = .055; outer = [(x - w / 2 + e, z1), (x - w / 2 + e, z0 + tip + .02), (x, z0 + .08), (x + w / 2 - e, z0 + tip + .02), (x + w / 2 - e, z1)]
    inner = [(x - w / 2 + 2 * e, z1), (x - w / 2 + 2 * e, z0 + tip + .05), (x, z0 + .15), (x + w / 2 - 2 * e, z0 + tip + .05), (x + w / 2 - 2 * e, z1)]
    band(trim, outer, inner, y - .004, y - .003, "gold")
    crest(trim, x, z0 + tip + .72, .36, y - .004)
    emit(part, "Banner", 1.3, False); emit(trim, "BannerTrim", 0, False)
    back = Part(); g = .022
    sheet(back, [(x - w / 2 - g, z0 + tip - .01), (x, z0 - .03), (x + w / 2 + g, z0 + tip - .01), (x + w / 2 + g, z1), (x - w / 2 - g, z1)], y + .01, "ink")
    emit(back, "BannerEdge", 0, False)


def pillar(x, y, r, name="Pillar"):
    part = Part()
    part.box((x - r * 1.5, y - r * 1.5, 0), (x + r * 1.5, y + r * 1.5, .2), 0, "pillar", .02)
    tube(part, x, y, [(r * 1.35, .2), (r * 1.35, .28), (r * 1.12, .34), (r, .4), (r * .94, TOP)], "pillar", 24)
    emit(part, name, 1.3, False)


def candles(x, y, high, arms=3):
    part, fire = Part(), Part()
    tube(part, x, y, [(.17, 0), (.17, .03), (.05, .08), (.025, .14), (.025, high * .5), (.045, high * .52), (.025, high * .55), (.022, high)], "gold", 14)
    spots = [0] if arms == 1 else [-.24, 0, .24]
    if arms > 1: part.box((x - .25, y - .016, high - .05), (x + .25, y + .016, high - .015), 0, "gold", .005)
    for a in spots:
        up = high + (.07 if a == 0 else 0)
        tube(part, x + a, y, [(.02, high - .03), (.055, up), (.055, up + .02), (0, up + .02)], "gold", 12)
        tube(part, x + a, y, [(.03, up + .02), (.03, up + .2), (0, up + .2)], "wax", 12)
        for size, row, dy in ((1, "fire", 0), (.58, "flame", -.02)):
            sheet(fire, [(x + a + size * .045 * p, up + .22 + size * .15 * q) for p, q in ((0, 0), (.8, .18), (.85, .42), (.35, .75), (0, 1.1), (-.35, .7), (-.85, .38), (-.7, .15))], y - .04 + dy, row)
    emit(part, "Candle", 1.3, False); emit(fire, "Flame", 0, False, GLOW)


def fireplace(x):
    y, part, fire = BACK, Part(), Part(); w = 1.15
    sheet(part, arch(x, 0, 1.12, w * 1.0, point=.5), y - .29, "soot")
    band(part, [(x - w / 2 - .34, 0), (x - w / 2 - .34, 1.5), (x - .3, 1.5), (x, 1.5), (x + .3, 1.5), (x + w / 2 + .34, 1.5), (x + w / 2 + .34, 0)],
         [(x - w / 2, 0), (x - w / 2, .84), (x - .3, 1.09), (x, 1.12), (x + .3, 1.09), (x + w / 2, .84), (x + w / 2, 0)], y - .42, y, "wall2")
    part.box((x - w / 2 - .46, y - .56, 1.5), (x + w / 2 + .46, y, 1.64), 0, "pillar", .015)
    part.box((x - w / 2 - .4, y - .62, 0), (x + w / 2 + .4, y - .3, .07), 0, "wall0", .015)
    for k, (dx, z) in enumerate(((-.16, .1), (.17, .1), (0, .22))): part.box((x + dx - .3, y - .5, z), (x + dx + .3, y - .38, z + .12), 0, "wood", .03)
    for size, row, dy in ((1, "fire", 0), (.6, "flame", -.01)):
        for dx, tall in ((-.24, .42), (.02, .62), (.25, .38)):
            sheet(fire, [(x + dx + .17 * size * p, .27 + tall * size * q) for p, q in ((-.6, 0), (.6, 0), (1, .3), (.55, .62), (.12, 1.05), (-.35, .66), (-1, .3))], y - .43 + dy, row)
    emit(part, "Fireplace", 1.3, False); emit(fire, "Fire", 0, False, GLOW)
    shield = Part(); z = 2.03
    sheet(shield, [(x - .27, z + .27), (x - .26, z - .05), (x - .16, z - .24), (x, z - .36), (x + .16, z - .24), (x + .26, z - .05), (x + .27, z + .27)], y - .06, "cloth")
    crest(shield, x, z, .24, y - .07); emit(shield, "Shield", 0, False)
    edge = Part(); sheet(edge, [(x - .33, z + .33), (x - .32, z - .07), (x - .2, z - .29), (x, z - .43), (x + .2, z - .29), (x + .32, z - .07), (x + .33, z + .33)], y - .045, "gold"); emit(edge, "ShieldEdge", 0, False)
    edge = Part(); sheet(edge, [(x - .355, z + .355), (x - .345, z - .08), (x - .215, z - .31), (x, z - .46), (x + .215, z - .31), (x + .345, z - .08), (x + .355, z + .355)], y - .035, "ink"); emit(edge, "ShieldInk", 0, False)


if KIND in "AB":
    carpet(.55, 1.7, NEAR, BACK - .02)
    for x in (-1.15, 2.25, 4.45) if KIND == "A" else (-1.15, 2.25, 4.45): pillar(x, BACK - .28, .2)
    pillar(-4.4, BACK - .28, .2)
    base = Part(); base.box((-HALF, BACK - .07, 0), (HALF, BACK, .16), 0, "pillar", .01); emit(base, "Skirting", 1.3, False)
    if KIND == "A":
        window(.55, .75, 2.2, 1.0); window(-2.7, .75, 2.2, 1.0)
        banner(3.35, 1.0, .6, TOP); banner(-.5, .62, .95, TOP); banner(1.62, .62, .95, TOP)
        candles(2.25, BACK - 1.0, .68); candles(-1.15, BACK - 1.0, .68)
    else:
        window(3.35, .6, 2.25, 1.2); window(-2.7, .6, 2.25, 1.2)
        banner(.55, 1.25, .45, TOP)
        candles(2.25, BACK - .95, .68); candles(-1.15, BACK - .95, .68)
else:
    for x in (-3.9, -1.3, 1.02, 4.5):
        p = Part(); p.box((x - .13, BACK - .16, 0), (x + .13, BACK, TOP), 2, "pillar", .015); emit(p, "Post", 1.3, False)
    # 참나무 판벽
    p = Part(); p.box((-HALF, BACK - .06, 0), (HALF, BACK, .98), 0, "wood", .01); p.box((-HALF, BACK - .13, .98), (HALF, BACK, 1.07), 0, "pillar", .01)
    for x in np.arange(-HALF + .3, HALF - .3, .62): p.box((x, BACK - .085, .17), (x + .46, BACK - .05, .85), 2, "pillar", .012)
    emit(p, "Panels", 1.3, False)
    fireplace(2.75); window(-.14, 1.2, 2.2, 1.1); window(-2.6, 1.2, 2.2, 1.1)
    candles(1.35, BACK - .9, .72); candles(4.15, BACK - .9, .72)

# ---------- 화면 위쪽: 평소에는 안 보이고, 영주에게 다가가는 카메라(대화)에서만 보인다 ----------
if KIND == "A":
    HIGH = TOP + .38 * 3
    blocks("WallBack", lambda a, z, b: (a, BACK + b, z), -HALF, HALF, TOP, HIGH, .38, .95, (0, -1, 0))
    blocks("WallLeft", lambda a, z, b: (-HALF - b, a, z), NEAR, BACK, TOP, HIGH, .38, .95, (1, 0, 0))
    blocks("WallRight", lambda a, z, b: (HALF + b, a, z), NEAR, BACK, TOP, HIGH, .38, .95, (-1, 0, 0))
    p = Part(); p.box((-HALF, BACK - .56, TOP - .02), (HALF, BACK, TOP + .16), 0, "pillar", .015); emit(p, "Cornice", 1.3, False)      # 기둥과 깃발의 윗끝을 가리는 돌림띠

# ---------- 의자: 마녀 뒤에, 마녀와 같은 쪽을 본다 ----------
LEAN[0] = None


def chair(kind):
    body, velvet = Part(), Part(); w, z0, z1 = 1.16, .1, 2.12
    if kind == "royal":        # 금테에 둥근 윗머리, 가운데 왕관 장식
        outer, inner = arch(0, z0, z1, w, 16, .55), arch(0, z0 + .1, z1 - .1, w - .2, 16, .55)
        band(body, outer, inner, 0, .12, "frame"); sheet(velvet, inner, .03, "seat")
        for x in (-w / 2 + .03, w / 2 - .03): ball(body, x, .05, z1 - .2, .075, "frame")
        for x, h in ((-.13, .1), (0, .17), (.13, .1)): tube(body, x, .05, [(.05, z1 - .03), (.035, z1 + h * .6), (.0, z1 + h)], "frame", 10); ball(body, x, .05, z1 + h, .032, "frame")
    elif kind == "wing":       # 양옆이 앞으로 감싸는 푹신한 등받이
        outer, inner = arch(0, z0, z1, w, 16, .8), arch(0, z0 + .06, z1 - .06, w - .12, 16, .8)
        band(body, outer, inner, 0, .16, "frame"); sheet(velvet, inner, .02, "seat")
        for s in (-1, 1):
            side = Part(); x0, x1 = sorted((s * (w / 2 - .02), s * (w / 2 + .11)))
            velvet.box((x0, -.4, z0), (x1, .08, 1.62), 2, "seat", .05)
            ball(body, s * (w / 2 + .045), -.16, 1.68, .06, "frame")
    else:                      # 짙은 나무를 깎은 네모난 등받이, 뾰족한 기둥 머리
        for s in (-1, 1):
            x0, x1 = sorted((s * w / 2, s * (w / 2 - .13))); body.box((x0, 0, z0), (x1, .13, z1 - .08), 2, "frame", .015)
            tube(body, s * (w / 2 - .065), .065, [(.085, z1 - .08), (.085, z1 - .04), (.05, z1), (.075, z1 + .06), (0, z1 + .2)], "gold", 12)
        body.box((-w / 2, -.005, z1 - .4), (w / 2, .12, z1 - .2), 0, "frame", .015)
        top = [(-w / 2 + .13, z1 - .2), (-.3, z1 - .08), (0, z1 + .02), (.3, z1 - .08), (w / 2 - .13, z1 - .2)]
        sheet(body, top, .02, "frame"); band(body, top, [(x * .86, z1 - .2 + (z - z1 + .2) * .5) for x, z in top], 0, .1, "gold")
        sheet(velvet, [(-w / 2 + .13, z0), (w / 2 - .13, z0), (w / 2 - .13, z1 - .4), (-w / 2 + .13, z1 - .4)], .04, "seat")
    dots = Part()
    for j, z in enumerate(np.arange(.7, z1 - .3, .24)):
        for x in (-.39, -.13, .13, .39) if j % 2 else (-.45, -.26, 0, .26, .45):
            if abs(x) < w / 2 - .14: ball(dots, x, .02, z, .02, "gold")
    for s in (-1, 1):          # 팔걸이와 앉는 자리
        x0, x1 = sorted((s * (w / 2 + .02), s * (w / 2 - .12))); body.box((x0, -.75, .86), (x1, .02, .95), 1, "frame", .03); body.box((x0 + .02, -.72, .1), (x1 - .02, -.6, .86), 2, "frame", .02)
    velvet.box((-w / 2 + .1, -.72, .36), (w / 2 - .1, .0, .56), 0, "seat", .05)
    spot = (-2.17, 5.12, .1925, math.radians(15))
    for p, n, line in ((body, "Chair", 1.6), (velvet, "ChairVelvet", 1.3), (dots, "ChairDots", 0)): emit(p, n, line, True, None, False, spot)


chair(STYLE["chair"])
exec(src[src.index("# ---- 마녀 (앉은 모습) ----"):])
shoot(f"{OUT}/raw_{KIND}.png", GAME)
CLOSE2 = ((-1.75, .9, 1.9), (-.06, .985, -.1), 30, 0)
shoot(f"{OUT}/close_{KIND}.png", CLOSE2, size=(960, 960))
print("DONE", KIND)

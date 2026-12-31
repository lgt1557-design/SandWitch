# 영주 구스토의 후보 셋 (2026-12-31). 간단한 덩어리 모형이다. 숲 마녀(Char_Witch.fbx)의 뼈대에 그대로 얹어서 앉기, 받아먹기 같은 동작이 맞는지까지 본다
# 자리: 마녀의 T자세 좌표 그대로. x = 인물의 왼쪽, -y = 앞, z = 높이. VARCO는 쓰지 않는다
# view.py가 base2.py(셰이더 흉내, soup, tris, fbx)를 먼저 읽은 다음 이 파일을 exec 한다
from mathutils.bvhtree import BVHTree
from mathutils.geometry import delaunay_2d_cdt
TAU = math.pi*2; MX = 'mixamorig:'
hx = lambda h: tuple(int(h[i:i+2], 16)/255 for i in (0, 2, 4))
INK_, GOLD, GOLDS, CREAM, CREAMS = '1C130E', 'E3B64A', 'B4842C', 'F4EFE0', 'D3CBC0'
MATS = {}
def paint(c, s=None):      # 밝은 색과 그늘 색. s가 없으면 빛을 받지 않는 색
    k = (c, s)
    if k not in MATS:
        if s is None: MATS[k] = flat('F_'+c, hx(c))
        else: r = [min(1, b/max(a, 1e-4)) for a, b in zip(lin(hx(c)), lin(hx(s)))]; MATS[k] = toon('T_'+c+s, base=hx(c), shade=tuple(q*12.92 if q <= .0031308 else 1.055*q**(1/2.4)-.055 for q in r), edge=.12, shadow=0)
    return MATS[k]
def interp(t, K):      # K = [(자리, 값...)]을 매끈하게 잇는다. 점마다 기울기가 이어져 그늘이 울퉁불퉁하지 않다
    if t <= K[0][0]: return list(K[0][1:])
    slope = lambda i, c: 0 if (K[i][c]-K[i-1][c])*(K[i+1][c]-K[i][c]) <= 0 else 2/((K[i][0]-K[i-1][0])/(K[i][c]-K[i-1][c])+(K[i+1][0]-K[i][0])/(K[i+1][c]-K[i][c]))
    for i in range(len(K)-1):
        a, b = K[i], K[i+1]
        if t <= b[0]:
            h = b[0]-a[0]; u = (t-a[0])/h; out = []
            for c in range(1, len(a)):
                d = (b[c]-a[c])/h; m0 = slope(i, c) if i else d*1.5; m1 = slope(i+1, c) if i+2 < len(K) else d*1.5
                out.append((2*u**3-3*u*u+1)*a[c]+(u**3-2*u*u+u)*h*m0+(3*u*u-2*u**3)*b[c]+(u**3-u*u)*h*m1)
            return out
    return list(K[-1][1:])
def spline(P, n=8):
    P = [np.array(p, float) for p in P]; out = []
    for i in range(len(P)-1):
        a, b, c, d = P[max(i-1, 0)], P[i], P[i+1], P[min(i+2, len(P)-1)]
        for j in range(n): t = j/n; out.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return np.array(out+[P[-1]])

# ---------- 뼈 무게 ----------
def by_height(p):
    K = [('Hips', .48), ('Spine', .56), ('Spine1', .625), ('Spine2', .69)]; z = p[2]
    if z <= K[0][1]: return {'Hips': 1}
    for (a, x), (b, y) in zip(K, K[1:]):
        if z < y: t = (z-x)/(y-x); return {a: 1-t, b: t}
    return {'Spine2': 1}
def skirted(p):      # 엉덩이 아래의 옷자락은 허벅지를 따라간다
    if p[2] > .47: return by_height(p)
    t = min(1, (.47-p[2])/.07); l = max(0, min(1, .5+p[0]/.10)); return {'Hips': 1-t, 'LeftUpLeg': t*l, 'RightUpLeg': t*(1-l)}
def limb(names, cuts, axis, soft=.022):      # 팔다리: 관절 둘레에서 섞는다
    def w(p):
        d = abs(p[0]) if axis == 0 else -p[2]; out = {names[0]: 1.}
        for n, c in zip(names[1:], cuts): t = max(0, min(1, (d-c)/(2*soft)+.5)); out = {k: v*(1-t) for k, v in out.items()}; out[n] = t
        return out
    return w

class Lord:
    def __init__(s): s.parts = []; s.shift = 0
    def add(s, v, f, col, bone, ink=1.8):
        s.parts.append(dict(v=np.array(v, float), f=[tuple(q) for q in f], col=col, bone=bone if callable(bone) else (lambda p, b=bone: {b: 1}), ink=ink)); return s.parts[-1]
    def rings(s, R, col, bone, ink=1.8, caps=True):      # 고리를 차례로 잇는다
        n = len(R[0]); v = [p for r in R for p in r]; f = [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(len(R)-1) for i in range(n)]
        if caps:
            for j, way in ((0, -1), (len(R)-1, 1)):
                c = len(v); v.append(np.mean(R[j], axis=0)); f += [(j*n+i, j*n+(i+1) % n, c)[::way] for i in range(n)]
        q = s.add(v, f, col, bone, ink); s.out(q); return q
    def out(s, q):      # 면을 바깥으로
        bm = bmesh.new(); vs = [bm.verts.new(p) for p in q['v']]
        for f in q['f']: bm.faces.new([vs[i] for i in f])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.verts.index_update(); q['f'] = [tuple(v.index for v in f.verts) for f in bm.faces]; bm.free()
    def loft(s, prof, col, bone, ink=1.8, m=24, n=48, e=2.0, x=.002, a0=0, a1=TAU):      # prof = [(높이, 가로 반지름, 앞뒤 반지름, 앞뒤 자리)]
        z0, z1 = prof[0][0], prof[-1][0]; R = []; sg = lambda c: math.copysign(abs(c)**(2/e), c)
        for j in range(m+1):
            z = z0+(z1-z0)*j/m; rx, ry, cy = interp(z, prof); R.append([np.array((x+rx*sg(math.cos(TAU*i/n)), cy+ry*sg(math.sin(TAU*i/n)), z)) for i in range(n)])
        return s.rings(R, col, bone, ink)
    def ball(s, c, r, col, bone, ink=1.8, turn=None):
        R = []; T = turn or Matrix(); 
        for j in range(1, 14): a = math.pi*j/14; R.append([np.array(Vector(c)+T.to_3x3() @ Vector((r[0]*math.sin(a)*math.cos(TAU*i/24), r[1]*math.sin(a)*math.sin(TAU*i/24), -r[2]*math.cos(a)))) for i in range(24)])
        return s.rings(R, col, bone, ink)
    def sweep(s, P, W, col, bone, ink=1.8, side=(0, 0, 1), n=16, k=8):      # 길 P를 따라가는 굵기 W = [(side 쪽, 그 옆쪽)]
        Q = spline(P, k); WW = spline([(*w, 0) for w in W], k); R = []
        for i, p in enumerate(Q):
            t = Q[min(i+1, len(Q)-1)]-Q[max(i-1, 0)]; t /= np.linalg.norm(t); a = np.array(side, float); a -= t*(a@t); a /= np.linalg.norm(a); b = np.cross(t, a)
            R.append([p+a*max(WW[i][0], 2e-4)*math.cos(TAU*j/n)+b*max(WW[i][1], 2e-4)*math.sin(TAU*j/n) for j in range(n)])
        return s.rings(R, col, bone, ink)
    # ---- 겉면에 붙이는 납작한 모양: 앞에서 본 (x, z) 테두리를 겉면에 비춘다
    def decal(s, on, pts, col, up=.0012, edge=0, step=.007, back=False, base=None):
        if edge: s.decal(on, grow(pts, edge), (INK_, None), up*.6 if up < .003 else up-.0006, 0, step, back)
        n_ = lambda a, b: max(1, math.ceil(math.dist(a, b)/step)); pts = [tuple(np.array(a)+(np.array(b)-np.array(a))*i/n_(a, b)) for a, b in zip(pts, list(pts[1:])+[pts[0]]) for i in range(n_(a, b))]      # 긴 변은 나눠야 겉면을 따라 휜다
        on = on if isinstance(on, list) else [on]; key = id(on[0]), len(on)
        trees = [(BVHTree.FromPolygons([Vector(p) for p in q['v']], q['f']), q) for q in on]; P = [Vector(p) for p in pts]; xs, zs = zip(*pts)
        inner = [Vector((x, z)) for x in np.arange(min(xs)+step/2, max(xs), step) for z in np.arange(min(zs)+step/2, max(zs), step) if inside2(pts, x, z)]
        v2, _, f, *_ = delaunay_2d_cdt(P+inner, [], [tuple(range(len(P)))], 1, 1e-6); v = []; way = 1 if back else -1
        for p in v2:
            best = None
            for t, _q in trees:
                h = t.ray_cast(Vector((p.x, way*1., p.y)), Vector((0, -way, 0)))
                if h[0] is not None and (best is None or h[0].y*way > best.y*way): best = h[0]
            if best is None: best = min((t.find_nearest(Vector((p.x, way*.3, p.y)))[0] for t, _q in trees), key=lambda h: -h.y*way)
            v.append((p.x, best.y+way*up, p.y))
        q = s.add(v, f, col, on[0]['bone'], 0); q['face'] = way
        for i, g in enumerate(q['f']):
            a, b, c = (q['v'][g[k]] for k in (0, 1, 2))
            if np.cross(b-a, c-a)[1]*way < 0: q['f'][i] = g[::-1]
        return q
    def stroke(s, on, P, w, col=(INK_, None), up=.0016, both=False, back=False):      # 양 끝이 가는 펜 선. both면 끝까지 같은 굵기
        Q = spline(P, 6); L, R = [], []
        for i, p in enumerate(Q): t = Q[min(i+1, len(Q)-1)]-Q[max(i-1, 0)]; t = t/np.linalg.norm(t); h = w*(1 if both else max(.06, math.sin(math.pi*i/(len(Q)-1))**.7)); L.append((p[0]-t[1]*h, p[1]+t[0]*h)); R.append((p[0]+t[1]*h, p[1]-t[0]*h))
        return s.decal(on, L+R[::-1], col, up, 0, .02, back)
def inside2(P, x, z):
    k = False
    for (a, b), (c, d) in zip(P, P[1:]+P[:1]):
        if (b > z) != (d > z) and x < (c-a)*(z-b)/(d-b)+a: k = not k
    return k
def grow(P, w):
    P = [np.array(p, float) for p in P]; area = sum(a[0]*b[1]-a[1]*b[0] for a, b in zip(P, P[1:]+P[:1])); out = []
    for i, p in enumerate(P):
        a, b = p-P[i-1], P[(i+1) % len(P)]-p; m = [np.array((q[1], -q[0]))/max(np.linalg.norm(q), 1e-9) for q in (a, b)]; d = m[0]+m[1]; d = d/max(np.linalg.norm(d), .7)**2*1.0; d *= 2/max(1, np.linalg.norm(d)*1.0) if np.linalg.norm(d) > 2 else 1; out.append(tuple(p+d*w*(1 if area > 0 else -1)))
    return out
oval = lambda x, z, a, b, turn=0, n=26: [(x+a*math.cos(t)*math.cos(turn)-b*math.sin(t)*math.sin(turn), z+a*math.cos(t)*math.sin(turn)+b*math.sin(t)*math.cos(turn)) for t in (TAU*i/n for i in range(n))]
mirror = lambda P: [(.004-x, z) for x, z in P][::-1]

# ---------- 셋이 함께 쓰는 몸 ----------
def pig(s, skin, snout, eye='4A2C1A', lids=0, brow=('6B4226', .012, .0), smile=.018, ears='up', mouth=1.):
    s.skin = skin
    s.head = s.loft([(.738, .030, .030, -.030), (.748, .066, .060, -.034), (.775, .096, .086, -.036), (.810, .108, .096, -.036), (.850, .104, .094, -.032), (.890, .088, .082, -.028), (.918, .058, .056, -.026), (.932, .020, .020, -.026)], skin, 'Head', m=36)
    s.loft([(.690, .044, .042, -.018), (.755, .042, .040, -.024)], skin, 'Neck', m=6)
    # 코: 짧게 둔다. 입에 닿는 샌드위치의 자리가 마녀와 같다
    R = []
    for y, k in ((-.105, .92), (-.140, 1.), (-.149, .96), (-.1525, .84)): R.append([np.array((.002+.036*k*math.copysign(abs(math.cos(a))**.85, math.cos(a)), y, .803+.0255*k*math.copysign(abs(math.sin(a))**.85, math.sin(a)))) for a in (TAU*i/32 for i in range(32))])
    s.nose = s.rings(R, snout, 'Head', 1.6)
    for d in (-1, 1): s.decal(s.nose, oval(.002+d*.0130, .804, .0052, .0088, -d*.18), ('8E4A4A', None), .0010)
    for d in (-1, 1):
        P = lambda pts: pts if d > 0 else mirror(pts)
        cx, cz = .050, .853
        s.decal(s.head, P(oval(.078, .815, .017, .010)), ('F08F86', skin[1]) if skin[0] != 'C98A6B' else ('D9705C', skin[1]), .0008)
        s.decal(s.head, P(oval(cx, cz, .0205, .0255-.004*lids)), ('FFFFFF', None), .0014, .0018)
        s.decal(s.head, P(oval(cx-.0030, cz-.002, .0132, .0195-.003*lids)), (eye, None), .0021); s.decal(s.head, P(oval(cx-.0030, cz-.004, .0066, .0100)), (INK_, None), .0026)
        s.decal(s.head, oval((cx if d > 0 else .004-cx)-.0062, cz+.0070, .0048, .0058), ('FFFFFF', None), .0031)
        up = cz+.0255-.004*lids
        s.stroke(s.head, P([(cx-.0215, cz+.006), (cx-.012, up-.001), (cx+.004, up+.0010), (cx+.019, cz+.013), (cx+.0275, cz+.0085)]), .0030, up=.0034)
        s.stroke(s.head, P([(cx-.018, up+.012+brow[2]), (cx+.002, up+.012+brow[1]), (cx+.021, up+.010)]), .0034, (brow[0], None), .0024)
    # 웃는 입: 코 아래로 넓게
    s.stroke(s.head, [(.002+q*mouth, z) for q, z in ((-.045, .779+smile*.35*mouth), (-.032, .770), (0, .7625), (.032, .770), (.045, .779+smile*.35*mouth))], .0021, up=.0022); s.decal(s.head, [(-.020, .7665), (.002, .7630), (.024, .7665), (.015, .7565), (.002, .7535), (-.011, .7565)], ('A8433F', None), .0016)
    if ears:
        for d in (-1, 1):
            q = lambda x, y, z: (.002+d*x, y, z)
            if ears == 'up': P, W = [q(.056, -.020, .900), q(.078, -.022, .942), q(.098, -.038, .962), q(.112, -.060, .948)], [(.034, .012), (.033, .011), (.021, .008), (.002, .002)]
            elif ears == 'low': P, W = [q(.078, -.018, .888), q(.112, -.024, .912), q(.140, -.036, .890), q(.150, -.050, .850)], [(.028, .012), (.034, .011), (.027, .009), (.003, .003)]
            else: P, W = [q(.074, -.018, .892), q(.108, -.020, .914), q(.135, -.030, .912), q(.156, -.046, .895)], [(.026, .011), (.027, .010), (.018, .007), (.002, .002)]
            side = (d*.75, -.1, -.55) if ears == 'up' else (0, -.25, 1); e = s.sweep(P, W, skin, 'Head', 1.6, side)
            In = [np.array(p)+np.array((0, -.0065, -.001)) for p in P[:3]]; In.append(np.array(P[2])*.35+np.array(P[3])*.65+np.array((0, -.004, 0))); s.sweep(In, [(w[0]*.60, w[1]*.85) for w in W], snout, 'Head', 0, side)
def torso(s, col, hem=.33, e=2.15, line=True):
    global BODY; BODY = [(hem, .118, .104, -.016), (.44, .112, .102, -.018), (.52, .117, .112, -.024), (.58, .114, .110, -.024), (.64, .101, .090, -.020), (.690, .086, .066, -.017), (.716, .060, .050, -.016), (.730, .044, .040, -.018)]; s.body = s.loft(BODY, col, skirted, m=40, e=e); return s.body
def belt(s, z, col, buckle=None):
    K = [(z-.012, *[a+b for a, b in zip(interp(z-.012, BODY), (.0035, .0035, 0))]), (z, *[a+b for a, b in zip(interp(z, BODY), (.0055, .0055, 0))]), (z+.012, *[a+b for a, b in zip(interp(z+.012, BODY), (.0035, .0035, 0))])]; s.loft(K, col, skirted, 1.5, 6, e=2.15)
    if buckle: y = -interp(z, BODY)[1]+interp(z, BODY)[2]-.006; s.ball((.002, y, z), (.021, .006, .017), (GOLD, GOLDS), by_height, 1.4); s.ball((.002, y-.004, z), (.012, .005, .009), buckle, by_height, 0)
def arms(s, col, cuff, r=(.040, .042, .036, .030), end=.335, cuffr=.036):
    s.sleeve = {}
    for d in (-1, 1):
        L = 'Left' if d > 0 else 'Right'; q = lambda x, z, y=-.016: (.002+d*x, y, z); w = limb([L+'Shoulder', L+'Arm', L+'ForeArm', L+'Hand'], [.062, .198, .346], 0)
        s.sleeve[d] = s.sweep([q(.050, .688), q(.105, .691), q(.198, .687), q(.270, .685), q(end, .683)], [(r[0]*.9, r[0]*.9), (r[0], r[0]), (r[1], r[1]), (r[2], r[2]), (r[3], r[3])], col, w, side=(0, 0, 1), n=22)
        if cuff: s.sweep([q(end-.030, .683), q(end-.010, .683), q(end+.008, .683), q(end+.016, .683)], [(cuffr*.92, cuffr*.92), (cuffr, cuffr), (cuffr, cuffr), (cuffr*.86, cuffr*.86)], cuff, w, n=22)
        s.ball(q(.372, .682), (.034, .022, .021), s.skin, L+'Hand', 1.5)
        for f, rr in (('Thumb', .0092), ('Index', .0098), ('Middle', .0104), ('Pinky', .0095)):
            H = [np.array(RIG[MX+L+'Hand'+f+str(i)][0]) for i in (1, 2, 3)]; tip = np.array(RIG[MX+L+'Hand'+f+'3'][1]); P = [H[0]*1.35-H[1]*.35, *H, tip]; J = [L+'Hand'+f+str(i) for i in (1, 2, 3)]; cut = [abs(H[1][0]), abs(H[2][0])]
            s.sweep(P, [(rr, rr)]*4+[(rr*.72, rr*.72)], s.skin, limb(J, cut, 0, .004), 1.3, n=12, k=4)
def legs(s, pants, boot, r=.050):
    for d in (-1, 1):
        L = 'Left' if d > 0 else 'Right'; a, b, c, e = (np.array(RIG[MX+L+n][0]) for n in ('UpLeg', 'Leg', 'Foot', 'ToeBase')); w = limb([L+'UpLeg', L+'Leg', L+'Foot'], [-b[2], -c[2]], 2)
        s.sweep([a+np.array((0, 0, .01)), (a+b)/2, b, (b*.45+c*.55), c], [(r*1.05,)*2, (r,)*2, (r*.86,)*2, (r*.80,)*2, (r*.74,)*2], pants, w, side=(1, 0, 0), n=20)
        s.sweep([b*.55+c*.45, b*.3+c*.7, c+np.array((0, .002, .0)), c+np.array((d*.001, -.004, -.045))], [(r*.98,)*2, (r*.90,)*2, (r*.84,)*2, (r*.80,)*2], boot, w, side=(1, 0, 0), n=20)
        s.ball((c[0]+d*.006, c[1]-.032, c[2]-.066), (.038, .064, .030), boot, L+'Foot')
def crest(s, on, x, z, k, up, col=(GOLD, GOLDS)):      # 방의 깃발과 같은 영주의 문장: 엇갈린 숟가락과 포크
    for way in (-1, 1):
        c, n = math.cos(.62*way), math.sin(.62*way); put = lambda P: [(x+(a*c+b*n)*k, z+(-a*n+b*c)*k) for a, b in P]
        S = [put([(-.06, -1), (.06, -1), (.06, .32), (-.06, .32)])]
        if way < 0: S.append(put(oval(0, .58, .25, .37)))
        else: S += [put([(-.23, .28), (.23, .28), (.23, .5), (-.23, .5)])]+[put([(a, .46), (a+.11, .46), (a+.10, .98), (a+.01, .98)]) for a in (-.23, -.055, .12)]
        for i, P in enumerate(S): s.decal(on, P, col, up+.0004*(i > 0)+.0008*(way > 0), 0, .02)

# ---------- 후보 ----------
def make_A():      # 초록 벨벳과 흰 털깃, 작은 금관: 넉넉하고 당당한 영주
    s = Lord(); G, G2 = ('3F7F57', '29573D'), ('2B5C41', '1B3E2D'); pig(s, ('F6BFAE', 'DD9384'), ('EFA093', 'D07F75'), brow=('8A5230', .012, .001)); torso(s, G); arms(s, G, (CREAM, CREAMS), cuffr=.040); legs(s, G2, ('6B4226', '4A2C18'))
    s.decal(s.body, [(-.014, .36), (.018, .36), (.018, .70), (-.014, .70)], (GOLD, GOLDS), .0016, .0014)
    for z in (.45, .50, .55, .60): s.ball((.002, interp(z, [(.44, -.120), (.52, -.136), (.58, -.134), (.64, -.110)])[0]-.003, z), (.0078, .005, .0078), (CREAM, CREAMS), by_height, 1.2)
    belt(s, .485, ('6B4226', '4A2C18'), ('6B4226', '4A2C18'))
    # 털깃: 어깨를 덮는 둥근 망토와 까만 털 무늬
    rag = 48; R = []
    for z, rx, ry, cy in ((.752, .050, .046, -.024), (.756, .066, .060, -.024), (.742, .086, .078, -.022), (.715, .116, .096, -.020), (.680, .140, .112, -.020), (.650, .153, .121, -.021), (.632, .150, .119, -.021), (.628, .140, .110, -.021)):
        low = max(0, min(1, (.70-z)/.06)); R.append([np.array((.002+(rx+.004*low*math.sin(9*a))*math.cos(a), cy+(ry+.004*low*math.sin(9*a))*math.sin(a), z+.005*low*math.sin(9*a+1))) for a in (TAU*i/96 for i in range(96))])
    fur = s.rings(R, (CREAM, CREAMS), lambda p: ({'Spine2': 1} if abs(p[0]) < .06 else {'Spine2': 1-min(.40, (abs(p[0])-.06)*5), ('Left' if p[0] > 0 else 'Right')+'Arm': min(.40, (abs(p[0])-.06)*5)}), 1.8, False)
    for x, z in ((-.105, .680), (-.075, .655), (-.050, .690), (-.028, .656), (.030, .660), (.054, .692), (.080, .655), (.108, .682)): s.decal(fur, [(x-.0045, z+.010), (x+.0045, z+.010), (x+.0030, z-.004), (x, z-.013), (x-.0030, z-.004)], ('3A2A22', None), .0016)
    s.ball((.002, -.123, .700), (.017, .010, .017), (GOLD, GOLDS), 'Spine2', 1.5); s.ball((.002, -.131, .700), (.0095, .007, .0095), ('C8383C', '8E2530'), 'Spine2', 0)
    crown(s, (.002, -.030, .918), .052, .040, 5, 7); return s
def crown(s, c, r, h, tips, tilt, thin=.004):
    n = tips*8; T = Matrix.Translation(c) @ Matrix.Rotation(math.radians(tilt), 4, 'Y') @ Matrix.Rotation(math.radians(-6), 4, 'X'); R = []; top = lambda a: h*(.52+.48*abs(1-2*(((a+math.pi/2)/TAU*tips) % 1)))
    for rr, z in ((r, 0), (r*1.05, .4), (r*1.10, 1), (r*1.10-thin, 1), (r-thin, 0), (r, 0)): R.append([np.array(T @ Vector((rr*math.cos(a), rr*math.sin(a), z*top(a)))) for a in (TAU*i/n-math.pi/2 for i in range(n))])
    s.rings(R, (GOLD, GOLDS), 'Head', 1.6, False)
    for k in range(tips): a = TAU*k/tips-math.pi/2; s.ball(T @ Vector((r*1.10*math.cos(a), r*1.10*math.sin(a), h+.004)), (.0068,)*3, (GOLD, GOLDS), 'Head', 1.2)
def make_B():      # 파란 코트, 레이스 목장식, 깃털 달린 모자, 외알 안경: 까다로운 미식가
    s = Lord(); N, N2 = ('3E63A0', '294473'), ('2C3F66', '1D2A48'); pig(s, ('FBD9C4', 'E3A98F'), ('F2B3A0', 'D58F80'), lids=1, brow=('A9793E', .013, -.004), smile=-.012, mouth=.62, ears='side'); torso(s, N, hem=.27); arms(s, N, (CREAM, CREAMS), r=(.038, .036, .032, .028), end=.318, cuffr=.042); legs(s, (CREAM, CREAMS), ('3A2A22', '231813'), .046)
    b = s.body; s.decal(b, [(-.030, .30), (.034, .30), (.040, .52), (.036, .70), (-.032, .70), (-.036, .52)], ('E9C98A', 'C29A58'), .0014, .0016)      # 조끼
    for d in (-1, 1):
        P = [(.036, .70), (.040, .52), (.034, .30), (.046, .30), (.052, .52), (.049, .70)]; s.decal(b, P if d > 0 else mirror(P), (GOLD, GOLDS), .0022, .0008)
        for z in (.46, .52, .58): s.ball((.002+d*.068, interp(z, [(.44, -.103), (.52, -.112), (.58, -.110)])[0], z), (.0080, .005, .0080), (GOLD, GOLDS), by_height, 1.2)
        s.decal(b, (lambda P: P if d > 0 else mirror(P))([(.034, .722), (.064, .706), (.082, .664), (.060, .630), (.040, .600)]), N2, .0032, .0016)      # 젖힌 깃
    for z, w, y in ((.640, .036, -.126), (.664, .032, -.118), (.688, .027, -.106)):      # 세 겹 레이스
        n = 40; R = []
        for k, (dz, g) in enumerate(((.022, .45), (.012, .8), (-.010, 1.), (-.012, .96))): R.append([np.array((.002+w*g*math.cos(a), y+.014-.017*g*(1+.10*math.cos(7*a+k*0))*max(0, -math.sin(a))+.010*max(0, math.sin(a)), z+dz+.0030*math.cos(9*a)*(k > 1))) for a in (TAU*i/n for i in range(n))])
        s.rings(R, (CREAM, CREAMS), 'Spine2', 1.4)
    s.loft([(.712, .052, .050, -.021), (.722, .054, .052, -.022), (.744, .050, .048, -.024)], (CREAM, CREAMS), 'Spine2', 1.4, 6); s.ball((.002, -.082, .727), (.013, .009, .011), ('3FA7A0', '27746F'), 'Spine2', 1.3)
    # 콧수염: 코 밑에서 양쪽으로 말려 올라간다
    for d in (-1, 1): s.sweep([(.002+d*.004, -.143, .7755), (.002+d*.026, -.142, .7700), (.002+d*.050, -.133, .7750), (.002+d*.066, -.124, .789), (.002+d*.062, -.126, .799)], [(.0052, .0040), (.0070, .0050), (.0055, .0040), (.0034, .0030), (.0012, .0012)], ('C08A48', '94632C'), 'Head', 1.3, n=10)
    # 외알 안경
    Q = [(.052+.0265*math.cos(a), -.1325+.42*abs(.0265*math.cos(a)+.052-.040)*(1 if math.cos(a) > -.4 else .3), .853+.0300*math.sin(a)) for a in (TAU*i/16 for i in range(17))]; s.sweep(Q, [(.0024, .0024)]*17, (GOLD, GOLDS), 'Head', .9, side=(0, 1, 0), n=8, k=2)
    s.sweep([(.078, -.108, .850), (.094, -.092, .800), (.086, -.090, .750), (.060, -.104, .700)], [(.0014, .0014)]*4, (GOLD, GOLDS), 'Head', .6, side=(1, 0, 0), n=6)
    # 모자: 납작하고 폭신한 벨벳 모자와 긴 깃털. 오른쪽으로 기울었다
    T = Matrix.Translation((.000, -.026, .908)) @ Matrix.Rotation(math.radians(-9), 4, 'Y') @ Matrix.Rotation(math.radians(-10), 4, 'X')
    def hat(prof, col, ink=1.8, wob=0):
        R = [[np.array(T @ Vector(((r+wob*g*math.cos(10*a))*math.cos(a), (r+wob*g*math.cos(10*a))*.93*math.sin(a), z))) for a in (TAU*i/60 for i in range(60))] for r, z, g in prof]; return s.rings(R, col, 'Head', ink)
    hat([(.086, -.008, 0), (.091, .002, 0), (.090, .016, 0), (.084, .019, 0)], (GOLD, GOLDS)); hat([(.080, .012, 0), (.104, .022, .6), (.119, .037, 1), (.115, .054, 1), (.090, .068, .7), (.050, .075, .3), (.012, .076, 0)], N, 1.8, .0035)
    f = [T @ Vector(q) for q in ((-.082, -.045, .020), (-.108, -.030, .064), (-.112, .010, .108), (-.066, .052, .138), (.010, .078, .128), (.055, .088, .098))]; pl = s.sweep(f, [(.006, .005), (.020, .007), (.030, .009), (.032, .009), (.022, .008), (.002, .002)], (CREAM, CREAMS), 'Head', 1.6, side=(-.75, -.1, .7)); s.sweep([np.array(q)+np.array((0, -.0095, -.0)) for q in f[:5]], [(.0022, .0030)]*4+[(.0006, .0008)], ('E9A93C', 'B4842C'), 'Head', 0, side=(-.75, -.1, .7), n=6); s.ball(T @ Vector((-.080, -.050, .016)), (.013, .010, .013), ('3FA7A0', '27746F'), 'Head', 1.4)
    return s
def make_C():      # 보라 옷에 큰 냅킨을 두른 젊은 영주: 먹을 준비가 된 밝은 사람
    s = Lord(); V, V2 = ('8458A6', '5E3B7B'), ('5B4A6E', '3E314D'); pig(s, ('EFA88F', 'CF7F6A'), ('F8C4AE', 'DE9A86'), brow=('7A3F22', .016, .006), smile=.034, ears='low'); torso(s, V); arms(s, (CREAM, CREAMS), (V[0], V[1]), r=(.034, .032, .030, .027), cuffr=.034); legs(s, V2, ('8A5A38', '5F3B22'))
    for d in (-1, 1):      # 부푼 소매와 금빛 띠
        L = 'Left' if d > 0 else 'Right'; q = lambda x, z: (.002+d*x, -.016, z); w = limb([L+'Shoulder', L+'Arm'], [.062], 0)
        p = s.sweep([q(.046, .690), q(.066, .692), q(.105, .692), q(.150, .690), q(.172, .689)], [(.030, .030), (.049, .049), (.058, .056), (.049, .049), (.034, .034)], V, w, n=30); s.sweep([q(.166, .689), q(.180, .689)], [(.039, .039), (.038, .038)], (GOLD, GOLDS), w, 1.4, n=22, k=3)
        for z in (.662, .690, .718): s.stroke(p, [(.002+d*.062, .690+(z-.690)*.70), (.002+d*.105, z), (.002+d*.158, .690+(z-.690)*.75)], .0062, (GOLD, GOLDS), .0016)
    belt(s, .462, (GOLD, GOLDS))
    # 냅킨: 가슴을 덮고 목 뒤에서 묶었다. 매듭의 두 끝이 어깨 위로 보인다
    N_ = [(-.046, .706), (-.024, .712), (.002, .714), (.028, .712), (.050, .706), (.076, .690), (.086, .640), (.080, .575), (.060, .520), (.034, .487), (.002, .474), (-.030, .487), (-.056, .520), (-.076, .575), (-.082, .640), (-.072, .690)]
    bib = [tuple(p) for p in spline(N_+[N_[0]], 4)[:-1]]; s.decal(s.body, bib, (CREAM, CREAMS), .0042, .0020); I_ = [((x-.002)*.86+.002, (z-.597)*.88+.595) for x, z in bib]; ring = I_+[I_[0]]
    s.decal(s.body, I_, (GOLD, GOLDS), .0050); s.decal(s.body, [((x-.002)*.955+.002, (z-.597)*.965+.597) for x, z in I_], (CREAM, CREAMS), .0056); crest(s, s.body, .002, .632, .036, .0064)
    s.loft([(.706, .056, .052, -.020), (.718, .060, .056, -.021), (.735, .055, .052, -.023), (.742, .046, .044, -.024)], (CREAM, CREAMS), 'Spine2', 1.6, 8)
    for d in (-1, 1): s.sweep([(.002+d*.022, .040, .728), (.002+d*.070, .044, .752), (.002+d*.116, .036, .782), (.002+d*.142, .030, .776)], [(.010, .009), (.023, .008), (.025, .007), (.003, .003)], (CREAM, CREAMS), 'Spine2', 1.6, side=(0, .2, 1))
    # 곱슬 앞머리와 가는 금테
    H = ('9A5228', '6E3718')
    for x, y, z, r in ((-.052, -.050, .922, .025), (-.018, -.066, .936, .029), (.022, -.068, .938, .031), (.056, -.050, .922, .025), (-.036, -.010, .938, .032), (.036, -.010, .940, .034), (.000, -.030, .952, .032), (.000, .030, .915, .045)): s.ball((x+.002, y, z), (r, r*.92, r*.88), H, 'Head', 1.6)
    s.sweep([(.010, -.080, .955), (.030, -.092, .975), (.048, -.086, .966), (.040, -.082, .955)], [(.010, .010), (.009, .009), (.006, .006), (.001, .001)], H, 'Head', 1.5, n=12)
    n = 48; R = [[np.array((.002+rr*1.0*math.cos(a), -.029+rr*.93*math.sin(a), .902+z+.012*max(0, -math.sin(a))**8)) for a in (TAU*i/n for i in range(n))] for rr, z in ((.090, -.004), (.0935, -.004), (.0925, .006), (.088, .006), (.090, -.004))]; s.rings(R, (GOLD, GOLDS), 'Head', 1.4, False); s.ball((.002, -.1165, .917), (.0085, .005, .0100), ('3FA7A0', '27746F'), 'Head', 1.3)
    return s
MAKE_ = dict(A=make_A, B=make_B, C=make_C)

# ---------- 뼈대에 얹기 ----------
HEAD_UP = 1.09      # 머리를 뼈대의 목에서 이만큼 키운다
def load_rig():      # 마녀의 뼈대와 동작, 마녀의 몸
    global ARM, WOBS, RIG
    WOBS = fbx(ART+'Characters/Witch/Char_Witch.fbx'); ARM = next(o for o in WOBS if o.type == 'ARMATURE'); ARM.animation_data_create(); RIG = {b.name: (tuple(ARM.matrix_world @ b.head_local), tuple(ARM.matrix_world @ b.tail_local)) for b in ARM.data.bones}
    for o in WOBS: o.hide_render = True
def act(name, frame):
    a = next(a for a in bpy.data.actions if a.name.split('|')[-1] == name and 'mixamorig:Hips' in str([f.data_path for f in a.layers[0].strips[0].channelbags[0].fcurves][:400])) if name else None; ARM.animation_data.action = a
    if a: ARM.animation_data.action_slot = a.slots[0]; sc.frame_set(frame)
    else: 
        for b in ARM.pose.bones: b.matrix_basis = Matrix()
    bpy.context.view_layer.update()
def turn_bone(name, deg, axis):
    b = ARM.pose.bones[MX+name]; h = b.matrix.translation.copy(); b.matrix = Matrix.Translation(h) @ Matrix.Rotation(math.radians(deg), 4, axis) @ Matrix.Translation(-h) @ b.matrix; bpy.context.view_layer.update()
def stand(open_=20):      # T자세에서 팔만 내린 서 있는 모습
    act(None, 1)
    for L, d in (('Left', 1), ('Right', -1)): turn_bone(L+'Arm', d*(90-open_), 'Y'); turn_bone(L+'ForeArm', -d*8, 'Y'); turn_bone(L+'ForeArm', -14, 'X')
def place_lord(s, tag, scale, at, turn=0, wide=1.0):
    """지금 자세로 굳혀서 놓는다"""
    P = {b.name.replace(MX, ''): np.array(ARM.matrix_world @ b.matrix @ b.bone.matrix_local.inverted() @ ARM.matrix_world.inverted()) for b in ARM.pose.bones}; c, q = math.cos(turn), math.sin(turn); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); names = []
    for i, p in enumerate(s.parts):
        v = p['v']; v = np.array((.002, -.024, .752))+(v-np.array((.002, -.024, .752)))*HEAD_UP if p['bone'](v[0]).get('Head') else v; hv = np.c_[v, np.ones(len(v))]; out = np.zeros_like(v)
        for k, x in enumerate(v):
            for b, w in p['bone'](x).items():
                if w: out[k] += w*(P[b] @ hv[k])[:3]
        T = np.array([(f[0], f[j], f[j+1]) for f in p['f'] for j in range(1, len(f)-1)]); a, b, d = (out[T[:, j]] for j in range(3)); fn = np.cross(b-a, d-a); vn = np.zeros_like(out)
        for j in range(3): np.add.at(vn, T[:, j], fn)
        vn /= np.maximum(np.linalg.norm(vn, axis=1), 1e-12)[:, None]; w = (out @ Z.T)*np.array([scale*wide, scale*wide, scale])+np.array(at)
        names.append(soup(f'G_{tag}_{i}', w[T.ravel()], (vn @ Z.T)[T.ravel()], None, paint(*p['col']), True, p['ink']).name)
    return names
def place_witch(tag, scale, at, turn=0, face='Normal'):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); W = ART+'Characters/Witch/'; mb = toon('WBody'+tag, W+'T_Witch_Color.png', edge=.12, shadow=0, shadetex=W+'T_Witch_Shade.png'); mf = toon('WFace'+tag, W+f'T_Witch_Face_{face}.png', shade=(.95, .77, .72), edge=.05, shadow=0); names = []; c, q = math.cos(turn), math.sin(turn); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]])
    o = next(o for o in WOBS if o.name.startswith('Char_Witch')); e = o.evaluated_get(dg); t = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); t.matrix_world = e.matrix_world; v, n, uv, mi = tris(t); bpy.data.objects.remove(t); v = v @ Z.T*scale+np.array(at); n = n @ Z.T
    for k, m in enumerate((mb, mf)):
        g = mi == k
        if g.any(): names.append(soup(f'W_{tag}_{k}', v[g], n[g], uv[g], m, True, 2).name)
    return names
def sandwich(at):      # 받아먹는 자리를 보는 임시 샌드위치. 지금 자세에서 이미 놓일 자리라 뼈를 따라가지 않는다
    s = Lord(); at = np.array(at)
    for z, r, c in ((.016, (.060, .026, .015), ('DE9A45', 'A9662A')), (.0, (.063, .029, .009), ('8FBF4A', '5E9B3A')), (-.010, (.060, .026, .013), ('DE9A45', 'A9662A'))): s.ball(at+np.array((0, 0, z)), r, c, 'Root')
    return s

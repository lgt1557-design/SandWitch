# 성안의 시장(축제 대결의 배경)을 게임용 FBX, 질감, 재질, 프리팹으로 뽑는다. 고른 시안은 festival.py의 'bg'와 상대의 조리대(정면, SPOT 4)
# 실행(저장소 맨 위에서): blender -b --factory-startup -P market.py -- <그림 폴더> [다른 폴더]      확인은 market_check.py
# 좌표는 kit.py와 같다: x = 화면 오른쪽, y = 카메라 앞, z = 높이 (m). 숲 카메라의 바로 아래 땅이 원점이다. Env_Market을 (-19.9, 0, -12.75)에 놓으면 숲의 카메라에 맞는다
import sys, os, re, uuid, shutil; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT, *R_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(OUT).replace('\\', '/')
exec(open(HERE_+'/kit.py', encoding='utf8').read()); U_ = {}; exec(open(HERE_+'/../unity_id.py', encoding='utf8').read(), U_); fid = U_['fid']
TO = os.path.abspath(R_[0] if R_ else ART+'Env/Market').replace('\\', '/'); os.makedirs(TO+'/Materials', exist_ok=True); rnd = random.Random(4); INK = np.array(hx(INK_))

# ---------- 돌과 단색의 그림 2048x2048: 바닥 돌 16장, 성벽 돌 32장, 단색 32칸 ----------
N = 2048; AT = np.ones((N, N, 3), np.float32); FW, FH, WW, WH = 512, 256, 256, 128      # 그림의 칸. 바닥 한 칸 = 1.5 x 0.72m, 성벽 한 칸 = 1.3 x 0.42m
def crack(a, pts, w, base, s=3):
    """돌의 금 하나: 가장자리에서 굵게 시작해 꺾이며 가늘어지고, 한쪽에 그늘 한 단을 붙인다. 양 끝이 가늘고 휘면 눈이나 입처럼 보여서 꺾은 선으로 바꿨다"""
    h, W = a.shape[:2]; Q = np.array(pts, float); T = np.linspace(0, 1, len(Q)); yy, xx = np.mgrid[0:h*s, 0:W*s]; X = (xx+.5)/s; Y = (yy+.5)/s
    def cover(dy, k):
        best = np.full(X.shape, 9e9); th = np.zeros(X.shape)
        for p, q, t0, t1 in zip(Q, Q[1:], T, T[1:]):
            d = q-p; u = np.clip(((X-p[0])*d[0]+(Y-dy-p[1])*d[1])/max(d @ d, 1e-9), 0, 1); e = np.hypot(X-p[0]-u*d[0], Y-dy-p[1]-u*d[1]); t = t0+(t1-t0)*u; m = e < best; best[m] = e[m]; th[m] = t[m]
        return (best < w*k*np.maximum(1-th, 0)**.8).reshape(h, s, W, s).mean((1, 3))[..., None]
    c = cover(w*1.1, 1.6); a[:] = a*(1-c)+base*.80*c; c = cover(0, 1); a[:] = a*(1-c)+INK*c
r_ = random.Random(21); FLOOR, WALL_ = [], []
for i in range(16):
    x, y = i % 4*FW, i//4*FH; c = AT[y:y+FH, x:x+FW]; base = np.array(hx(('C9B691', 'C3AF89', 'CFBD9A')[i % 3])); c[:] = base; FLOOR.append((x, y))
    if i % 5 == 1:      # 밝은 얼룩 한 단 (흙의 규칙)
        yy, xx = np.mgrid[0:FH, 0:FW]; u, v = r_.uniform(140, 260), r_.uniform(90, 170); c[((xx-u)/90)**2+((yy-v)/26+.5*np.sin(xx/31))**2 < 1] = np.minimum(base*1.045, 1)
    if i in (2, 6, 9, 12):
        up = i in (2, 12); u, v = r_.uniform(90, 330), FH-3 if up else 3; l = r_.uniform(95, 140); g = r_.choice((-1, 1)); q = -1 if up else 1; P = [(u, v), (u+g*l*.16, v+q*l*.34), (u+g*l*.52, v+q*l*.46), (u+g*l*.66, v+q*l*.80), (u+g*l*1.02, v+q*l*.92)]; crack(c, P, r_.uniform(3.2, 4.2), base)
        if i in (2, 9): crack(c, [P[2], (P[2][0]+g*l*.30, P[2][1]+q*l*.06), (P[2][0]+g*l*.46, P[2][1]-q*l*.10)], 2.3, base)
for i in range(32):
    x, y = i % 8*WW, 4*FH+i//8*WH; c = AT[y:y+WH, x:x+WW]; base = np.array(hx(('CFC5AE', 'C8BDA5', 'D5CCB7')[i % 3])); c[:] = base; WALL_.append((x, y))
    if i % 11 in (1, 5): up = i % 2; u, v = r_.uniform(60, 190), WH-3 if up else 3; l = r_.uniform(42, 62); g = r_.choice((-1, 1)); q = -1 if up else 1; crack(c, [(u, v), (u+g*l*.18, v+q*l*.40), (u+g*l*.55, v+q*l*.55), (u+g*l*.72, v+q*l*.95)], r_.uniform(2.5, 3.1), base)
PAL = dict(gap='A08F72', wgap='8A8272', rope='5B4630', red='B9483F', yellow='E3B64A', blue='4A6FA5', cream='F4EFE0', sky='A9D8EA', cloud='F1F7F5', far='B9C9CF', far2='A6B9C3', roof='7C99B8', slit='8196A5', pole='8C7150', ink=INK_, cap='DAD2BE'); PI = {k: i for i, k in enumerate(PAL)}
for k, i in PI.items(): AT[N-256+i//16*128:N-256+i//16*128+128, i % 16*128:i % 16*128+128] = hx(PAL[k])
def swatch(k): i = PI[k]; return ((i % 16*128+64)/N, (N-256+i//16*128+64)/N)

# ---------- 모양을 모으는 통. 면은 늘 만든 차례의 앞쪽을 본다 ----------
class Part:
    def __init__(s): s.v, s.n, s.uv = [], [], []
    def face(s, pts, uv, toward=None):
        P = [np.array(p, float) for p in pts]; n = np.cross(P[1]-P[0], P[2]-P[0]); n /= np.linalg.norm(n); uv = [uv]*len(P) if isinstance(uv[0], float) else list(uv)
        if toward is not None and n @ np.array(toward, float) < 0: P.reverse(); uv.reverse(); n = -n
        for i in range(1, len(P)-1): s.v += [P[0], P[i], P[i+1]]; s.n += [n]*3; s.uv += [uv[0], uv[i], uv[i+1]]
    def mesh(s, m):      # baked()의 결과를 놓은 것
        v, n, uv = m; s.v += list(v); s.n += list(n); s.uv += [tuple(q) for q in uv]
    def arrays(s): return np.array(s.v), np.array(s.n), np.array(s.uv)
def tile(cell, w, full, W, H, flip, pad=3):
    x, y = cell; a, b = (x+pad)/N, (x+pad+(W-2*pad)*min(w/full, 1))/N; c, d = (y+pad)/N, (y+H-pad)/N
    if flip: a, b = b, a
    return [(a, c), (b, c), (b, d), (a, d)]
def courses(p, x0, x1, y, z0, z1, h=.42, w=1.0):
    p.face([(x0, y+.015, z0), (x1, y+.015, z0), (x1, y+.015, z1), (x0, y+.015, z1)], swatch('wgap'), (0, -1, 0)); z = z0; k = 0
    while z < z1-.05:
        x = x0-(k % 2)*w*.5; t = min(h, z1-z)
        while x < x1:
            e = x+w*rnd.uniform(.8, 1.25); a, c = max(x, x0)+.012, min(e, x1)-.012; x = e
            if c > a+.05: p.face([(a, y, z+.012), (c, y, z+.012), (c, y, z+t-.012), (a, y, z+t-.012)], tile(rnd.choice(WALL_), c-a, 1.3, WW, WH, rnd.random() < .5), (0, -1, 0))
        z += h; k += 1
def block(p, x0, x1, y0, y1, z0, z1, key):
    q = swatch(key); X, Y, Z = (x0, x1), (y0, y1), (z0, z1)
    for s in (0, 1): p.face([(X[s], y0, z0), (X[s], y1, z0), (X[s], y1, z1), (X[s], y0, z1)], q, (2*s-1, 0, 0)); p.face([(x0, Y[s], z0), (x1, Y[s], z0), (x1, Y[s], z1), (x0, Y[s], z1)], q, (0, 2*s-1, 0)); p.face([(x0, y0, Z[s]), (x1, y0, Z[s]), (x1, y1, Z[s]), (x0, y1, Z[s])], q, (0, 0, 2*s-1))
THINGS = []      # (이름, 중심, [(재질, 모양)])
def thing(name, pivot, *parts): THINGS.append((name, pivot, parts))

# 바닥
g = Part(); g.face([(-15, 2.3, -.02), (15, 2.3, -.02), (15, 16.5, -.02), (-15, 16.5, -.02)], swatch('gap'), (0, 0, 1)); y = 2.5; k = 0
while y < 16:
    d = .72; x = -14-(k % 2)*.5
    while x < 14:
        w = rnd.uniform(.85, 1.45); g.face([(x+.02, y+.02, 0), (x+w-.02, y+.02, 0), (x+w-.02, y+d-.02, 0), (x+.02, y+d-.02, 0)], tile(rnd.choice(FLOOR), w, 1.5, FW, FH, rnd.random() < .5), (0, 0, 1)); x += w
    y += d; k += 1
thing('Market_Ground', (0, 0, 0), ('Stone', g))
# 성벽과 그 위의 이. 라운드 카메라에는 아래 2.4m만 보이고, 위쪽은 가까이 다가간 대화 카메라에 보인다
w = Part(); courses(w, -14, 14, 15.5, 0, 3.78); block(w, -14, 14, 15.40, 15.9, 3.78, 3.92, 'cap'); x = -13.6
while x < 13.6: courses(w, x, x+.95, 15.46, 3.92, 4.62, .35, .6); block(w, x-.04, x+.99, 15.40, 15.86, 4.62, 4.72, 'cap'); [w.face([(q, 15.46, 3.92), (q, 15.84, 3.92), (q, 15.84, 4.62), (q, 15.46, 4.62)], swatch('wgap'), (s, 0, 0)) for q, s in ((x, -1), (x+.95, 1))]; x += 1.62
thing('Market_Wall', (0, 0, 0), ('Stone', w))
# 성벽 너머의 먼 성. 멀수록 푸르고 옅게, 외곽선 없이
t = Part()
def tower(x, y, r, h, rh, flag=None):
    M = 24; C = [(x+r*math.cos(TAU*i/M), y+r*math.sin(TAU*i/M)) for i in range(M)]; q = swatch('far'); c2 = swatch('roof')
    for i in range(M):
        a, b = C[i], C[(i+1) % M]; o = ((a[0]+b[0])/2-x, (a[1]+b[1])/2-y, 0); t.face([(*a, 2), (*b, 2), (*b, h), (*a, h)], q, o); A, B = [(x+(c[0]-x)*1.18, y+(c[1]-y)*1.18) for c in (a, b)]; t.face([(*A, h), (*B, h), (x, y, h+rh)], c2, (*o[:2], .5))
    for z in (h*.62, h*.82): t.face([(x-.10*r, y-r*1.02, z), (x+.10*r, y-r*1.02, z), (x+.10*r, y-r*1.02, z+.45*r), (x-.10*r, y-r*1.02, z+.45*r)], swatch('slit'), (0, -1, 0))
    if flag: t.face([(x-.05, y, h+rh-.2), (x+.05, y, h+rh-.2), (x+.05, y, h+rh+1.5), (x-.05, y, h+rh+1.5)], swatch('slit'), (0, -1, 0)); t.face([(x+.05, y, h+rh+1.45), (x+1.5, y, h+rh+1.1), (x+.05, y, h+rh+.75)], swatch(flag), (0, -1, 0))
for q in ((-9.5, 33, 1.9, 9.5, 3.6, 'red'), (1.0, 38, 2.4, 11.5, 4.4, 'yellow'), (8.0, 34, 1.6, 8.2, 3.0, None), (-3.6, 36, 1.5, 8.6, 2.8, None), (15, 36, 2.0, 9.4, 3.4, 'blue')): tower(*q)
for x0, x1, h in ((-9.5, -3.6, 7.2), (-3.6, 8, 7.8), (8, 15, 6.6)): t.face([(x0, 38.5, 2), (x1, 38.5, 2), (x1, 38.5, h), (x0, 38.5, h)], swatch('far'), (0, -1, 0))
sky = Part(); sky.face([(-60, 60, -4), (60, 60, -4), (60, 60, 45), (-60, 60, 45)], swatch('sky'), (0, -1, 0))
for cx, cz, s in ((-19, 15, 1.5), (9, 19, 1.9), (26, 13, 1.3), (-38, 20, 1.6)):
    for dx, rr in ((-3.0, 1.0), (-1.2, 1.7), (1.0, 1.35), (2.9, .8)): R = rr*s; sky.face([(cx+dx*s, 59.9-dx*.01, cz)]+[(cx+dx*s+R*1.25*math.cos(math.pi*i/24), 59.9-dx*.01, cz+R*math.sin(math.pi*i/24)) for i in range(25)][::-1], swatch('cloud'), (0, -1, 0))
thing('Market_FarCastle', (0, 0, 0), ('Stone', t)); thing('Market_Sky', (0, 0, 0), ('Sky', sky))
# 가판 셋. 몸통 그림은 빨강과 파랑이 함께 쓴다
def stall(kind, c1, c2): b, c = vg.V(), vg.V(); aw = vg.awning; vg.awning = lambda b_, c_, w, y0, z0, y1, z1, n, a, d_: aw(b_, c_, w, y0, z0, y1, z1, n, c1, c2); vg.STALL[kind](b, c, random.Random(6)); vg.awning = aw; return b, c
TEX = {}
def paint_(v, name, size, style=None):
    m = baked(v, name, size, style); TEX[name] = f'{OUT}/tex_{name}_{os.getpid()}.png'; return m[:3]
def placed(m, x, y, z=0, s=1, turn=0): v, n, uv = m; a = math.radians(turn+180); c, q = math.cos(a), math.sin(a); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); p = Part(); p.mesh((v @ Z.T*s+np.array((x, y, z)), n @ Z.T, uv)); return p
(a, ca), (b, cb), (_, cc) = stall('A', vg.CREAM, 'B9483F'), stall('B', vg.CREAM, '4F8A5A'), stall('A', vg.CREAM, '4A6FA5'); SA, SB = paint_(a, 'Stall', 2048), paint_(b, 'Cart', 2048)
for n, body, mat, cl, x, y in (('StallBlue', SA, 'Stall', cc, -5.0, 12.3), ('CartGreen', SB, 'Cart', cb, .55, 12.9), ('StallRed', SA, 'Stall', ca, 5.5, 12.3)): k = 'Awning'+dict(StallBlue='Blue', CartGreen='Green', StallRed='Red')[n]; cl = paint_(cl, k, 1024, vg.CLOTH); thing('Market_'+n, (x, y, 0), (mat, placed(body, x, y, 0, .82)), (k, placed(cl, x, y, 0, .82)))
pb = vg.V(); pb.at(0); vg.barrel(pb, random.Random(2)); n1 = len(pb.v); pc = vg.V(); vg.crate(pc, random.Random(2)); BA, CR = paint_(pb, 'Barrel', 1024), paint_(pc, 'Crate', 1024)
for n, m, x, y in (('Barrel1', BA, -2.75, 11.7), ('Crate1', CR, 3.3, 12.2), ('Barrel2', BA, 7.1, 10.3)): thing('Market_'+n, (x, y, 0), (n[:-1], placed(m, x, y)))
# 줄에 매단 깃발 셋. 중심이 줄의 가운데라 흔들 때 이것만 돌리면 된다
for j, (x0, x1) in enumerate(((-7, -1.3), (-1.3, 3.6), (3.6, 9))):
    y, z = 10.6, 2.50; Q = spline([(x0, y, z), ((x0+x1)/2, y, z-.30), (x1, y, z)], 12); f, r = Part(), Part(); Q = Q[::4]; h = .016
    for p, q in zip(Q, Q[1:]):
        for a_, b_ in (((0, -h), (-h*.87, h/2)), ((-h*.87, h/2), (h*.87, h/2)), ((h*.87, h/2), (0, -h))): r.face([(p[0], p[1]+a_[0], p[2]+a_[1]), (q[0], q[1]+a_[0], q[2]+a_[1]), (q[0], q[1]+b_[0], q[2]+b_[1]), (p[0], p[1]+b_[0], p[2]+b_[1])], swatch('rope'), (0, a_[0]+b_[0], a_[1]+b_[1]))
    for i in range(1, 12):
        x = x0+(x1-x0)*i/12; u = 2*i/12-1; zz = z-.30*(1-u*u); w_ = .15
        for (e, d, key) in ((.011, 0, 'ink'), (0, .008, ('red', 'yellow', 'blue', 'cream')[i % 4])):
            for s in (-1, 1): f.face([(x-w_-e*1.6, y-.004+s*(.006+d), zz+e*.6), (x+w_+e*1.6, y-.004+s*(.006+d), zz+e*.6), (x, y-.004+s*(.006+d), zz-.30-e*2.2)], swatch(key), (0, s, 0))
    thing(f'Market_Flags{j+1}', ((x0+x1)/2, y, z), ('Stone', f), ('Trim', r))
# ---------- 상대의 조리대: 고른 시안(정면, 몸 1.5배)의 크기를 그대로 구웠다. 중심은 바닥 가운데 ----------
act('Idle', 1); hz, hy = (float(np.mean([h[i] for h in hands()])) for i in (2, 1)); S_, AT_ = 1.5, (0, 5.55); cs = S_*.84/1.545*1.05; TOPZ = 1.125*cs
keep = baked; L_ = {}
def baked(v, name, size=2048, style=None, **k): m = keep(v, name, size, style, **k); L_[name] = m; TEX[name] = f'{OUT}/tex_{name}_{os.getpid()}.png'; return m
RC, CW, _ = rival_counter('Counter', 'B33A3E', 'E3B64A'); baked = keep; CY = AT_[1]+hy*S_-.20*cs; COUNTER = [(k, placed(L_[n][:3], 0, 0, 0, cs)) for k, n in (('Counter', 'Counter'), ('CounterCloth', 'Counter천'))]
print('RESULT 조리대 자리', (0, round(CY, 4)), '너비', round(CW*cs, 3), '윗면', round(TOPZ, 4), '요리사', AT_, '발 높이', round(TOPZ-hz*S_+.02*S_, 4), '샌드위치', (0, round(CY-.17*cs, 4), round(TOPZ, 4)), '배율', round(cs*.86, 4), flush=True)

# ---------- 저장 ----------
gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'market/'+n).hex; ENV = ART+'Env/'; read = lambda p: open(p, encoding='utf8').read()
def text(p, s): open(p, 'w', encoding='utf8', newline='\n').write(s)
def meta(path, like, name, extra=''): text(f'{TO}/{path}.meta', re.sub(r'^guid: \w+', 'guid: '+gid(name), read(like), count=1, flags=re.M).replace('  externalObjects: {}\n', '  externalObjects:'+(('\n'+extra) if extra else ' {}\n'), 1))
im = bpy.data.images.new('T_Market_Stone', N, N); im.pixels.foreach_set(np.concatenate([AT, np.ones((N, N, 1), np.float32)], 2).ravel()); im.filepath_raw = TO+'/T_Market_Stone.png'; im.file_format = 'PNG'; im.save(); TEX['Stone'] = None
MATS_ = {'Stone': ('Stone', 0), 'Sky': ('Stone', 0), 'Trim': ('Stone', .9), **{k: (k, .9) for k in ('Stall', 'Cart', 'AwningBlue', 'AwningGreen', 'AwningRed', 'Barrel', 'Crate')}, 'Counter': ('Counter', 1.3), 'CounterCloth': ('CounterCloth', 1.3)}
for t_ in sorted({v[0] for v in MATS_.values()}):
    if t_ != 'Stone': shutil.copy(TEX['Counter천' if t_ == 'CounterCloth' else t_], f'{TO}/T_Market_{t_}.png')
    meta(f'T_Market_{t_}.png', ENV+'Castle/T_Castle_Color.png.meta', 'T_'+t_)
OLD = re.search(r'guid: (\w+)', read(ENV+'Castle/T_Castle_Color.png.meta'))[1]
for k, (t_, line) in MATS_.items():
    s = read(ENV+'Castle/M_Castle_Wall.mat').replace('M_Castle_Wall', 'M_Market_'+k).replace(OLD, gid('T_'+t_)).replace('_OutlineWidth: 0\n', f'_OutlineWidth: {line}\n'); sh = (1, 1, 1) if k == 'Sky' else SHADE; s = re.sub(r'(_ShadeColor: )\{.*?\}', lambda m: m[1]+'{r: %s, g: %s, b: %s, a: 1}' % sh, s)
    if k == 'Sky': s = s.replace('_ShadowStrength: 0.8', '_ShadowStrength: 0')
    text(f'{TO}/Materials/M_Market_{k}.mat', s); meta(f'Materials/M_Market_{k}.mat', ENV+'Castle/M_Castle_Wall.mat.meta', 'M_'+k)
SLOT = {k: bpy.data.materials.new('M_Market_'+k) for k in MATS_}
def make(name, pivot, parts):
    A = [p.arrays() for _, p in parts]; v, n, uv = (np.concatenate([a[i] for a in A]) for i in range(3)); which = np.concatenate([[i]*(len(a[0])//3) for i, a in enumerate(A)])
    T = v.reshape(-1, 3, 3); ok = np.linalg.norm(np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]), axis=1) > 1e-9; v, n, uv = (a.reshape(len(ok), 3, -1)[ok].reshape(-1, a.shape[1]) for a in (v, n, uv))
    o = soup(name, v-np.array(pivot), n, uv, SLOT[parts[0][0]], True, 0); o.name = o.data.name = name; [o.data.materials.append(SLOT[k]) for k, _ in parts[1:]]; o.data.polygons.foreach_set('material_index', which[ok].astype(np.int32)); o.location = pivot; print('RESULT', name, len(o.data.polygons), flush=True); return o
def save(file, objs, keys):
    bpy.ops.object.select_all(action='DESELECT'); [(setattr(o, 'hide_render', False), o.select_set(True)) for o in objs]; bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=f'{TO}/{file}.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='OFF', use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False)
    meta(file+'.fbx', ENV+'Castle/Env_Castle.fbx.meta', file, ''.join(f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: M_Market_{k}\n    second: {{fileID: 2100000, guid: {gid("M_"+k)}, type: 2}}\n' for k in keys))
    print('RESULT', file, '삼각형', sum(len(o.data.polygons) for o in objs), '조각', len(objs), flush=True)
def prefab(name, file, quiet):      # FBX를 담은 프리팹. quiet = 그림자를 드리우지 않는 조각
    G = gid(file); pid = lambda s: abs(fid('Prefab', name+s)); tgt = lambda i: f'{{fileID: {i}, guid: {G}, type: 3}}'; tr = fid('Transform', '//RootNode/root/Transform'); mod = lambda i, p, v: f'    - target: {tgt(i)}\n      propertyPath: {p}\n      value: {v}\n      objectReference: {{fileID: 0}}\n'
    M = ''.join(mod(fid('MeshRenderer', f'//RootNode/root/{q}/MeshRenderer'), 'm_CastShadows', 0) for q in quiet)+mod(fid('GameObject', '//RootNode/root'), 'm_Name', name)+''.join(mod(tr, p, v) for p, v in (('m_LocalPosition.x', 0), ('m_LocalPosition.y', 0), ('m_LocalPosition.z', 0), ('m_LocalRotation.w', 1), ('m_LocalRotation.x', 0), ('m_LocalRotation.y', 0), ('m_LocalRotation.z', 0), ('m_LocalEulerAnglesHint.x', 0), ('m_LocalEulerAnglesHint.y', 0), ('m_LocalEulerAnglesHint.z', 0)))
    text(f'{TO}/{name}.prefab', f'%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1001 &{pid("i")}\nPrefabInstance:\n  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_Modification:\n    serializedVersion: 3\n    m_TransformParent: {{fileID: 0}}\n    m_Modifications:\n{M}    m_RemovedComponents: []\n    m_RemovedGameObjects: []\n    m_AddedGameObjects: []\n    m_AddedComponents: []\n  m_SourcePrefab: {{fileID: 100100000, guid: {G}, type: 3}}\n'); meta(name+'.prefab', ART+'Characters/Guests/Guest_Farmer.prefab.meta', name+'.prefab')
for o in list(bpy.data.objects): clear_(o)
HULLS.clear(); ROOM_ = [make(*t_) for t_ in THINGS]; save('Env_Market', ROOM_, [k for k in MATS_ if not k.startswith('Counter')]); C_ = make('Prop_RivalCounter', (0, 0, 0), COUNTER); save('Prop_RivalCounter', [C_], ['Counter', 'CounterCloth'])
prefab('Market', 'Env_Market', [t_[0] for t_ in THINGS])
for d, n in ((TO, 'Market'), (TO+'/Materials', 'Market/Materials')): text(d+'.meta', re.sub(r'^guid: \w+', 'guid: '+gid(n), read(ENV+'Castle.meta'), count=1, flags=re.M))

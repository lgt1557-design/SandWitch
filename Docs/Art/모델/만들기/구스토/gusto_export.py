# 고른 구스토(2026-12-31, B의 옷과 1번 얼굴)를 게임용 파일로 저장한다. 저장소 맨 위에서:
#   blender -b --factory-startup -P 이파일 -- 모형|얼굴 [Assets/_Project/Art 대신 둘 폴더]
#   모형: Characters/Gusto/Char_Gusto.fbx (마녀의 뼈대 그대로. 동작은 없다: Char_Witch.fbx의 것을 쓴다), 색 그림, 재질, .meta
#   얼굴: T_Gusto_Face_*.png 열두 장과 .meta. 마녀처럼 얼굴 칸(재질 1번)의 그림을 갈아 끼운다
import bpy, bmesh, sys, os, re, math, uuid; import numpy as np; from mathutils import Matrix, Vector
HG = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); sys.dont_write_bytecode = True; ARG = sys.argv[sys.argv.index('--')+1:]
ROOT = os.path.abspath(HG+'/../../../../..').replace('\\', '/')+'/'; ART = ROOT+'Assets/_Project/Art/'; MK = ROOT+'Docs/Art/모델/만들기/'; TO = (os.path.abspath(ARG[1]).replace('\\', '/') if len(ARG) > 1 else ART.rstrip('/'))+'/Characters/Gusto'
gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'gusto/'+n).hex; read = lambda p: open(p, encoding='utf-8').read(); W_ = ART+'Characters/Witch/'
def text(p, t): os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'w', encoding='utf-8', newline='\n').write(t)
def fbx(p): o = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=p); return [x for x in bpy.data.objects if x not in o]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
lin = lambda c: tuple(q/12.92 if q <= .04045 else ((q+.055)/1.055)**2.4 for q in c)
src = read(HG+'/gusto.py')
# 면을 줄인다: 둥근 덩어리와 관의 마디를 성기게
for a, b in (('range(1, 14): a = math.pi*j/14', 'range(1, 10): a = math.pi*j/10'), ('TAU*i/24)*0', 'TAU*i/24)*0')): src = src.replace(a, b)
src = src.replace('math.cos(TAU*i/24)', 'math.cos(TAU*i/16)').replace('math.sin(TAU*i/24)', 'math.sin(TAU*i/16)').replace('for i in range(24)]) ', 'for i in range(16)]) ').replace('-r[2]*math.cos(a)))) for i in range(24)])', '-r[2]*math.cos(a)))) for i in range(16)])')
src = src.replace("side=(0, 0, 1), n=16, k=8):", "side=(0, 0, 1), n=16, k=8):\n        n = max(6, round(n*.62)); k = max(2, round(k*.5))").replace('m=24, n=48, e=2.0', 'm=20, n=40, e=2.0').replace('step=.007', 'step=.013')
# 손가락을 가늘게: 손에 든 빵 위로 나오지 않게 (후보에서는 빵 두께의 2%만큼 나왔다)
assert src.count("('Thumb', .0092), ('Index', .0098), ('Middle', .0104), ('Pinky', .0095)") == 1
src = src.replace("('Thumb', .0092), ('Index', .0098), ('Middle', .0104), ('Pinky', .0095)", "('Thumb', .0084), ('Index', .0084), ('Middle', .0088), ('Pinky', .0080)")
exec(compile(src, 'gusto.py', 'exec')); fs = read(HG+'/face.py').replace('rr = .0118;', 'rr = .0102;'); exec(compile(fs, 'face.py', 'exec'))
load_rig(); LIFT_ = Lord.decal
def decal(s, on, pts, col, up=.0012, edge=0, step=.007, back=False, base=None):      # 머리에 붙이는 것은 모형 대신 얼굴 그림에 그린다
    if on is getattr(s, 'head', 0): s.flat = getattr(s, 'flat', []); s.flat += ([(up*.6 if up < .003 else up-.0006, grow(pts, edge), INK_)] if edge else [])+[(up, pts, col[0])]; return
    return LIFT_(s, on, pts, col, up, edge, .007, back, base)
Lord.decal = decal
S0 = 2048; X0, Z0, SPAN = -.113, .7165, .230      # 얼굴 그림이 덮는 자리: 앞에서 본 x와 z (머리를 키우기 전)
K = '1'; F = FACE[K]; SKIN = F['skin']; HAIR = F['hair']; WR = (SKIN[1], None); X = lambda x: .002+x; MZ = .7725
def fill(img, P, c):      # 네 배로 잘게 나눠 칠한다
    Q = [((x-X0)/SPAN*S0, (z-Z0)/SPAN*S0) for x, z in P]; xs, ys = zip(*Q); x0, x1, y0, y1 = max(0, int(min(xs))-1), min(S0, int(max(xs))+2), max(0, int(min(ys))-1), min(S0, int(max(ys))+2)
    if x1 <= x0 or y1 <= y0: return
    n = 4; h, w = (y1-y0)*n, (x1-x0)*n; d = np.zeros((h, w+1), np.int8); yy = y0+(np.arange(h)+.5)/n      # 가로줄마다 경계를 뒤집는다 (짝홀)
    for (ax, ay), (bx, by) in zip(Q, Q[1:]+Q[:1]):
        r = np.nonzero((ay > yy) != (by > yy))[0]
        if len(r): cx = np.clip(np.ceil(((bx-ax)*(yy[r]-ay)/(by-ay)+ax-x0)*n-.5), 0, w).astype(int); np.add.at(d, (r, cx), 1)
    m = (np.cumsum(d, axis=1)[:, :w] & 1).reshape(y1-y0, n, x1-x0, n).mean((1, 3))[..., None]; img[y0:y1, x0:x1] = img[y0:y1, x0:x1]*(1-m)+np.array(hx(c))*m
# ---------- 표정 ----------
class Pen:      # face.py의 human처럼 s.decal, s.stroke로 그린다
    def __init__(s): s.head = object(); s.flat = []
    decal = decal; stroke = Lord.stroke
def mir(d): return (lambda P: P) if d > 0 else mirror
def lines(s, cheek=0, frown=0, eye_wr=True, fold=0.):
    H = s.head; cx, cz = F['at']; a, b = F['size']
    for d in (-1, 1):
        P = mir(d); s.decal(H, P(oval(cx+.026, .8155+cheek, .0150, .0085)), (F['cheek'], None), .0008); s.stroke(H, P([(.021, .802), (.033, .795+fold), (.039+fold, .781+fold)]), .0015, WR, .0024)
        if eye_wr: s.stroke(H, P([(cx-a*.75, cz-b*1.32), (cx+.001, cz-b*1.62), (cx+a*.85, cz-b*1.20)]), .0013, WR, .0024); s.stroke(H, P([(cx-a*.55, cz-b*1.72), (cx+.003, cz-b*2.02), (cx+a*.75, cz-b*1.62)]), .0011, WR, .0024)
        for q in (0, 1): s.stroke(H, P([(cx+a*1.22, cz+.001-.005*q), (cx+a*1.45, cz+.004-.0085*q), (cx+a*1.70, cz+.009-.014*q)]), .0011, WR, .0024)
    for q in range(2+(frown > 0)): x = (-.006, .010, .002)[q]; s.stroke(H, [(x, .860-frown), (x+.0015, .868), (x+.0005, .877)], .0014+frown*.05, WR, .0024)
def brows(s, lift=(0, 0), inn=(0, 0), out=(0, 0)):      # (인물의 오른쪽, 왼쪽): 높이, 안쪽 끝, 바깥 끝
    cx, cz = F['at']; a, b = F['size']
    for i, d in enumerate((-1, 1)):
        bz = cz+b+.0115+lift[i]; B = mir(d)([(cx-a*1.10, bz-.002+inn[i]), (cx-a*.35, bz+.0035+inn[i]*.3), (cx+a*.45, bz+.0040+out[i]*.4), (cx+a*1.28, bz-.0045+out[i])]); s.stroke(s.head, B, .0051, (INK_, None), .0038); s.stroke(s.head, B, .0040, HAIR, .0046)
def eyes(s, kind, lid=.3, look=(0, 0), big=1., low=.12, iris=.86):
    H = s.head; cx, cz = F['at']; a, b = F['size']; sl = F['slant']
    for d in (-1, 1):
        P = mir(d)
        if kind == '웃음': s.stroke(H, P([(cx-a*1.02, cz-.007), (cx-a*.55, cz+.0065), (cx+.001, cz+.0110), (cx+a*.6, cz+.0065), (cx+a*1.08, cz-.007)]), .0036, up=.0030)
        elif kind == '감음':
            s.decal(H, P(oval(cx, cz, a, b, sl*.5, 40)), (mix_(SKIN), None), .0010, .0010); s.stroke(H, P([(cx-a*1.04, cz+.0010), (cx-a*.5, cz-.0062), (cx+.001, cz-.0085), (cx+a*.55, cz-.0055), (cx+a*1.14, cz+.0030)]), .0033, up=.0030)
        elif kind == '찡그림':      # > <
            for q in (1, -1): s.stroke(H, P([(cx+a*.95, cz+q*.0125), (cx+a*.1, cz+q*.0050), (cx-a*.85, cz-.0005)]), .0034, up=.0030)
        else:
            A, B_ = a*(1+(big-1)*.4), b*big; e = oval(cx, cz, A, B_, sl*.5/big, 40); n = (-math.sin(sl*.5/big), math.cos(sl*.5/big)); at = lambda t: n[0]*cx+n[1]*cz+B_*t; up, lo = at(1-2*lid), at(-1+2*low); cut = lambda p: clip(clip(p, n[0], n[1], up), -n[0], -n[1], -lo)
            s.decal(H, P(grow(e, .0022)), (mix_(SKIN), None), .0010, .0010); s.decal(H, P(cut(e)), ('FFFDF6', None), .0018); lx, lz, r = look[0]*d, look[1], b*iris
            s.decal(H, P(cut(oval(cx+lx, cz+lz, r*.86, r))), (F['eye'], None), .0023); s.decal(H, P(cut(oval(cx+lx, cz+lz-.001, r*.42, r*.52))), (INK_, None), .0027); s.decal(H, P(cut(oval(cx+lx-.0045*d, cz+lz+.0028-b*lid*.75, .0036, .0036))), ('FFFFFF', None), .0032)
            t = (n[1], -n[0]); half = A*math.sqrt(max(.05, 1-(1-2*lid)**2)); m = (cx+n[0]*(up-n[0]*cx-n[1]*cz), cz+n[1]*(up-n[0]*cx-n[1]*cz)); bow = B_*2*lid if lid < .2 else .0015
            if lid < .1: s.stroke(H, P([(cx-A*1.02, cz+B_*.25), (cx-A*.6, cz+B_*.86), (cx, cz+B_*1.05), (cx+A*.62, cz+B_*.86), (cx+A*1.12, cz+B_*.30)]), .0031, up=.0036)
            else: W = [(m[0]+t[0]*q, m[1]+t[1]*q) for q in (-half*1.10, -half*.4, half*.45, half*1.18)]; W[1:3] = [(x, z+.0011) for x, z in W[1:3]]; s.stroke(H, P(W), .0031, up=.0036)
def shut(top, bot): return [tuple(p) for p in spline(top, 5)[:-1]]+[tuple(p) for p in spline([top[-1], *bot, top[0]], 5)[:-1]]
def mouth(s, kind):
    H = s.head; z = MZ
    if kind == '비죽':      # 한쪽만 올라간 다문 입 (보통과 같다)
        w, hi = .024, .0072; T = [(X(-w*.80), z-.0010), (X(-w*.30), z-.0030), (X(w*.35), z-.0005), (X(w*.80), z+hi*.55), (X(w*1.05), z+hi)]; s.stroke(H, T, .0018, up=.0026); s.stroke(H, [(T[-1][0]-.001, T[-1][1]-.0050), (T[-1][0]+.0040, T[-1][1]+.0005), (T[-1][0]+.0025, T[-1][1]+.0065)], .0018, up=.0026)
    if kind in ('크게', '앙'):
        w, dp, c = (.030, .0175, .0080) if kind == '크게' else (.0215, .0195, .0005); top = [(X(-w), z+c), (X(-w*.5), z+.0022), (X(0), z+.0012), (X(w*.5), z+.0022), (X(w), z+c)]; q = .52 if kind == '크게' else .70; M = shut(top, [(X(w*.84), z-dp*q), (X(w*.45), z-dp*.95), (X(0), z-dp), (X(-w*.45), z-dp*.95), (X(-w*.84), z-dp*q)])
        s.decal(H, M, ('7E2A2A', None), .0024, .0020); s.decal(H, clip(M, 0, -1, -(z-.0032)), ('FFFDF4', None), .0030); s.decal(H, clip(oval(X(0), z-dp*.98, w*.56, dp*.38), 0, -1, -(z-dp*.94)), ('E2706A', None), .0030)
        g = sorted([p for p in M if .3*w < p[0]-.002 < .58*w and p[1] > z-.0032])
        s.decal(H, clip(clip(clip(M, 0, -1, -(z-.0032)), 1, 0, X(w*.62)), -1, 0, -X(w*.34)), ('F0B93A', None), .0032)
    if kind == '뾰로통':      # 배고파 재촉: 처진 입꼬리, 이를 조금 드러낸다
        w = .021; M = shut([(X(-w), z-.0085), (X(-w*.45), z-.0010), (X(w*.1), z+.0008), (X(w*.6), z-.0018), (X(w), z-.0090)], [(X(w*.5), z-.0098), (X(0), z-.0085), (X(-w*.5), z-.0095)]); s.decal(H, M, ('FFFDF4', None), .0024, .0020)
        for q in (-.45, -.05, .35): s.stroke(H, [(X(w*q), z+.0005), (X(w*q), z-.0085)], .0006, up=.0034, both=True)
        s.stroke(H, [(X(-.010), z-.0150), (X(0), z-.0135), (X(.010), z-.0150)], .0013, WR, .0024)
    if kind == '오': s.decal(H, oval(X(0), z-.0075, .0085, .0100), ('7E2A2A', None), .0024, .0020)
    if kind == '잠': s.decal(H, oval(X(.004), z-.0045, .0070, .0050, .15), ('7E2A2A', None), .0024, .0018)
    if kind == '메롱':
        T = [(X(-.022), z-.0060), (X(-.012), z+.0005), (X(-.002), z-.0050), (X(.009), z+.0008), (X(.021), z-.0065)]; s.decal(H, shut([(X(-.006), z-.0036), (X(.0015), z-.0035), (X(.0095), z+.0002)], [(X(.0110), z-.0100), (X(.0050), z-.0165), (X(-.0035), z-.0130)]), ('E2706A', None), .0024, .0018); s.stroke(H, [(X(.0025), z-.0035), (X(.0040), z-.0110)], .0009, ('A8433F', None), .0030); s.stroke(H, T, .0021, up=.0034)
    if kind in ('오물1', '오물2'):
        d = 1 if kind == '오물1' else -1; s.stroke(H, [(X(-.012+d*.004), z-.0045), (X(-.004+d*.004), z-.0010), (X(.004+d*.004), z-.0060), (X(.012+d*.004), z-.0020)], .0021, up=.0026)
        c = .054; s.stroke(H, mir(d)([(c-.008, .7990), (c+.006, .7925), (c+.0200, .7965)]), .0019, WR, .0026); s.decal(H, mir(d)(oval(.0685, .8175, .0205, .0165)), (F['cheek'], None), .0009)      # 음식을 문 볼 (원래의 붉은 볼을 덮는 크기)
def face(name):
    s = Pen()
    if name in ('Normal', 'Greed', 'Happy'): q = Lord(); human(q, K, dict(Normal='보통', Greed='욕심', Happy='웃음')[name]); return q.flat
    if name == 'Blink': lines(s); brows(s, (-.0026, .0049), (-.005, -.005)); eyes(s, '감음'); mouth(s, '비죽')
    if name == 'Joy': lines(s, .008, eye_wr=False, fold=.006); brows(s, (.0105, .0105)); eyes(s, '웃음'); mouth(s, '크게')
    if name == 'Hungry': lines(s, frown=.004); brows(s, (-.0050, -.0020), (-.0085, -.0085), (.0015, .0030)); eyes(s, '뜸', .34, (.0055, -.0015)); mouth(s, '뾰로통')
    if name == 'Sleep': lines(s); brows(s, (.0010, .0010), (.0015, .0015), (-.0030, -.0030)); eyes(s, '감음'); mouth(s, '잠')
    if name == 'Wake': lines(s, eye_wr=False); brows(s, (.0110, .0130), (.0020, .0020)); eyes(s, '뜸', .0, (0, 0), 1.28, 0., .62); mouth(s, '오')
    if name == 'Bite': lines(s, .004, fold=.004); brows(s, (.0070, .0090)); eyes(s, '뜸', .16, (.0010, -.0042), 1.1, .06); mouth(s, '앙')
    if name in ('Chew1', 'Chew2'): lines(s, .005, eye_wr=False, fold=.003); brows(s, (.0045, .0045)); eyes(s, '웃음'); mouth(s, '오물'+name[-1])
    if name == 'Yuck':
        for x in (-.052, -.040, -.028, .034, .046, .058): s.stroke(s.head, [(x, .894), (x+.0004, .8815)], .0009, ('7E8468', None), .0005, True)
        lines(s, frown=.004); brows(s, (-.0010, .0010), (-.0075, -.0075), (.0030, .0030)); eyes(s, '찡그림'); mouth(s, '메롱')
    return s.flat
FACES = ('Normal', 'Hungry', 'Happy', 'Sleep', 'Wake', 'Yuck', 'Blink', 'Bite', 'Chew1', 'Chew2', 'Joy', 'Greed')
def save(a, n):      # a = 아래에서 위로
    h, w = a.shape[:2]; im = bpy.data.images.new(n, w, h); im.pixels.foreach_set(np.dstack([a, np.ones((h, w))]).astype(np.float32).ravel()); os.makedirs(TO, exist_ok=True); sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGB'; sc.view_settings.view_transform = 'Standard'; im.file_format = 'PNG'; im.save_render(f'{TO}/{n}.png', scene=sc)
    t = read(W_+'T_Witch_Color.png.meta'); text(f'{TO}/{n}.png.meta', re.sub(r'^guid: \w+', 'guid: '+gid(n), t, count=1, flags=re.M))
def faces(only=FACES):
    for n in only:
        a = np.empty((S0, S0, 3)); a[:] = hx(SKIN[0])
        if n == 'Yuck':      # 질색: 모자 아래로 푸르스름한 그늘이 번진다. 볼 옆에서는 0이라 이음새가 없다
            x, z = np.meshgrid(X0+(np.arange(S0)+.5)/S0*SPAN, Z0+(np.arange(S0)+.5)/S0*SPAN); sm = lambda q: (lambda k: k*k*(3-2*k))(np.clip(q, 0, 1)); k = (.8*sm((z-.838)/.050)*sm((.088-abs(x-.002))/.030))[..., None]; a = a*(1-k)+np.array(hx('A9B49A'))*k
        for up, P, c in sorted(face(n), key=lambda q: q[0]): fill(a, P, c)
        save(a, 'T_Gusto_Face_'+n); print('RESULT 얼굴', n)
# ---------- 모형 ----------
def model():
    s = make_H(K, '보통'); cols, V, FA, UV, MI, BW = {}, [], [], [], [], []; n0 = 0; report = {}
    for p in s.parts:
        v = np.array(p['v']); head = bool(p['bone'](v[0]).get('Head')); T = [(f[0], f[j], f[j+1]) for f in p['f'] for j in range(1, len(f)-1)]; T = [t for t in T if np.linalg.norm(np.cross(v[t[1]]-v[t[0]], v[t[2]]-v[t[0]])) > 1e-10]
        if p['ink'] == 0 and 'face' not in p:      # 선이 없어야 하는 작은 덩어리(귓속, 깃대, 보석의 반짝임): 게임의 외곽선은 뒷면으로 그리므로 보이는 쪽 면만 남긴다
            c = v.mean(0); side = np.array((math.copysign(1, c[0]), 0, 0)) if .80 < c[2] < .87 and abs(c[0]) > .09 else np.array((0, -1, .3)); T = [t for t in T if np.cross(v[t[1]]-v[t[0]], v[t[2]]-v[t[0]])@side > 0]
        ci = cols.setdefault(tuple(p['col']), len(cols)); isf = p is s.head; w = (lambda q: np.array((.002, -.024, .752))+(q-np.array((.002, -.024, .752)))*HEAD_UP) if head else (lambda q: q)
        for t in T:
            m = np.cross(v[t[1]]-v[t[0]], v[t[2]]-v[t[0]]); m = m/np.linalg.norm(m); front = isf and m[1] < -.05 and v[list(t), 1].mean() < -.03; FA.append([n0+i for i in t]); MI.append(int(front)); UV += [((v[i][0]-X0)/SPAN, (v[i][2]-Z0)/SPAN) if front else ((ci % 8+.5)/8, (ci//8+.5)/8) for i in t]
        V += [w(q) for q in v]; BW += [p['bone'](q) for q in v]; n0 += len(v)
    me = bpy.data.meshes.new('Char_Gusto'); me.from_pydata(V, [], FA); me.uv_layers.new(name='UV').data.foreach_set('uv', np.array(UV, np.float32).ravel()); me.polygons.foreach_set('material_index', MI); me.polygons.foreach_set('use_smooth', [True]*len(FA)); o = bpy.data.objects.new('Char_Gusto', me); sc.collection.objects.link(o)
    for m in ('M_Gusto_Body', 'M_Gusto_Face'): me.materials.append(bpy.data.materials.new(m))
    G = {}
    for i, w in enumerate(BW):
        t = sum(x for x in w.values() if x > .001)
        for b, x in w.items():
            if x > .001: nm = MX+b; g = G.get(nm) or G.setdefault(nm, o.vertex_groups.new(name=nm)); g.add([i], x/t, 'REPLACE'); assert nm in ARM.data.bones, nm
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context='VERTS'); bm.to_mesh(me); bm.free(); o.parent = ARM; o.modifiers.new('Armature', 'ARMATURE').object = ARM
    bub = next(x for x in WOBS if x.name.startswith('Bubble')); gi = bub.vertex_groups['Bubble'].index      # 콧물 방울을 구스토의 코 밑, 콧수염 앞으로 옮긴다. 뼈의 자리는 동작이 정하므로 모형을 민다 (방울의 크기 0.6~1.08에 맞춘 가운데 값)
    for q in bub.data.vertices:
        if any(g.group == gi and g.weight > .5 for g in q.groups): q.co += Vector((.018, -.090, .055))
    act('Sit', 1); pose = {b.name: b.matrix_basis.copy() for b in ARM.pose.bones}; ARM.animation_data_clear()
    for x in WOBS:
        x.hide_render = False
        if x.type == 'MESH' and x is not bub: bpy.data.objects.remove(x)
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    for b in ARM.pose.bones: b.matrix_basis = pose[b.name]      # 마녀의 FBX처럼 앉은 자세로 둔다. 방울과 물방울은 크기가 0에 가까워 동작이 없을 때도 안 보인다
    bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT'); [x.select_set(True) for x in (o, bub, ARM)]; bpy.context.view_layer.objects.active = ARM; os.makedirs(TO, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=TO+'/Char_Gusto.fbx', use_selection=True, object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', axis_forward='-Z', axis_up='Y', path_mode='STRIP'); print('RESULT 모형 삼각형', len(FA), '얼굴', sum(MI), '점', len(me.vertices), '색', len(cols), '뼈', len(G))
    C, D = (np.zeros((256, 256, 3)) for _ in range(2))
    for (c, d), i in cols.items(): y, x = i//8*32, i % 8*32; C[y:y+32, x:x+32] = hx(c); D[y:y+32, x:x+32] = hx(d or c)
    save(C, 'T_Gusto_Color'); save(D, 'T_Gusto_Shade')
    t = read(W_+'Char_Witch.fbx.meta'); t = re.sub(r'    clipAnimations:\n.*?\n    isReadable', '    clipAnimations: []\n    isReadable', t, count=1, flags=re.S); t = t.replace('importAnimation: 1', 'importAnimation: 0'); text(TO+'/Char_Gusto.fbx.meta', re.sub(r'^guid: \w+', 'guid: '+gid('Char_Gusto'), t, count=1, flags=re.M))
    g_ = lambda n: re.search(r'guid: (\w+)', read(W_+n+'.meta'))[1]; srgb = lambda q: q*12.92 if q <= .0031308 else 1.055*q**(1/2.4)-.055; r = [srgb(min(1, b/a)) for a, b in zip(lin(hx(SKIN[0])), lin(hx(SKIN[1])))]
    for n, tex in (('Body', 'Color'), ('Face', 'Face_Normal')):
        t = read(W_+f'Materials/M_Witch_{n}.mat').replace('M_Witch_', 'M_Gusto_').replace(g_(f'T_Witch_{tex}.png'), gid('T_Gusto_'+tex)).replace(g_('T_Witch_Shade.png'), gid('T_Gusto_Shade')).replace('_OutlineTangent: 1', '_OutlineTangent: 0')      # 방향을 바꾸지 않은 모형이라 외곽선도 그대로 민다. WitchModelImporter가 필요 없다
        if n == 'Face': t = re.sub(r'_ShadeEdge: \S+', '_ShadeEdge: 0.12', re.sub(r'_ShadeColor: \{.*?\}', '_ShadeColor: {r: %.4f, g: %.4f, b: %.4f, a: 1}' % tuple(r), t))
        text(f'{TO}/Materials/M_Gusto_{n}.mat', t); text(f'{TO}/Materials/M_Gusto_{n}.mat.meta', re.sub(r'^guid: \w+', 'guid: '+gid('M_'+n), read(W_+f'Materials/M_Witch_{n}.mat.meta'), count=1, flags=re.M))
    for d in ('', '/Materials'): text(f'{TO}{d}.meta', f'fileFormatVersion: 2\nguid: {gid("폴더"+d)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
if __name__ == '__main__': (model if ARG[0] == '모형' else lambda: faces([n for n in FACES if len(ARG) < 3 or n in ARG[2].split(',')]))(); print('RESULT 끝', ARG[0])

# 바다 재료 3개 (2026-12-28, 사용자): 훈제 연어·게살·새우. 그림체 C (굵은 갈색 외곽선, 납작한 색, 두 단 명암)
# 실행: blender -b --factory-startup -P seafoods.py -- <출력 폴더> <bins|big|open|shut>
#   bins: 새 재료와 지금 재료를 통에 담아 나란히 / big: 새 재료 3개만 크게 / open, shut: 샌드위치에 올린 모습
# 모양을 만드는 함수는 basicfoods.py를 그대로 쓴다
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix
ARGS = sys.argv[sys.argv.index('--')+1:]; WHAT = ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__)); __file__ = os.path.join(HERE, 'basicfoods.py')
sys.argv = sys.argv[:sys.argv.index('--')+1]+[ARGS[0], 'none']
src = open(__file__, encoding='utf-8').read(); exec(compile(src[:src.index("ONLY = None\nif MODE in")], 'basicfoods.py', 'exec'))
# SEA-BEGIN (내보내기 코드가 여기서부터 SEA-END까지 읽어 쓴다)
def shell(n, rows, mats, pick, p, ring=False, sharp=60, fold=False):   # 점 격자 rows[i][j] → 면. ring이면 j가 한 바퀴 이어지고 양 끝을 막는다. pick(i, j) = 재질 번호
    I, J = len(rows), len(rows[0]); vs = [q for r in rows for q in r]; fs, mi = [], []
    for i in range(I-1):
        for j in range(J if ring else J-1): k = (j+1) % J; fs.append((i*J+j, i*J+k, (i+1)*J+k, (i+1)*J+j)); mi.append(pick(i, j))
    if ring:   # 끝을 막는다. fold면 윗면과 아랫면을 마주 이어(휜 끝이 까맣게 뚫려 보이지 않게)
        for i in (0, I-1):
            c = [(i*J+j, i*J+j+1, i*J+J-2-j, i*J+J-1-j) for j in range(J//2-1)] if fold else [tuple(i*J+j for j in range(J))]; fs += c; mi += [2 if fold else pick(min(i, I-2), 0)]*len(c)
    o = meshobj(n, vs, fs, mats, p); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for q, m in zip(o.data.polygons, mi): q.material_index = m
    o.data.set_sharp_from_angle(angle=math.radians(sharp)); return ink(o)

# --- 훈제 연어: 물결치는 얇은 장. 활처럼 휜 크림색 기름 줄
SAM = toon('SalmonFace', 'FF8552', 'DB5230'); SAE = toon('SalmonEdge', 'DE5A32', 'A83A1E'); SAF = toon('SalmonFat', 'FFE0C2', 'F0A683')
def salmon_c(p, loc, rot, v=0, l=.158, w=.078, amp=.0050):
    e = piece('Salmon', p, loc, rot); N = 6; g = .058; S, M_ = [-1], []   # S = 길이 방향의 칸, M_ = 그 칸이 살(0)인지 기름 줄(1)인지
    b = (2-g*(N-1))/N
    for k in range(N):
        S += [-1+k*(b+g)+b*(q+1)/3 for q in range(3)]; M_ += [0]*3
        if k < N-1: S.append(-1+k*(b+g)+b+g); M_.append(1)
    V = (-1, -.90, -.6, -.3, 0, .3, .6, .90, 1); hw = lambda s: w/2*(1-.42*abs(s)**4)*(1+.045*math.sin(4*s+v*1.7))
    def at(s, q, up=0): return (s*l/2-.011*q*q+.004*math.sin(3*q+v), q*hw(s)+.004*math.sin(2.2*s+v), amp*math.sin(s*6.3+v*1.9+q*.8)+.0022*q*q+up)
    t = .0055; top = [[at(s, q) for q in V] for s in S]; low = [[(x, y, z-t) for x, y, z in r] for r in top]; J = len(V)
    rows = [a+b_[::-1] for a, b_ in zip(top, low)]   # 윗면을 지나 아랫면으로 돌아오는 고리
    shell('Salmon', rows, [SAM, SAF, SAE], lambda i, j: 2 if j == 0 or j >= J-2 else M_[i], e, True, fold=True)
    rib = lambda s, a, b_, n=8: [at(s, a+(b_-a)*i/n, .0012) for i in range(n+1)]
    for k, a, b_ in ((1, -.75, -.25), (3, .15, .62), (4, -.60, -.25)): pen(e, rib(-1+k*(b+g)+b*.45, a, b_), 'E9683E', .0008)
    strip3([at(-.78+.40*i/8, .66, .0014) for i in range(9)], .0019, .0010, WHITE, e); return e
def bin_salmon(p): heap(salmon_c, [(.004, .056, -.076, .10), (-.006, .030, -.060, -.14), (.006, .002, -.044, .12), (-.004, -.026, -.028, -.10), (.004, -.054, -.013, .09)], p, .18)

# --- 게살: 도톰한 다리 살. 등은 빨갛고 옆과 결이 갈라진 끝은 하얗다
CRR = toon('CrabRed', 'F2452B', 'B92418'); CRW = toon('CrabWhite', 'FFF6E8', 'E6C3AC'); CRL = 'FF9A7C'
def crab_c(p, loc, rot, v=0, l=.118, r=.0225, red=(2, 6)):
    e = piece('Crab', p, loc, rot); I, J = 15, 16
    def rad(t): return r*(.62+.38*min(1, t*5)**.6)*(1-.10*math.sin(math.pi*t*2+v)*.6)*(1 if t < .86 else 1-.30*(t-.86)/.14)
    def at(t, a, up=0): q = rad(t)+up; return (math.cos(a)*q*1.06+.0045*math.sin(math.pi*t+v*.5), (t-.5)*l, r*.80+math.sin(a)*q*.86)
    lo, hi = red   # 빨간 등이 덮는 칸 (한 칸 22.5도, 2~6이 위쪽 가운데). 경계는 톱니처럼 조금 들쭉날쭉하게
    def A(i, j): a = TAU*j/J; return a+(.07*math.sin(i*1.3+v*2) if j in (lo % J, hi % J) else 0)
    rows = [[at(i/(I-1), A(i, j)) for j in range(J)] for i in range(I)]
    shell('Crab', rows, [CRW, CRR], lambda i, j: int((j-lo) % J < hi-lo and 0 < i < I-2), e, True, 70)
    for a, t0, t1 in ((1.25, .14, .58), (1.85, .30, .74), (1.60, .60, .80)): strip3([at(t0+(t1-t0)*i/8, a, .0006) for i in range(9)], .0012, .0012, tone(CRL), e)   # 빨간 등의 옅은 결
    for a, t0, t1 in ((1.45, .16, .34), (1.15, .66, .86), (2.0, .46, .62)): pen(e, [at(t0+(t1-t0)*i/8, a, .0007) for i in range(9)], None, .0009)
    strip3([at(.12+.22*i/8, 2.15, .0010) for i in range(9)], .0015, .0008, WHITE, e); return e
def bin_crab(p): heap(crab_c, [(-.058, .024, -.090, -.50), (-.004, .030, -.086, -.44), (.050, .026, -.090, -.52), (-.034, -.018, -.050, -.46), (.022, -.020, -.046, -.52), (.066, -.022, -.060, -.46)], p, .06)

# --- 새우: 동그랗게 말린 껍질 벗긴 새우. 마디마다 주황 줄, 꼬리는 빨간 부채
SHB = toon('ShrimpBody', 'FFD0B8', 'EC9A80'); SHS = toon('ShrimpStripe', 'FF7A4C', 'D44F2C'); SHT = toon('ShrimpTail', 'E8391F', 'A82214')
def shrimp_c(p, loc, rot, v=0, s=1):
    e = piece('Shrimp', p, loc, rot); SEG, PER, J = 6, 4, 12; I = SEG*PER+1; ro = .0165*s
    def frame(t): a = math.radians(62+242*t); R = (.0275-.0040*t)*s; return a, R
    def rad(t): return ro*(1-.52*t**1.3)*(.58+.42*min(1, t*7)**.6)*(1+.075*abs(math.sin(math.pi*t*SEG)))
    def at(t, b, up=0): a, R = frame(t); q = rad(t)+up; d = R+math.cos(b)*q; return (math.cos(a)*d, math.sin(a)*d, ro*.80+math.sin(b)*q*.88)   # b: 0 = 등(바깥), 90도 = 위
    shell('Shrimp', [[at(i/(I-1), TAU*j/J) for j in range(J)] for i in range(I)], [SHB, SHS], lambda i, j: int(i % PER == PER-1), e, True, 70)
    a, R = frame(1); c = Vector((math.cos(a)*R, math.sin(a)*R, 0)); d = a+math.pi/2   # 꼬리 부채: 세 갈래
    for k, (o_, ln) in enumerate(((-.62, .021), (.50, .021), (-.05, .024))):
        q = layer(e, 'Fin', .0065*s+.0022*k); q.location = (c.x, c.y, .0065*s+.0022*k); q.rotation_euler = (0, 0, d+o_)
        P = [(x*ln*s, y*.0074*s) for x, y in ((-.10, -.30), (.45, -.85), (.86, -.80), (1, -.10), (.90, .62), (.5, .85), (-.10, .30))]; M = len(P); h = .0045*s   # 밑면까지 막아야 위에서 봐도 외곽선이 이어진다
        f = meshobj('ShrimpFin', [(x, y, 0) for x, y in P]+[(x, y, h) for x, y in P], [(j, (j+1) % M, (j+1) % M+M, j+M) for j in range(M)]+[tuple(range(M, 2*M)), tuple(range(M))[::-1]], SHT, q); f.data.set_sharp_from_angle(angle=math.radians(50)); ink(f)
    for t0, t1, b in ((.20, .31, .75), (.53, .64, .80), (.70, .80, .9)): pen(e, [at(t0+(t1-t0)*i/8, b, .0006) for i in range(9)], None, .0009*s)
    strip3([at(.06+.24*i/8, 1.15, .0010) for i in range(9)], .0017*s, .0009*s, WHITE, e); return e
def bin_shrimp(p): heap(lambda *a: shrimp_c(*a, 1.24), [(-.043, .040, -.094, 2.9), (.043, .044, -.072, 1.25), (-.041, -.036, -.048, 2.7), (.045, -.034, -.024, 1.4)], p, .14)   # 큼직하게 네 마리. 여럿 넣으면 엉켜 보인다. 꼬리는 바깥쪽 위로
SEA = [('SmokedSalmon', bin_salmon), ('Crab', bin_crab), ('Shrimp', bin_shrimp)]

# --- 샌드위치에 올린 모습: 통과 같은 조각을 그대로 겹쳐 놓는다. 덮었을 때 앞이 되는 +y로 조금 넘긴다
def sea_top(e, n, k=5, x0=-.196, dx=.098):   # k = 몇 몫
    for i in range(k):
        x = x0+dx*i; f = i % 2
        if n == 'SmokedSalmon': salmon_c(e, (x, .012, .010+.007*f), (.05, 0, 1.25+(.10, -.10, .06)[i % 3]), i, .176, .092)
        elif n == 'Crab':
            for j, (y, red) in enumerate(((.058, (-1, 5)), (-.020, (1, 6)))): crab_c(e, (x+(.026 if j else -.010), y, .002), (0, 0, math.pi/2-.52+.06*math.sin(i*2+j*1.7)), i*2+j, .124, .0225, red)   # 비스듬히 눕힌다. 세우면 덮었을 때 하얀 끝이 이빨처럼, 반듯이 눕히면 벽돌처럼 보인다
        else:
            for j in range(2): shrimp_c(e, (x+(.024 if j else -.004), -.028 if j else .056, .002+.004*f), (0, 0, (1.4 if j else 2.8)+.5*math.sin(i*2.1+j)), i, 1.13)
# SEA-END
def scene_bins(rows, zoom=62):
    sl = bpy.data.objects.new('Slope', None); col.objects.link(sl); sl.location = (0, 0, .5); sl.rotation_euler = (math.pi/4, 0, 0)
    for r, L_ in enumerate(rows):
        for k, (n, fn) in enumerate(L_): e = bin_at(n, (k-(len(L_)-1)/2)*PX*1.04, ((len(rows)-1)/2-r)*PV*1.04, sl); fn(e); bpy.context.view_layer.update(); print('TRIS', n, tris(e)); tray(e)
    for o in list(bpy.data.objects):
        if o.type == 'MESH' and o.name.startswith('Tray'):
            o.data.materials.clear(); o.data.materials.append(WOOD); o.data.materials.append(DARK); o.data.polygons[1].material_index = 1; o.modifiers.clear(); o.data.polygons.foreach_set('use_smooth', [False]*len(o.data.polygons)); ink(o)
    sun(sl.rotation_euler.to_matrix() @ Vector((-.42, .50, 1)))
if WHAT == 'big': scene_bins([SEA]); sc.render.resolution_x, sc.render.resolution_y = 1500, 620; look((0, -.86, 1.52), (0, .004, .490), 80)
elif WHAT == 'bins':
    M = dict(MEATS); scene_bins([SEA+[('Ham', M['Ham'])], [(n, M[n]) for n in ('Bacon', 'Cheddar', 'Pepperoni', 'Salami')]]); sc.render.resolution_x, sc.render.resolution_y = 1500, 740; look((0, -1.30, 2.05), (0, .0, .486), 78)
else:
    shut = WHAT == 'shut'
    for k, (n, _) in enumerate(SEA):
        root = bpy.data.objects.new('Bread_'+n, None); col.objects.link(root); root.location = ((k-1)*.70, 0, 0); b, t = baguette_c(root, 'wheat' if k == 1 else 'white', True, shut); filling(b, .72 if shut else 1); sea_top(layer(t, 'TopFill', .002), n); bpy.context.view_layer.update(); print('TOPTRIS', n, tris(t))
    sun(Vector((-.45, -.30, 1))); sc.render.resolution_x, sc.render.resolution_y = 1900, 420 if shut else 560; look((0, -2.35, 2.0), (0, .03 if shut else .05, .03), 48)
shot(f'sea_{WHAT}.png'); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, f'sea_{WHAT}.blend')); print('DONE')

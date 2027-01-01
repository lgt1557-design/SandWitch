# 재만 남은 가게의 후보 셋을 그린다 (그림만. 고른 것만 게임용으로 다시 뽑는다)
# 실행(저장소 맨 위에서): blender -b --factory-startup -P ash_shop.py -- <그림 폴더> A|B|C [사람 없이는 '빈'] [해뜰때]
# 좌표: 가게 씬(Lunch)의 카메라와 같다. x = 월드 x + 14, y = 월드 z + 18.3, z = 높이. Env_Shop.json의 자리와도 같다
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT, WHICH, *MODE = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(OUT).replace('\\', '/')
exec(open(HERE_+'/kit.py', encoding='utf8').read()); rnd = random.Random(7)
SHOP = ((0, -11.9, 15), (0, math.cos(math.radians(55)), -math.sin(math.radians(55))), 35, 0); MORAE, TOBY = (.30, 3.20), (-2.60, .25); WORLD = []
CHAR, COAL, BURN, GREY, SOOT, ASH, ASH2, PLAS = '57463D', '3E332F', '6E5646', '8C857D', 'A39C91', 'BDB6AC', 'D3CDC3', 'B9AE9C'
free = lambda x, y, r=.95: all(math.hypot(x-a, y-b) > r for a, b in (MORAE, TOBY))      # 두 사람이 설 자리는 비운다
def blob(name, x, y, rx, ry, col, z, w=.07, s=0, n=260): WORLD.append(plain(name, [(x+rx*q*math.cos(t), y+ry*q*math.sin(t), z) for i in range(n) for t in [TAU*i/n] for q in [1+w*math.sin(5*t+s)+w*.7*math.sin(9*t+2.1*s)+w*.35*math.sin(17*t+s)]], [tuple(range(n))], col))
HP = {}
def heap_paint(c):
    if c not in HP: HP[c] = toon('heap'+c[0], base=hx(c[0]), shade=(.80, .79, .80), edge=float(SUN.z)-.035, shadow=0)
    return HP[c]
def heap(x, y, rx, ry, h, s=0, col=(ASH, '958E86'), top=True):
    """재 더미. 둥글고 낮은 언덕에 색 두 단, 위쪽에 밝은 재 한 겹"""
    M, K = 72, 22; f = lambda t: 1+.10*math.sin(3*t+s)+.06*math.sin(7*t+2*s); g = lambda a: .5+.5*math.cos(math.pi*a); P = [[(x+rx*a*f(t)*math.cos(t), y+ry*a*f(t)*math.sin(t), .012+h*g(a)*(1+.16*math.sin(2*t+s)*a)) for t in (TAU*i/M for i in range(M))] for a in np.linspace(1, .0005, K)]; v, n, u = [], [], []
    def nor(a, t): e = .02; p = lambda a_, t_: np.array((rx*a_*f(t_)*math.cos(t_), ry*a_*f(t_)*math.sin(t_), h*g(a_)*(1+.16*math.sin(2*t_+s)*a_))); q = np.cross(p(a, t+e)-p(a, t-e), p(a-e, t)-p(a+e, t)); return q/max(np.linalg.norm(q), 1e-9)
    A = np.linspace(1, .0005, K)
    for j in range(K-1):
        for i in range(M):
            i2 = (i+1) % M; c = [(j, i), (j, i2), (j+1, i2), (j+1, i)]
            for q in (c[:3], [c[0], c[2], c[3]]): v += [P[a][b] for a, b in q]; n += [nor(max(A[a], .03), TAU*b/M) for a, b in q]
    n = np.array(n); n[n[:, 2] < 0] *= -1; COUNT[0] += 1; WORLD.append(soup(f'H_{COUNT[0]}', np.array(v), n, None, heap_paint(col), False, 1.1).name)
def lump(x, y, k=1.0, s=0): heap(x, y, 1.15*k, .80*k, .62*k, s); heap(x+.75*k, y-.25*k, .62*k, .46*k, .36*k, s+2); heap(x-.80*k, y-.18*k, .50*k, .36*k, .26*k, s+4)
def jag(b, x, y, z, a, d, h, col=CHAR, k=1.0, lean=(0, 0), s=1):
    """탄 기둥: 위로 갈수록 타서 가늘고, 끝이 비스듬히 갈라졌다. 위쪽은 숯, 아래쪽은 그을린 나무"""
    m = .55 if h > 1 else .4; w = lambda t: 1-.28*max(0, t-.45)/.55; rows = []
    for t in (0, m-.10, m+.06, .84): e = (x+lean[0]*t*h, y+lean[1]*t*h); rows.append([(e[0]+sx*a/2*w(t), e[1]+sy*d/2*w(t), z+t*h+(.07*sx*s if 0 < t < .8 else 0)) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    e = (x+lean[0]*h, y+lean[1]*h); tip = [(e[0]-a*.36, e[1]-d*.3, z+h*(1.0 if s > 0 else .86)), (e[0]+a*.34, e[1]-d*.3, z+h*(.86 if s > 0 else 1.0)), (e[0]+a*.30, e[1]+d*.3, z+h*.90), (e[0]-a*.30, e[1]+d*.3, z+h*.93)]
    for lo, hi, c, q in ((rows[0], rows[1], BURN, 1), (rows[1], rows[2], CHAR, 1), (rows[2], rows[3], COAL, 1), (rows[3], tip, COAL, .92)): b.add(lo+hi, [(3, 2, 1, 0), (4, 5, 6, 7)]+[(i, (i+1) % 4, 4+(i+1) % 4, 4+i) for i in range(4)], c, k*q)
def beam(b, p, q, r, col=CHAR, k=1.0):      # 쓰러진 들보
    p, q = Vector(p), Vector(q); o = b.m.copy(); d = q-p; b.m = Matrix.Translation(p) @ d.to_track_quat('X', 'Z').to_matrix().to_4x4(); L = d.length; b.box(L*.30, 0, -r/2, L*.60, r, r, col, k, .02); b.box(L*.76, 0, -r*.42, L*.34, r*.84, r*.84, COAL, k, .02); b.box(L*.96, r*.12, -r*.25, L*.10, r*.5, r*.45, COAL, k, .02); b.m = o
def boards(b, x0, x1, y0, y1, hole, pal, w=.42, gone=.0):
    """마루. hole(x, y)가 참이면 타서 없다. 끝이 들쭉날쭉하다"""
    y = y0; j = 0
    while y < y1-.05:
        x = x0-(j % 3)*.9; o_ = rnd.uniform(-1.1, 1.1)
        while x < x1:
            L = rnd.uniform(1.9, 3.1); a, c = max(x, x0), min(x+L, x1); x += L; run = None; X = np.arange(a, c+.01, .1); ok = [not hole(q+o_, y+w/2+o_*.3) for q in X]
            for q, o in zip(list(X)+[c], ok+[False]):
                if o and run is None: run = q
                if not o and run is not None:
                    if q-run > .35 and rnd.random() > gone: b.box((run+q)/2, y+w/2, -.05, q-run-.015, w-.015, .06, *rnd.choice(pal), .008)
                    run = None
        y += w; j += 1
def stones(b, x0, x1, y0, y1, hole, pal):
    y = y0
    while y < y1-.1:
        x = x0
        while x < x1-.1:
            w = min(rnd.uniform(.72, 1.05), x1-x)
            if not hole(x+w/2, y+.35): b.box(x+w/2, y+.35, -.05, w-.035, .665, .06, *rnd.choice(pal), .014)
            x += w
        y += .70
def wall(b, x, y, L, turn, H, plaster=PLAS, t=.20):
    """무너진 벽: 위가 들쭉날쭉한 회벽에 그을음. H = 왼쪽부터의 높이들"""
    o = b.m.copy(); b.m = o @ Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, 'Z'); n = len(H)-1; P = []
    for i in range(n+1): P.append((L*i/n, H[i]))
    for i in range(n):
        (a, h), (c, g) = P[i], P[i+1]; lo = .30
        for z0, z1, c_, k in ((0, 1, plaster, 1), (1, 2, '7D726A', 1)):      # 아래는 회벽, 위는 그을음
            f = lambda h_, z: 0 if z == 0 else (h_*.66 if z == 1 else h_); q = lambda u, h_, z, s: (u, s*t/2, f(h_, z)); v = [q(a, h, z0, -1), q(c, g, z0, -1), q(c, g, z1, -1), q(a, h, z1, -1), q(a, h, z0, 1), q(c, g, z0, 1), q(c, g, z1, 1), q(a, h, z1, 1)]; b.add(v, [(0, 1, 2, 3), (7, 6, 5, 4), (3, 2, 6, 7), (1, 5, 6, 2), (4, 0, 3, 7)], c_, k)
    b.box(L/2, 0, 0, L+.05, t+.10, .26, BURN, .9, .02); b.m = o
def give(b, name, size=2048, kind='prop', style=None, line=1.1, shadow=True): WORLD.append(put(baked(b, name, size, style, kind, line), flip=0, shadow=shadow))
def bits(n, x0, x1, y0, y1):      # 흩어진 숯 조각. 작고 적게
    b = vg.V()
    for i in range(n):
        x, y = rnd.uniform(x0, x1), rnd.uniform(y0, y1)
        if free(x, y, .8): b.at(x, y, 0, 0, 0, rnd.uniform(0, 180)); b.box(0, 0, 0, rnd.uniform(.16, .42), .10, .08, rnd.choice((CHAR, COAL)), 1, .01)
    b.at(); give(b, 'Bits', 512)
SM = {}
def puff(alpha, col):
    k = (alpha, col)
    if k not in SM:
        m = bpy.data.materials.new('smoke'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); e, tr, mx, o = (t.nodes.new('ShaderNode'+q) for q in ('Emission', 'BsdfTransparent', 'MixShader', 'OutputMaterial')); e.inputs[0].default_value = (*lin(hx(col)), 1); mx.inputs[0].default_value = alpha; t.links.new(tr.outputs[0], mx.inputs[1]); t.links.new(e.outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], o.inputs[0]); m.surface_render_method = 'BLENDED'; SM[k] = m
    return SM[k]
def smoke(x, y, z, h, w, s=0, alpha=.34, col='F1EDE6'):
    """가는 연기 한 줄기: 올라가며 굵어졌다가 끝이 가늘어지는 띠. 카메라를 본다"""
    d = Vector(SHOP[1]); r = Vector((1, 0, 0)); u = Vector((0, .35, .94)); n = 40; A = []
    for side in (-1, 1): A.append([Vector((x, y, z))+u*(h*t)+r*(.34*h*.28*math.sin(t*5.2+s)*(.25+t)+.10*h*t+side*w*(math.sin(math.pi*min(1, t*.94+.03))**.8)*(.35+.65*t)*(1+.20*math.sin(t*11+s+side))) for t in np.linspace(0, 1, n)])
    v = []
    for i in range(n-1): a, b_, c, e = A[0][i], A[1][i], A[1][i+1], A[0][i+1]; v += [a, b_, c, a, c, e]
    COUNT[0] += 1; WORLD.append(soup(f'S_{COUNT[0]}', np.array([tuple(q) for q in v]), np.tile(-np.array(d), (len(v), 1)), None, puff(alpha, col), False).name)
def ground(dirt, grass, scorch, ashen):
    WORLD.append(quad('Dirt', [(-30, -20, -.10), (30, -20, -.10), (30, 30, -.10), (-30, 30, -.10)], dirt))
    for q in ((-13.2, 7.6, 3.6, 3.2, 1), (12.6, 8.8, 4.0, 2.8, 2), (-11.8, -5.8, 2.6, 2.2, 3), (11.6, -4.6, 2.5, 2.6, 4)): blob('Grass', *q[:4], grass, -.09, .05, q[4])
    blob('Scorch', 0, .6, 9.9, 8.4, scorch, -.085, .045, 1.3); blob('Scorch2', 0, .6, 9.2, 7.8, ashen, -.08, .04, 2.2)
def corner_posts(b, H): 
    for x, y, h, l in H: jag(b, x, y, 0, .34, .34, h, lean=l, s=1 if x < 0 else -1)
noise = lambda x, y, s=0: math.sin(x*1.1+s)+math.sin(y*1.7+1.3*s)+.6*math.sin(x*2.3-y*1.1+s)
HALL = [(BURN, 1), (BURN, .9), (CHAR, 1.08), (BURN, 1.08)]; STONE_ = [('A59E91', 1), ('968F84', 1), ('B0A99B', 1), ('9D958A', .96)]
def sign(x, y, z, turn, tilt=8):      # 떨어진 간판: 그을린 판에 바게트 샌드위치
    b = vg.V(); b.at(x, y, z, tilt, 0, turn); b.box(0, 0, 0, 2.1, .95, .09, BURN, 1.05, .02); b.box(0, 0, .07, 1.9, .76, .03, '8A6B52', 1, .01); o = b.m.copy()
    for z_, c, w_, h_ in ((.10, 'C08B4E', .30, .05), (.13, '7F8F55', .34, .03), (.155, 'A6554A', .30, .03), (.18, 'CF9C5C', .26, .07)): b.m = o @ Matrix.Translation((0, 0, z_)); b.add([(u*math.cos(q)*.66 if abs(math.cos(q)) > 1 else .66*math.copysign(abs(math.cos(q))**.45, math.cos(q)), w_/2*math.copysign(abs(math.sin(q))**.7, math.sin(q)) if abs(math.sin(q)) > 1e-6 else 0, e) for e in (0, h_) for u in (1,) for q in (TAU*i/28 for i in range(28))], [tuple(range(28))[::-1], tuple(range(28, 56))]+[(i, (i+1) % 28, 28+(i+1) % 28, 28+i) for i in range(28)], c, 1)
    b.at(); give(b, 'Sign', 512)
def scene_A():      # 기둥만 남은 집터: 마루와 돌바닥이 남고, 둘레에 탄 기둥이 서 있다
    ground('B59F80', '8FA36E', '7E7468', '978E83'); hole = lambda x, y: noise(x*1.3, y, 1) > .85 or abs(x)+.5*noise(x*2, y, 3) > 8.0 or y+.4*noise(x*1.6, 2, 5) < -6.0
    b = vg.V(); boards(b, -8, 8, -6.4, 1.0, hole, HALL); give(b, 'Hall', 4096, 'floor_wood', shadow=False); b = vg.V(); stones(b, -7.9, 7.9, 1.05, 4.5, lambda x, y: noise(x, y, 4) > 1.9, STONE_); stones(b, -7.9, 7.9, 4.75, 8.9, lambda x, y: noise(x, y, 2) > .9, STONE_); give(b, 'Kitchen', 4096, 'floor_stone', shadow=False)
    b = vg.V(); corner_posts(b, [(-7.9, -5.9, .9, (0, 0)), (-7.9, -2.4, 2.0, (.04, 0)), (-7.9, 1.0, 1.35, (0, .05)), (-7.9, 4.6, 2.9, (0, 0)), (7.9, -5.9, 1.5, (0, 0)), (7.9, -2.4, .7, (0, 0)), (7.9, 1.0, 2.5, (-.05, 0)), (7.9, 4.6, 2.1, (0, 0)), (-4.0, 4.6, 1.6, (.05, 0)), (4.1, 4.6, 2.8, (-.03, 0)), (-2.2, -6.3, .55, (0, 0)), (2.6, -6.3, .8, (0, 0))])
    beam(b, (4.1, 4.5, 2.2), (7.3, 1.6, .16), .24); beam(b, (-6.9, -1.2, .14), (-3.6, -2.9, .12), .24); beam(b, (2.1, -3.9, .13), (5.5, -2.7, .13), .22); wall(b, -7.9, 1.2, 3.2, 90, [1.2, .8, 1.0, .5, 1.5]); wall(b, -7.7, 4.6, 3.5, 0, [1.9, 1.3, 1.5, .7, .9, .4]); wall(b, 4.3, 4.6, 3.4, 0, [.4, .7, .5, 1.1, 1.5]); give(b, 'Frame', 4096)
    lump(-5.3, 2.9, 1.15, 1); lump(5.0, .2, 1.0, 2); lump(.6, -3.6, .85, 3); lump(-5.6, -4.6, .8, 5); lump(3.2, 6.3, 1.0, 6); [blob('Pale', *q[:4], ASH, .022, .06, q[4]) for q in ((-4.9, 2.6, 2.3, .95, 1), (4.7, -.1, 2.1, .9, 2), (.5, -3.9, 2.0, .75, 4), (-5.2, -4.8, 1.9, .7, 3))]; bits(16, -7, 7, -5.5, 4); smoke(-5.3, 3.0, .45, 3.0, .24, 0); smoke(5.0, .3, .40, 2.7, .20, 2); smoke(3.2, 6.3, .4, 2.4, .2, 4)
def scene_B():      # 바만 남은 가게: 모래가 늘 서던 바가 타서 가운데가 내려앉았다. 지금 부엌에는 화덕이 없어서 돌로 남을 것은 바닥뿐이다
    ground('B59F80', '8FA36E', '7E7468', '978E83'); hole = lambda x, y: noise(x*1.2, y, 6) > .10 or y < -5.9
    b = vg.V(); boards(b, -8, 8, -6.4, 1.0, hole, HALL); give(b, 'Hall', 4096, 'floor_wood', shadow=False); b = vg.V(); stones(b, -7.9, 7.9, 1.05, 4.5, lambda x, y: False, STONE_); stones(b, -7.9, 7.9, 4.75, 8.9, lambda x, y: noise(x, y, 2) > .7, STONE_); give(b, 'Kitchen', 4096, 'floor_stone', shadow=False)
    b = vg.V(); X, Y = .30, 1.99
    for x0, x1, tilt, s_ in ((-4.5, -1.75, 3.5, 1), (2.05, 4.5, -5, -1)):      # 남은 두 토막. 안쪽 끝이 내려앉고 타들어 갔다
        L = x1-x0; b.at(X+(x0 if s_ > 0 else x1), Y, 0, 0, tilt, 0); O = lambda u: s_*u
        for i in range(5):
            cut = L-.30*((i*2) % 5)/2-.05; m = cut-.55; y = -.50+.25*i; b.box(O(m/2), y, 1.02, m, .24, .11, '7B6350', (.95, 1.03, 1, .97, 1.05)[i], .012); b.box(O(m+.26), y, 1.025, .52, .235, .10, COAL, 1, .03)
        for i in range(int((L-.45)/.27)): h = .92-(.16*((i*3) % 4)/3 if i > (L-.45)/.27-4 else 0); b.box(O(.16+.27*i), -.46, .08, .255, .06, h, CHAR if i % 3 else BURN, (1, 1.07)[i % 2], .01)
        b.box(O((L-.5)/2), 0, 0, L-.5, 1.0, .10, COAL); b.box(O(.06), 0, .05, .14, 1.06, .98, BURN, .95, .02); b.box(O(L-.75), .30, 0, .16, .16, 1.0, COAL, 1, .02)
    b.at(); beam(b, (X-1.6, Y-.25, .72), (X+.25, Y-.62, .10), .17, '6E5646'); beam(b, (X+1.95, Y+.25, .66), (X+.55, Y+.05, .10), .17, '6E5646'); give(b, 'Bar', 4096)
    b = vg.V(); corner_posts(b, [(-7.9, -5.9, .5, (0, 0)), (-7.9, 1.0, .9, (0, .05)), (-7.9, 4.6, 1.7, (.04, 0)), (7.9, -2.4, .6, (0, 0)), (7.9, 1.0, 1.1, (-.05, 0)), (7.9, 4.6, 2.2, (0, 0)), (4.1, 4.6, 1.3, (0, 0))])
    beam(b, (3.0, -1.0, .14), (6.3, -2.6, .13), .24); beam(b, (-6.9, -2.6, .13), (-4.3, -4.1, .12), .22); wall(b, 4.3, 4.6, 3.4, 0, [.5, .9, .7, 1.3, 1.6]); wall(b, -7.7, 4.6, 2.9, 0, [1.3, .8, 1.0, .5, .3]); wall(b, -7.9, -2.2, 3.0, 90, [.3, .7, .5, .9, .6]); give(b, 'Frame', 4096)
    blob('Pale', X+.1, Y-.15, 1.9, .55, ASH, .022, .06, 2); heap(X+1.05, Y-.1, .85, .50, .42, 2); heap(X-.95, Y-.25, .62, .36, .28, 4)
    lump(5.9, -.7, 1.0, 2); lump(-5.6, -.9, 1.0, 5); lump(.8, -3.9, 1.0, 3); lump(3.4, 6.4, .9, 6); [blob('Pale', *q[:4], ASH, .022, .06, q[4]) for q in ((.6, -4.2, 2.2, .8, 1), (-5.3, -1.2, 2.1, .9, 3))]
    bits(14, -7, 7, -5.5, .8); smoke(X+1.05, Y-.05, .5, 2.7, .22, 1, .42); smoke(-5.6, -.8, .55, 2.6, .20, 3)
def scene_C():      # 하얀 재에 덮인 터: 거의 다 사라지고 재가 눈처럼 덮였다. 그을린 간판 하나가 남았다
    ground('B8A78E', '9AA87F', '8B8277', 'A8A097'); blob('AshField', 0, .2, 8.4, 6.9, ASH, .004, .05, .7); 
    b = vg.V(); show_ = lambda x, y: noise(x*1.3, y*1.1, 2) < .75 or abs(x) > 7.3; boards(b, -8, 8, -6.0, 1.0, show_, HALL); give(b, 'Hall', 4096, 'floor_wood', shadow=False); b = vg.V(); stones(b, -7.9, 7.9, 1.05, 4.5, lambda x, y: noise(x, y, 5) < .15, STONE_); give(b, 'Kitchen', 4096, 'floor_stone', shadow=False)
    for q in ((-3.6, -3.4, 2.1, .8, 1), (3.9, 2.6, 1.7, .7, 2), (1.2, -1.2, 1.5, .55, 4), (-5.6, 3.6, 1.5, .6, 5), (5.6, -3.9, 1.6, .7, 6)): blob('Pale', *q[:4], ASH2, .018, .06, q[4])
    b = vg.V(); corner_posts(b, [(-7.9, -5.6, .45, (0, 0)), (-7.9, -1.0, .6, (0, 0)), (-7.9, 4.6, 1.5, (.06, 0)), (7.9, -3.0, .5, (0, 0)), (7.9, 1.0, .8, (0, 0)), (7.9, 4.6, 1.2, (-.05, 0)), (1.9, 4.6, .6, (0, 0))]); wall(b, -7.7, 4.6, 2.6, 0, [1.1, .6, .8, .3]); wall(b, 5.4, 4.6, 2.3, 0, [.3, .6, .4, .9]); give(b, 'Frame', 2048)
    lump(-5.4, 1.4, 1.5, 1); lump(5.2, 1.0, 1.55, 2); lump(-3.9, -4.3, 1.15, 3); lump(4.4, -4.0, 1.05, 5); lump(-.8, 6.4, 1.2, 6); sign(1.5, -2.2, .05, -14, 5); heap(2.45, -2.62, .80, .42, .30, 2); bits(9, -6.5, 6.5, -5.3, 4); smoke(-5.4, 1.5, .6, 2.9, .22, 0, .40); smoke(5.2, 1.1, .6, 2.6, .20, 2, .40)
globals()['scene_'+WHICH](); P_ = []
if '빈' not in MODE:
    VI = ART+'Characters/Villagers/'; P_ += shopper('Witch', *MORAE, .01, 1.5, turn=-14, face='Normal', home=GA); P_ += shopper('Beaver', *TOBY, .01, 1.5, turn=38, home=VI)
    for x, y in (MORAE, TOBY): P_.append(plain('Foot', [(x+.44*math.cos(TAU*i/40), y+.26*math.sin(TAU*i/40), .03) for i in range(40)], [tuple(range(40))], '6F665C'))
name = f'재_{WHICH}'+('_빈' if '빈' in MODE else ''); snap(name, WORLD+P_, clear=False, view=SHOP)
if '해뜰때' in MODE:      # 해가 뜰 때의 빛: 오른쪽 위에서 따뜻한 빛, 왼쪽 아래는 푸른 그늘
    i = bpy.data.images.load(f'{OUT}/{name}.png'); W, H = i.size; a = np.array(i.pixels[:], np.float32).reshape(H, W, 4); y, x = np.mgrid[0:H, 0:W]; t = np.clip((x/W*.6+y/H*.7-.15), 0, 1)[..., None]; a[..., :3] = np.clip(a[..., :3]*(np.array((.80, .82, .98))*(1-t)+np.array((1.16, 1.0, .80))*t), 0, 1); i.pixels[:] = a.ravel(); i.filepath_raw = f'{OUT}/{name}_해뜰때.png'; i.file_format = 'PNG'; i.save()

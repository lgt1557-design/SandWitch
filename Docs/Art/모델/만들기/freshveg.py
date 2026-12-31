# 버섯과 루꼴라의 썬 조각과 통에 담긴 모습 (2026-12-31). 지금 게임은 양파와 양상추의 모형에 색만 입혀 쓴다. 그림체는 basicfoods.py(두 단 명암, 굵은 갈색 외곽선)와 같다
# 실행: blender -b --factory-startup -P freshveg.py -- <출력 폴더> <bins|big|open>
#   bins: 통에 담아 지금 재료와 나란히 / big: 새 재료만 크게 / open: 빵에 올린 모습을 지금 재료와 나란히
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix
ARGS = sys.argv[sys.argv.index('--')+1:]; ARGS[0] = os.path.abspath(ARGS[0]); WHAT = ARGS[1]; HERE = os.path.dirname(os.path.abspath(__file__)); __file__ = os.path.join(HERE, 'basicfoods.py'); sys.argv = sys.argv[:sys.argv.index('--')+1]+[ARGS[0], 'none']
src, sea = (open(os.path.join(HERE, n), encoding='utf-8').read() for n in ('basicfoods.py', 'seafoods.py')); exec(compile(src[:src.index("ONLY = None\nif MODE in")], 'basicfoods.py', 'exec'))
exec(compile(sea[sea.index('def scene_bins'):sea.index("if WHAT == 'big'")], 'seafoods.py', 'exec'))
# FRESH-BEGIN (내보내기 코드가 여기서부터 FRESH-END까지 읽어 쓴다)
def smooth(P, k=4):      # 점들을 부드럽게 잇는 닫힌 곡선
    n = len(P); out = []
    for i in range(n):
        a, b, c, d = (Vector(P[(i+j) % n]) for j in (-1, 0, 1, 2))
        for t in (j/k for j in range(k)): out.append(tuple(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)))
    return out
def inset(P, w):      # 테두리를 안으로 w만큼
    n = len(P); out = []
    for i in range(n): d = Vector(P[(i+1) % n])-Vector(P[i-1]); d.normalize(); out.append((P[i][0]-d.y*w, P[i][1]+d.x*w))
    return out
def plate_c(n, P, h, m, e, bevel=.0022):      # 모서리를 조금 깎은 납작한 조각
    N = len(P); Q = inset(P, bevel); vs = [(*q, 0) for q in P]+[(*q, h-bevel) for q in P]+[(*q, h) for q in Q]
    fs = [(j*N+i, j*N+(i+1) % N, (j+1)*N+(i+1) % N, (j+1)*N+i) for j in range(2) for i in range(N)]+[tuple(range(2*N, 3*N)), tuple(range(N))[::-1]]
    o = meshobj(n, vs, fs, m, e); o.data.set_sharp_from_angle(angle=math.radians(50)); return ink(o)

# --- 버섯: 세로로 저민 양송이. 연한 갈색 갓 껍질, 크림색 속살, 갈색 주름
MSK = toon('MushSkin', 'D3A06A', '9A683C'); MFA = toon('MushFace', 'FFF0D6', 'E3C49C'); MGI = toon('MushGill', 'A87448', '7C5030'); MLI = 'E9CFA8'
CAPR = [(.0, .038), (-.020, .034), (-.034, .021), (-.040, .004), (-.037, -.007), (-.026, -.009), (-.013, -.006), (-.0105, -.020), (-.0125, -.034), (.0, -.038), (.0125, -.034), (.0105, -.020), (.013, -.006), (.026, -.009), (.037, -.007), (.040, .004), (.034, .021), (.020, .034)]
def mushroom_c(p, loc, rot, v=0, s=1.):
    e = piece('Mushroom', p, loc, rot); h = .0105; w = 1+.05*math.sin(v*2.3); P = smooth([(x*s*w, y*s) for x, y in CAPR], 3); plate_c('MushBody', P, h, MSK, e)
    I = [(x*.86, (y-.004)*.86+.0025) if y > -.0085 and abs(x) > .0135 or y > -.004 else (x*.80, y*.93) for x, y in smooth(CAPR, 3)]
    flat('MushFace', [(x*s*w, y*s) for x, y in I], h+.0005, MFA, e)
    for sd in (-1, 1): flat('MushGill', [(sd*x*s*w, y*s) for x, y in ((.0135, .0035), (.022, .0045), (.031, .002), (.029, -.0035), (.021, -.0045), (.0135, -.002))][::sd], h+.0010, MGI, e)
    pen(e, [(q*s, h_, h+.0013) for q, h_ in ((-.005, -.028*s), (-.0042, -.020*s), (-.0046, -.012*s))], MLI, .0009); strip3([((-.024+.020*t)*s, (.017+.0085*math.sin(math.pi*t*.6))*s, h+.0013) for t in (i/6 for i in range(7))], .0012, .0012, tone(MLI), e)
    strip3([(math.cos(a)*.0365*s*w, math.sin(a)*.0335*s, h+.0009) for a in (math.radians(112+34*i/8) for i in range(9))], .0014, .0010, WHITE, e); return e
def bin_mushroom(p): heap(lambda *a: mushroom_c(*a, 1.16), [(-.046, .040, -.092, .35), (.042, .044, -.088, -.30), (.0, -.004, -.074, .1), (-.050, -.030, -.060, -.45), (.050, -.026, -.056, .5), (.006, .046, -.050, 2.9), (-.028, .012, -.034, .55), (.036, .008, -.028, -.6), (.002, -.040, -.020, .12)], p, .12)

# --- 루꼴라: 톱니처럼 깊게 파인 길쭉한 잎. 잎끝이 넓고 둥글다
ARL = toon('ArugLeaf', '6DB02F', '3B7D22', edge=.60); ARD = toon('ArugLeaf2', '539A2B', '2C671C', edge=.60); ARV = toon('ArugVein', 'D3EC9C', '9CC65A', edge=.70)
HALF_ = [(-.074, .0024), (-.050, .0030), (-.042, .0052), (-.038, .0180), (-.030, .0215), (-.023, .0165), (-.020, .0068), (-.013, .0072), (-.008, .0225), (.002, .0260), (.010, .0195), (.013, .0090), (.020, .0100), (.026, .0240), (.040, .0290), (.054, .0250), (.066, .0140), (.071, .0)]
def arugula_c(p, loc, rot, v=0, s=1., m=None):      # +y가 잎끝
    e = piece('Arugula', p, loc, rot); L_ = [(HALF_[0][0], .0024)]
    for (y0, w0), (y1, w1) in zip(HALF_, HALF_[1:]): L_ += [(y0+(y1-y0)*j/2, w0+(w1-w0)*j/2) for j in (1, 2)]
    z = lambda y, u: .010*math.sin(math.pi*(y+.074)/.145)+.0060*abs(u)**1.6*math.sin(y*95+v*1.9+(1 if u > 0 else 0))-.0030*u*u; bend = lambda y: .010*math.sin((y+.074)*13+v*1.3)-.006
    U = (-1, -.55, 0, .55, 1); J = len(U); top = [((w*u+bend(y))*s, (y-.004*abs(u))*s, z(y, u)*s) for y, w in L_ for u in U]; M = len(top); vs = top+[(x, y, q-.0034) for x, y, q in top]; K = len(L_); f = []
    for i in range(K-1):
        for j in range(J-1): a, b = i*J+j, (i+1)*J+j; f += [(a, a+1, b+1, b), (M+b, M+b+1, M+a+1, M+a)]
        a, b = i*J, (i+1)*J; f += [(a, b, M+b, M+a), (b+J-1, a+J-1, M+a+J-1, M+b+J-1)]
    f += [(j+1, j, M+j, M+j+1) for j in range(J-1)]
    o = meshobj('Leaf', vs, f, m or (ARD if v % 3 == 1 else ARL), e); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.00005); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); ink(o)
    at = lambda y, u, w: ((w*u+bend(y))*s, y*s, z(y, u)*s+.0014); K2 = 16; l, r = [], []
    for i in range(K2+1): y = -.074+.128*i/K2; w = (.0030-.0024*i/K2)*s; x, y_, q = at(y, 0, 0); l.append((x-w, y_, q)); r.append((x+w, y_, q))
    meshobj('Vein', l+r, [(i, i+K2+1, i+K2+2, i+1) for i in range(K2)], ARV, e)
    for y, w in ((-.038, .020), (-.004, .026), (.030, .028)):
        for sd in (-1, 1): strip3([at(y-.006+.010*t, sd*.80*t, w) for t in (j/6 for j in range(7))], .0011, .0011, ARV, e)
    return e
def bin_arugula(p): heap(lambda *a: arugula_c(*a, 1.12), [(-.040, .012, -.080, .16), (.042, .010, -.076, -.18), (.002, .016, -.064, .02), (-.032, -.006, -.046, -.24), (.036, -.004, -.040, .26), (.002, -.012, -.022, -.06)], p, .08)
def one_fresh(n, e):      # 키 한 번에 올라가는 한 몫. 자리는 basicfoods_export.py의 one_veg와 같은 방식
    if n == 'Mushroom':
        for i in range(2): mushroom_c(e, (-.040+.080*i, -.040+.010*i, .024+.003*i), (.10, .06, (.16, -.20)[i]), i, 1.02)
    else:
        for i in range(3): arugula_c(e, (-.052+.052*i, -.036+.008*(i % 2), .040+.004*(i % 2)), (.10, 0, math.pi+(.30, -.05, -.34)[i]), i, .92)
FRESH = [('Mushroom', bin_mushroom), ('Arugula', bin_arugula)]
# FRESH-END
V = dict(FOODS); NEAR = [(n, V[n]) for n in ('Onion', 'Lettuce', 'Tomato', 'Cucumber')]
if WHAT == 'big': scene_bins([FRESH]); sc.render.resolution_x, sc.render.resolution_y = 1200, 700; look((0, -.86, 1.52), (0, .004, .490), 105)
elif WHAT == 'bins': scene_bins([FRESH+NEAR]); sc.render.resolution_x, sc.render.resolution_y = 1900, 420; look((0, -1.30, 2.05), (0, .0, .486), 47)
else:
    ex = open(os.path.join(HERE, 'basicfoods_export.py'), encoding='utf-8').read(); exec(compile('T_ = .10\n'+ex[ex.index('def one_veg'):ex.index("    else: drizzle(e, {'Mayo'")], 'one', 'exec'))
    for k, n in enumerate(('Onion', 'Mushroom', 'Lettuce', 'Arugula')):
        root = bpy.data.objects.new('Bread_'+n, None); col.objects.link(root); root.location = ((k-1.5)*.62, 0, 0); b, t = baguette_c(root, 'white', True, False)
        for j in (-1, 0, 1): e = layer(b, 'One', .050); e.location = (j*.15, 0, .050-.02 if k != 2 else .058); (one_veg if k % 2 == 0 else one_fresh)(n, e)
    sun(Vector((-.45, -.30, 1))); sc.render.resolution_x, sc.render.resolution_y = 1900, 520; look((0, -2.35, 2.0), (0, .03, .03), 42)
sc.render.film_transparent = False; bg.inputs[0].default_value = (*rgb('C99A60'), 1); bg.inputs[1].default_value = 0
sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.color_mode = 'RGB'; shot({'big': '가까이.jpg', 'bins': '통.jpg', 'open': '빵.jpg'}[WHAT]); print('RESULT 끝', WHAT)

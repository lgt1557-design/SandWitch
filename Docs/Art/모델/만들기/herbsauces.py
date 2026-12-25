# 4라운드 약초 소스 두 가지 (2026-12-25, 사용자): Sleepy = 짙은 남색 소스 속 라벤더 Z, Zippy = 주황 소스 속 반짝이는 E
# 실행: blender -b --factory-startup -P herbsauces.py -- <출력 폴더> <bins|open|shut|one_Sleepy|one_Zippy>
# 모양을 만드는 함수는 basicfoods.py를 그대로 쓴다 (같은 외곽선, 두 단 명암)
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix
ARGS = sys.argv[sys.argv.index('--')+1:]; WHAT = ARGS[1]
HERE = os.path.dirname(os.path.abspath(__file__)); __file__ = os.path.join(HERE, 'basicfoods.py')
sys.argv = sys.argv[:sys.argv.index('--')+1]+[ARGS[0], 'none']
src = open(__file__, encoding='utf-8').read(); exec(compile(src[:src.index("ONLY = None\nif MODE in")], 'basicfoods.py', 'exec'))

NAVY = toon('SleepySauce', '323A8C', '1E2260', ('272D74', '181B4E'), .60); NAVYL = toon('SleepyLine', '323A8C', '1E2260')
ORNG = toon('ZippySauce', 'FF7A1A', 'CC4E0C', ('EC6410', 'B8430A'), .60); ORNGL = toon('ZippyLine', 'FF7A1A', 'CC4E0C')
ZTOP = toon('ZTop', 'D9C6FF', 'A98FE6'); ZSIDE = toon('ZSide', '9A7FDC', '7259B8')
ETOP = toon('ETop', 'FFF08A', 'FFD23E'); ESIDE = toon('ESide', 'FFB81F', 'DB8A10')
STAR = plain('Sparkle', 'FFFFFF')
# 글자 모양 (가로 1 x 세로 1.15, 가운데 0). 게임에서 20픽셀쯤이라 획을 굵게
ZP = [(-.5, .575), (.5, .575), (.5, .27), (-.06, -.27), (.5, -.27), (.5, -.575), (-.5, -.575), (-.5, -.27), (.06, .27), (-.5, .27)][::-1]
EP = [(-.46, .575), (.46, .575), (.46, .29), (-.13, .29), (-.13, .145), (.36, .145), (.36, -.145), (-.13, -.145), (-.13, -.29), (.46, -.29), (.46, -.575), (-.46, -.575)][::-1]
HERB = {'Sleepy': (NAVY, NAVYL, '151842', ZP, ZSIDE, ZTOP), 'Zippy': (ORNG, ORNGL, 'B8430A', EP, ESIDE, ETOP)}

def star(p, x, y, z, s):   # 네 갈래 반짝임
    flat('Sparkle', [(x+math.cos(a)*r, y+math.sin(a)*r) for a, r in ((TAU*i/8+math.pi/2, s if i % 2 == 0 else s*.26) for i in range(8))], z, STAR, p)
def letter(p, kind, mat, s, h=.009, sparkle=0):   # mat: 놓을 자리와 방향 (글자는 xy 평면, 앞이 +z)
    _, _, _, P, side, top = HERB[kind]; e = layer(p, 'Letter'+kind); e.matrix_local = mat
    plate('Letter', [(x*s, y*s) for x, y in P], h, side, top, e)
    g = s*.055   # 왼쪽 위 획의 흰 하이라이트
    flat('Glint', [(-.38*s, .43*s-g), (-.05*s, .43*s-g*.6), (-.05*s, .43*s+g*.6), (-.38*s, .43*s+g)], h+.0006, WHITE, e)
    if sparkle: star(e, .44*s, .52*s, h+.0060, s*.36*sparkle)
    return e
def on(pos, n, turn, sink=.0):   # 표면 위: n 방향을 보고 turn만큼 돌림
    n = Vector(n).normalized(); y = (Vector((0, 1, 0))-n*n.y); y = y.normalized() if y.length > .2 else Vector((0, 0, 1)); x = y.cross(n)
    return Matrix.Translation(Vector(pos)-n*sink) @ Matrix((x, y, n)).transposed().to_4x4() @ Matrix.Rotation(turn, 4, 'Z')

# --- 통에 담긴 모습: (x, y, 크기, 돌림)
SPOTS = {'Sleepy': [(-.034, .030, .054, .22), (.036, .042, .042, -.26), (.034, -.022, .050, .16), (-.036, -.038, .042, -.20), (.004, -.066, .026, .30), (-.006, .070, .024, -.2), (.068, .012, .022, .2)],
         'Zippy': [(-.036, .032, .052, -.16), (.036, .038, .044, .24), (.032, -.028, .050, -.16), (-.036, -.038, .042, .20), (.000, -.068, .026, -.28), (.000, .072, .024, .15), (.070, .008, .022, -.2)]}
def bin_herb(kind):
    def fn(p):
        m, _, pen_c, *_ = HERB[kind]; at, ph = sauce(kind, p, m, 2.4, groove=.8); pen_sauce(at, ph, SPANS[:5], pen_c, p)
        for a0, a1, k in ((108, 150, 2), (285, 312, 2)): a = math.radians(a0); glint_on(at, a, math.radians(a1), (k-a/TAU)/2.4, 2.4, .015, p)
        R = lambda a: .0915/((abs(math.cos(a))**3.4+abs(math.sin(a))**3.4)**(1/3.4))
        def z(x, y): a = math.atan2(y, x); q = min(.98, math.hypot(x, y)/R(a)); return -.046+.042*(1-q**3.2)
        for i, (x, y, s, t) in enumerate(SPOTS[kind]):
            d = .012; n = (-(z(x+d, y)-z(x-d, y))/(2*d)*.5, -(z(x, y+d)-z(x, y-d))/(2*d)*.5, 1)
            letter(p, kind, on((x, y, z(x, y)+.0035), n, t, .005), s, .009, sparkle=(kind == 'Zippy')*(1 if i in (0, 2) else .8 if i == 1 else 0))
    return fn

# --- 샌드위치에 뿌린 모습: 다른 소스보다 굵은 물결과 글자
def melt(name, tubes, blobs, m, p):   # 여러 줄기를 하나로 녹여 붙인다
    objs = [tube('t', P, r, m, p) for P, r in tubes]+[blob('b', s, c, m, p, 2) for s, c in blobs]
    bm = bmesh.new(); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); inv = p.matrix_world.inverted()
    for o in objs: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(inv @ o.matrix_world); bm.from_mesh(me)
    for o in objs: bpy.data.objects.remove(o)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); col.objects.link(o); o.parent = p; me.materials.append(m)
    r = o.modifiers.new('r', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = .0030; r.use_smooth_shade = True; s = o.modifiers.new('s', 'SMOOTH'); s.factor = .5; s.iterations = 4; ink(o, .0024); return o
def herb_drizzle(e, kind, z=.082, y=-.022, amp=.017, X=.240):
    m = HERB[kind][1]; N_ = 50; path = [(-X+2*X*i/N_, y-amp*math.cos(math.pi*i/6), z) for i in range(N_+1)]
    melt(kind+'Drizzle', [(path, .0150)], [((.019, .019, .014), path[0]), ((.019, .019, .014), path[-1])], m, e)
    for i in range(7):   # 물결의 등성이와 골마다 하나씩, 소스에 반쯤 잠기게
        j = 4+7*i; x, yy, _ = path[min(N_, j)]
        letter(e, kind, on((x, yy, z+.0135), (0, -.60, 1), (.2, -.22, .12)[i % 3], .004), .037, .010, sparkle=(kind == 'Zippy')*(i % 2 == 0)*1.0)
# --- 덮은 뒤: 윗빵 바로 밑에서 나와 야채를 덮으며 흘러내린 소스. 글자는 높이·크기·기울기가 제각각 (2026-12-25 사용자)
FLOW = [(-.060, .064), (-.086, .058), (-.104, .040), (-.115, .016), (-.120, -.010), (-.120, -.036), (-.117, -.062)]   # 옆에서 본 길: (앞뒤, 아래 빵 자른 면에서의 높이)
RUNS = [(-.222, .28), (-.196, .44), (-.166, .33), (-.138, .465), (-.108, .38), (-.082, .43), (-.054, .34), (-.022, .475), (.010, .42), (.036, .32), (.064, .455), (.094, .36), (.122, .44), (.150, .47), (.180, .35), (.204, .46), (.226, .29)]   # (자리, 흘러내린 길이). .48이면 아래 빵 옆면에서 끝나 도마에 닿지 않는다 (2026-12-25 사용자)
LETTERS = {'Sleepy': [(-.192, .30, .036, .35), (-.134, .37, .038, -.28), (-.078, .25, .040, .16), (-.018, .375, .036, .22), (.046, .27, .038, -.38), (.104, .35, .040, .24), (.170, .31, .036, -.20)],
           'Zippy': [(-.196, .27, .036, -.25), (-.138, .37, .040, .22), (-.080, .26, .036, -.34), (-.022, .375, .038, .16), (.040, .28, .040, -.14), (.098, .37, .034, .32), (.160, .33, .040, -.18)]}
def herb_drip(b, kind):
    m = HERB[kind][1]; K = len(FLOW)-1
    def F(x, t, up=0):
        q = max(0, min(K-1e-6, t*K)); i = int(q); f = q-i; g = lambda j: FLOW[max(0, min(K, j))]
        c = [.5*(2*g(i)[a]+(g(i+1)[a]-g(i-1)[a])*f+(2*g(i-1)[a]-5*g(i)[a]+4*g(i+1)[a]-g(i+2)[a])*f*f+(3*g(i)[a]-g(i-1)[a]-3*g(i+1)[a]+g(i+2)[a])*f**3) for a in (0, 1)]
        d = [g(i+1)[a]-g(i)[a] for a in (0, 1)]; n = Vector((0, d[1], -d[0])).normalized(); r = taper(x/(L/2))/taper(0)
        return Vector((x, c[0]*(.25+.75*r), BH+c[1]))+n*up, n
    e = layer(b, 'Drip'); tubes = []; blobs = []
    ends = sorted(RUNS); N_ = 40
    for i in range(N_+1):   # 위쪽은 이어진 한 장
        x = -.228+.456*i/N_; tubes.append(([F(x, .30*j/4+.03*math.sin(i*.9)*(j == 4))[0] for j in range(5)], .0085))
    for i, (x, t) in enumerate(ends):   # 아래로 갈수록 갈라져 방울이 된다
        r = .0092+.0030*(t > .45)+.0014*math.sin(i*2.3); tubes.append(([F(x+.004*math.sin(j*.7+i), t*j/12, .001)[0] for j in range(13)], r)); c, _ = F(x+.004*math.sin(12*.7+i), t, .002); blobs.append(((r*1.28, r*1.1, r*1.45), c))
    melt(kind+'Drip', tubes, blobs, m, e)
    for i, (x, t, s, turn) in enumerate(LETTERS[kind]):
        c, n = F(x, t, .0165); letter(e, kind, on(c, n+Vector((.12*math.sin(i*2.1), 0, .35)), turn, .003), s*.75, .008, sparkle=(kind == 'Zippy')*(i % 3 == 1)*1.1)

if WHAT == 'bins' or WHAT.startswith('one_'):
    sl = bpy.data.objects.new('Slope', None); col.objects.link(sl); sl.location = (0, 0, .5); sl.rotation_euler = (math.pi/4, 0, 0); one = WHAT[4:]
    L_ = [('HoneyMustard', bin_honey), ('SweetChilli', bin_chilli), ('Sleepy', bin_herb('Sleepy')), ('Zippy', bin_herb('Zippy'))]; L_ = [q for q in L_ if not one or q[0] == one]
    for k, (n, fn) in enumerate(L_): e = bin_at(n, (k-(len(L_)-1)/2)*PX*1.04, 0, sl); fn(e); bpy.context.view_layer.update(); print('TRIS', n, tris(e)); tray(e)
    for o in list(bpy.data.objects):
        if o.type == 'MESH' and o.name.startswith('Tray'):
            o.data.materials.clear(); o.data.materials.append(WOOD); o.data.materials.append(DARK); o.data.polygons[1].material_index = 1; o.modifiers.clear(); o.data.polygons.foreach_set('use_smooth', [False]*len(o.data.polygons)); ink(o)
    sun(sl.rotation_euler.to_matrix() @ Vector((-.42, .50, 1))); sc.render.resolution_x, sc.render.resolution_y = (400, 400) if one else (1800, 520); look((0, -.86, 1.52), (0, .004, .490), 92 if one else 34)
else:
    shut = WHAT == 'shut'
    for k, (kind, n, herb) in enumerate((('white', 'Turkey', 'Sleepy'), ('wheat', 'Pepperoni', 'Zippy'))):
        if len(ARGS) > 2 and ARGS[2] != herb: continue
        root = bpy.data.objects.new('Bread_'+herb, None); col.objects.link(root); root.location = ((k-.5)*.70, 0, 0); b, t = baguette_c(root, kind, True, shut)
        rest_veg(b, CHIL if k else HONL, .72 if shut else 1); rest_top(t, n); bpy.context.view_layer.update()
        if shut: herb_drip(b, herb)
        else: f = layer(b, 'Herb', BH); herb_drizzle(f, herb); bpy.context.view_layer.update(); print('TRIS', herb, tris(f))
    sun(Vector((-.45, -.30, 1))); sc.render.resolution_x, sc.render.resolution_y = 1800, 560 if shut else 760; look((0, -2.35, 2.0), (0, 0 if shut else .03, .05), 66)
if len(ARGS) > 2: WHAT += '_'+ARGS[2]
shot(f'herb_{WHAT}.png'); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, f'herb_{WHAT}.blend')); print('DONE')

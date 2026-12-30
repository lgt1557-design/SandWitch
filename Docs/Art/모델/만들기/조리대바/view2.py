# 바 후보를 게임 카메라로 낮과 밤에 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 결과폴더 A|B|C|D|E|지금 (D 저장: 정한 바를 게임용 파일로, D 확인: 그 파일로 찍기)
# 밤은 마을과 같은 방법(Sandwich/Village Night: 화면 전체에 밤하늘 색을 곱하고 등불 자리마다 빛을 더함)을 그림에 계산해 넣는다
import sys, os; HB = os.path.dirname(os.path.abspath(__file__)); A2 = sys.argv[sys.argv.index('--')+1:]; OUT2 = os.path.abspath(A2[0]); K2 = A2[1]; sys.dont_write_bytecode = True
sys.argv = ['x', '--', OUT2, '없음']; __file__ = os.path.join(HB, '../뒤쪽건물/view.py'); exec(compile(open(__file__, encoding='utf-8').read(), '가게', 'exec'))
sys.path.insert(0, HB); import bar2, lamps as lp, split as sp
from bpy_extras.object_utils import world_to_camera_view
game('Env_Shop', -14, -18.3, skip=('Wall_Front', 'Signs', 'Wall_Mid', 'Pickup', 'Lamps')); game('Prop_ShopEntry', -14, -18.3)
for x in (-17.2, -14.2, -11.2): game('Prop_GuestTable', x, -19.9); game('Prop_GuestTable', x, -23.3)
if os.environ.get('OUTER'):      # 외벽을 낮춰 보는 시안: OUTER=높이. 옆벽과 뒷벽을 그 높이에서 자르고 맨 위 보를 다시 얹는다
    import bmesh; OH = float(os.environ['OUTER']); bpy.context.view_layer.update(); beams = []
    for o in [q for q in bpy.data.objects if q.name.split('.')[0] in ('Wall_Left', 'Wall_Right', 'Wall_Back', 'Floor_Hall')]:      # 모서리 기둥은 Floor_Hall에 붙어 있다
        P = [o.matrix_world @ v.co for v in o.data.vertices]; T = [p for p in P if p.z > 2.9]; G = []
        for p in T: g = next((g for g in G if (g[0]-p).length < .8), None) if o.name.startswith('Floor') else G[0] if G else None; g.append(p) if g else G.append([p])
        beams += [[f(p[i] for p in g) for i in (0, 1) for f in (min, max)]+[.01 if o.name.startswith('Floor') else 0] for g in G]; print('RESULT 보', o.name, len(G))
        if OH < 3:
            bm = bmesh.new(); bm.from_mesh(o.data); M = o.matrix_world.inverted(); bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:], plane_co=M @ Vector((0, 0, OH-.1)), plane_no=(o.matrix_world.to_3x3().transposed() @ Vector((0, 0, 1))).normalized(), clear_outer=True); bm.to_mesh(o.data); bm.free()
    if OH < 3:
        cap = vg.V(); [cap.box((x0+x1)/2, (y0+y1)/2, OH-.24, x1-x0, y1-y0, .24+e, sp.TIM, 1.03) for x0, x1, y0, y1, e in beams]; put(cap, '외벽 보', 0, 0, 2048, vg.WOOD, line=.0105)
    lp.SPOT = ((-18.583, lp.Y, -14.125, 0), (-9.43, lp.Y, -14.125, 0))+tuple((x, min(y, OH-.42), z, t) for x, y, z, t in lp.SPOT[2:]); lp.WALL = [s[:3] for s in lp.SPOT]      # 앞의 둘은 짜임을 맞춘 벽의 기둥 위
put(sp.make(style=A2[3] if A2[3:] else None), '벽', 0, 0, 2048, vg.WOOD, line=.0105); game('Prop_MeatPrep', -12.6, -9.9, 90); game('Prop_VegPrep', -12.6, -7.7, 90); game('Prop_Bed', *rm.BED)
AT = (-13.7, 0, -16.31); base = Matrix.Translation(U(*AT))
def grab(path, f): 
    L = [o for o in bring_in(path) if o.type == 'MESH']; keep = [o for o in L if f(o.name.split('.')[0])]
    for o in L:
        if o not in keep: bpy.data.objects.remove(o)
    return keep
def show(o, name, t, line): o.data.materials.clear(); o.data.materials.append(toonmat(name, tex(t), 0)); outline(o, line)
if K2 == '지금':
    game('Prop_Bar', AT[0], AT[2]); game('Prop_BreadShelf', -21.37, -15, 90)
    for o in grab('Props/Counter_Vegetable/Prop_Counter_Vegetable.fbx', lambda n: True):
        show(o, o.name, 'Props/Counter_Vegetable/Prop_Counter_Vegetable_BaseColor.png' if o.name.startswith('Food') else 'Env/Shop/T_Shop_Counter_Color.png', .0065); o.matrix_world = base @ o.matrix_world
elif A2[2:3] == ['확인']:      # 저장한 게임용 파일을 게임 카메라로 찍는다
    for o in grab('Env/Shop/Prop_CounterBar.fbx', lambda n: True):
        m = o.data.materials[0].name.split('.')[0]; show(o, m, f'Env/Shop/{m.replace("M_", "T_")}_Color.png' if m[0] == 'M' else f'Props/{m[5:]}/{m}_BaseColor.png', .0105 if m == 'M_Shop_CounterBar' else .006); o.matrix_world = base @ o.matrix_world
    K2 += '_게임'+''.join(A2[3:])
else:
    b, spots, loaves = (bar2.sketch if K2 in 'DE' else bar2.build)(K2); put(b, '바'+K2, AT[0], AT[2], 4096, vg.WOOD, line=.0105)
    F2 = {}
    for kind, d in (('meat', 'Counter_Meat'), ('veg', 'Counter_Vegetable')):
        for o in grab(f'Props/{d}/Prop_{d}.fbx', lambda n: n.startswith('Food')): F2[o.name.split('.')[0][5:]] = o; show(o, o.name, f'Props/{d}/Prop_{d}_BaseColor.png', .006)
    un = Matrix.Rotation(math.radians(-45), 4, 'X')      # 지금 조리대의 칸은 45도로 기울어 있다. 눕힌다
    for n, (x, y, z, a) in spots:
        o = F2.pop(n); P = [un @ o.matrix_world @ v.co for v in o.data.vertices]; lo = [min(p[i] for p in P) for i in range(3)]; hi = [max(p[i] for p in P) for i in range(3)]
        s = min(.36/(hi[0]-lo[0]), .28/(hi[1]-lo[1])); c0 = Vector(((lo[0]+hi[0])/2, (lo[1]+hi[1])/2, lo[2]))
        o.matrix_world = base @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(a), 4, 'X') @ Matrix.Scale(s, 4) @ Matrix.Translation(-c0) @ un @ o.matrix_world
    for o in F2.values(): bpy.data.objects.remove(o)
    # 빵: 보관대의 빵(씨까지)을 떼어 온다
    src = grab('Env/Shop/Prop_BreadShelf.fbx', lambda n: True)[0]; me = src.data; par = list(range(len(me.vertices)))
    def root(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for e in me.edges: par[root(e.vertices[0])] = root(e.vertices[1])
    isl = {}
    for i in range(len(par)): isl.setdefault(root(i), []).append(i)
    co = [src.matrix_world @ v.co for v in me.vertices]; box = lambda g: [f(co[i][k] for i in g) for k in range(3) for f in (min, max)]
    big = sorted((box(g), g) for g in isl.values() if len(g) == 97); small = [(box(g), g) for g in isl.values() if len(g) != 97 and max(box(g)[1]-box(g)[0], box(g)[3]-box(g)[2], box(g)[5]-box(g)[4]) < .12]
    import bmesh; from mathutils.bvhtree import BVHTree
    KINDS = [(.2, 2), (-.3, .16), (-1, -.24)]; loaf = []
    for lo_, hi_ in KINDS:
        bx, g = max((q for q in big if lo_ <= q[0][2] < hi_), key=lambda q: q[0][5]); ids = set(g)
        for sb, sg in small:
            if all(sb[k] > bx[k]-.02 and sb[k+1] < bx[k+1]+.02 for k in (0, 2, 4)): ids |= set(sg)
        tree = BVHTree.FromPolygons(co, [tuple(p.vertices) for p in me.polygons if p.vertices[0] in set(g)]); ids = set(g) | {i for sb, sg in small if set(sg) <= ids for near in [tree.find_nearest(sum((co[i] for i in sg), Vector())/len(sg))] if near[3] is not None and near[3] < .012 and sb[4]+sb[5] > bx[4]+bx[5]+.04 for i in sg}      # 아래쪽 깨는 보이지 않아 뺀다
        bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in ids], context='VERTS'); m = bpy.data.meshes.new('빵'); bm.to_mesh(m); bm.free()
        m.transform(src.matrix_world); c0 = [(bx[0]+bx[1])/2, (bx[2]+bx[3])/2, (bx[4]+bx[5])/2]; m.transform(Matrix.Translation([-q for q in c0])); loaf.append(m)
    bpy.data.objects.remove(src); mat = toonmat('빵', tex('Env/Shop/T_Shop_BreadShelf_Color.png'), 0); rr = random.Random(2)
    for m in loaf: m.materials.clear(); m.materials.append(mat)
    BIG = bar2.LOAF.get(K2, .9)
    for x, y, z, a, k, w in loaves:      # 세로로 셋, 위에 둘
        for dx, dz in ((-.24, .065), (0, .065), (.24, .065), (-.12, .15), (.12, .15)):
            o = bpy.data.objects.new('빵', loaf[k]); sc.collection.objects.link(o); outline(o, .0065)
            o.matrix_world = base @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(a), 4, 'X') @ Matrix.Translation((dx*w/.82*(BIG if BIG > 1 else 1), 0, dz*BIG/.9)) @ Matrix.Rotation(math.radians(90+rr.uniform(-5, 5)), 4, 'Z') @ Matrix.Scale(BIG, 4)
    if A2[2:] == ['저장']:      # 게임용 파일: 바, 재료 열둘(Food_*), 빵 세 종류(Bread_0~2, 화면 왼쪽부터)가 한 fbx의 조각이다. 원점은 바의 바닥 가운데
        import to_game; bpy.context.view_layer.update(); parts = {}
        for o in list(sc.collection.all_objects):
            n = o.name.split('.')[0]
            if n.startswith('Food_') or n == '빵': parts.setdefault(n if n != '빵' else 'Bread_%d' % loaf.index(o.data), []).append(o)
        order = sorted((k for k in parts if k[0] == 'B'), key=lambda k: -parts[k][0].matrix_world.translation.x); made = []; names = {k: 'Bread_%d' % i for i, k in enumerate(order)}
        for k, L in parts.items():
            bm = bmesh.new()
            for o in L: m = o.data.copy(); m.transform(base.inverted() @ o.matrix_world); bm.from_mesh(m)
            for f in bm.faces: f.material_index = 0
            m = bpy.data.meshes.new(names.get(k, k)); bm.to_mesh(m); bm.free(); P = [v.co for v in m.vertices]; c0 = Vector([(min(p[i] for p in P)+max(p[i] for p in P))/2 for i in range(3)]); m.transform(Matrix.Translation(-c0))
            mt = 'M_Shop_BreadShelf' if k in names else 'Prop_Counter_Meat' if k.startswith('Food_meat') else 'Prop_Counter_Vegetable'; m.materials.append(bpy.data.materials.get(mt) or bpy.data.materials.new(mt))
            for o in L: bpy.data.objects.remove(o)
            q = bpy.data.objects.new(names.get(k, k), m); sc.collection.objects.link(q); q.location = c0; made.append(q)
        to_game.save('CounterBar', *vg.bake(bar2.sketch(K2)[0], 'Prop_CounterBar', 4096, vg.WOOD), more=made)
        print('RESULT 조각', sorted(q.name for q in made)); sys.exit()
if K2 != '지금' and 'sandwich' in globals():      # 완성한 샌드위치 자리
    for i in range(3): s_ = sandwich(); s_.scale = (1.6,)*3; s_.location = U(-11.75+.6*i, 1.2, -16.67); s_.rotation_euler = (0, 0, math.radians(90))
else: print('RESULT 샌드위치 모델 없음')
lp.place(globals()); person('Witch', -13.7, -15.1)
for w, x, z, t in (('Farmer', -17.2, -19.28, 0), ('Lady', -11.2, -22.68, 0)):
    r, m = guest(w, act='SitIdle', frame=12, color=1, face='Happy', w=.0115); r.location = U(x, .05, z); r.rotation_euler = (0, 0, math.radians(180)); r.scale = r.scale*1.5
def night(src, dst, hero):
    im = bpy.data.images.load(src); w, h = im.size; px = np.empty(w*h*4, np.float32); im.pixels.foreach_get(px); px = px.reshape(h, w, 4); bpy.context.view_layer.update()
    X, Y = np.meshgrid((np.arange(w)+.5)/w, (np.arange(h)+.5)/h); L = np.ones((h, w, 3), np.float32)*np.array([40, 48, 98])/255*lp.SKY; side = c.matrix_world.to_3x3() @ Vector((1, 0, 0))
    for p, R_m, s, col in [(q, *lp.WALL_LIGHT, (255, 186, 104)) for q in lp.WALL]+[(q, *lp.CANDLE_LIGHT, (255, 186, 104)) for q in lp.CANDLES]+[((hero[0], .6, hero[1]), 3.5, .6, (210, 190, 190))]:
        P = U(*p); v = world_to_camera_view(sc, c, P); q = world_to_camera_view(sc, c, P+side*R_m); rad = (q.x-v.x)*w/h
        if v.z < 0: continue
        t = np.clip(np.hypot((X-v.x)*w/h, (Y-v.y)/.74)/rad, 0, 1); L += (np.where(t < .45, 1-(t/.45)*.45, .55*(1-(t-.45)/.55))*s)[..., None]*np.array(col)/255
        if R_m != 3.5: t = np.clip(np.hypot((X-v.x)*w/h, Y-v.y)/(rad*.16), 0, 1); px[..., :3] += ((1-t)**2*.5)[..., None]*np.array([1, .75, .4])      # 불꽃 둘레의 빛
    L /= np.maximum(1, L.max(2, keepdims=True)); px[..., :3] = np.clip(px[..., :3]*L, 0, 1); im.pixels.foreach_set(px.ravel()); im.filepath_raw = dst; im.file_format = 'PNG'; im.save()
look(FRONT, f'바_낮_{K2}'); night(f'{OUTD}/바_낮_{K2}.png', f'{OUTD}/바_밤_{K2}.png', (-13.7, -15.1))
if os.environ.get('OUTER'): look(BACK, f'바_뒤_{K2}')
cam((-13.4, 7.2, -21.8), 50, 0, 38); shot(f'{OUTD}/바_가까이_{K2}.png'); print('RESULT 끝', K2)

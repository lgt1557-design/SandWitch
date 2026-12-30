# 가게를 게임 카메라로 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 결과폴더 할일   (할일: 앞 | 뒤 | 칸막이:A | 방:A | 높이:1.4 (환경 변수 WALL=색|짜임으로 기존 벽과 맞춘 모양) | 높이:게임). 가구의 자리는 보기이고 정한 것이 아니다
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); MV = os.path.abspath(os.path.join(HERE_, '../마을')); sys.path[:0] = [HERE_, MV]; sys.dont_write_bytecode = True
A_ = sys.argv[sys.argv.index('--')+1:]; OUTD = os.path.abspath(A_[0]); JOB = A_[1].split(':'); os.makedirs(OUTD, exist_ok=True)
sys.argv = ['x', '--', OUTD, 'B', 'A', '광장']; __file__ = os.path.join(MV, 'goods_view.py'); T0 = open(__file__, encoding='utf-8').read()
exec(compile(T0[:T0.index("for a in (('Env_VillageGround'")], '마을 도구', 'exec'))
def game(f, x, z, turn=0, skip=(), y=0):      # Env/Shop의 파일을 그대로 읽는다
    for o in bring_in(f'Env/Shop/{f}.fbx'):
        if o.name.split('.')[0] in skip: bpy.data.objects.remove(o); continue
        if o.type != 'MESH': continue
        n = o.data.materials[0].name.split('.')[0][2:]; o.data.materials[0] = toonmat(o.name, tex(f'Env/Shop/T_{n}_Color.png'), 0)
        if not o.name.startswith(('Floor', 'Entry_Floor', 'Entry_Rug')): outline(o, .0105)
        o.matrix_world = Matrix.Translation(U(x, y, z)) @ Matrix.Rotation(math.radians(-turn), 4, 'Z') @ o.matrix_world
def person(who, x, z, t=0):
    r, m = guest(who, act='Idle', frame=1, color=1, face='Happy', w=.0115); r.location = U(x, .02, z); r.rotation_euler = (0, 0, math.radians(t+180)); r.scale = r.scale*1.5
def shop(lamps=True):
    game('Env_Shop', -14, -18.3, skip=('Wall_Front', 'Signs', 'Wall_Mid', 'Pickup')+(() if lamps else ('Lamps',))); game('Prop_ShopEntry', -14, -18.3)
    game('Prop_Bar', -13.7, -16.31); game('Prop_BreadShelf', -21.37, -15, 90)
    for x in (-16.8, -13.8, -10.8): game('Prop_GuestTable', x, -20.6)
import rooms as rm
def new(f, name, x, z, turn=0, size=1024): put(rm.make(f), name, x, z, size, vg.WOOD, line=.0105, turn=-turn)
def kitchen():
    for f, x, z, t in (('MeatPrep', -20.7, -4.75, 0), ('VegPrep', -18.7, -4.75, 0), ('Pantry', -14.35, -5.75, 0), ('PrepTable', -16.8, -9.2, 0), ('ChopBlock', -20.6, -7.6, 0), ('FirewoodRack', -21.45, -9.6, 90), ('OvenTools', -21.3, -11.4, 90)): game('Prop_'+f, x, z, t)
    new(rm.sink, '개수대', -17., -4.7); new(rm.sacks, '상자와 자루', -12.9, -8.2)
def room(k):
    game('Prop_Bed', *rm.BED)
    for f, n, x, z, t in rm.SETS[k]: new(f, n, x, z, t)
FRONT, BACK = (-14, 16.23, -30.66), (-14, 16.23, -20.7)
def look(at, name): cam(at, 55, 0, 35); shot(f'{OUTD}/{name}.png')
if JOB[0] in ('앞', '뒤'):
    shop()
    for f, x, z in (('Prop_MeatPrep', -20.5, -4.75), ('Prop_VegPrep', -18.4, -4.75), ('Prop_Bed', -8, -5.2)): game(f, x, z)
    person('Witch', -14, -9.5 if JOB[0] == '뒤' else -15.3); look(BACK if JOB[0] == '뒤' else FRONT, '건물_'+JOB[0])
if JOB[0] == '칸막이':      # 마녀의 방은 A로 채우고 칸막이만 바꾼다
    k = JOB[1]; shop(); kitchen(); room('A'); put(rm.make(rm.SPLITS[k]), '칸막이'+k, 0, 0, 2048, vg.WOOD, line=.0105)
    person('Witch', -15.6, -11.6); look(BACK, '칸막이_뒤_'+k); look(FRONT, '칸막이_앞_'+k)
if JOB[0] == '방':
    k = JOB[1]; shop(); kitchen(); room(k); put(rm.make(rm.SPLITS['C']), '칸막이', 0, 0, 2048, vg.WOOD, line=.0105)
    person('Witch', -9.1, -11.6); look(BACK, '방_뒤_'+k); cam((-9, 9.2, -13.6), 55, 0, 40); shot(f'{OUTD}/방_가까이_{k}.png')
if JOB[0] == '높이':      # 확정한 배치에서 칸막이의 높이를 견준다. '게임'은 뽑아 둔 파일을 읽는다. 가린 비율은 카메라에서 점마다 선을 쏘아 잰다
    import split as sp; from mathutils.bvhtree import BVHTree
    NEAR = sp.SPLIT+sp.TOPW/2+.5+.08      # 주인공(반지름 0.5, 틈 0.08)이 앞줄에 가장 가까이 설 수 있는 z
    k = JOB[1]; H = sp.HEIGHT if k == '게임' else float(k); shop(lamps=False); b = sp.make(H, style=os.environ.get('WALL')); wall = BVHTree.FromPolygons([Vector(v) for v in b.v], b.f)
    if k == '게임': game('Prop_BackSplit', 0, 0)
    else: put(b, '칸막이'+k, 0, 0, 2048, vg.WOOD, line=.0105)
    def pts(old):
        bpy.context.view_layer.update(); D = bpy.context.evaluated_depsgraph_get()
        return [e.matrix_world @ v.co for o in bpy.data.objects if o not in old and o.type == 'MESH' for e in [o.evaluated_get(D)] for v in e.data.vertices]
    def hid(P, at, dx=0, dz=0):
        eye, m, n = U(at[0], at[1], at[2]), U(dx, 0, dz), 0
        for p in P: d = p+m-eye; n += wall.ray_cast(eye, d.normalized(), d.length-.01)[0] is not None
        return round(100*n/len(P))
    for f, x, z, t in (('Prop_MeatPrep', -12.6, -9.9, 90), ('Prop_VegPrep', -12.6, -7.7, 90), ('Prop_Bed', *rm.BED, 0)):
        old = set(bpy.data.objects); game(f, x, z, t); P = pts(old); X, Z = [-p.x for p in P], [-p.y for p in P]
        inside = sum(any(abs(-p.x-c[0]) < s[0]/2 and abs(-p.y-c[2]) < s[2]/2 and p.z < H for _, c, s in sp.boxes(H)) for p in P)
        print('RESULT 가림', k, f, hid(P, BACK), '%  x', round(min(X), 2), round(max(X), 2), 'z', round(min(Z), 2), round(max(Z), 2), '칸막이 속의 점', inside)
    old = set(bpy.data.objects); person('Witch', 0, 0); W = pts(old); print('RESULT 키', round(max(p.z for p in W), 2))
    FACE = [e.matrix_world @ v for o in bpy.data.objects if o not in old and o.type == 'MESH' for e in [o.evaluated_get(bpy.context.evaluated_depsgraph_get())] for q in e.data.polygons if q.material_index == 1 for v in [q.center]]      # 손님의 재질 1번이 얼굴
    for n, at, x, z in (('부엌, 앞줄에 붙어 섬', BACK, -19, NEAR), ('부엌 한가운데', BACK, -16, -11), ('고기 손질대', BACK, -13.85, -9.9), ('방, 앞줄에 붙어 섬', BACK, -10, NEAR), ('방, 칸막이에 붙어 섬', BACK, -11.4, -9), ('방, 침대 앞', BACK, -7.8, -7.2), ('드나드는 곳', BACK, -12, -12.6), ('조리대', FRONT, -13.7, -15.3), ('조리대 뒤, 앞줄에 붙어 섬', FRONT, -12, -14.6)): print('RESULT 가림', k, n, hid(W, at, x, z), '%  얼굴', hid(FACE, at, x, z), '%')
    for o in set(bpy.data.objects)-old: o.hide_render = True
    for x, z in ((-13.85, -9.9), (-19, NEAR), (-10, NEAR)): person('Witch', x, z)
    look(BACK, '높이_뒤_'+k); person('Witch', -13.7, -15.3); look(FRONT, '높이_앞_'+k)
print('RESULT 끝', ':'.join(JOB))

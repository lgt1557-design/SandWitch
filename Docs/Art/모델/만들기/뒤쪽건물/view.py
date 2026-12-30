# 가게를 게임 카메라로 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 결과폴더 할일   (할일: 앞 | 뒤 | 칸막이:A | 방:A). 가구의 자리는 보기이고 정한 것이 아니다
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
def shop():
    game('Env_Shop', -14, -18.3, skip=('Wall_Front', 'Signs', 'Wall_Mid', 'Pickup')); game('Prop_ShopEntry', -14, -18.3)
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
print('RESULT 끝', ':'.join(JOB))

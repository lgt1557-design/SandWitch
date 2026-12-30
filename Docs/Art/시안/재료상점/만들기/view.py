# 후보를 게임의 모델 옆에 놓고 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 결과폴더 할일
# 할일: 마을:모양:자리 | 견주기 | 손질대 | 주방:모양   (쉼표로 여러 개). 모양 A·B·C, 자리 1·2·3
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); MV = os.path.abspath(os.path.join(HERE_, '../../../모델/만들기/마을')); sys.path[:0] = [HERE_, MV]; sys.dont_write_bytecode = True
A_ = sys.argv[sys.argv.index('--')+1:]; OUTD = os.path.abspath(A_[0]); JOB = A_[1].split(':'); os.makedirs(OUTD, exist_ok=True)
sys.argv = ['x', '--', OUTD, 'B', 'A', '광장']; __file__ = os.path.join(MV, 'goods_view.py'); T0 = open(__file__, encoding='utf-8').read()
exec(compile(T0[:T0.index("for a in (('Env_VillageGround'")], '마을 도구', 'exec'))
import shops as sh
def model(fn, name, x, z, *a, turn=0, y=0, size=2048, line=.012, **k):
    b, c, f = sh.make(fn, *a, **k)
    put(b, name+'나무', x, z, size, vg.WOOD, line=line, turn=turn, y=y)
    if c.v: put(c, name+'천', x, z, 512, vg.CLOTH, line=line, turn=turn, y=y)
    if f.v: put(f, name+'음식', x, z, size, gd.FOOD, line=.008, turn=turn, y=y)
def person(who, x, z, t=0, s=1.5):
    r, m = guest(who, act='Idle', frame=1, color=1, face='Happy', w=.0115); r.location = U(x, .02, z); r.rotation_euler = (0, 0, math.radians(t+180)); r.scale = r.scale*s
def lift(name, h):
    bpy.context.view_layer.update()
    for o in sc.objects:
        if name in o.name: o.matrix_world = Matrix.Translation((0, 0, h)) @ o.matrix_world
def ground(col='829F45'): flat('땅', [(-60, -60), (60, -60), (60, 60), (-60, 60)], -.01, col)
# 자리: (종류, 가운데 x, 너비, 항아리 자리를 비우나). z는 모두 4.2
SPOT = {'1': (('야채', 2.8, 4.2, True), ('고기', 7.5, 4.2, False)),
        '2': (('물건', 2.7, 2.9, True), ('야채', 5.7, 2.4, False), ('고기', 8.4, 2.4, False)),
        '3': (('지금', 4.0, 5.2, True), ('고기', 8.3, 2.4, False))}
JARX = {'1': 4.3, '2': 3.5, '3': 2.15}
if JOB[0] == '마을':
    K, P = JOB[1], JOB[2]
    for a in (('Env_VillageGround',), ('Prop_ShopFront', -4.2, 5), ('Prop_Well', .4, -.6), ('Prop_HouseL', -12.8, 6), ('Prop_HouseR', 14, 6), ('Prop_Bench', -6.9, 4.2), ('Prop_LampPost', -11.6, 2.6), ('Prop_Forge', -9.75, -2.3), ('Prop_FlowerCart', 7.4, -2.9), ('Prop_MarketRug', 8.7, .55), ('Prop_TipJar', JARX[P], 4.15)): place(*a)
    lift('TipJar', .91); place('Prop_LampPost', 10.5, 4.5)      # 9.2에 있던 등불은 고기상점 자리라 옮긴다. 이웃의 길에 닿지 않는 곳
    if P == '2': place('Prop_Barrel', .7, 4.7)
    for kind, x, w, jar in SPOT[P]:
        if kind == '지금':
            place('Prop_Stall', x, 4.2); place('Prop_StallGoods', x, 4.2)      # 지금 진열대를 그대로
        elif kind == '물건':
            b, c2, f = sh.V(), sh.V(), sh.V(); vg.counter(b, random.Random(6), w); sh.awn(b, c2, w, sh.ic('4F7FA8')); put(b, '물건나무', x, 4.2, 2048); put(c2, '물건천', x, 4.2, 512, vg.CLOTH)
        else: model(sh.SHOP[K], kind+'상점', x, 4.2, kind, w, jar=jar)
    for a in ((-14, 2.6, 1.), (14.4, 1.8, 1.), (2.6, 8.6, 1.1), (8.4, 8.8, 1.2)): tree(*a)
    person('Witch', 3.0, 1.4, 0); person('Farmer', 8.4, 1.6, 12); person('Lady', -8.4, .8, -15)
    ph = math.radians(55); cam((0, 27*math.sin(ph), 1.3-27*math.cos(ph)), 55, 0); shot(f'{OUTD}/마을_{K}{P}.png')
    cam((5.6, 7.4, -5.6), 37, 0, 42); shot(f'{OUTD}/가까이_{K}{P}.png')
elif JOB[0] == '견주기':      # 위: 지금 진열대와 우리 가게 앞면, 아래: 후보
    ground(); K = JOB[1]; place('Prop_ShopFront', -9.6, 5); place('Prop_Stall', -2, 4.2); place('Prop_StallGoods', -2, 4.2); shopprop('Bar', -4.6, .4)
    model(sh.SHOP[K], '야채상점', 3.3, 4.2, '야채', 4.2); model(sh.SHOP[K], '고기상점', 8.6, 4.2, '고기', 4.2)
    person('Witch', 6.2, 1.0); person('Farmer', 2.4, 1.0, 10); cam((.4, 15.2, -11.0), 45, 0, 37); shot(f'{OUTD}/견주기_{K}.png')
elif JOB[0] == '손질대':      # 여섯을 한 줄에. 가게 바와 손님 탁자, 마녀와 나란히
    ground('B48A5A'); K = 'ABC'
    for i, k in enumerate(K):
        x = -4.6+4.6*i; model(sh.PREP[k], '고기손질'+k, x-1.0, 1.2, '고기', line=.009, size=1024); model(sh.PREP[k], '야채손질'+k, x+1.0, 1.2, '야채', line=.009, size=1024)
    shopprop('GuestTable', -5.6, -1.7); shopprop('Bar', 2.6, -1.5); person('Witch', -3.1, -2.0)
    cam((.2, 11.6, -11.6), 45, 0, 32); shot(f'{OUTD}/손질대_나란히.png')
    for i, k in enumerate(K): cam((-4.6+4.6*i, 3.7, -3.0), 38, 0, 34); shot(f'{OUTD}/손질대_{k}.png')
elif JOB[0] == '확정':      # 저장한 게임용 파일을 다시 읽어 자리 1과 바 옆에 놓는다
    def game(f, x, z, area):
        L = [o for o in bring_in(f'Env/{area}/Prop_{f}.fbx') if o.type == 'MESH']; bpy.context.view_layer.update(); P = [o.matrix_world @ v.co for o in L for v in o.data.vertices]
        print('RESULT 크기', f, [o.name for o in L], 'x %.2f~%.2f 높이 %.2f~%.2f 앞뒤(z) %.2f~%.2f' % (-max(p.x for p in P), -min(p.x for p in P), min(p.z for p in P), max(p.z for p in P), -max(p.y for p in P), -min(p.y for p in P)))
        for o in L:
            n = o.data.materials[0].name.split('.')[0][2:]; o.data.materials[0] = toonmat(n, tex(f'Env/{area}/T_{n}_Color.png'), 0); outline(o, LINE); o.matrix_world = Matrix.Translation(U(x, 0, z)) @ o.matrix_world
    if JOB[1] == '마을':
        for a in (('Env_VillageGround',), ('Prop_ShopFront', -4.2, 5), ('Prop_Well', .4, -.6), ('Prop_HouseL', -12.8, 6), ('Prop_HouseR', 14, 6), ('Prop_Bench', -6.9, 4.2), ('Prop_LampPost', -11.6, 2.6), ('Prop_LampPost', 10.5, 4.5), ('Prop_Forge', -9.75, -2.3), ('Prop_FlowerCart', 7.4, -2.9), ('Prop_TipJar', 4.3, 4.15)): place(*a)
        lift('TipJar', .91); game('VegShop', 2.8, 4.2, 'Village'); game('MeatShop', 7.5, 4.2, 'Village'); person('Witch', 3.0, 1.4); ph = math.radians(55); cam((0, 27*math.sin(ph), 1.3-27*math.cos(ph)), 55, 0)
    else: ground('B48A5A'); game('MeatPrep', -1.1, 1.2, 'Shop'); game('VegPrep', 1.1, 1.2, 'Shop'); shopprop('Bar', 0, -1.7); person('Witch', -2.8, .2); cam((0, 8.0, -7.0), 45, 0, 30)
    shot(f'{OUTD}/확정_{JOB[1]}.png')
print('RESULT 끝', ':'.join(JOB))

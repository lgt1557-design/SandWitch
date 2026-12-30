# 후보를 확정한 마을 소품, 이웃과 함께 찍는다. blender -b --factory-startup -P carpenter_view.py -- 결과폴더 할일
# 할일: 가까이:목공대|알림판:A|B|C|D (목공대 D가 확정)  /  나란히:목공대|알림판  /  마을:A|B|C (게임 카메라 55도)  /  크기 (막는 크기를 잰다)
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); MV = os.path.abspath(os.path.join(HERE_, '../마을')); sys.path[:0] = [HERE_, MV]; sys.dont_write_bytecode = True
A_ = sys.argv[sys.argv.index('--')+1:]; OUTD = os.path.abspath(A_[0]); JOB = A_[1].split(':'); os.makedirs(OUTD, exist_ok=True); NB_ = os.path.abspath(HERE_ + '/../../이웃')
import carpenter as cp, random
if JOB[0] == '크기':
    for n, L in cp.PROP.items():
        for k, f in zip('ABCD', L): b = cp.V(); f(b, random.Random(3)); a = list(zip(*b.v)); print('RESULT', n, k, 'Unity x %.2f~%.2f z %.2f~%.2f 높이 %.2f 바닥 %.3f 삼각형 %d' % (-max(a[0]), -min(a[0]), -max(a[1]), -min(a[1]), max(a[2]), min(a[2]), sum(len(q)-2 for q in b.f)))
    sys.exit()
sys.argv = ['x', '--', OUTD, 'B', 'A', '광장']; __file__ = os.path.join(MV, 'goods_view.py'); T0 = open(__file__, encoding='utf-8').read(); exec(compile(T0[:T0.index("for a in (('Env_VillageGround'")], '마을 도구', 'exec'))
guest.__globals__['src'] = NB_
def cand(n, k, x, z, size=2048): b = vg.V(); cp.PROP[n]['ABCD'.index(k)](b, random.Random(3)); return put(b, n+k, x, z, size, vg.WOOD, line=.010)
def neighbour(who, x, z, t=0, face='Happy'):
    NB_ = os.path.abspath(HERE_ + ('/../../목수' if who == 'Beaver' else '/../../이웃')); guest.__globals__['src'] = NB_
    r, m = guest(who, act=None, face=face, w=.0095)
    with bpy.data.libraries.load(f'{NB_}/{who}.blend') as (a, q): q.objects = [n for n in a.objects if n.startswith('Prop_')]
    for p in q.objects: sc.collection.objects.link(p); p.parent = r; p.modifiers[0].object = r; p.data.materials[0] = m.data.materials[0]; outline(p, .0095)
    with bpy.data.libraries.load(f'{NB_}/../손님/Farmer.blend') as (a, q): q.actions = ['Idle']
    d = r.animation_data_create(); d.action = q.actions[0]; d.action_slot = q.actions[0].slots[0]; sc.frame_set(1); P_ = {p.name: p.matrix_basis.copy() for p in r.pose.bones}; r.animation_data_clear()
    for p in r.pose.bones: p.matrix_basis = P_[p.name]
    r.location = U(x, .02, z); r.rotation_euler = (0, 0, math.radians(t+180)); r.scale = r.scale*1.5
def doll(x, z):      # 목수의 키(1.56m)와 자리만 보는 회색 인형. 모습의 후보가 아니다
    b = vg.V(); g = 'A8A39C'; b.turn(0, 0, [(.2, 0), (.3, .12), (.33, .4), (.24, .74)], g, .95, 18); b.ball(0, 0, 1.13, .43, g, 1); put(b, '키 인형', x, z, 256, {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0}, line=.010)
if JOB[0] == '가까이':
    flat('땅', [(-60, -60), (60, -60), (60, 60), (-60, 60)], -.01, 'C2B697'); n, k = JOB[1:]; cand(n, k, 0, 0); (neighbour('Beaver', 0, 1.2, 0, 'Normal') if k == 'D' else doll(0, 1.2)) if n == '목공대' else neighbour('Lily', -2.0, -.2, -10)
    RX = sc.render; RX.resolution_x, RX.resolution_y = 1200, 900; cam(*(((0, 5.95, -4.9), 46, 0, 27) if n == '목공대' else ((-.4, 6.1, -4.9), 46, 0, 30))); shot(f'{OUTD}/{n}_가까이_{k}.png')
elif JOB[0] == '나란히':      # 위: 확정한 일터 소품과 이웃, 아래: 후보 셋
    flat('땅', [(-60, -60), (60, -60), (60, 60), (-60, 60)], -.01, 'C2B697'); n = JOB[1]
    place('Prop_Forge', -4.6, 2.2); neighbour('Bruno', -2.9, 2.2, 0); place('Prop_FlowerCart', .7, 2.2); neighbour('Lily', -1.35, 2.2, 0); place('Prop_MarketRug', 4.0, 2.2); neighbour('Marta', 5.7, 2.3, 0)
    for i, k in enumerate('ABC'): x = (i-1)*4.1; cand(n, k, x, -1.6); n == '목공대' and doll(x, -.4)
    n == '알림판' and neighbour('Pip', -2.05, -1.7, 0); cam((.2, 13.2, -9.0), 55, 0, 28); shot(f'{OUTD}/{n}_나란히.png')
else:      # 자리는 VillageSetup.cs와 같다
    K = JOB[1]
    for a in (('Env_VillageGround',), ('Prop_ShopFront', -4.2, 5), ('Prop_Well', .4, -.6), ('Prop_HouseL', -12.8, 6), ('Prop_HouseR', 14, 6), ('Prop_Bench', -6.9, 4.2), ('Prop_LampPost', -11.6, 2.6), ('Prop_LampPost', 10.5, 4.5), ('Prop_VegShop', 2.8, 4.2), ('Prop_MeatShop', 7.5, 4.2), ('Prop_Forge', -9.75, -2.3), ('Prop_FlowerCart', 7.4, -2.9), ('Prop_MarketRug', 8.7, .55)): place(*a)
    for a in ((-14, 2.6, 1.), (14.4, 1.8, 1.), (2.6, 8.6, 1.1), (8.4, 8.8, 1.2)): tree(*a)
    for x, z in ((-12.6, -6), (-3, -7.4), (2.8, -7.4), (12.2, -6)): bush(x, z)
    cand('목공대', K, 11.7, -3.2); cand('알림판', 'B' if K == 'D' else K, -6, -4.8); neighbour('Beaver', 11.7, -2) if K == 'D' else doll(11.7, -2); neighbour('Bruno', -7.9, -2.3, 10); neighbour('Lily', 5.4, -2.5, 0); neighbour('Marta', 10.2, .3, 0)
    ph = math.radians(55); cam((0, 27*math.sin(ph), 1.3-27*math.cos(ph)), 55, 0); shot(f'{OUTD}/마을_{K}.png')
print('RESULT 끝', ':'.join(JOB))

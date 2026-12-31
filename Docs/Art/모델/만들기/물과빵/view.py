# 물과 빵 후보를 지금 샌드위치와 함께 게임의 가게에 놓고 찍는다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/물과빵/view.py -- 결과폴더 할일
# 할일: 모양 | 먹기 | 가게:지금 | 가게:A | 가게:B | 가게:C | 쟁반모양 | 쟁반:가 | 쟁반:나 | 쟁반:다 (물과 빵은 A, 샌드위치도 쟁반에)
# 자리와 방향은 씬 Lunch와 SandwichesView의 값 그대로다(2026-12-31)
import sys, os; MW = os.path.dirname(os.path.abspath(__file__)); SC = os.path.abspath(MW+'/../직원색'); sys.path[:0] = [MW, SC]; sys.dont_write_bytecode = True
__file__ = SC+'/view.py'; T2 = open(__file__, encoding='utf-8').read(); exec(compile(T2[:T2.index("if JOB_[0] == '줄'")], '직원 도구', 'exec'))      # 무대, 카메라, 직원, 손님, 글자를 그대로 쓴다
import meal
YAW = lambda a: Matrix.Rotation(math.radians(-a), 4, 'Z'); SPOT = lambda x, y, z, yaw=0: Matrix.Translation(U(x, y, z)) @ YAW(yaw)      # Unity의 자리와 방향
KEPT = {}; ON = JOB_[1] if JOB_[0] == '쟁반' else None
def sandwich(M, eat=1., on=None):      # 지금 게임의 Sandwich_Temp. on: 쟁반에 얹은 크기(가, 나, 다)
    on = on or ON; w, d, size = meal.SERVE[on] if on else (0, 0, 1.35)
    if on: b = meal.V(); meal.tray(b, w, d); add(b, '쟁반'+on, M, .007, 512); M = M @ Matrix.Translation((0, 0, .022))
    if not KEPT:
        for o in bring_in('Food/Sandwich_Baguette/Sandwich_Baguette.fbx'):
            n = o.name.split('.')[0]; o.hide_render = True
            if n in ('BreadTop', 'BreadBottom', 'Cheese', 'Lettuce'): o.data.transform(Matrix.Translation(o.location) @ o.rotation_euler.to_matrix().to_4x4() @ Matrix.Diagonal((*o.scale, 1))); KEPT[n] = o
    for n, o in KEPT.items():
        q = o.copy(); q.data = o.data.copy(); sc.collection.objects.link(q); q.hide_render = False; q.data.materials.clear(); q.data.materials.append(toonmat('샌드위치', tex('Food/Sandwich_Baguette/Sandwich_Baguette_Toasted.png'), 0)); outline(q, .006)
        q.matrix_world = M @ Matrix.Diagonal((size*eat, size, size, 1)) @ (Matrix.Translation((0, 0, .075)) @ Matrix.Rotation(math.pi, 4, 'X') if n == 'BreadTop' else Matrix())
def water(k, M, eat=1., squash=False):      # squash: 지금 코드처럼 전체의 길이를 줄인다. 아니면 식빵만 줄인다
    if k == NOW: return sandwich(M, eat)
    rest, food = meal.make(k); e = meal.MEAL[k][1]; S = Matrix.Diagonal((eat, 1, 1, 1)); add(rest, '컵'+k, M @ (S if squash else Matrix()), .007, 512); add(food, '식빵'+k, M @ (S if squash else Matrix.Translation((e, 0, 0)) @ S @ Matrix.Translation((-e, 0, 0))), .007, 512)
def bone(rig, n): bpy.context.view_layer.update(); return rig.matrix_world @ next(p for p in rig.pose.bones if p.name.split(':')[-1] == n).head
def hero(x, z, yaw, things):      # 왼손, 오른손, 머리. things: 물과 빵이면 후보의 이름, 샌드위치면 None
    r, m = guest('Witch', act='Walk', frame=5, color=1, face='Happy', w=.0115); r.location = U(x, .1, z); r.rotation_euler = (0, 0, math.radians(-yaw)); r.scale = r.scale*1.5; A = math.radians(yaw)
    for n, (ox, oy, oz), k in zip(('LeftHand', 'RightHand', 'Head'), ((-.2, .03, .15), (.2, .03, .15), (0, .94, -.3)), things):
        p = bone(r, n)+U(ox*math.cos(A)+oz*math.sin(A), oy, -ox*math.sin(A)+oz*math.cos(A)); M = Matrix.Translation(p) @ YAW(yaw); water(k, M) if k else sandwich(M)
def hare(i, x, z, yaw, k, act=('Run', 5)):
    staff('토끼', cs.HARE['나'][i], x, z, -yaw, *act); A = math.radians(yaw); M = SPOT(x+.5*math.sin(A), .82, z+.5*math.cos(A), yaw); water(k, M) if k else sandwich(M)
def eater(who, x, z, k, eat=1., color=1):
    r, m = guest(who, act='SitIdle', frame=1, color=color, face='Normal', w=.0115); r.location = U(x, .05, z+.62); r.rotation_euler = (0, 0, math.radians(180)); r.scale = r.scale*1.5
    M = SPOT(x, .77, z+.1, 180); water(k, M, eat) if k else sandwich(M, eat)
J = JOB_
if J[0] == '모양':      # 윗줄은 테이블과 손에서의 방향, 아랫줄은 바 위에서의 방향
    ground(); crop(1600, 900)
    for i, (k, n) in enumerate(zip((NOW,)+tuple(KD), ('보통 샌드위치', *meal.NAME.values()))): x = 1.62-1.08*i; text(n, x, -.92, .105); water(k, AT(x, -.42) @ YAW(180)); water(k, AT(x, .42) @ YAW(90))
    near(0, -.12, 0, 2.5); shot(f'{OUTD}/모양.png')
elif J[0] == '먹기':      # 왼쪽 셋은 식빵만 줄어들 때, 오른쪽 셋은 지금 코드 그대로 전체가 눌릴 때
    ground(); crop(1600, 1000)
    for i, (e, n) in enumerate(((1, '처음'), (.6, '반쯤'), (.25, '다 먹기 직전'), (1, '처음'), (.6, '반쯤'), (.25, '다 먹기 직전'))):
        x = 1.85-.7*i-.18*(i > 2); text(n, x, -1.12, .075); [water(k, AT(x, -.7+.72*j) @ YAW(180), e, i > 2) for j, k in enumerate(KD)]
    text('식빵만 줄어들게 (추천)', 1.15, -1.38, .11); text('지금 코드 그대로', -1.13, -1.38, .11); near(0, -.26, 0, 3.0); shot(f'{OUTD}/먹기.png')
elif J[0] == '쟁반모양':
    ground(); crop(1600, 900)
    for x, k, n in ((1.72, None, '지금'), (.75, '가', '가 작게'), (-.18, '나', '나 조금 작게'), (-1.22, '다', '다 지금 크기')): text(n, x, -.92, .105); sandwich(AT(x, -.42) @ YAW(180), 1, k); sandwich(AT(x, .1) @ YAW(180), .5, k)
    [water('A', AT(x, .62) @ YAW(180)) for x in (.75, -.18, -1.22)]; near(0, -.12, 0, 2.7); shot(f'{OUTD}/쟁반모양.png')
else:      # 게임의 홀 화면. 바 위에는 샌드위치와 물과 빵이 번갈아 놓인다
    k = 'A' if ON else J[1]; name = '쟁반_'+ON if ON else '가게_'+k; tag = '쟁반'+ON if ON else k; game('Env_Shop', -14, -18.3, skip=("Wall_Front", "Signs", "Lamps", "Pickup")); game('Prop_Bar', -13.7, -16.31)
    for x in (-11.2, -14.2, -17.2): [game('Prop_GuestTable', x, z) for z in (-19.9, -23.3)]
    for i in range(4): M = SPOT(-11.75+.45*i, 1.15, -16.67, 90); water(k, M) if i % 2 else sandwich(M)
    hero(-12.75, -21.9, 180, (k, None, k)); hare(1, -15.7, -21.9, 90, k); hare(2, -9.9, -18.9, 180, None)
    eater('Farmer', -11.2, -19.9, k); eater('Lady', -14.2, -19.9, None); eater('OldMan', -17.2, -19.9, k, 1, 2); eater('Lady', -11.2, -23.3, None, .6, 2); eater('Farmer', -14.2, -23.3, k, .5, 3)
    cam((-14, 15, -30.2), 55, 0, 35); shot(f'{OUTD}/{name}.png'); snip(name, 560, 240, 900, 640)
    MADE.discard(name+'.png'); os.remove(f'{OUTD}/{name}.png'); crop(1200, 800)      # 화면 전체는 남기지 않는다
    for n, p, h in (('바', (-11.1, 1.15, -16.9), 1.75), ('손', (-12.75, 1.1, -21.9), 2.7)): near(*U(*p), h); shot(f'{OUTD}/가까이_{n}_{tag}.png')
for f in os.listdir(OUTD):
    if f in MADE: i = bpy.data.images.load(f'{OUTD}/{f}'); i.pixels[0]; i.file_format = 'JPEG'; i.filepath_raw = f'{OUTD}/{f[:-4]}.jpg'; i.save(quality=92); os.remove(f'{OUTD}/{f}')
print('RESULT 끝', ':'.join(J))

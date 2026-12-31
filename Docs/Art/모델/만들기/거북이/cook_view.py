# 만드는 동작 후보를 지금 가게(낡기 전의 색)에서 게임 카메라로 찍는다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/거북이/cook_view.py -- 결과폴더 모양:A | 게임:A | 게임:지금 | 옆 | 쉬기 | 자리 | 발판:A | 발판:게임
# 모양: 한 바퀴를 여섯 장으로 이어 붙임 / 게임: 조리대에 설 때의 카메라와 가까이서, 한 바퀴를 아래로 이어 붙임 / 옆: 바닥에 설 때와 발판에 설 때 / 자리: 머리 끝의 높이와 손이 항아리, 쟁반에 닿는지 잼
import sys, os; CV = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True; ARG = sys.argv[sys.argv.index('--')+1:]; OUT3 = os.path.abspath(ARG[0]); J3 = ARG[1].split(':'); os.makedirs(OUT3, exist_ok=True)
SC3 = os.path.abspath(CV+'/../직원색'); sys.path[:0] = [CV, SC3]; sys.argv = ['x', '--', OUT3, '없음']; __file__ = SC3+'/view.py'; T3 = open(__file__, encoding='utf-8').read(); exec(compile(T3[:T3.index("if JOB_[0] == '줄'")], '직원 도구', 'exec'))
import cook as ck, stool as st; from bpy_extras.object_utils import world_to_camera_view
CAM3 = (-14, 16.92, -32.69)      # 조리대에 설 때의 카메라
# 배치마다 거북이의 x 둘, z, 발판 높이, 팁 항아리의 (x, z), 완성한 쟁반의 (x, z)들, 쟁반을 돌린 각도(90이면 바를 가로지르고 0이면 바를 따라 눕는다)
PLACE = {'지금': ((-10.6, -9.1), -15.70, 0, (-9.5, -16.66), [(-11.75+.45*i, -16.67) for i in range(3)], 90),
         'z만': ((-10.6, -9.1), ck.Z, ck.STEP, (-9.5, -16.66), [(-11.75+.45*i, -16.67) for i in range(3)], 90),
         '추천': ((-11.0, -9.6), ck.Z, ck.STEP, (-10.3, -16.80), [(-11.95, -16.86), (-11.12, -16.86), (-9.6, -16.86)], 0)}
VIEW = (880, 60, 820, 330)      # 게임 화면(1920x1080)에서 잘라 볼 곳: 왼쪽, 위, 너비, 높이
def shop():
    game('Env_Shop', -14, -18.3, skip=('Wall_Front', 'Signs', 'Wall_Mid', 'Pickup', 'Lamps', 'Wall_Left', 'Wall_Right', 'Wall_Back', 'Floor_Hall')); [game(n, 0, 0) for n in ('Prop_BackSplit', 'Prop_ShopWalls')]
    for x in (-17.2, -14.2, -11.2): [game('Prop_GuestTable', x, z) for z in (-19.9, -23.3)]
def counter(jar=None):
    for o in bring_in('Env/Shop/Prop_CounterBar.fbx'):
        if o.type != 'MESH': continue
        m = o.data.materials[0].name.split('.')[0]; o.data.materials.clear(); o.data.materials.append(toonmat(m, tex(f'Env/Shop/{m.replace("M_", "T_")}_Color.png' if m[0] == 'M' else f'Props/{m[5:]}/{m}_BaseColor.png'), 0)); outline(o, .0105 if m == 'M_Shop_CounterBar' else .006); o.matrix_world = Matrix.Translation(U(-13.7, 0, -16.31)) @ o.matrix_world
    for o in bring_in('Env/Village/Prop_TipJar.fbx') if jar else ():
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(toonmat('팁', tex('Env/Village/T_Village_TipJar_Color.png'), 0)); outline(o, .008); o.matrix_world = Matrix.Translation(U(jar[0], 1.14, jar[1])) @ o.matrix_world
def step(x, z, k='B'):      # 발판의 후보. '게임'이면 저장한 파일
    if k != '게임': return add(st.make(k), f'발판{x}', Matrix.Translation(U(x, 0, z)))
    for o in bring_in('Env/Shop/Prop_CookStool.fbx'):
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(toonmat('발판', tex('Env/Shop/T_Shop_CookStool_Color.png'), 0)); outline(o, .008); o.matrix_world = Matrix.Translation(U(x, 0, z)) @ o.matrix_world
def trays(spots, turn):      # 완성한 샌드위치와 쟁반. 크기와 놓는 높이는 SandwichTraySetup과 같다
    for x, z in spots:
        M = Matrix.Translation(U(x, 1.15, z)) @ Matrix.Rotation(math.radians(turn), 4, 'Z')
        for f, n, up, s in (('SandwichTray/Prop_SandwichTray', 'SandwichTray/T_Food_SandwichTray_Color', 0, 1), ('Sandwich_Baguette/Sandwich_Baguette', 'Sandwich_Baguette/Sandwich_Baguette_Toasted', .022, 1.12)):
            for o in bring_in(f'Food/{f}.fbx'):
                if o.type != 'MESH': continue
                o.data.materials.clear(); o.data.materials.append(toonmat(f'음식 {n[-12:]}', tex(f'Food/{n}.png'), 0)); flip = Matrix.Translation((0, 0, .125)) if o.name.startswith('BreadTop') else Matrix(); o.matrix_world = M @ Matrix.Translation((0, 0, up)) @ Matrix.Scale(s, 4) @ flip @ o.matrix_world; outline(o, .006)
RIG = []
def turtle(i, x, z, lift):
    r = staff('거북이', cs.TURTLE['나'][i], x, z, 180); r.location = U(x, ck.FLOOR+lift, z); r.rotation_euler = (0, 0, math.pi); m = next(o for o in bpy.data.objects if o.type == 'MESH' and any(q.type == 'ARMATURE' and q.object == r for q in o.modifiers)); RIG.append((r, m, i)); return r
def pose(k, t):      # 뼈의 자세는 크기 1, 원점에서 잡고 제자리에 되돌린다. 둘은 때를 어긋나게 한다
    bpy.context.view_layer.update()
    for r, m, i in RIG:
        keep = r.matrix_world.copy(); r.matrix_world = Matrix(); bpy.context.view_layer.update(); ck.Body(r, m).pose(ck.COOK[k][2]((t+.37*i) % 1)); r.matrix_world = keep; bpy.context.view_layer.update()
def strip(names, out, cols):      # 이어 붙인다
    L = []
    for n in names: i = bpy.data.images.load(f'{OUTD}/{n}.png', check_existing=False); w, h = i.size; a = np.empty(w*h*4, 'f'); i.pixels.foreach_get(a); L.append(a.reshape(h, w, 4)); MADE.discard(n+'.png'); os.remove(f'{OUTD}/{n}.png')
    a = np.concatenate([np.concatenate(L[j:j+cols], 1) for j in range(0, len(L), cols)][::-1], 0); q = bpy.data.images.new(out, a.shape[1], a.shape[0]); q.pixels.foreach_set(a.ravel()); q.filepath_raw = f'{OUTD}/{out}.png'; q.file_format = 'PNG'; q.save(); MADE.add(out+'.png')
def top_px(): bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); return [round(1080*(1-max(world_to_camera_view(sc, c, m.evaluated_get(dg).matrix_world @ v.co).y for v in m.evaluated_get(dg).data.vertices))) for r, m, i in RIG]
XS, Z3, LIFT, JAR, TRAYS, TRAYTURN = PLACE['지금' if J3[-1] == '지금' else '추천']
if J3[0] == '모양':
    ground('B48A5A'); counter(); step(XS[0], Z3); turtle(0, XS[0], Z3, LIFT); crop(520, 480); n = []; p = U(XS[0], 1.15, -16.15)
    for i in range(6): pose(J3[1], i/6); near(p.x, p.y, p.z, 1.75); shot(f'{OUTD}/모양_{i}.png'); n.append(f'모양_{i}')
    strip(n, '모양_'+J3[1], 3)
elif J3[0] == '옆':
    ground('B48A5A'); counter(); r = turtle(0, XS[1], Z3, 0); crop(560, 560); n = []
    for i in range(2):
        if i: step(XS[1], Z3); r.location = U(XS[1], ck.FLOOR+LIFT, Z3)
        pose('B', .02); cam((-3.2, 1.95, -16.3), 9, -90, 17); shot(f'{OUTD}/옆_{i}.png'); n.append(f'옆_{i}')
    strip(n, '바닥과발판', 2)
elif J3[0] == '발판':      # 바 뒤에서 비스듬히 본 것과 게임 화면
    k = J3[1]; shop(); counter(JAR); person('Witch', -13.7, -15.1); [(turtle(i, x, Z3, LIFT), step(x, Z3, k)) for i, x in enumerate(XS)]; pose('B', .1); crop(620, 460); cam((-6.9, 2.1, -12.9), 24, 138, 26); shot(f'{OUTD}/발판뒤_{k}.png')
    crop(1920, 1080); cam(CAM3, 55, 0, 35); r_ = sc.render; x0, y0, w, h = 1040, 100, 460, 230; r_.use_border = r_.use_crop_to_border = True; r_.border_min_x, r_.border_max_x, r_.border_min_y, r_.border_max_y = x0/1920, (x0+w)/1920, 1-(y0+h)/1080, 1-y0/1080; shot(f'{OUTD}/발판게임_{k}.png'); r_.use_border = False
elif J3[0] == '쉬기':
    shop(); counter(JAR); trays(TRAYS[:1], TRAYTURN); person('Witch', -13.7, -15.1); [(turtle(i, x, Z3, LIFT), step(x, Z3)) for i, x in enumerate(XS)]; ck.COOK['쉬기'] = ('', 48, ck.rest); pose('쉬기', .2); p = U(XS[0], 1.15, -16.15); crop(440, 400); near(p.x, p.y, p.z, 1.75); shot(f'{OUTD}/쉬기.png')
elif J3[0] == '자리':      # 틈은 손과 팔에서 가장 가까운 곳까지(m). 음수면 겹침
    for i, x in enumerate(XS): turtle(i, x, Z3, LIFT)
    crop(1920, 1080); cam(CAM3, 55, 0, 35); bpy.context.view_layer.update(); print('RESULT 평판 별의 아래 끝은 112px')
    for name, (xs, z, lift, jar, spots, turn) in PLACE.items():
        for r, m, i in RIG: r.location = U(xs[i], ck.FLOOR+lift, z)
        w, d = (.19, .395) if turn else (.395, .19)
        for k in ck.COOK:
            top, a, b, side = [], 9, [9]*len(spots), []
            for j in range(12):
                pose(k, j/12); top.append(min(top_px())); E = []
                for r, m, i in RIG:
                    e = m.evaluated_get(bpy.context.evaluated_depsgraph_get()); Q = np.array([(e.matrix_world @ v.co)[:] for v in e.data.vertices]); ux, uy, uz = -Q[:, 0], Q[:, 2], -Q[:, 1]; E.append((ux.min(), ux.max())); on = (uy > 1.13) & (uy < 1.71); a = min(a, (np.hypot(ux-jar[0], uz-jar[1])[on]).min()-.245); on &= uy < 1.33
                    for q, (x, y) in enumerate(spots):
                        if on.any(): dx, dz = abs(ux[on]-x)-w, abs(uz[on]-y)-d; b[q] = min(b[q], np.where((dx < 0) & (dz < 0), np.maximum(dx, dz), np.hypot(np.maximum(dx, 0), np.maximum(dz, 0))).min())
                side.append(E[1][0]-E[0][1])
            print('RESULT', name, k, '머리 끝', min(top), 'px | 항아리와의 틈', round(float(a), 2), '| 쟁반과의 틈', [round(float(v), 2) for v in b], '| 두 거북이 사이', round(float(min(side)), 2), '| 둘의 x 끝', round(float(E[1][1]), 2))
elif J3[0] == '게임':      # 조리대에 설 때의 카메라와 가까이서 본 것을 한 바퀴 모두. 15장/초
    k = J3[1]; shop(); counter(JAR); trays(TRAYS, TRAYTURN); person('Witch', -13.7, -15.1)
    for i, x in enumerate(XS): turtle(i, x, Z3, LIFT); LIFT and step(x, Z3)
    count = 48 if k == '지금' else ck.COOK[k][1]; p = U(XS[0], 1.15, -16.15); names = {'게임': [], '가까이': []}; act = bpy.data.actions['StandIdle']
    for f in range(0, count, 2):
        if k == '지금':
            for r, m, i in RIG: d = r.animation_data or r.animation_data_create(); d.action = act; d.action_slot = act.slots[0]
            sc.frame_set(f+1)
        else: pose(k, f/count)
        crop(1920, 1080); cam(CAM3, 55, 0, 35); r_ = sc.render; x0, y0, w, h = VIEW; r_.use_border = r_.use_crop_to_border = True; r_.border_min_x, r_.border_max_x, r_.border_min_y, r_.border_max_y = x0/1920, (x0+w)/1920, 1-(y0+h)/1080, 1-y0/1080; n = f'게임_{k}_{f}'; shot(f'{OUTD}/{n}.png'); names['게임'].append(n); r_.use_border = False
        crop(440, 400); near(p.x, p.y, p.z, 1.75); n = f'가까이_{k}_{f}'; shot(f'{OUTD}/{n}.png'); names['가까이'].append(n)
    for a, b in names.items(): strip(b, f'{a}_{k}', 1); print('RESULT', a, k, len(b), '장')
for f in os.listdir(OUTD):      # 저장소에는 JPG로 둔다
    if f in MADE: i = bpy.data.images.load(f'{OUTD}/{f}'); i.pixels[0]; i.file_format = 'JPEG'; i.filepath_raw = f'{OUTD}/{f[:-4]}.jpg'; i.save(quality=88); os.remove(f'{OUTD}/{f}')
print('RESULT 끝', ':'.join(J3))

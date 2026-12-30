# 저장한 작은 가게 벽(Prop_ShopWalls_1, _2)을 큰 가게와 같은 가구, 같은 게임 카메라로 낮과 밤에 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 결과폴더 1|2|3   (3은 지금의 큰 가게)
# 셋을 찍은 뒤 `-- 결과폴더 모으기 [jpg를 둘 폴더]`로 나란히 붙인다. 카메라와 탁자, 벽등의 자리는 2026-12-30의 Lunch.unity에서 옮겨 적은 값
import sys, os; HB = os.path.dirname(os.path.abspath(__file__)); A2 = sys.argv[sys.argv.index('--')+1:]; OUT2 = os.path.abspath(A2[0]); sys.dont_write_bytecode = True
if A2[1] == '모으기':
    import bpy, numpy as np
    def px(p): i = bpy.data.images.load(p); w, h = i.size; a = np.empty(w*h*4, np.float32); i.pixels.foreach_get(a); return a.reshape(h, w, 4)
    for t in ('낮', '밤'):
        L = [px(f'{OUT2}/작은벽_{t}_{k}.png')[::2, ::2] for k in '123']; bar = np.ones((L[0].shape[0], 12, 4), np.float32); a = np.concatenate([L[0], bar, L[1], bar, L[2]], 1)
        i = bpy.data.images.new(t, a.shape[1], a.shape[0]); i.pixels.foreach_set(a.ravel()); i.filepath_raw = f'{OUT2}/나란히_{t}.png'; i.file_format = 'PNG'; i.save()
    if len(A2) > 2:      # 고를 때 볼 그림을 jpg로 옮긴다
        s = bpy.context.scene; s.view_settings.view_transform = 'Standard'; s.render.image_settings.file_format = 'JPEG'; s.render.image_settings.quality = 90; os.makedirs(A2[2], exist_ok=True)
        for n in ('나란히_낮', '나란히_밤', *(f'작은벽_{t}_{k}' for t in ('낮', '밤', '문', '이음') for k in '12')): bpy.data.images.load(f'{OUT2}/{n}.png').save_render(os.path.abspath(f'{A2[2]}/{n}.jpg'), scene=s)
    sys.exit()
K2 = int(A2[1]); sys.argv = ['x', '--', OUT2, '없음']; __file__ = os.path.join(HB, 'view.py'); exec(compile(open(__file__, encoding='utf-8').read(), '가게', 'exec'))
sys.path.insert(0, os.path.join(HB, '../조리대바')); import lamps as lp, split as sp, small_walls as sw
from bpy_extras.object_utils import world_to_camera_view
if A2[2:]:      # 낡은 모습: 셋째 값의 폴더(old_shop.py의 결과)에 같은 이름의 그림이 있으면 그것을 쓴다
    tex_new = tex
    def tex(p): q = os.path.join(os.path.abspath(A2[2]), os.path.basename(p)); return bpy.data.images.load(q, check_existing=True) if os.path.exists(q) else tex_new(p)
CAM = (-14, 15, -30.2); T2 = open(os.path.join(HB, '../조리대바/view2.py'), encoding='utf-8').read(); exec(T2[T2.index('def grab('):T2.index("if K2 == '지금'")]+T2[T2.index('def night('):T2.index('look(FRONT')])
game('Env_Shop', -14, -18.3, skip=('Wall_Front', 'Signs', 'Wall_Mid', 'Pickup', 'Lamps', 'Wall_Left', 'Wall_Right', 'Wall_Back', 'Floor_Hall')); game('Prop_BackSplit', 0, 0)
game('Prop_ShopWalls', 0, 0, skip=() if K2 == 3 else ('Prop_ShopWalls',))      # 바닥(Floor_Hall_Low)은 어느 크기에서나 큰 가게의 것
if K2 == 3: game('Prop_ShopEntry', -14, -18.3); left, right = sp.WEST, sp.EAST
else:
    game(f'Prop_ShopWalls_{K2}', 0, 0); left, right, front = sw.SIZES[K2]; H = sw.DOOR_HALF; d0, d1 = left+sw.DOOR_FROM_WALL, right-sw.DOOR_FROM_WALL; F0 = sp.SOUTH-.5; Z1, W = -14.1, .005      # 안쪽 벽의 보 밑까지. 지금 코드의 -14.2로는 바닥이 0.06m 띠로 보인다. W: 판끼리 조금 겹친다
    def dark(x0, x1, z0, z1):      # ShopSizeSetup의 Cover: 벽 바깥의 바닥을 가린다
        o = flat('가림', [(x0-W, z0), (x1+W, z0), (x1+W, z1), (x0-W, z1)], .01, '000000')
    dark(sp.WEST-.5, left, F0, Z1); dark(right, sp.EAST+.5, F0, Z1)
    if front > sp.SOUTH:
        for a, b in ((left, d0-H), (d0+H, d1-H), (d1+H, right)): dark(a, b, F0, front)
        for d in (d0, d1): dark(d-H, d+H, F0, front-.1-sw.PORCH)
TABLES = {1: ((-17.2, -19.9), (-14.2, -19.9), (-11.2, -19.9)), 2: None, 3: None}[K2] or [(x, z) for z in (-19.9, -23.3) for x in (-17.2, -14.2, -11.2)]
for x, z in TABLES: game('Prop_GuestTable', x, z)
game('Prop_MeatPrep', -12.6, -9.9, 90); game('Prop_VegPrep', -12.6, -7.7, 90); game('Prop_Bed', *rm.BED)
base = Matrix.Translation(U(-13.7, 0, -16.31))
for o in grab('Env/Shop/Prop_CounterBar.fbx', lambda n: True):
    m = o.data.materials[0].name.split('.')[0]; show(o, m, f'Env/Shop/{m.replace("M_", "T_")}_Color.png' if m[0] == 'M' else f'Props/{m[5:]}/{m}_BaseColor.png', .0105 if m == 'M_Shop_CounterBar' else .006); o.matrix_world = base @ o.matrix_world
lp.SPOT = [(x if not (z < -16 and abs(x+14) > 7) else (left+.125 if x < -14 else right-.125), y, z, t) for x, y, z, t in lp.SPOT]; lp.WALL = [s[:3] for s in lp.SPOT]; lp.CANDLES = [(x+.5, .86, z+.1) for x, z in TABLES]
lp.place(globals()); person('Witch', -13.7, -15.1)
r, m = guest('Farmer', act='SitIdle', frame=12, color=1, face='Happy', w=.0115); r.location = U(-17.2, .05, -19.28); r.rotation_euler = (0, 0, math.radians(180)); r.scale = r.scale*1.5
look(CAM, f'작은벽_낮_{K2}'); night(f'{OUTD}/작은벽_낮_{K2}.png', f'{OUTD}/작은벽_밤_{K2}.png', (-13.7, -15.1))
cam((left+4.6, 6.2, -26.6 if K2 != 1 else -24.7), 48, -30, 42); shot(f'{OUTD}/작은벽_문_{K2}.png')      # 왼쪽 문을 가까이
cam((left+5, 7.5, -20.5), 48, -28, 42); shot(f'{OUTD}/작은벽_이음_{K2}.png'); look(BACK, f'작은벽_뒤_{K2}'); print('RESULT 끝', K2)      # 옆벽과 안쪽 벽이 만나는 곳

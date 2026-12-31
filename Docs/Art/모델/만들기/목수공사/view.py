# 비버 목수가 공사하는 안 셋을 게임 카메라로 찍는다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 결과폴더 할일
# 할일: 동작:톱질|바닥|벽|인사|걷기 (여덟 순간을 이어 붙임) / 마을:1|2 (산 날 저녁, 1 톱질 2 따라오는 모습) / 밤:바닥|벽 / 아침:바닥|벽|넓히기|탁자|떠남 / 모으기 [jpg를 둘 폴더]
import sys, os, random; WV = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True
ARG = sys.argv[sys.argv.index('--')+1:]; O4 = os.path.abspath(ARG[0]); J4 = ARG[1].split(':'); os.makedirs(O4, exist_ok=True); IN = J4[0] in ('밤', '아침')
sys.argv = ['x', '--', O4, '없음']; __file__ = os.path.join(WV, '../뒤쪽건물/view.py'); exec(compile(open(__file__, encoding='utf-8').read(), '가게', 'exec'))
sys.path[:0] = [WV, os.path.join(WV, '../조리대바')]; import work as wk; from poser import Body; from bpy_extras.object_utils import world_to_camera_view
BV = os.path.abspath(WV+'/../../목수')
def beaver(x, z, turn, act, t, face=None, hold=None, y=.02):      # turn 0이면 카메라를 본다. 자(Prop_Beaver)는 일할 때 두지 않는다
    guest.__globals__['src'] = BV; r, m = guest('Beaver', act=None, face=face or wk.FACE[act], w=.0095); Body(r, m).pose(wk.ACT[act](t)); G = None
    r.location = U(x, y, z); r.rotation_mode = 'XYZ'; r.rotation_euler = (0, 0, math.radians(turn+180)); r.scale = (1.5,)*3; bpy.context.view_layer.update()
    kind = hold or {'톱질': '톱', '바닥': '망치', '벽': '망치', '인사': '연장통', '걷기': '연장통'}[act]; b = vg.V(); {'톱': wk.handsaw, '망치': wk.hammer, '연장통': wk.toolbox}[kind](b)
    g = put(b, kind, 0, 0, 512, {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0}, line=.007); g.matrix_world = r.matrix_world @ wk.tool(r, kind); return r, m, g, kind
def prop_(f, name, x, z, turn=0, y=0, size=1024): b = vg.V(); f(b); return put(b, name, x, z, size, vg.WOOD, line=.0105, y=y, turn=turn)
def join(names, out):
    L = []
    for n in names: i = bpy.data.images.load(f'{O4}/{n}.png'); w, h = i.size; a = np.empty(w*h*4, 'f'); i.pixels.foreach_get(a); L.append(a.reshape(h, w, 4)); os.remove(f'{O4}/{n}.png')
    a = np.concatenate(L, 1); q = bpy.data.images.new(out, a.shape[1], a.shape[0]); q.pixels.foreach_set(a.ravel()); q.filepath_raw = f'{O4}/{out}.png'; q.file_format = 'PNG'; q.save()
rr4 = random.Random(4)
if J4[0] == '동작':
    k = J4[1]; flat('바닥', [(-60, -60), (60, -60), (60, 60), (-60, 60)], -.01, 'C2A06C'); turn = {'톱질': 40, '바닥': 45, '벽': 150, '인사': 10, '걷기': 35}[k]
    a = math.radians(turn); fx, fz = math.sin(a), -math.cos(a)      # 비버의 앞. turn이 +면 화면 오른쪽 앞
    if k == '톱질': prop_(lambda b: wk.horses(b, rr4), '받침', fx*.62-fz*.6, fz*.62+fx*.6, turn)
    if k == '바닥': prop_(wk.hole, '구멍', fx*.85, fz*.85, turn); prop_(lambda b: wk.planks(b, rr4, 2), '새 널', fx*.85, fz*.85, turn)
    if k == '벽': prop_(lambda b: (b.box(0, 0, 0, 1.7, .16, 1.3, 'E0D3B0', 1), [b.box(s*.8, 0, 0, .18, .24, 1.3, FRAME_, .9) for s in (-1, 1)], b.box(0, 0, 1.3, 1.9, .28, .14, FRAME_, 1)), '벽', fx*1.06, fz*1.06, turn) if (FRAME_ := vg.FRAME) else 0
    R4 = sc.render; R4.resolution_x, R4.resolution_y = 420, 420; r, m, g, kind = beaver(0, 0, turn, k, 0); N = []
    for i in range(8):
        keep = r.matrix_world.copy(); r.matrix_world = Matrix(); bpy.context.view_layer.update(); Body(r, m).pose(wk.ACT[k](i/8)); r.matrix_world = keep; bpy.context.view_layer.update(); g.matrix_world = r.matrix_world @ wk.tool(r, kind)
        cam((fx*.3, 4.9, -5.2+fz*.3), 40, 0, 26); shot(f'{O4}/_{k}{i}.png'); N.append(f'_{k}{i}')
    join(N, '동작_'+k)
def folk_(who, x, z, t=0, face='Happy', src_=None, act='Idle', f=1):      # 이웃은 이웃 폴더, 주인공과 손님은 손님 폴더의 모형
    NB_ = os.path.abspath(WV+'/../../이웃'); GU_ = os.path.abspath(WV+'/../../손님'); home = GU_ if who == 'Witch' else NB_; guest.__globals__['src'] = home; r, m = guest(who, act=None, face=face, w=.0095)
    with bpy.data.libraries.load(f'{GU_}/Farmer.blend') as (a, q): q.actions = [act]
    d = r.animation_data_create(); d.action = q.actions[0]; d.action_slot = q.actions[0].slots[0]; sc.frame_set(f); P_ = {p.name: p.matrix_basis.copy() for p in r.pose.bones}; r.animation_data_clear()
    for p in r.pose.bones: p.matrix_basis = P_[p.name]
    r.location = U(x, .02, z); r.rotation_euler = (0, 0, math.radians(t+180)); r.scale = r.scale*1.5
def light(src, dst, sky, spots):      # 저녁과 밤: 게임처럼 화면 전체에 하늘빛을 곱하고 등불 자리마다 빛을 더한다. spots = [(x, y, z), 반지름, 세기, 색, 불꽃인가]
    im = bpy.data.images.load(src); w, h = im.size; px = np.empty(w*h*4, np.float32); im.pixels.foreach_get(px); px = px.reshape(h, w, 4); bpy.context.view_layer.update()
    X, Y = np.meshgrid((np.arange(w)+.5)/w, (np.arange(h)+.5)/h); L = np.ones((h, w, 3), np.float32)*np.array(sky, np.float32); side = c.matrix_world.to_3x3() @ Vector((1, 0, 0))
    for p, rad_m, s, col, fire in spots:
        P = U(*p); v, q = world_to_camera_view(sc, c, P), world_to_camera_view(sc, c, P+side*rad_m); rad = (q.x-v.x)*w/h; t = np.clip(np.hypot((X-v.x)*w/h, (Y-v.y)/.74)/rad, 0, 1); L += (np.where(t < .45, 1-(t/.45)*.45, .55*(1-(t-.45)/.55))*s)[..., None]*np.array(col)/255
        if fire: t = np.clip(np.hypot((X-v.x)*w/h, Y-v.y)/(rad*.13), 0, 1); px[..., :3] += ((1-t)**2*.5)[..., None]*np.array([1, .75, .4])
    L /= np.maximum(1, L.max(2, keepdims=True)); px[..., :3] = np.clip(px[..., :3]*L, 0, 1); im.pixels.foreach_set(px.ravel()); im.filepath_raw = dst; im.file_format = 'PNG'; im.save()
WARM = (255, 186, 104)
def both(name, at, near_, sky=None, spots=()):      # 게임 카메라와 가까이
    for n, a in ((name, at), (name+'_가까이', near_)):
        cam(*a); f = f'{O4}/{n}.png'; shot(f); sky and light(f, f, sky, spots)
if J4[0] == '마을':      # 산 날 저녁. 물건의 자리는 VillageSetup.cs와 같다
    for a in (('Env_VillageGround',), ('Prop_ShopFront', -4.2, 5), ('Prop_Well', .4, -.6), ('Prop_HouseL', -12.8, 6), ('Prop_HouseR', 14, 6), ('Prop_Bench', -6.9, 4.2), ('Prop_LampPost', -11.6, 2.6), ('Prop_LampPost', 10.5, 4.5), ('Prop_VegShop', 2.8, 4.2), ('Prop_MeatShop', 7.5, 4.2), ('Prop_Forge', -9.75, -2.3), ('Prop_FlowerCart', 7.4, -2.9), ('Prop_Workbench', 11.7, -3.2), ('Prop_NoticeBoard', -6, -4.8)): place(*a)
    for a in ((-14, 2.6, 1.), (14.4, 1.8, 1.), (2.6, 8.6, 1.1), (8.4, 8.8, 1.2)): tree(*a)
    for x, z in ((-12.6, -6), (-3, -7.4), (2.8, -7.4), (12.2, -6)): bush(x, z)
    folk_('Bruno', -1.8, -2.2, 10); folk_('Lily', 9, -1.9); ph = math.radians(55); GAME = ((0, 27*math.sin(ph), 1.3-27*math.cos(ph)), 55, 0)
    if J4[1] == '1':
        beaver(-1.35, 3.6, 0, '톱질', .2); prop_(lambda b: wk.horses(b, rr4), '받침', -.85, 2.9); prop_(lambda b: wk.stack(b, rr4, 3), '널', .75, 2.1, 74); prop_(lambda b: (wk.toolbox(b)), '통', -2.75, 3.2, 70).scale = (1.5,)*3; folk_('Witch', -4.0, 1.3, 40)
        L_ = [((-11.6, 2.9, 2.6), 4, .5, WARM, True), ((10.5, 2.9, 4.5), 4, .5, WARM, True), ((-5.3, 2.45, 4.1), 3, .35, WARM, True), ((-2.95, 2.45, 4.1), 3, .35, WARM, True)]
        both('마을_톱질', GAME, ((-1.5, 8.2, -4.4), 47, 0, 30), (.93, .70, .60), L_)
    else:
        folk_('Witch', 5.0, -5.0, -80, act='Walk', f=4); beaver(7.4, -5.0, -80, '걷기', .2); both('마을_따라옴', GAME, ((6.6, 6.5, -11.6), 45, 0, 30))
if IN:      # 가게 안. 뒤쪽건물/small_view.py의 장면을 그대로 쓴다. 낡은 그림은 Docs/Art/모델/낡은가게/C
    what = J4[1]; new = {'밤': {'바닥': '', '벽': '바닥', '넓히기': '바닥벽'}, '아침': {'탁자': '', '바닥': '바닥', '벽': '바닥벽', '넓히기': '바닥벽', '떠남': '바닥'}}[J4[0]][what]; K2 = 2 if J4 == ['아침', '넓히기'] else 1
    WALLS = ('ShopWalls_1', 'Wall_Front', 'BackSplit'); FLOORS = ('Floor_Hall', 'Rug'); OLD = [f'T_Shop_{n}_Color.png' for k, s in (('바닥', FLOORS), ('벽', WALLS)) if k not in new for n in s]; tex_new = tex
    def tex(p): n = os.path.basename(p); return bpy.data.images.load(os.path.abspath(f'{WV}/../../낡은가게/C/{n}'), check_existing=True) if n in OLD else tex_new(p)
    T5 = open(os.path.join(WV, '../뒤쪽건물/small_view.py'), encoding='utf-8').read(); HB = os.path.join(WV, '../뒤쪽건물'); sys.path.insert(0, HB); import lamps as lp, split as sp, small_walls as sw
    VT = open(os.path.join(WV, '../조리대바/view2.py'), encoding='utf-8').read(); exec(VT[VT.index('def grab('):VT.index("if K2 == '지금'")]); T5 = T5[T5.index("game('Env_Shop'"):T5.index('lp.place(globals())')]; ROW = '2: None'; assert ROW in T5; exec(compile(T5.replace(ROW, '2: ((-17.2, -19.9), (-14.2, -19.9), (-11.2, -19.9))'), '작은 가게', 'exec'))      # 넓힌 다음 날의 탁자는 아직 셋이다
    lp.place(globals()); GAME = ((-14, 15, -30.2), 55, 0); night_ = J4[0] == '밤'; box_ = lambda x, z, t: setattr(prop_(wk.toolbox, '통', x, z, t, .02), 'scale', (1.5,)*3); near_ = ((-14.4, 7.2, -24.4), 47, 0, 34)
    if not night_: person('Witch', -13.7, -15.1)
    if what == '바닥':
        beaver(-14.6, -17.35, 0, '바닥', .0 if night_ else .45); box_(-12.6, -17.6, 60)
        if night_: prop_(wk.hole, '구멍', -14.6, -18.2, 0, .02); prop_(lambda b: wk.planks(b, rr4, 1), '새 널', -14.6, -18.2, 0, .02); prop_(lambda b: wk.stack(b, rr4, 3), '널', -17.3, -17.7, 12, .02)
        else: prop_(lambda b: wk.chips(b, rr4), '대팻밥', -14.4, -18.2, 0, .02); prop_(lambda b: wk.loose(b), '남은 널', -17.0, -17.8, 12, .02)
    if what == '벽':
        beaver(-18.7, -15.2, 180, '벽', .4); box_(-17.2, -15.0, 20); prop_(lambda b: wk.stack(b, rr4, 2), '널', -17.6, -17.5, 8, .02); near_ = ((-17.2, 7.2, -21.9), 47, 0, 34)
    if what == '넓히기':
        beaver(-14.2, -21.9, 0, '바닥', .4); box_(-12.4, -22.1, 60); prop_(lambda b: wk.stack(b, rr4, 2), '널', -16.6, -22.6, 8, .02); prop_(lambda b: wk.chips(b, rr4), '대팻밥', -14.2, -22.8, 0, .02); near_ = ((-14.2, 7.2, -28.8), 47, 0, 34)
    if what == '탁자': beaver(-9.7, -19.9, -80, '바닥', .45); box_(-9.2, -21.4, 30); prop_(lambda b: wk.chips(b, rr4), '대팻밥', -9.9, -21.2, 0, .02); near_ = ((-11.2, 7.2, -26.2), 47, 0, 34)
    if what == '떠남': beaver(-18.95, -20.9, 12, '인사', .1); near_ = ((-17.2, 7.2, -27.2), 47, 0, 34)
    if night_:
        q = {'바닥': (-13.1, -17.0), '벽': (-20.0, -15.2), '넓히기': (-12.9, -21.6)}[what]; prop_(wk.lantern, '등', *q, 0, .02); both('밤_'+what, GAME, near_, tuple(v*1.25/255 for v in (40, 48, 98)), [((q[0], .2, q[1]), 5.5, 1.0, WARM, True)])
    else: both('아침_'+what, GAME, near_)
if J4[0] == '모으기':      # 셋째 값의 폴더에 jpg로 옮긴다
    s = bpy.context.scene; s.view_settings.view_transform = 'Standard'; s.render.image_settings.file_format = 'JPEG'; s.render.image_settings.quality = 90; dst = os.path.abspath(ARG[2])
    for n in sorted(os.listdir(O4)):
        if n.endswith('.png') and n[0] != '_': bpy.data.images.load(f'{O4}/{n}').save_render(f'{dst}/{n[:-4]}.jpg', scene=s)
print('RESULT 끝', ':'.join(J4))

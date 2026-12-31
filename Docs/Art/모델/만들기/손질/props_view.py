# 그릇·소스 병·재료 덩어리 후보를 게임의 모델 옆에 놓고 찍는다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/손질/props_view.py -- 결과폴더 할일
# 할일: 그릇 | 병 | 덩어리:고기 | 덩어리:야채 | 줄기 | 나란히 | 주방:A:A:A:Ham:Tomato (그릇:병:덩어리:고기 재료:야채 재료. '지금'도 된다) | 따르기:A:A:Mayo | 섞기:A:Tuna
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); MV = os.path.abspath(os.path.join(HERE_, '../마을')); sys.path[:0] = [HERE_, MV]; sys.dont_write_bytecode = True
A_ = sys.argv[sys.argv.index('--')+1:]; OUTD = os.path.abspath(A_[0]); JOB = A_[1].split(':'); os.makedirs(OUTD, exist_ok=True)
sys.argv = ['x', '--', OUTD, 'B', 'A', '광장']; __file__ = os.path.join(MV, 'goods_view.py'); T0 = open(__file__, encoding='utf-8').read()
exec(compile(T0[:T0.index("for a in (('Env_VillageGround'")], '마을 도구', 'exec'))
import props as pr
MADE, shot_ = set(), shot
def shot(p): shot_(p); MADE.add(os.path.basename(p))
FOOD_ = {**gd.FOOD, 'long': 0, 'short': 0}      # 화면에서 40픽셀쯤이라 결을 긋지 않는다. 펜 선은 모양에 넣었다
KD = 'ABC'; NOW = '지금'; CREAM_NOW = pr.ic('E8DEC5'); LINE_ = .008
TURN = lambda a: Matrix.Rotation(math.radians(a), 4, 'Z')
def add(b, name, M, line=LINE_, size=512):      # Blender 자리에 놓는다
    if not b.v: return
    o, im = vg.bake(b, name, size, FOOD_); o.data.materials.append(toonmat(name, im, 0)); outline(o, line); o.matrix_world = M; return o
TOOLS = {}
def tool(name, col, M, line=LINE_):      # 지금 게임의 임시 모형. 재료의 색만 입힌다
    if not TOOLS:
        for o in bring_in('Env/Shop/Prop_PrepTools.fbx'): o.data.transform(o.matrix_world); TOOLS[o.name.split('.')[0]] = o; o.hide_render = True
    o = TOOLS[name].copy(); o.data = o.data.copy(); sc.collection.objects.link(o); o.hide_render = False; i = bpy.data.images.new(name, 4, 4); i.pixels = [*vg.ink.hexa(col), 1]*16
    o.data.materials.clear(); o.data.materials.append(toonmat(name+col, i, 0)); outline(o, line/max(M.to_scale())); o.matrix_world = M; return o
def blade(name, M): o = tool(name, 'FFFFFF', M); f = 'MeatPrep' if name == 'Cleaver' else 'VegPrep'; o.data.materials[0] = toonmat(name+'날', tex(f'Env/Shop/T_Shop_{f}_Color.png'), 0)
def dish(k, zone, M): tool('Dish', CREAM_NOW, M) if k == NOW else add(pr.ware(pr.DISH, k, zone), '접시'+k+zone, M)
def bowl(k, zone, M, sauce, full=.5):
    tool('Bowl', CREAM_NOW, M) if k == NOW else add(pr.ware(pr.BOWL, k, zone), '볼'+k+zone, M); q = .88+.2*full; tool('Fill', pr.ic(sauce), M @ Matrix.Translation((0, 0, .035+.05*full)) @ Matrix.Diagonal((q, q, 1, 1)))
def jar(k, sauce, M):
    if k == NOW: tool('Jar', pr.ic(pr.SAUCE[sauce][1]), M); tool('JarCap', CREAM_NOW, M); return
    b, s = pr.jar(k, sauce); add(b, '병'+k+sauce, M); add(s, '소스'+k+sauce, M)
def chunk(k, food, M, left=1.):      # left: 남은 길이. 게임처럼 길이만 줄인다
    q = .2 if food in pr.MEATS else .16; M = M @ Matrix.Diagonal((left, 1, 1, 1))
    tool('Chunk', pr.ic(pr.FOODS[food][3]), M @ Matrix.Diagonal((.42, q, q, 1)), LINE_) if k == NOW else add(pr.chunk(k, food), '덩어리'+k+food, M)
SLICE = {}
def slices(food, M, n=5, far=.05, up=.03):      # 게임에서 그릇에 쌓이는 조각과 같은 모형과 자리
    if not SLICE:
        for o in bring_in('Food/Food_Basic/Food_Basic.fbx'):
            if o.type == 'MESH': o.data.transform(o.matrix_world); o.matrix_world = Matrix(); SLICE[o.name] = o; o.hide_render = True
    q = SLICE['One_'+food]; P = [v.co for v in q.data.vertices]; lo, hi = [Vector([f(p[a] for p in P) for a in range(3)]) for f in (min, max)]; size = (.2 if food in pr.MEATS else .16)*1.1/max(hi.x-lo.x, hi.y-lo.y); m = toonmat('조각', tex('Food/Food_Basic/Food_Basic.png'), 0)
    for i in range(n):
        o = q.copy(); o.data = q.data.copy(); sc.collection.objects.link(o); o.hide_render = False; o.data.materials.clear(); o.data.materials.append(m); outline(o, .005/size); a = i*2.4
        o.matrix_world = M @ Matrix.Translation((-far*math.cos(a), -far*math.sin(a), .035+(i*up if up else i//5*.022+i % 5*.004))) @ TURN(-i*40) @ Matrix.Scale(size, 4) @ Matrix.Translation(-(lo+hi)/2)
def game(f, x, z, turn=0, skip=(), y=0):
    for o in bring_in(f'Env/Shop/{f}.fbx'):
        if o.name.split('.')[0] in skip: bpy.data.objects.remove(o); continue
        if o.type != 'MESH': continue
        n = o.data.materials[0].name.split('.')[0][2:]; o.data.materials[0] = toonmat(o.name, tex(f'Env/Shop/T_{n}_Color.png'), 0)
        if not o.name.startswith(('Floor', 'Entry_Floor', 'Entry_Rug')): outline(o, .0105)
        o.matrix_world = Matrix.Translation(U(x, y, z)) @ TURN(-turn) @ o.matrix_world
def person(who, x, z, t=0): r, m = guest(who, act='Idle', frame=1, color=1, face='Happy', w=.0115); r.location = U(x, .02, z); r.rotation_euler = (0, 0, math.radians(180+t)); r.scale = r.scale*1.5
def ground(col='A9804F'): flat('바닥', [(-60, -60), (60, -60), (60, 60), (-60, 60)], -.01, col)
def crop(w, h): sc.render.resolution_x, sc.render.resolution_y = w, h
AT = lambda x, y, z=0, s=1.: Matrix.Translation((x, y, z)) @ Matrix.Scale(s, 4)
# 카메라: 게임과 같은 55도. 가까이 찍을 때도 멀리서 좁게 찍어 게임의 원근과 같게 한다. 화면 세로가 h미터
def near(x, y, z, h): d = 19; a = math.radians(55); c.location = Vector((x, y, z))+Vector((0, math.cos(a), math.sin(a)))*d; c.rotation_euler = Vector((0, -math.cos(a), -math.sin(a))).to_track_quat('-Z', 'Y').to_euler(); c.data.sensor_fit = 'VERTICAL'; c.data.angle = 2*math.atan(h/2/d)
FONT = []
def text(s, x, y, size=.09, z=.08):      # 카메라를 보는 이름표
    if not FONT: FONT.append(bpy.data.fonts.load(R+'/Fonts/Jua-Regular.ttf'))
    q = bpy.data.curves.new(s, 'FONT'); q.body = s; q.font = FONT[0]; q.size = size; q.align_x = 'CENTER'; q.align_y = 'CENTER'; o = bpy.data.objects.new(s, q); sc.collection.objects.link(o); m = emit('글', (.012, .007, .005), shade=None); m.use_backface_culling = False; q.materials.append(m); o.location = (x, y, z); o.rotation_euler = Matrix(((-1, 0, 0), (0, -math.sin(math.radians(55)), math.cos(math.radians(55))), (0, math.cos(math.radians(55)), math.sin(math.radians(55))))).transposed().to_euler()
if JOB[0] == '그릇':      # 줄: 접시(고기), 접시(야채), 볼(참치마요), 볼(마요네즈). 칸: 지금, A, B, C
    ground(); crop(1600, 1230)
    for i, (k, n) in enumerate(zip((NOW,)+tuple(KD), ('지금 (임시)', 'A 나무', 'B 띠 두른 도자기', 'C 양철'))):
        x = .96-.64*i; text(n, x, -1.22); dish(k, '고기', AT(x, -.88)); slices('Ham', AT(x, -.88)); dish(k, '야채', AT(x, -.34)); slices('Tomato', AT(x, -.34), 14, .085, 0); bowl(k, '고기', AT(x, .14), 'C98A72'); bowl(k, '야채', AT(x, .56), 'F8F0D2', 1)
    near(0, -.27, 0, 1.98); shot(f'{OUTD}/그릇.png')
elif JOB[0] == '병':      # 윗줄은 세워 둔 모습, 아랫줄은 따르는 모습. 방향은 게임에서 보이는 쪽
    ground(); crop(1600, 760)
    for i, (k, n) in enumerate(zip((NOW,)+tuple(KD), ('지금 (임시)', 'A 딱지 붙인 유리병', 'B 흘러내린 도자기 단지', 'C 나무 주전자'))):
        x = 1.17-.78*i; text(n, x, -.55)
        for j, s in enumerate(pr.SAUCE): jar(k, s, AT(x-.235*(j-1), -.1, .11) @ TURN(-90))
        jar(k, 'SweetChilli', AT(x+.05, .3, .11) @ TURN(-90) @ Matrix.Rotation(math.radians(112), 4, 'X'))
    near(0, -.08, .05, 1.5); shot(f'{OUTD}/병.png')
elif JOB[0] == '덩어리':      # 칸: 재료, 줄: 지금, A, B, C
    ground(); L = [f for f in pr.FOODS if (f in pr.MEATS) == (JOB[1] == '고기')]; w = .31*len(L)+.55; h = 2.6; crop(1920, round(1920*h/w)); X = (len(L)-1)*.155-.2
    for i, f in enumerate(L): text(pr.FOODS[f][1], X-.31*i, -1.5, .068); [chunk(k, f, AT(X-.31*i, -.86+.62*j, .1) @ TURN(-82)) for j, k in enumerate((NOW,)+tuple(KD))]
    for j, n in enumerate((NOW, 'A', 'B', 'C')): text(n, X+.33, -1.06+.62*j, .11)
    near(0, -.15, 0, h); shot(f'{OUTD}/덩어리_{JOB[1]}.png')
elif JOB[0] == '줄기':      # 써는 동안: 길이만 줄이는 지금 코드 그대로일 때 모양
    ground(); L = ('Ham', 'Cheddar', 'Tuna', 'EggMayo', 'Tomato', 'Cucumber', 'Lettuce', 'GreenPepper'); crop(1920, 1040)
    for i, f in enumerate(L): text(pr.FOODS[f][1], 1.05-.36*i, -.98, .068); [chunk('C', f, AT(1.05-.36*i, -.46+.52*j-.1*(j > 1), .1) @ TURN(-82), q) for j, q in enumerate((1, .6, .3))]
    for j, n in enumerate(('처음', '40% 썬 뒤', '70% 썬 뒤')): text(n, 1.38, -.62+.52*j-.1*(j > 1), .066)
    near(-.02, -.14, 0, 1.75); shot(f'{OUTD}/덩어리_썰리는모습.png')
elif JOB[0] == '나란히':      # 게임에 있는 것 옆에 셋을 모두: 손질대 둘, 마녀, 바. 바 위에 후보를 늘어놓는다
    ground('B48A5A'); game('Prop_Bar', 0, -1.35); game('Prop_MeatPrep', 1.0, .75); game('Prop_VegPrep', 3.2, .75); person('Witch', -2.4, .5); H = 1.135; Z = 1.72
    for i, k in enumerate(KD):
        x = 2.85-2.3*i; text(k, x+1.02, Z-.16, .24, H+.13); dish(k, '고기', AT(x+.62, Z-.1, H)); slices('Ham', AT(x+.62, Z-.1, H)); bowl(k, '야채', AT(x+.18, Z-.12, H), 'F8F0D2'); jar(k, 'SweetChilli', AT(x-.14, Z-.1, H+.11) @ TURN(-90)); jar(k, 'Mayo', AT(x-.36, Z-.1, H+.11) @ TURN(-90))
        chunk(k, 'Ham', AT(x-.62, Z+.08, H+.1) @ TURN(-82)); chunk(k, 'Tomato', AT(x-.9, Z+.08, H+.08) @ TURN(-82))
    for x, zone, f in ((1.0, '고기', 'Tuna'), (3.2, '야채', 'Lettuce')):
        D = Matrix.Translation(U(x+.56, .885, .75-.14)); q = (.2, .16)[zone == '야채']; dish('B', zone, D); slices(f, D, *((3, .05, .03) if zone == '고기' else (10, .085, 0))); chunk('C', f, Matrix.Translation(U(x+.03, {'고기': .985, '야채': .935}[zone]+q/2, .75-.14)))
    crop(1920, 1080); near(0, .35, .8, 4.9); shot(f'{OUTD}/나란히.png')
else:      # 게임 화면: 주방, 따르기, 섞기. 자리는 PrepWorkView의 값 그대로
    game('Env_Shop', -14, -18.3, skip=('Wall_Front', 'Signs', 'Wall_Mid', 'Pickup', 'Lamps')); game('Prop_BackSplit', 0, 0); game('Prop_Bed', -7.8, -5.35); game('Prop_Bar', -13.7, -16.31)
    game('Prop_MeatPrep', -12.6, -9.9, 90); game('Prop_VegPrep', -12.6, -7.7, 90)
    def spot(zone, x, y, z): return Matrix.Translation(U(-13.85+z, y, {'고기': -9.9, '야채': -7.7}[zone]-x)) @ TURN(-90)
    TOPS = {'고기': .985, '야채': .935}; W, J, C_ = (JOB[1:4]+['C']*3)[:3]
    if JOB[0] == '주방':
        for zone, f, left in (('고기', JOB[4], .75), ('야채', JOB[5], .6)):
            q = .2 if zone == '고기' else .16; D = spot(zone, .56, .885, 1.11); dish(W, zone, D); slices(f, D, *((3, .05, .03) if zone == '고기' else (10, .085, 0))); chunk(C_, f, spot(zone, .028, TOPS[zone]+q/2, 1.11), left)
            blade('Cleaver' if zone == '고기' else 'Knife', spot(zone, .06, TOPS[zone]+.2, .86) @ Matrix.Rotation(math.radians(20), 4, 'X'))
        name = '주방_'+(W if W == J == C_ else '추천')
        for i, s in enumerate(pr.SAUCE): jar(J, s, spot('야채', -.5-.0*i, .885+.11, .95+.2*i))      # 보기로 세워 둔 자리. 게임에서는 담을 때만 나온다
    elif JOB[0] == '따르기':
        for zone in ('고기', '야채'): dish(W, zone, spot(zone, .56, .885, 1.11))
        s = JOB[3]; col = pr.SAUCE[s][1]; bowl(W, '야채', spot('야채', .08, .935, 1.11), col, .6); H = spot('야채', .04, .935+.38, 1.11-.25-.07); P = H @ Matrix.Rotation(math.radians(112), 4, 'X'); jar(J, s, P); m = P @ Vector((0, 0, .19)); tool('Chunk', pr.ic(col), Matrix.Translation(m) @ Matrix.Rotation(math.radians(90), 4, 'Y') @ Matrix.Diagonal((max(.01, m.z-.975), .035, .035, 1))); name = f'따르기_{J}'
    else:
        f = JOB[2]; zone = '고기'; [dish(W, z, spot(z, .56, .885, 1.11)) for z in ('고기', '야채')]; bowl(W, zone, spot(zone, .08, .985, 1.11), pr.FOODS[f][3], .5); tool('Spoon', '9E5E2E', spot(zone, .14, .985+.42, 1.05) @ Matrix.Rotation(math.radians(20), 4, 'Y')); name = f'섞기_{W}'
    person('Witch', -13.85+.45, {'주방': -9.2, '따르기': -7.4, '섞기': -9.6}[JOB[0]], 90)
    cam((-14, 16.23, -20.7), 55, 0, 35); shot(f'{OUTD}/{name}.png')
    i = bpy.data.images.load(f'{OUTD}/{name}.png'); a = np.empty(1920*1080*4, np.float32); i.pixels.foreach_get(a); a = a.reshape(1080, 1920, 4)[1080-660:1080-270, 780:1300]; q = bpy.data.images.new('잘라낸 화면', 520, 390); q.pixels.foreach_set(a.ravel()); q.update(); q.filepath_raw = f'{OUTD}/{name}_실제크기.png'; q.file_format = 'PNG'; q.save(); MADE.add(f'{name}_실제크기.png')      # 게임에서 보이는 크기 그대로
    if name != '주방_추천': MADE.discard(name+'.png'); os.remove(f'{OUTD}/{name}.png')      # 화면 전체는 하나만 남긴다
    p = U(-12.95, .9, -8.95); crop(1200, 900); near(p.x, p.y, p.z, 3.1); shot(f'{OUTD}/{name}_가까이.png')
for f in os.listdir(OUTD):      # 저장소에는 JPG로 둔다. 함께 도는 다른 할일의 그림은 건드리지 않는다
    if f in MADE: i = bpy.data.images.load(f'{OUTD}/{f}'); i.pixels[0]; i.file_format = 'JPEG'; i.filepath_raw = f'{OUTD}/{f[:-4]}.jpg'; i.save(quality=90); os.remove(f'{OUTD}/{f}')
print('RESULT 끝', ':'.join(JOB))

# 탁자 천과 황금 샌드위치 후보를 지금 가게에 놓고 게임 카메라로 찍는다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/가구/view.py -- 결과폴더 할일
# 할일: 천:지금|A|B|C | 꽃:A|B|C | 금:A|B|C | 깔개 (달 깔개의 그림 하나) | 아이콘:AAA (고른 천, 꽃무늬, 황금 샌드위치. 목수의 판에 나오는 그림 셋을 결과폴더에 넣는다)
# 가게와 카메라는 뒤쪽건물/small_view.py(가장 큰 가게)를, 자리는 씬 Lunch의 값(2026-12-31)을 쓴다. 말풍선은 게임의 그림을 화면 크기 그대로 얹는다
import sys, os; HOME_ = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True; ARG9 = sys.argv[sys.argv.index('--')+1:]; OUT9 = os.path.abspath(ARG9[0]); KIND9, *PICK9 = ARG9[1].split(':'); PICK9 = (PICK9 or ['지금'])[0]; os.makedirs(OUT9, exist_ok=True)
SV = os.path.abspath(HOME_+'/../뒤쪽건물/small_view.py'); T9 = open(SV, encoding='utf-8').read(); SCENE = KIND9 in ('천', '꽃', '금')
if SCENE:
    T9 = T9[:T9.index('lp.place(globals()); person(')]+'lp.place(globals())\n'; sys.argv = ['x', '--', OUT9, '3']; __file__ = SV; exec(compile(T9, '가장 큰 가게', 'exec'))
else:
    sys.argv = ['x', '--', OUT9, '없음']; __file__ = os.path.abspath(HOME_+'/../뒤쪽건물/view.py'); exec(compile(open(__file__, encoding='utf-8').read(), '도구', 'exec'))
sys.path.insert(0, HOME_); import cloth, gold; from bpy_extras.object_utils import world_to_camera_view
YAW = lambda a: Matrix.Rotation(math.radians(-a), 4, 'Z'); SPOT = lambda x, y, z, yaw=0: Matrix.Translation(U(x, y, z)) @ YAW(yaw)
def lay(kind, k, at):      # 천을 탁자들에 깐다
    im = cloth.PICK[kind][k][0]('무늬'+kind+k); o = cloth.mesh(); o.data.materials.append(toonmat('천'+kind+k, im, 0)); outline(o, .0105)
    for i, (x, z) in enumerate(at): q = o if i == 0 else o.copy(); i and sc.collection.objects.link(q); q.matrix_world = SPOT(x, 0, z)
def trophy(k, x, y, z): return put(gold.make(k), '금'+k, x, z, 1024, {**vg.WOOD, 'long': 0, 'short': .1, 'crack': 0, 'thick': .008}, line=.009, y=y)
KEPT = {}
def sandwich(x, z, yaw, eat=1.):      # 쟁반에 얹은 지금 샌드위치. 크기 1.12, 쟁반 바닥 0.022
    M = SPOT(x, .77, z, yaw)
    if not KEPT:
        for o in bring_in('Food/SandwichTray/Prop_SandwichTray.fbx')+bring_in('Food/Sandwich_Baguette/Sandwich_Baguette.fbx'):
            n = o.name.split('.')[0]; o.hide_render = True
            if n in ('Tray', 'BreadTop', 'BreadBottom', 'Cheese', 'Lettuce'): o.data.transform(o.matrix_basis); KEPT[n] = o
    for n, o in KEPT.items():
        q = o.copy(); q.data = o.data.copy(); q.parent = None; sc.collection.objects.link(q); q.hide_render = False; q.data.materials.clear(); s = 1 if n == 'Tray' else 1.12
        q.data.materials.append(toonmat('음식'+(n if n == 'Tray' else ''), tex('Food/SandwichTray/T_Food_SandwichTray_Color.png' if n == 'Tray' else 'Food/Sandwich_Baguette/Sandwich_Baguette_Toasted.png'), 0)); outline(q, .006)
        q.matrix_world = M if n == 'Tray' else M @ Matrix.Translation((0, 0, .022)) @ Matrix.Diagonal((s*eat, s, s, 1)) @ (Matrix.Translation((0, 0, .075)) @ Matrix.Rotation(math.pi, 4, 'X') if n == 'BreadTop' else Matrix())
HEADS = []
def eater(who, x, z, color=1, across=False, bubble=False):      # 바 쪽에 앉아 카메라를 본다. across: 문 쪽에 앉아 등을 보인다
    r, m = guest(who, act='SitIdle', frame=1, color=color, face='Normal', w=.0115); r.location = U(x, .05, z+(-.62 if across else .62)); r.rotation_euler = (0, 0, math.radians(0 if across else 180)); r.scale = r.scale*1.5
    if bubble: HEADS.append((x, 1.75, z+.62))
def pixels(p): i = bpy.data.images.load(p, check_existing=False); w, h = i.size; a = np.empty(w*h*4, np.float32); i.pixels.foreach_get(a); return a.reshape(h, w, 4)
def save(a, p): i = bpy.data.images.new('저장', a.shape[1], a.shape[0], alpha=p.endswith('png')); i.pixels.foreach_set(a.astype(np.float32).ravel()); i.update(); i.filepath_raw = p; i.file_format = 'PNG' if p.endswith('png') else 'JPEG'; i.save(**({} if p.endswith('png') else {'quality': 92}))
def fit(a, w, h):      # 넓이 평균으로 줄인다
    H, W = a.shape[:2]; ys, xs = np.linspace(0, H, h*4+1).astype(int)[:-1], np.linspace(0, W, w*4+1).astype(int)[:-1]; return a[ys][:, xs].reshape(h, 4, w, 4, -1).mean((1, 3))
def stamp(a, s, x, y): h, w = s.shape[:2]; x, y = int(x-w/2), int(y-h/2); t = a[y:y+h, x:x+w]; k = s[..., 3:]; t[..., :3] = t[..., :3]*(1-k)+s[..., :3]*k
if SCENE:
    for x, z, who, co in ((-11.2, -19.9, 'Farmer', 1), (-14.2, -19.9, 'Lady', 1), (-17.2, -23.3, 'OldMan', 2), (-11.2, -23.3, 'Lady', 2), (-14.2, -23.3, 'Farmer', 3)): eater(who, x, z, co, bubble=(x, z) in ((-14.2, -23.3), (-17.2, -23.3)))
    eater('OldMan', -11.2, -19.9, 1, True); [sandwich(x, z, y, e) for x, z, y, e in ((-11.2, -19.71, 180, 1), (-14.2, -19.71, 180, 1), (-11.2, -20.09, 0, .6), (-11.2, -23.11, 180, .6))]
    person('Witch', -13.7, -15.1)
    if KIND9 in ('천', '꽃') and PICK9 != '지금': lay(KIND9, PICK9, TABLES)
    if KIND9 == '금': trophy(PICK9, -18, 1.4, -14)
    f = f'{OUT9}/{KIND9}_{PICK9}.png'; cam(CAM, 55, 0, 35); shot(f); a = pixels(f); bpy.context.view_layer.update(); b = fit(pixels(R+'/UI/Paper/UI_CloudBubble.png'), 132, 107); d = fit(pixels(R+'/UI/Icons/Icon_Sandwich_Temp.png'), 76, 60)
    for h in HEADS: v = world_to_camera_view(sc, c, U(*h)); stamp(a, b, v.x*1920, v.y*1080+50); stamp(a, d, v.x*1920, v.y*1080+58)
    save(a, f'{OUT9}/{KIND9}_{PICK9}_화면.jpg'); x0, y0, w, h = (220, 60, 900, 520) if KIND9 == '금' else (520, 380, 900, 640); save(a[1080-y0-h:1080-y0, x0:x0+w], f'{OUT9}/{KIND9}_{PICK9}_실제크기.jpg')
    if KIND9 == '금': cam((-18, 6.2, -19.4), 42, 0, 30)
    else: cam((-12.7, 6.6, -25.2), 47, 0, 34)
    g = f'{OUT9}/{KIND9}_{PICK9}_가까이.png'; shot(g); save(pixels(g), g[:-3]+'jpg'); os.remove(f); os.remove(g)
if KIND9 in ('아이콘', '깔개'):
    for o in list(bpy.data.objects):
        if o.type == 'MESH': o.hide_render = True
    sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = 1024; sc.render.resolution_percentage = 100; sc.render.image_settings.color_mode = 'RGBA'; base9 = set(bpy.data.objects)
    for name, k in zip(('Cloth', 'ClothFlower', 'GoldSandwich'), PICK9) if KIND9 == '아이콘' else (('MoonRug', 0),):
        if name == 'GoldSandwich': trophy(k, 0, 0, 0); at, far, fov = (0, .24, 0), 4.2, 15
        elif name == 'MoonRug': put(rm.make(rm.rug_moon), '깔개', 0, 0, 1024, vg.WOOD, line=.0105); at, far, fov = (0, 0, 0), 9, 20
        else: game('Prop_GuestTable', 0, 0); lay('꽃' if 'Flower' in name else '천', k, ((0, 0),)); at, far, fov = (0, .38, 0), 7, 18
        p9, y9 = math.radians(38), math.radians(-28 if name != 'GoldSandwich' else -18); eye = (at[0]-far*math.sin(y9)*math.cos(p9), at[1]+far*math.sin(p9), at[2]-far*math.cos(y9)*math.cos(p9)); cam(eye, 38, math.degrees(y9), fov)
        q9 = f'{OUT9}/_{name}.png'; shot(q9); save(fit(pixels(q9), 512, 512), f'{OUT9}/UI_{name}Icon.png'); os.remove(q9)
        for o in set(bpy.data.objects)-base9: bpy.data.objects.remove(o)
print('RESULT 끝', ARG9[1])

# 이야기 화면의 시안을 찍는 도구 모음 (2027-01-01). 숲 라운드와 같은 카메라, 빛, 셰이더 흉내에 마을 소품, 손님, 영주 모형을 한 장면에 세운다
# 다른 파일이 exec 한다. 먼저 OUT(그림 폴더)이 있어야 한다. 좌표: x = 화면 오른쪽, y = 카메라 앞, z = 높이 (m). 게임 파일은 읽기만 한다
import sys, os, math, random; sys.dont_write_bytecode = True
ROOT = os.getcwd().replace('\\', '/')+'/'; MK = ROOT+'Docs/Art/모델/만들기/'; os.makedirs(OUT, exist_ok=True)
src = open(MK+'목조방/지붕하늘_시안/base2.py', encoding='utf8').read().replace("P='C:/SandWitch/SandWitch_Unity/'", f"P='{ROOT}'")
exec(src[:src.index('# ---- 숲 ----')]); import bmesh; ROOM = []; WITCH = []
exec(open(MK+'구스토/gusto.py', encoding='utf8').read()); exec(open(MK+'구스토/face.py', encoding='utf8').read()); load_rig(); exec(src[src.index('# ---- 빛과 카메라 ----'):])
sys.path[:0] = [MK+'마을', MK+'조리대12칸', MK+'바테이블', MK+'가게펜선']
import village as vg, counter12 as ct, counter_low as low
SHADE = (.80, .76, .80)
def clear_(o): bpy.data.objects.remove(o)
def baked(b, name, size=2048, style=None, kind='prop', line=1.3, shadow=False):
    """마을 소품(vg.V)을 칠해서 삼각형 묶음으로. 앞면이 카메라를 보게 돌린다"""
    o, im = vg.bake(b, name, size, style or vg.WOOD, kind); p = f'{OUT}/tex_{name}_{os.getpid()}.png'; im.filepath_raw = p; im.file_format = 'PNG'; im.save(); v, n, uv, _ = tris(o); clear_(o); return v, n, uv, toon('K'+name, p, shade=SHADE), line, name
COUNT = [0]
def put(m, x=0, y=0, z=0, s=1.0, turn=0, line=None, shadow=False, flip=180):
    v, n, uv, mat, ln, name = m; t = math.radians(turn+flip); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); COUNT[0] += 1; ln = ln if line is None else line
    return soup(f'K_{name}_{COUNT[0]}', v @ Z.T*s+np.array((x, y, z)), n @ Z.T, uv, mat, shadow, ln).name
def fbxpart(path, tex, pick, shade=SHADE, line=1.0):
    out = {}; ob = fbx(ART+path); mat = toon('F'+os.path.basename(tex), ART+tex, shade=shade)
    for o in ob:
        if o.type == 'MESH' and pick(o.name): v, n, uv, _ = tris(o); out[o.name] = (v-np.array(o.matrix_world.translation), n, uv, mat, line, o.name)
    [clear_(o) for o in ob]; return out
GA = ART+'Characters/Guests/'; G0 = set(bpy.data.actions); _f = fbx(GA+'Char_Guest_Farmer.fbx'); GACT = {a.name.split('|')[-1].split('.')[0]: a for a in bpy.data.actions if a not in G0}; [setattr(o, 'hide_render', True) for o in _f]
def shopper(who, x, y, z=0, s=1.5, turn=0, color=1, face='Normal', act_='Idle', frame=1, line=1.2, tag='', home=None):
    """가게 손님 하나. 굳힌 자세로 놓는다"""
    ob = fbx((home or ROOT+'Docs/Art/모델/손님/')+f'Char_Guest_{who}.fbx'); r = next(o for o in ob if o.type == 'ARMATURE'); r.animation_data_create(); a = GACT[act_]; r.animation_data.action = a; r.animation_data.action_slot = a.slots[0]; sc.frame_set(frame); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); T = (home or ROOT+'Docs/Art/모델/손님/질감/')+'T_Guest_'+who; t = math.radians(turn); c, q = math.cos(t), math.sin(t); Z = np.array([[c, -q, 0], [q, c, 0], [0, 0, 1]]); out = []; COUNT[0] += 1
    for o in ob:
        if o.type != 'MESH': continue
        e = o.evaluated_get(dg); k = bpy.data.objects.new('tmp', bpy.data.meshes.new_from_object(e)); k.matrix_world = e.matrix_world; v, n, uv, mi = tris(k); clear_(k)
        for i, (tx, ed) in enumerate(((f'{T}_Color_{color}.png', .12), (f'{T}_Face_{face}.png', .05))):
            g = mi == i
            if g.any() and os.path.exists(tx): out.append(soup(f'Q_{who}{COUNT[0]}_{o.name}_{i}', v[g] @ Z.T*s+np.array((x, y, z)), n[g] @ Z.T, uv[g], toon(f'Q{who}{COUNT[0]}{i}', tx, shade=SHADE, edge=ed, shadow=0), True, line).name)
    [clear_(o) for o in ob]; return out
PALE = {}
def plain(name, v, f, col, shade=None, z=None, line=0):
    """한 가지 색의 판이나 덩어리"""
    V_ = [Vector(p) for p in v]; T = [(a[0], a[i], a[i+1]) for a in f for i in range(1, len(a)-1)]; P_, N_ = [], []
    for t in T: q = [V_[i] for i in t]; n = (q[1]-q[0]).cross(q[2]-q[0]).normalized(); P_ += q; N_ += [n]*3
    COUNT[0] += 1; return soup(f'P_{name}_{COUNT[0]}', P_, N_, None, paint(col, shade), False, line).name
def quad(name, pts, col, line=0): return plain(name, pts, [tuple(range(len(pts)))], col, None, line=line)
def ink_line(name, pts, w, col=INK_, n=(0, 0, 1), up=.003):
    """양 끝이 가는 펜 선. pts는 3D 점, n은 면의 방향"""
    Q = spline(pts, 6); N_ = np.array(n, float); L, R = [], []
    for i, p in enumerate(Q): t = Q[min(i+1, len(Q)-1)]-Q[max(i-1, 0)]; t /= max(np.linalg.norm(t), 1e-9); d = np.cross(N_, t); h = w*max(.05, math.sin(math.pi*i/(len(Q)-1))**.7); L.append(p+d*h+N_*up); R.append(p-d*h+N_*up)
    k = len(Q); return plain(name, L+R, [(i, k+i, k+i+1, i+1) for i in range(k-1)], col)
def show(names):
    """이 물건들만 보이게"""
    names = set(names)
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o.name not in names
def snap(name, names, clear=True, view=GAME, size=(1920, 1080)):
    show(names); sc.render.film_transparent = clear; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA' if clear else 'RGB'; shoot(f'{OUT}/{name}.png', view, size=size); print('RESULT', name, flush=True)
def project(p, view=GAME, W=1920, H=1080):
    d = Vector(view[1]).normalized(); r = d.cross(Vector((0, 0, 1))).normalized(); u = r.cross(d); q = Vector(p)-Vector(view[0]); f = H/2/math.tan(math.radians(view[2])/2); return W/2+q.dot(r)/q.dot(d)*f, H/2-q.dot(u)/q.dot(d)*f
def hands():      # 지금 자세의 손 자리 (1배)
    return [tuple(ARM.matrix_world @ ARM.pose.bones[MX+h+'Hand'].head) for h in ('Left', 'Right')]

# ---------- 임시 인물: 영주의 뼈대와 얼굴을 빌려 옷만 바꿨다 ----------
def tall_hat(s, col, band):
    T = Matrix.Translation((.000, -.022, .905)) @ Matrix.Rotation(math.radians(-6), 4, 'X')
    def hat(prof, c, ink=1.8, wob=0, k=9): return s.rings([[np.array(T @ Vector(((r+wob*g*math.cos(k*a))*math.cos(a), (r+wob*g*math.cos(k*a))*.94*math.sin(a), z))) for a in (TAU*i/72 for i in range(72))] for r, z, g in prof], c, 'Head', ink)
    hat([(.088, -.012, 0), (.092, .000, 0), (.090, .046, 0), (.085, .050, 0)], band); hat([(.084, .040, 0), (.098, .060, .5), (.122, .092, 1), (.124, .122, 1), (.102, .146, .8), (.055, .158, .3), (.010, .160, 0)], col, 1.8, .0055)
def make_chef(face='3', mood='보통', coat=('F7F1E4', 'CFC6BD'), red=('B33A3E', '7E2530')):
    s = Lord(); human(s, face, mood); torso(s, coat, hem=.27); arms(s, coat, red, r=(.040, .038, .034, .030), end=.318, cuffr=.040); legs(s, ('4A4450', '322E38'), ('3A2A22', '231813'), .046); b = s.body
    for d in (-1, 1):
        for z in (.50, .56, .62): s.ball((.002+d*.036, -interp(z, BODY)[1]+interp(z, BODY)[2]+.004, z), (.0085, .006, .0085), red, by_height, 1.2)
    s.stroke(b, [(.066, .69), (.060, .60), (.052, .50), (.050, .38)], .0020); s.decal(b, [(-.110, .470), (.114, .470), (.100, .290), (-.096, .290)], red, .0030, .0016)
    s.loft([(.700, .064, .060, -.020), (.716, .068, .064, -.022), (.738, .058, .056, -.024), (.746, .046, .044, -.024)], red, 'Spine2', 1.6, 8); s.ball((.002, -.088, .712), (.016, .012, .014), red, 'Spine2', 1.4)
    for d in (-1, 1): s.sweep([(.002+d*.006, -.092, .708), (.002+d*.022, -.108, .684), (.002+d*.030, -.116, .655)], [(.006, .004), (.015, .005), (.004, .003)], red, 'Spine2', 1.4, side=(1, 0, 0))
    tall_hat(s, coat, red); return s
def food_set(): return fbxpart('Food/Food_Basic/Food_Basic.fbx', 'Food/Food_Basic/Food_Basic.png', lambda n: n.startswith(('One_', 'Bread')), shade=(.86, .78, .78), line=.9)
LAYERS = ((('One_Lettuce', (-.17, 0, .17)),), (('One_Tomato', (-.16, .01, .18)),), (('One_Ham', (-.15, .02, .17)),), (('One_Cheddar', (-.15, .02, .17)),))
def stack(F_, k, x, y, z, s, turn=0):
    """빵 위에 k겹을 쌓은 샌드위치. k = 5면 윗빵까지"""
    out = [put(F_['BreadBottom_White'], x, y, z, s, turn, flip=0)]; c, q = math.cos(math.radians(turn)), math.sin(math.radians(turn)); h = .030
    for i in range(min(k, 4)):
        for n, X_ in LAYERS[i]:
            if n not in F_: n = next(f for f in F_ if f.startswith('One_') and ('Ham' in f if 'Ham' in n else 'Chedd' in f or 'American' in f)) if any('Ham' in f or 'Chedd' in f or 'American' in f for f in F_) else 'One_Tomato'
            for dx in X_: out.append(put(F_[n], x+dx*c*s, y+dx*q*s, z+h*s, s, turn, flip=0))
        h += .020
    if k >= 5:
        top = next((f for f in F_ if f.startswith('BreadTop_White')), 'BreadBottom_White'); out.append(put(F_[top], x, y, z+(h+.01)*s, s, turn, flip=0))
    return out
def rival_counter(name, cloth, trim, cols=6):
    """상대의 조리대: 우리 조리대(18칸)와 같은 몸통에 손님 쪽 앞면과 천을 더했다"""
    b = ct.V(); r = random.Random(3); SL, TOP_, W_ = low.make(b, r, '가', cols); n_ = 15; p_ = (W_-.06)/n_; [b.box(-W_/2+.03+p_*(i+.5), .265, .08, p_-.008, .04, .97, vg.FRAME, r.choice([.92, 1, 1.06])) for i in range(n_)]; b.box(0, .25, .08, W_-.08, .01, .97, vg.DARK, .7, 0); b.box(0, .30, .02, W_+.03, .07, .12, vg.FRAME, .8)
    for s in (-1, 1): b.box(s*(W_/2-.04), .285, .0, .09, .06, 1.03, vg.FRAME, .85)
    c = ct.V(); hang(c, W_*.56, .318, .60, 1.05, cloth, trim)
    return [baked(b, name, 2048, {**vg.WOOD, 'crack': .05}), baked(c, name+'천', 512, {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0})], W_, SL
def hang(c, w, y, z0, z1, cloth, trim):      # 앞에 늘어뜨린 천과 금빛 마름모
    c.box(0, y, z0, w, .014, z1-z0, cloth, 1, 0); c.box(0, y+.006, z0, w, .012, .045, trim, 1, 0); m = (z0+z1)/2+.02; r = (z1-z0)*.27
    c.at(0, y+.012, m, 0, 45); c.box(0, 0, -r/2, r, .008, r, trim, 1, 0); c.at()
def judge_table(name, w, cloth, trim):      # 심사하는 영주의 긴 상. 윗면 높이 1, 앞면이 카메라 쪽
    b = ct.V(); r = random.Random(8)
    for i in range(3): b.box(0, -.30+.30*i, .92, w, .292, .08, vg.BOARD, r.choice((.95, 1, 1.04)))
    n = round(w/.17); p = (w-.1)/n; [b.box(-w/2+.05+p*(i+.5), .40, .06, p-.008, .04, .86, vg.FRAME, r.choice((.92, 1, 1.06))) for i in range(n)]; b.box(0, .37, .06, w-.1, .01, .86, vg.DARK, .7, 0); b.box(0, .43, 0, w, .06, .13, vg.FRAME, .8)
    c = ct.V(); hang(c, w*.5, .452, .42, .93, cloth, trim); return [baked(b, name, 2048, {**vg.WOOD, 'crack': .05}), baked(c, name+'천', 512, {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0})]

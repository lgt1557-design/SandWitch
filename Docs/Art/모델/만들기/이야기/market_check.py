# 저장한 시장을 다시 읽어 숲의 카메라로 찍고, 재질과 프리팹이 가리키는 파일을 확인한다. 저장소 맨 위에서: blender -b --factory-startup -P market_check.py -- <그림 폴더> [라운드,대화,사람,숲,파일,비교]  (비교는 숲과 사람을 찍은 뒤에)
import sys, os, re, glob; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT, *R_ = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(OUT).replace('\\', '/'); WHAT = R_[0].split(',') if R_ else ['라운드', '대화', '사람', '숲', '파일']
ROOT = os.getcwd().replace('\\', '/')+'/'; MA = ROOT+'Assets/_Project/Art/Env/Market/'; read = lambda p: open(p, encoding='utf8').read()
if '파일' in WHAT:
    ids = {re.search(r'guid: (\w+)', read(f))[1]: f for f in glob.glob(ROOT+'Assets/**/*.meta', recursive=True)}; n = 0
    for f in [q for e in ('*.mat', '*.fbx.meta', '*.prefab') for q in glob.glob(MA+'**/'+e, recursive=True)]:
        for g in re.findall(r'guid: (\w{32})', read(f)): n += 1; assert g in ids or g.startswith('0000000000000000'), (f, g)
    files = [f for f in glob.glob(MA+'**/*', recursive=True) if not f.endswith('.meta')]; assert all(os.path.exists(f+'.meta') for f in files); mine = [re.search(r'guid: (\w+)', read(f))[1] for f in glob.glob(MA+'**/*.meta', recursive=True)]; assert len(set(mine)) == len(mine); print('RESULT 파일', len(files), '가리키는 곳', n, '모두 있음')
if '숲' in WHAT:      # 지금 게임의 숲을 같은 카메라로
    b2 = read(ROOT+'Docs/Art/모델/만들기/목조방/지붕하늘_시안/base2.py').replace("P='C:/SandWitch/SandWitch_Unity/'", f"P='{ROOT}'"); exec(b2[:b2.index('# ---- 방 ----')]); ROOM = []; WITCH = []; exec(b2[b2.index('# ---- 빛과 카메라 ----'):]); shoot(OUT+'/숲.png', GAME); print('RESULT 숲의 삼각형', sum(len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH'))
if '비교' in WHAT:      # 위는 숲, 아래는 시장
    import bpy, numpy as np
    def rd(f): i = bpy.data.images.load(f); w, h = i.size; p = np.empty(w*h*4, np.float32); i.pixels.foreach_get(p); return p.reshape(h, w, 4)
    a, b = rd(OUT+'/숲.png'), rd(OUT+'/시장_구경꾼.png'); R = np.concatenate([b, np.full((16, *a.shape[1:]), (.1, .07, .05, 1), np.float32), a]); n = bpy.data.images.new('o', R.shape[1], R.shape[0]); n.pixels.foreach_set(R.astype(np.float32).ravel()); n.filepath_raw = OUT+'/시장_숲과비교.png'; n.file_format = 'PNG'; n.save()
if set(WHAT) & {'라운드', '대화', '사람'}:
    exec(read(HERE_+'/kit.py')); wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin((.05, .16, .15)), 1); gid2 = {re.search(r'guid: (\w+)', read(f))[1]: f[:-5] for f in glob.glob(MA+'*.png.meta')}; LOOK = {}
    for f in glob.glob(MA+'Materials/*.mat'):
        s = read(f); num = lambda k: float(re.search(k+r': ([\d.]+)', s)[1]); col = lambda k: tuple(float(q) for q in re.findall(r'[rgb]: ([\d.]+)', re.search(k+r': \{(.*?)\}', s)[1])); LOOK[os.path.basename(f)[:-4]] = (toon('M'+os.path.basename(f), gid2[re.search(r'm_Texture: \{fileID: 2800000, guid: (\w+)', s)[1]], litc=col('_LitColor'), shade=col('_ShadeColor'), edge=num('_ShadeEdge'), shadow=num('_ShadowStrength')), num('_OutlineWidth'))
    def load(file, at=(0, 0, 0), cast=False):
        out = []
        for o in fbx(MA+file):
            if o.type != 'MESH': continue
            v, n, uv, mi = tris(o); g = np.cross(v[1::3]-v[::3], v[2::3]-v[::3]); bad = ((g*n[::3]).sum(1) < 0).sum(); assert not bad, (o.name, '뒤집힌 면', bad)
            for i, m in enumerate(o.data.materials): q = mi == i; k = m.name.split('.')[0]; q.any() and out.append(soup(f'V_{o.name}_{i}', v[q]+np.array(at), n[q], uv[q], LOOK[k][0], cast, LOOK[k][1]).name)
            clear_(o)
        return out
    M = load('Env_Market.fbx'); C = load('Prop_RivalCounter.fbx', (0, float(os.environ.get('COUNTER_Y', 5.2)), 0), True)
    if '라운드' in WHAT: snap('시장_빈배경', M, False); snap('시장_조리대', M+C, False)
    if '대화' in WHAT: snap('시장_대화왼쪽', M+C, False, CLOSE); snap('시장_대화가운데', M+C, False, ((0, 1.0, 1.75), (0, 1, 0), 30, 0))
    if '사람' in WHAT:
        rnd = random.Random(4); P = []
        for who, x, y, c, f, a in (('Squirrel', -5.75, 10.7, 1, 'Normal', 1), ('Lady', -3.25, 11.3, 2, 'Normal', 3), ('Lady', -2.25, 10.5, 1, 'Happy', 1), ('Farmer', -1.2, 11.1, 2, 'Happy', 9), ('OldMan', .9, 10.9, 1, 'Normal', 5), ('Mole', 1.9, 10.5, 1, 'Normal', 1), ('Farmer', 2.9, 11.2, 1, 'Happy', 1), ('Lady', 3.85, 10.7, 3, 'Happy', 7)): P += shopper(who, x, y, 0, 1.32, rnd.uniform(-14, 14), c, f, 'Idle', a, 1.0)
        snap('시장_구경꾼', M+C+P, False)

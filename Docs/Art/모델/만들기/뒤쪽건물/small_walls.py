# 좁은 가게(1)와 가운데 가게(2)의 벽과 문. 확정된 큰 벽(split.py)과 나가는 곳(가게문/entry.py)의 부품을 그대로 써서 크기만 바꾼다
# 저장소 맨 위에서: blender -b --factory-startup -P 이파일            → Prop_ShopWalls_1.fbx, _2.fbx 와 T_Shop_ShopWalls_1_Color.png, _2_
# 자리는 Unity 월드 좌표라서 월드 (0,0,0)에 놓으면 맞는다(Prop_ShopWalls와 같다). .meta와 재질은 만들지 않는다. 기존 파일은 고치지 않는다
# ---- 크기는 여기만 바꾼다. Assets/Editor/ShopSizeSetup.cs 맨 위의 숫자와 같게 둔다 ----
SIZES = {1: (-20.4, -7.6, -22.4), 2: (-20.4, -7.6, -24.3)}      # 벽의 가운데 선(월드): 왼쪽 x, 오른쪽 x, 앞 z
DOOR_FROM_WALL, DOOR_HALF, PORCH = 1.7, .75, 1.                 # 옆벽에서 문의 가운데까지, 문 너비의 반, 문밖 바닥의 길이(앞 테두리의 가운데 선에서)
FRONT_HEIGHT, END_HEIGHT = .35, .14                             # 앞 테두리와 문밖 끝 테두리의 높이. 큰 가게와 같다
LAMP_Z = (-18.115, -10.185)                                     # 벽등이 걸리는 z. 벽등 뒤에는 늘 기둥이 온다
# --------------------------------------------------------------------------------------
import sys, os; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import split as sp
from split import SPLIT, WEST, EAST, NORTH, E_, OUTER
SIDE = SPLIT-.14      # 옆벽이 안쪽 벽의 보에 닿는 자리

def runs(size):      # 앞 홀의 옆벽 둘은 안쪽 벽까지, 뒤쪽의 옆벽 둘은 안쪽 벽에서 뒷벽까지. 뒷벽은 큰 가게와 같다
    left, right, front = SIZES[size]
    hall = [(0, x, front-.16, SIDE, 0, front-.2, SPLIT-E_) for x in (left, right)]
    back = [(0, x, SIDE, NORTH+.16, 0, SPLIT-E_, NORTH+E_) for x in (WEST, EAST)]
    return (*hall, *back, OUTER[2])

def posts(a, c, plain=sp.posts):      # 벽등 자리에 기둥이 오게 나누고, 그 사이는 1.6m에 가장 가깝게 나눈다
    if (a, c) == OUTER[2][2:4]: return plain(a, c)
    P = [a, *sorted(z for z in LAMP_Z if a+.8 < z < c-.8), c]; Q = [a]
    for p, q in zip(P, P[1:]):
        n = min(range(1, 30), key=lambda k: max((q-p)/k/1.6, 1.6*k/(q-p))); Q += [p+(q-p)*i/n for i in range(1, n+1)]
    return Q

def walls(size):
    R = runs(size); old = sp.OUTER, sp.posts; sp.OUTER, sp.posts = R, posts      # build는 OUTER일 때만 옆벽의 두 끝에 굵은 기둥을 세운다
    try: b = sp.make(runs=R)
    finally: sp.OUTER, sp.posts = old
    moved = 0      # 회벽의 끝은 굵은 끝 기둥 속으로 0.1m 넣는다. 그대로 두면 바깥 모서리에서 기둥과 보 사이로 흰 줄이 보인다
    for i, v in enumerate(b.v):
        for s, at, a, c, *_ in R:
            if s or abs(abs(-v[0]-at)-sp.THICK/2) > 1e-4: continue
            for z, d in ((a+.01, .1), (c-.01, -.1)):
                if abs(-v[1]-z) < 1e-4: b.v[i] = (v[0], -(z+d), v[2]); moved += 1
    assert moved == 32, moved      # 옆벽 넷 x 두 끝 x 점 넷
    return b

def entry(size):      # 앞 테두리, 문밖 바닥, 깔개. Env_Shop과 Prop_ShopEntry의 것을 잘라 쓰므로 새 재질이 없다
    import bpy
    src = os.path.join(HERE, '../가게문/entry.py'); G = {'__name__': 'entry', '__file__': src}; T = open(src, encoding='utf-8').read()
    exec(compile(T[:T.index('border, floor, rug =')], src, 'exec'), G)      # 장면을 비우고 Env_Shop을 읽는다
    bmesh, np, Matrix, sill, add, cut, world_bm = (G[k] for k in ('bmesh', 'np', 'Matrix', 'sill', 'add', 'cut', 'world_bm'))
    left, right, front = SIZES[size]; bx = lambda x: -(x+14); y0 = -(front+18.3); move = Matrix.Translation((0, y0-6, 0)); home = Matrix.Translation((14, 18.3, 0))
    doors = sorted(bx(x) for x in (left+DOOR_FROM_WALL, right-DOOR_FROM_WALL)); H = DOOR_HALF; out = 6+PORCH
    border, floor, rug = bmesh.new(), bmesh.new(), bmesh.new()
    for b in (border, floor, rug): b.loops.layers.uv.new('UVMap')
    for o in G['src'].values(): o.data.uv_layers[0].name = 'UVMap'
    edge = max(v.co.y for v in world_bm('Floor_Hall').verts if v.co.z < .1 and abs(v.co.x) < 5)      # 지금 있는 홀 바닥의 앞 끝. 양 끝의 모서리 기둥은 뺀다
    x = bx(right)
    for d in (*doors, None):
        add(sill(x, bx(left) if d is None else d-H, FRONT_HEIGHT), border, move)
        if d is None: break
        x = d+H; long = out-G['WALL']
        for s in (-1, 1): add(sill(-long/2, long/2, FRONT_HEIGHT), border, move @ Matrix.Translation((d+s*(H+.15), G['WALL']+long/2, 0)) @ Matrix.Rotation(np.pi/2, 4, 'Z') @ Matrix.Translation((0, -6, 0)))
        add(sill(-H-.3, H+.3, END_HEIGHT, .4), border, move @ Matrix.Translation((d, out+.06-6, 0)))
        a, c = max(edge, y0)-.04, y0+PORCH      # 홀 바닥이 이미 깔린 곳에는 겹쳐 깔지 않는다
        if a < c-.05:
            f = world_bm('Floor_Hall'); k = c-(edge-.01)
            for co, no in (((d-H, 0, 0), (-1, 0, 0)), ((d+H, 0, 0), (1, 0, 0)), ((0, a-k, 0), (0, -1, 0)), ((0, c-k, 0), (0, 1, 0))): cut(f, co, no, False)
            add(f, floor, Matrix.Translation((0, k, -.002)))
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=G['S']+'Prop_ShopEntry.fbx')
    r = next(o for o in bpy.data.objects if o not in old and o.name.startswith('Entry_Rug')); r.data.uv_layers[0].name = 'UVMap'
    for s, d in zip((-1, 1), doors):
        b = bmesh.new(); b.from_mesh(r.data); b.transform(r.matrix_world); bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.x*s < 0], context='VERTS')
        add(b, rug, move @ Matrix.Translation((d-s*5.7, 0, 0)))
    L = [('Entry_Border', border, 'M_Shop_Wall_Front'), ('Entry_Rug', rug, 'M_Shop_Rug')]+([('Entry_Floor', floor, 'M_Shop_Floor_Hall')] if floor.faces else [])
    made = []
    for n, b, m in L: b.transform(home); made.append(G['finish'](f'{n}_{size}', b, m))
    return made

def boxes(size):      # 막아야 할 상자: 이름, 가운데 (x, z), 크기 (x, z). 보이는 두께로 잡는다
    left, right, front = SIZES[size]; L = []; add = lambda n, x0, x1, z0, z1: L.append((n, (round((x0+x1)/2, 3), round((z0+z1)/2, 3)), (round(x1-x0, 3), round(z1-z0, 3))))
    for n, x in (('왼쪽', left), ('오른쪽', right)): add('홀 옆벽 '+n, x-E_, x+E_, front-.2, SPLIT)
    for n, x in (('왼쪽', WEST), ('오른쪽', EAST)): add('뒤 옆벽 '+n, x-E_, x+E_, SPLIT-E_, NORTH+E_)
    add('뒷벽', WEST, EAST, NORTH-E_, NORTH+E_); d0, d1, H = left+DOOR_FROM_WALL, right-DOOR_FROM_WALL, DOOR_HALF
    for a, c in ((left, d0-H), (d0+H, d1-H), (d1+H, right)): add('앞 테두리', a, c, front-.15, front+.15)
    for d in (d0, d1):
        for a, c in ((d-H-.3, d-H), (d+H, d+H+.3)): add('문밖 옆', a, c, front-PORCH, front-.15)
        add('문밖 끝', d-H, d+H, front-PORCH-.12, front-PORCH)
    return L

if __name__ == '__main__':
    import bpy, village as vg; from bar_export import export
    SHOP = os.path.abspath(os.path.join(HERE, '../../../../../Assets/_Project/Art/Env/Shop'))
    only = [int(a) for a in sys.argv[sys.argv.index('--')+1:]] if '--' in sys.argv else SIZES      # 뒤에 -- 1 을 붙이면 1번만
    for size in only:
        more = entry(size); keep = set(more)
        for o in list(bpy.data.objects):
            if o not in keep: bpy.data.objects.remove(o)
        name = f'ShopWalls_{size}'; o, im = vg.bake(walls(size), 'Prop_'+name, 4096, vg.WOOD); o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new('M_Shop_'+name))
        im.filepath_raw = f'{SHOP}/T_Shop_{name}_Color.png'; im.file_format = 'PNG'; im.save(); export([o, *more], f'{SHOP}/Prop_{name}.fbx')
        # 확인: 저장한 파일을 다시 읽어 자리와 재질을 적는다 (Unity 월드 좌표)
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{SHOP}/Prop_{name}.fbx')
        for q in bpy.data.objects:
            P = [q.matrix_world @ v.co for v in q.data.vertices]
            lim = lambda k: (round(-max(p[k] for p in P), 3), round(-min(p[k] for p in P), 3))
            print('RESULT', q.name, [m.name for m in q.data.materials], '삼각형', len(q.data.polygons), 'x', lim(0), 'z', lim(1), 'y', (round(min(p.z for p in P), 3), round(max(p.z for p in P), 3)))
        for b in boxes(size): print('RESULT 상자', size, *b)

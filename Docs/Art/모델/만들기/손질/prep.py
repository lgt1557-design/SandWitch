# 손질대 위를 비우고(시안 Docs/UI/손질느낌_시안.html의 tidy와 같은 규칙), 칼 둘·그릇·소스 병·재료 덩어리·젓는 숟가락을 Prop_PrepTools.fbx로 뽑는다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/손질/prep.py -- [그림.png]
# 손질대의 원본은 고치기 전 커밋(SOURCE)에서 읽으므로 여러 번 돌려도 결과가 같다. 칼은 손질대에 놓여 있던 것이고, 그릇·병·덩어리의 모양은 [임시]다.
import bpy, bmesh, math, os, subprocess, sys, tempfile
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '../바테이블')); sys.dont_write_bytecode = True
from bar_export import export
SHOP, SOURCE = 'Assets/_Project/Art/Env/Shop/', 'a34a86e'
# 도마를 옮기는 만큼(Blender 좌표. Unity의 x와 z를 뒤집은 것). 두 손질대의 도마 가운데가 Unity의 (-0.16, -0.14)에 온다
BOARD = dict(Prop_MeatPrep=(-.06, .14, 0), Prop_VegPrep=(-.14, .06, 0))
SHELF = .63                                       # 치즈와 토마토 상자를 아래 선반으로 내리는 만큼
KNIFE = dict(Prop_MeatPrep='Cleaver', Prop_VegPrep='Knife')

def islands(o):                                   # 같은 자리의 점을 이어 한 덩어리로 묶는다
    me, spot, up = o.data, {}, []
    def top(a):
        while up[a] != a: a = up[a]
        return a
    ids = []
    for v in me.vertices:
        k = tuple(round(c, 4) for c in v.co)
        if k not in spot: spot[k] = len(up); up.append(len(up))
        ids.append(spot[k])
    for p in me.polygons:
        for i in p.vertices: up[top(ids[i])] = top(ids[p.vertices[0]])
    out = {}
    for v in me.vertices: out.setdefault(top(ids[v.index]), []).append(v.index)
    return list(out.values())
def box(me, ids): P = [me.vertices[i].co for i in ids]; return [min(p[a] for p in P) for a in range(3)], [max(p[a] for p in P) for a in range(3)]
def only(o, name, ids):                           # 그 점들만 가진 새 물건
    n = o.copy(); n.data = o.data.copy(); n.name = n.data.name = name; bpy.context.scene.collection.objects.link(n); drop(n, set(range(len(n.data.vertices)))-set(ids)); return n
def drop(o, ids):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.verts[i] for i in ids], context='VERTS'); bm.to_mesh(o.data); bm.free()

def desk(f):
    src = os.path.join(tempfile.gettempdir(), f+'_src.fbx')
    raw = subprocess.run(['git', 'show', f'{SOURCE}:{SHOP}{f}.fbx'], capture_output=True, check=True).stdout
    open(src, 'wb').write(subprocess.run(['git', 'lfs', 'smudge'], input=raw, capture_output=True, check=True).stdout)
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=src); objs = [o for o in bpy.data.objects if o not in before]; blade = []
    for o in objs: o.data.transform(o.matrix_world); o.matrix_world = Matrix()
    for o in objs:
        gone = set()
        for ids in islands(o):
            lo, hi = box(o.data, ids)
            if lo[2] < .87 or hi[2] > 1.21 or (lo[2] > 1.1 and -lo[1] > .15): continue      # 탁자와, 위에 매단 것
            if -hi[0] > .19: move = Vector((0, 0, -SHELF))
            elif lo[2] > .9249:
                gone |= set(ids)
                if 'Food' not in o.name: blade.append(ids)
                continue
            else: move = Vector(BOARD[f])
            for i in ids: o.data.vertices[i].co += move
        if blade and gone and 'Food' not in o.name: tool = knife(o, KNIFE[f], blade)
        if gone: drop(o, gone)
    for o in objs: o.name = o.name.split('.')[0]
    export(objs, os.path.abspath(f'{SHOP}{f}.fbx')); return tool

def knife(o, name, parts):                        # 원점은 손잡이 가운데, Unity에서 +z가 칼끝, 날이 아래
    a, b = sorted(parts, key=lambda ids: box(o.data, ids)[1][2]-box(o.data, ids)[0][2])      # 더 얇은 쪽이 날
    mid = lambda ids: sum((o.data.vertices[i].co for i in ids), Vector())/len(ids)
    way = mid(a)-mid(b); way.z = 0; way.normalize(); flat = Vector((0, 0, 1)); down = way.cross(flat)*EDGE[name]
    n = only(o, name, a+b); n.data.transform(Matrix.Translation(-mid(b)))
    turn = Matrix((-flat if EDGE[name] > 0 else flat, -way, -down)).to_4x4(); n.data.transform(turn); return n
EDGE = dict(Cleaver=1, Knife=1)

def lathe(name, line, n=20):                      # (반지름, 높이)를 돌린 그릇
    bm = bmesh.new(); rings = []
    for r, z in line: rings.append([bm.verts.new((r*math.cos(i*2*math.pi/n), r*math.sin(i*2*math.pi/n), z)) for i in range(n)] if r else [bm.verts.new((0, 0, z))])
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            q = [a[i % len(a)], a[(i+1) % len(a)], b[(i+1) % len(b)], b[i % len(b)]]; q = [v for k, v in enumerate(q) if v not in q[:k]]
            if len(q) > 2: bm.faces.new(q)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(40)); me.uv_layers.new()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

bpy.ops.wm.read_factory_settings(use_empty=True)
tools = [desk('Prop_MeatPrep'), desk('Prop_VegPrep')]
tools += [lathe('Dish', [(0, 0), (.15, 0), (.21, .03), (.22, .042), (.212, .05), (.2, .042), (.15, .018), (0, .018)]),            # 납작한 그릇
          lathe('Bowl', [(0, 0), (.09, 0), (.13, .035), (.15, .095), (.142, .1), (.134, .092), (.115, .04), (0, .03)]),          # 소스를 담는 그릇
          lathe('Fill', [(0, .004), (.1, .004), (.125, 0), (0, -.004)]),                                                         # 그 안의 소스 (높이가 자란다)
          lathe('Jar', [(0, -.11), (.07, -.11), (.085, -.095), (.085, .06), (.06, .1), (.045, .11), (0, .11)], 16),              # 소스 병. 가운데가 원점
          lathe('JarCap', [(0, .1), (.056, .1), (.056, .135), (.03, .15), (.018, .2), (0, .2)], 16)]                             # 병의 주둥이
chunk = lathe('Chunk', [(0, 0), (.5, 0), (.5, .8), (.45, .92), (.33, .985), (0, 1)], 16)      # 써는 재료 덩어리. 지름과 길이가 1이고, 원점은 칼이 닿는 쪽 끝, Unity의 -x로 뻗는다
chunk.data.transform(Matrix.Rotation(math.radians(90), 4, 'Y')); tools.append(chunk)
# 나무 숟가락 (Docs/UI/젓기_시안.html에서 2026-12-30 사용자가 고름). 쥐는 곳이 원점이고 Unity에서 아래(-y)로 0.34m 뻗는다. (폭, 높이)를 돌린 뒤 머리만 납작하게 누른다
head = [(.046*math.sin(t), -.165-.06*math.cos(t)) for t in [math.pi*.88*k/7 for k in range(8)]]
spoon = lathe('Spoon', [(r*1.5, z*1.5) for r, z in head+[(.012, -.1), (.013, -.02), (.015, .06), (.018, .085), (.013, .098), (0, .1)]], 12)
for v in spoon.data.vertices:
    if v.co.z < -.16: v.co.y *= .48
tools.append(spoon)
for o in tools:
    if o.name not in ('Cleaver', 'Knife'): o.data.materials.append(bpy.data.materials.get('M_Shop_PrepPlain') or bpy.data.materials.new('M_Shop_PrepPlain'))
    P = [v.co for v in o.data.vertices]; print('RESULT', o.name, len(o.data.polygons), [[round(f(p[a] for p in P), 3) for a in range(3)] for f in (min, max)])
export(tools, os.path.abspath(SHOP+'Prop_PrepTools.fbx'))

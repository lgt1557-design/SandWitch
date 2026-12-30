# 가게의 벽 (2026-12-30 확정). 안쪽 벽(Prop_BackSplit)과 외벽(Prop_ShopWalls)을 처음부터 1.4m로 지은 같은 벽으로 만든다
# 앞에서 부엌으로 가는 길 하나만 열려 있고, 방은 부엌에서만 들어간다. 외벽에는 창문과 문이 없다
# 그대로 부르면 게임용 파일로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일
# 자리는 Unity 월드 좌표라서 월드 (0,0,0)에 놓으면 맞는다. 재질과 .meta는 바(Prop_Bar)의 것을 본뜨고, 다시 뽑아도 guid가 같다
import sys, os, math; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import rooms as rm; from mathutils import Matrix
from rooms import SPLIT, DIV, BACKW, L_, R_, DOOR, ub
HEIGHT, THICK, TOPW = 1.4, .2, .36                 # 벽의 높이, 회벽 두께, 맨 위 덮개 판의 너비
PLASTER, TIM, TIM2 = 'BDB5A3', '7E583A', '704D30'  # 전부터 있던 외벽(T_Shop_Wall_Left_Color)에서 잰 색
GAP = (-16.95, -14.35)                             # 앞에서 부엌으로 가는 길 (x)
WEST, EAST, NORTH, SOUTH = -22, -6, -4, -24.3      # 외벽의 가운데 선
CAP, LID, BASE = .16, .07, .2                      # 맨 위 보, 그 위의 덮개 판, 아래 보의 높이
# (가로인가, 선의 자리, 시작, 끝, 길에 닿는 끝, 덮개의 시작과 끝)
E_ = TOPW/2
INNER = ((1, SPLIT, L_, GAP[0], 1, WEST+E_, GAP[0]+.04), (1, SPLIT, GAP[1], R_, 0, GAP[1]-.04, EAST-E_), (0, DIV, DOOR, BACKW, 0, DOOR-.04, NORTH-E_))
OUTER = ((0, WEST, SOUTH-.16, NORTH+.16, 0, SOUTH-.2, NORTH+E_), (0, EAST, SOUTH-.16, NORTH+.16, 0, SOUTH-.2, NORTH+E_), (1, NORTH, WEST+.1, EAST-.1, None, WEST+E_, EAST-E_))
def part(b, s, at, a, c, t, y, h, col, k=1., e=.02):      # 벽을 따라 a에서 c까지, 두께 t
    ub(b, a, c, at-t/2, at+t/2, y, h, col, k, e) if s else ub(b, at-t/2, at+t/2, a, c, y, h, col, k, e)
def brace(b, s, at, p, q, y0, y1):      # p에서 q로 올라가는 버팀대
    o = b.m.copy(); m = (p+q)/2; b.m = o @ (Matrix.Translation((-m, -at, (y0+y1)/2)) if s else Matrix.Translation((-at, -m, (y0+y1)/2)) @ Matrix.Rotation(math.radians(90), 4, 'Z'))
    b.m = b.m @ Matrix.Rotation(-math.atan2(y1-y0, p-q), 4, 'Y'); b.box(0, 0, -.06, math.hypot(q-p, y1-y0), .235, .12, TIM2); b.m = o
def posts(a, c): n = max(1, round((c-a)/1.6)); return [a+(c-a)*i/n for i in range(n+1)]
def build(b, h=HEIGHT, runs=INNER):
    w = h-CAP-LID
    for s, at, a, c, end, l0, l1 in runs:
        part(b, s, at, a+.01, c-.01, THICK, 0, w, PLASTER, 1, 0); part(b, s, at, a, c, .28, 0, BASE, TIM, 1.03); part(b, s, at, a, c, .28, w, CAP, TIM, 1.03); part(b, s, at, l0, l1, TOPW, h-LID, LID, TIM, 1.12)
        Q = posts(a, c)
        for q in Q[1:-1]: part(b, s, at, q-.09, q+.09, .25, BASE, w-BASE, TIM2)
        for e in {0: (a,), 1: (c,), None: ()}[end]+((c,) if runs is OUTER and s == 0 else ()): q0 = e-.29 if e == c else e-.01; part(b, s, at, q0, q0+.3, .3, 0, w, TIM, 1.06)
        for i, (p, q) in enumerate(zip(Q, Q[1:])):      # 가운데를 보고 마주 기운 버팀대. 한 칸씩 건너 넣는다
            i = min(i, len(Q)-2-i)
            if i % 2 == 0: up = (p+q)/2 < (a+c)/2; brace(b, s, at, p+.12, q-.12, *((BASE+.05, w-.05) if up else (w-.05, BASE+.05)))
def make(h=HEIGHT, runs=INNER): return rm.make(lambda b, r: build(b, h, runs))
def boxes(h=HEIGHT):      # 막아야 할 상자: 이름, 가운데(x, y, z), 크기(x, y, z). 덮개 판의 너비로 잡는다
    out = []
    for n, (x0, x1) in (('앞줄 왼쪽', (L_, GAP[0])), ('앞줄 오른쪽', (GAP[1], R_))): out.append((n, ((x0+x1)/2, h/2, SPLIT), (x1-x0, h, TOPW)))
    return out+[('부엌과 방 사이', (DIV, h/2, (DOOR+BACKW)/2), (TOPW, h, BACKW-DOOR))]
def low_floor(o):      # 바닥(Env_Shop의 Floor_Hall)에 붙어 있는 3m 모서리 기둥 여섯을 뺀다
    import bmesh; bm = bmesh.new(); bm.from_mesh(o.data); M = o.matrix_world.copy(); top = [v for v in bm.verts if (M @ v.co).z > 1]; S = set(top); go = list(top)
    while go:
        for e in go.pop().link_edges:
            for v in e.verts:
                if v not in S: S.add(v); go.append(v)
    print('RESULT 바닥에서 뺀 기둥의 점', len(S), '남은 점', len(bm.verts)-len(S)); bmesh.ops.delete(bm, geom=list(S), context='VERTS'); bm.to_mesh(o.data); bm.free()
if __name__ == '__main__':
    import bpy, to_game, village as vg; from mathutils import Vector
    bpy.ops.wm.read_factory_settings(use_empty=True); to_game.save('BackSplit', *vg.bake(make(), 'Prop_BackSplit', 2048, vg.WOOD))
    for n, c, s in boxes(): print('RESULT 상자', n, '가운데', [round(q, 3) for q in c], '크기', [round(q, 3) for q in s])
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=to_game.SHOP+'/Env_Shop.fbx'); fl = next(o for o in bpy.data.objects if o not in old and o.name.startswith('Floor_Hall')); low_floor(fl)
    fl.data.transform(Matrix.Translation((14, 18.3, 0)) @ fl.matrix_world); fl.matrix_world = Matrix(); fl.name = fl.data.name = 'Floor_Hall_Low'; mt = bpy.data.materials.get('M_Shop_Floor_Hall'); fl.data.materials.clear(); fl.data.materials.append(mt)
    to_game.save('ShopWalls', *vg.bake(make(runs=OUTER), 'Prop_ShopWalls', 4096, vg.WOOD), more=[fl])

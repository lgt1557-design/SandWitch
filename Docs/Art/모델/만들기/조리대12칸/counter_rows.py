# 한 줄씩 넓어지는 조리대. 18칸(한 줄에 6칸)짜리 몸통 하나를 만들어 색을 칠한 뒤 다섯 조각으로 자른다: Start(9칸), Row4, Row5, Row6(한 줄씩), End(계단 모양의 오른쪽 끝).
# 게임은 Start + 열린 줄까지의 Row + End를 이어 붙여 9, 12, 15, 18칸을 만든다. (Assets/Scripts/Lunch/CounterRows.cs)
# 한 몸을 칠하고 잘랐으므로 Start와 Row끼리는 나뭇결까지 그대로 이어진다. End만 어디에나 붙으므로, 그 앞에서 판자의 색을 하나로 하고 이음새를 두지 않는다.
# 모양과 치수는 counter_low.py의 '가' 그대로다. 저장: blender -b --factory-startup -P counter_rows.py -- 결과폴더
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME, ME + '/../바테이블']; sys.dont_write_bytecode = True
import bpy, bmesh, random, counter12 as ct, counter_low as low
from mathutils import Matrix
from counter12 import P, BW, STAG, BOARD, DARK
FIRST, LAST = 3, 6                              # 처음과 끝의 한 줄 칸 수
SIZE, SEED = 2048, 3
cut_at = lambda cols: STAG[0] + P*(cols - 1) + BW/2 + .005      # Q의 자리를 0 + STAG[0]으로 볼 때, cols칸 뒤에서 자르는 x. 맨 윗줄의 막는 판이 시작하기 바로 앞이다
left = lambda cols: P*(cols - 1)/2              # 가운데가 0인 몸통에서 Q 줄의 기준까지

def planks(b, r, w, d):                         # counter_low.planks와 같은 판자. 색은 첫 이음새의 왼쪽만 다르다
    for i, at in enumerate((.42, .78)):         # 왼쪽 끝에서 이음새까지(m)
        for a, c, k in ((-w/2, -w/2 + at, (.95, 1.04)[i]), (-w/2 + at, w/2, 1)): b.box((a+c)/2, d*(i+.5), low.TOPZ, c-a-.008, d-.008, low.H, BOARD, k)
    b.box(0, d, low.TOPZ+.004, w-.04, d*2-.03, low.H-.014, DARK, 1.15, 0)

def bake():
    low.planks = planks; b = ct.V(); low.make(b, random.Random(SEED), '가', LAST)
    return ct.bake(b, low.BAKE['가'], SIZE, {**ct.WOOD, 'crack': 0, 'thick': .0075})

def pieces(o):                                  # 가운데가 0인 18칸 몸통 → 이름과 메시. x는 Q 줄의 기준(왼쪽 끝 통)이 0
    out, edges = {}, [None] + [cut_at(n) for n in range(FIRST, LAST+1)] + [None]
    for name, lo, hi in zip(['Start'] + [f'Row{n}' for n in range(FIRST+1, LAST+1)] + ['End'], edges, edges[1:]):
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(Matrix.Translation((left(LAST), 0, 0)))
        for x, side in ((lo, 'clear_inner'), (hi, 'clear_outer')):
            if x is not None: bmesh.ops.bisect_plane(bm, geom=[*bm.verts, *bm.edges, *bm.faces], plane_co=(x, 0, 0), plane_no=(1, 0, 0), **{side: True})
        if name == 'End': bm.transform(Matrix.Translation((-P*(LAST - FIRST), 0, 0)))      # 9칸일 때의 자리
        me = bpy.data.meshes.new('Counter_' + name); bm.to_mesh(me); bm.free(); out[name] = me
    return out
def parts(cols): return [('Start', 0)] + [(f'Row{n}', 0) for n in range(FIRST+1, cols+1)] + [('End', P*(cols - FIRST))]      # 조각과 오른쪽으로 미는 만큼

if __name__ == '__main__':
    from bar_export import export
    OUT = os.path.abspath(sys.argv[sys.argv.index('--')+1]); os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True); o, im = bake(); mat = bpy.data.materials.new('M_CounterRows'); objs = []
    for name, me in pieces(o).items():
        me.transform(Matrix.Translation((low.QX - STAG[0], 0, 0))); me.materials.clear(); me.materials.append(mat); q = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(q); objs.append(q)
        X = [v.co.x for v in me.vertices]; print('RESULT', me.name, 'x %.4f ~ %.4f' % (min(X), max(X)), '삼각형', sum(len(p.vertices)-2 for p in me.polygons))
    bpy.data.objects.remove(o); im.filepath_raw = f'{OUT}/T_CounterRows_Color.png'; im.file_format = 'PNG'; im.save(); export(objs, f'{OUT}/Prop_CounterRows.fbx')
    for n in range(FIRST, LAST+1): print('RESULT', n*3, '칸: 빵과 카메라의 x(Unity) %.4f, 너비 %.4f' % (-(low.QX - STAG[0] + left(n)), low.width(n)))

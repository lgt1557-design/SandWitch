# 사용자가 고른 낮은 조리대를 게임용 모형과 그림으로 저장한다. 통의 자리가 지금 조리대와 같아서 Body_12 대신 끼우면 된다. 기존 Prop_Counter12는 건드리지 않는다.
# blender -b --factory-startup -P counter_low_export.py -- 결과폴더 가|나|다 [한 줄의 칸 수, 비우면 4]     (.meta는 Unity가 만들게 둔다)
# 15칸(Counter_15Low)은 칸 수를 5로 준 것이다. 이름의 숫자는 구역 하나의 칸 수(한 줄 × 3)
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME, ME + '/../바테이블']; sys.dont_write_bytecode = True
import bpy, random, counter12 as ct, counter_low as low; from mathutils import Matrix; from bar_export import export
OUT, KIND, *REST = sys.argv[sys.argv.index('--')+1:]; OUT = os.path.abspath(OUT); os.makedirs(OUT, exist_ok=True)
low.COLS = int(REST[0]) if REST else 4; NAME = f'{low.COLS*3}Low'
bpy.ops.wm.read_factory_settings(use_empty=True); b = ct.V(); slots, board, w = low.make(b, random.Random(3), KIND); s = low.shift()
o, im = ct.bake(b, low.BAKE[KIND], 2048, {**ct.WOOD, 'crack': .1, 'thick': .0075}); o.name = o.data.name = 'Body_' + NAME; o.data.transform(Matrix.Translation((s, 0, 0))); o.data.materials.append(bpy.data.materials.new('M_Counter' + NAME))
im.filepath_raw = f'{OUT}/T_Counter{NAME}_Color.png'; im.file_format = 'PNG'; im.save(); export([o], f'{OUT}/Prop_Counter{NAME}.fbx')
unity = lambda p: '(%.4f, %.4f, %.4f)' % (-(p[0]+s) + 0, p[2], -p[1])
last = low.KEYS[2][low.COLS-1]
print('RESULT Board', unity(board), 'Q', unity(slots['Q']), last, unity(slots[last]), '너비 %.4f 상판 앞뒤 %.3f 삼각형 %d' % (w, low.depth(KIND), sum(len(p.vertices)-2 for p in o.data.polygons)))

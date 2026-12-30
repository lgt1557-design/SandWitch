# 사용자가 고른 낮은 조리대를 게임용 모형과 그림으로 저장한다. 통의 자리가 지금 조리대와 같아서 Body_12 대신 끼우면 된다. 기존 Prop_Counter12는 건드리지 않는다.
# blender -b --factory-startup -P counter_low_export.py -- 결과폴더 가|나|다     (.meta는 Unity가 만들게 둔다)
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [ME, ME + '/../바테이블']; sys.dont_write_bytecode = True
import bpy, random, counter12 as ct, counter_low as low; from mathutils import Matrix; from bar_export import export
OUT, KIND = sys.argv[sys.argv.index('--')+1:][:2]; OUT = os.path.abspath(OUT); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); b = ct.V(); slots, board, w = low.make(b, random.Random(3), KIND); s = low.shift()
o, im = ct.bake(b, low.BAKE[KIND], 2048, {**ct.WOOD, 'crack': .1, 'thick': .0075}); o.name = o.data.name = 'Body_12Low'; o.data.transform(Matrix.Translation((s, 0, 0))); o.data.materials.append(bpy.data.materials.new('M_Counter12Low'))
im.filepath_raw = OUT + '/T_Counter12Low_Color.png'; im.file_format = 'PNG'; im.save(); export([o], OUT + '/Prop_Counter12Low.fbx')
unity = lambda p: '(%.4f, %.4f, %.4f)' % (-(p[0]+s) + 0, p[2], -p[1])
print('RESULT Board', unity(board), 'Q', unity(slots['Q']), 'V', unity(slots['V']), '너비 %.3f 상판 앞뒤 %.3f' % (w, low.depth(KIND)))

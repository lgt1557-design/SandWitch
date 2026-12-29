# 확정한 일터 소품(브루노 B, 릴리 A, 마르타 B)을 게임용 파일로 저장한다. Assets/_Project/Art 아래에 그대로 복사하면 되는 모양.
# blender -b --factory-startup -P props_export.py -- Forge|FlowerCart|MarketRug
import sys, os; NB = os.path.dirname(os.path.abspath(__file__)); VE = os.path.join(NB, '..', '마을', 'village_export.py'); __file__ = VE
exec(compile(open(VE, encoding='utf-8').read().split('bpy.ops.wm.read_factory_settings')[0].replace("OUT = ART + '/Village'", "OUT = NB + '/../../이웃/게임용/Env/Village'"), 'export', 'exec')); sys.path.insert(0, NB)
import props; n = sys.argv[-1]; bpy.ops.wm.read_factory_settings(use_empty=True)
b = vg.V(); {'Forge': props.anvil_B, 'FlowerCart': props.cart_A, 'MarketRug': props.pack_B}[n](b, random.Random(3)); save('Prop_' + n, [(n, b, 1024, vg.WOOD)])

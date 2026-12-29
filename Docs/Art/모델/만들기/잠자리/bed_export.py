# 확정한 잠자리(C 달 침대)를 게임용 파일로 저장한다: blender -b --factory-startup -P bed_export.py
import sys, os; ND = os.path.dirname(os.path.abspath(__file__)); VE = os.path.join(ND, '..', '마을', 'village_export.py'); __file__ = VE
t = open(VE, encoding='utf-8').read().split('bpy.ops.wm.read_factory_settings')[0].replace("OUT = ART + '/Village'", "OUT = ND + '/../../잠자리/게임용/Env/Shop'").replace('_Village_', '_Shop_').replace("'village/'", "'shop/'")
exec(compile(t, 'export', 'exec')); sys.path.insert(0, ND)
import bed; bpy.ops.wm.read_factory_settings(use_empty=True); b = vg.V(); bed.bed_C(b, random.Random(5)); save('Prop_Bed', [('Bed', b, 1024, vg.WOOD)])

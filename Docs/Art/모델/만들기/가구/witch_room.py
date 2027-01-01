# 마녀의 방에 놓는 것(사용자가 고름, 2027-01-01)을 게임용 파일로 저장한다. 모양은 뒤쪽건물/rooms.py의 후보 A다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/가구/witch_room.py
# 달 깔개의 목수 그림: blender -b --factory-startup -P Docs/Art/모델/만들기/가구/view.py -- Assets/_Project/Art/UI/Shop 깔개
import sys, os; HERE9 = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE9, HERE9+'/../뒤쪽건물']; sys.dont_write_bytecode = True
import bpy, to_game as tg, rooms as rm, village as vg
bpy.ops.wm.read_factory_settings(use_empty=True)
for name, f in (('Cauldron', rm.cauldron), ('WitchShelf', rm.shelf), ('WitchDesk', rm.desk), ('MoonRug', rm.rug_moon)): tg.save(name, *vg.bake(rm.make(f), 'Prop_'+name, 1024, vg.WOOD))

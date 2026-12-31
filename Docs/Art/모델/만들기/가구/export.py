# 고른 천, 꽃무늬, 황금 샌드위치를 게임용 파일로 저장한다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/가구/export.py -- A A A      (천, 꽃무늬, 황금 샌드위치 차례. 고른 글자로 바꿔 다시 부르면 같은 파일을 덮는다)
# Prop_TableCloth.fbx(천 하나를 두 무늬가 함께 쓴다), Prop_GoldSandwich.fbx와 그림, 재질을 만든다. guid가 그대로라 씬을 다시 잇지 않아도 바뀐다. 물건 그림은 view.py의 '아이콘'이 만든다
import sys, os; HERE9 = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE9, HERE9+'/../뒤쪽건물']; sys.dont_write_bytecode = True; PLAIN, FLOWER, SHINE = sys.argv[sys.argv.index('--')+1:]
import bpy, to_game as tg, cloth, gold, village as vg
bpy.ops.wm.read_factory_settings(use_empty=True)
tg.save('TableCloth', cloth.mesh('Prop_TableCloth'), cloth.PICK['천'][PLAIN][0]('천'))
im, t, m = cloth.PICK['꽃'][FLOWER][0]('꽃'), 'T_Shop_TableClothFlower_Color', 'M_Shop_TableClothFlower'      # 꽃무늬는 그림과 재질뿐이다
im.filepath_raw = f'{tg.SHOP}/{t}.png'; im.file_format = 'PNG'; im.save(); tg.meta('T_Shop_Bar_Color.png.meta', t+'.png.meta', (tg.BAR_TEX, tg.gid(t)))
tg.meta('Materials/M_Shop_Bar.mat', f'Materials/{m}.mat', ('M_Shop_Bar', m), (tg.BAR_TEX, tg.gid(t))); tg.meta('Materials/M_Shop_Bar.mat.meta', f'Materials/{m}.mat.meta', (tg.BAR_MAT, tg.gid(m)))
tg.save('GoldSandwich', *vg.bake(gold.make(SHINE), 'Prop_GoldSandwich', 1024, {**vg.WOOD, 'long': 0, 'short': .1, 'crack': 0, 'thick': .008}))

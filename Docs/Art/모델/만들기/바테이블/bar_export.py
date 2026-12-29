# 확정한 바(Final)를 게임용 파일로 저장한다: Prop_Bar.fbx, T_Shop_Bar_Color.png. blender -b --factory-startup -P bar_export.py
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, ME); sys.dont_write_bytecode = True
import bpy, bar
OUT = os.path.abspath(ME + '/../../../../../Assets/_Project/Art/Env/Shop')
def export(objs, path):      # 가게/shop_low.py와 같은 설정
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', use_custom_props=False, bake_anim=False, path_mode='STRIP')
if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True); o, im = bar.make('Final'); o.name = o.data.name = 'Prop_Bar'; o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new('M_Shop_Bar'))
    export([o], OUT + '/Prop_Bar.fbx'); im.filepath_raw = OUT + '/T_Shop_Bar_Color.png'; im.file_format = 'PNG'; im.save(); print('RESULT bar', im.size[0], os.path.getsize(im.filepath_raw)//1024, 'KB')

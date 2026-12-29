# 확정한 A로 가게의 색 그림을 다시 그려 결과 폴더에 저장한다 (모양·UV는 그대로). 원래 그림은 git 9413022에 있다
# blender -b --factory-startup -P apply.py -- 원래그림폴더 결과폴더 이름,이름,...   이름: Floor_Hall, Wall_Left, Signs, GuestTable, Counter ...
import sys, os; ME=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,ME); sys.dont_write_bytecode=True
import bpy, ink_atlas as ink
from styles import S, KIND
SRC,OUT,NAMES=sys.argv[sys.argv.index('--')+1:]; SRC,OUT=os.path.abspath(SRC),os.path.abspath(OUT); ART=os.path.abspath(ME+'/../../../../../Assets/_Project/Art')
for n in NAMES.split(','):
    bpy.ops.wm.read_factory_settings(use_empty=True); env=n.split('_')[0] in('Floor','Wall') or n in('Signs','Lamps')
    if n=='Counter':
        bpy.ops.import_scene.fbx(filepath=f'{ART}/Props/Counter_Vegetable/Prop_Counter_Vegetable.fbx'); L=[o for o in bpy.data.objects if o.type=='MESH' and not o.name.startswith('Food')]
        [o.select_set(o in L) for o in bpy.data.objects]; bpy.context.view_layer.objects.active=o=next(o for o in L if o.name=='Body'); bpy.ops.object.join(); tex=f'{ART}/Props/Counter_Vegetable/Prop_Counter_Vegetable_BaseColor.png'
    else:
        bpy.ops.import_scene.fbx(filepath=f'{ART}/Env/Shop/'+('Env_Shop.fbx' if env else f'Prop_{n}.fbx')); o=next(o for o in bpy.data.objects if o.type=='MESH' and (o.name==n or not env)); tex=f'{SRC}/T_Shop_{n}_Color.png'
    if n=='Floor_Kitchen':      # 작은 탁자(Pickup)는 물체만 나뉘었고 그림은 바닥과 함께 쓴다
        [x.select_set(x.name in(n,'Pickup')) for x in bpy.data.objects]; bpy.context.view_layer.objects.active=o; bpy.ops.object.join()
    bpy.context.view_layer.update(); full=n if env else 'Prop_'+n; g=f'{SRC}/T_Shop_{n}_Emission.png'
    im=ink.repaint(o,bpy.data.images.load(tex),S['A'],KIND.get(full,'wall' if n.startswith('Wall') else 'prop'),4096 if n in('Floor_Hall','Floor_Kitchen') else None,seed=sum(map(ord,full)),glow=bpy.data.images.load(g) if os.path.exists(g) else None,fill=n=='Counter')
    im.filepath_raw=f'{OUT}/T_Shop_{n}_Color.png'; im.file_format='PNG'; im.save(); print('RESULT',n,im.size[0],os.path.getsize(im.filepath_raw)//1024,'KB')

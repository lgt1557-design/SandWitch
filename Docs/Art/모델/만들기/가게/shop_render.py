# 매장 건물 렌더: 게임 카메라 쿼터뷰, 위에서 본 그림, 앞면 바깥(컷신), 홀 눈높이. shop_building.py 다음에 exec
import bpy, math, os
from mathutils import Vector
OUT=r"C:\SandWitch\SandWitch_Unity\Docs\Art\시안\매장"+"\\"
sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=1600; sc.render.resolution_y=900; sc.eevee.taa_render_samples=48
sc.view_settings.view_transform='AgX' if 'AgX' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'
w=sc.world; nt=w.node_tree; nt.nodes['Background'].inputs[0].default_value=(.62,.74,.90,1); nt.nodes['Background'].inputs[1].default_value=1.0
sun=bpy.data.objects.get('Sun'); sun.data.energy=3.5; sun.data.color=(1,.95,.86); sun.rotation_euler=(math.radians(50),0,math.radians(150)); sun.data.angle=math.radians(3)
# 바깥 땅(돌길): 앞면 컷신용
if not bpy.data.objects.get('Street'):
    me=bpy.data.meshes.new('Street'); me.from_pydata([(-30,-30,-.07),(30,-30,-.07),(30,40,-.07),(-30,40,-.07)],[],[(0,1,2,3)])
    m=bpy.data.materials.new('StreetMat'); m.use_nodes=True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.42,.39,.34,1); me.materials.append(m)
    o=bpy.data.objects.new('Street',me); sc.collection.objects.link(o)
cam=sc.camera
def look(t): cam.rotation_euler=(Vector(t)-cam.location).to_track_quat('-Z','Y').to_euler()
def hide(names,on=True):
    for n in names:
        o=bpy.data.objects.get(n)
        if not o: continue
        for c in [o]+list(o.children_recursive): c.hide_render=on
def shot(fn,loc,t,lens=28,ortho=None,hidden=()):
    hide(['Wall_Back','Wall_Front','Wall_Left','Wall_Right','Wall_Mid','Roof'],False); hide(hidden,True)
    cam.data.type='ORTHO' if ortho else 'PERSP'
    if ortho: cam.data.ortho_scale=ortho; cam.location=loc; cam.rotation_euler=(0,0,0)
    else: cam.data.lens=lens; cam.location=loc; look(t)
    cam.data.clip_end=300; sc.render.filepath=OUT+fn; bpy.ops.render.render(write_still=True)
# 1 게임 카메라: 주방(뒷방) 쪽 위에서 입구 쪽을 봄. 카메라 쪽 벽(뒷벽)과 처마는 숨김
shot('건물_1_쿼터뷰.png',(0,-21,15.5),(0,-1.2,0),30,hidden=('Wall_Back','Roof'))
# 2 같은 방향, 뒷방 칸막이도 숨긴 모습(게임에서 가리면 반투명)
shot('건물_2_쿼터뷰_칸막이숨김.png',(0,-21,15.5),(0,-1.2,0),30,hidden=('Wall_Back','Wall_Mid','Roof'))
# 3 앞면 바깥(엠마가 가게를 알려 주는 컷신 자리)
shot('건물_3_앞면.png',(3.5,20.5,2.6),(0,6,2.6),28)
# 4 홀에서 본 주방(손님 눈높이)
shot('건물_4_홀눈높이.png',(-2.0,5.2,1.65),(1.6,-2.5,1.1),22,hidden=('Roof',))
# 5 위에서 본 그림
sc.render.resolution_x=1400; sc.render.resolution_y=1400
shot('건물_5_위.png',(0,-1.5,40),None,ortho=17.5,hidden=('Roof',))
sc.render.resolution_x=1600; sc.render.resolution_y=900
result={'ok':True}

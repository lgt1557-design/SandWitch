# 컷신 거리 렌더(street_build.py 다음에 exec). 카메라 자리는 배치도 B의 1~4번 + 위에서 본 그림, 밤은 조명만 바꿈
import bpy, math, os
from mathutils import Vector
OUT=r"C:\SandWitch\SandWitch_Unity\Docs\Art\시안\거리"+"\\"; os.makedirs(OUT,exist_ok=True)
sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=1600; sc.render.resolution_y=900; sc.eevee.taa_render_samples=48
sc.view_settings.view_transform='AgX'
if not sc.world: sc.world=bpy.data.worlds.new('World')
w=sc.world; w.use_nodes=True; bg=w.node_tree.nodes['Background']
sun=bpy.data.objects.get('Sun')
if not sun:
    sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN')); sc.collection.objects.link(sun)
cam=bpy.data.objects.get('Cam')
if not cam:
    cam=bpy.data.objects.new('Cam',bpy.data.cameras.new('Cam')); sc.collection.objects.link(cam)
sc.camera=cam; cam.data.clip_end=500
def mode(night):
    if night:
        bg.inputs[0].default_value=(.05,.08,.17,1); bg.inputs[1].default_value=1.0
        sun.data.energy=.9; sun.data.color=(.55,.68,1); sun.rotation_euler=(math.radians(55),0,math.radians(-40))
    else:
        bg.inputs[0].default_value=(.62,.74,.90,1); bg.inputs[1].default_value=1.0
        sun.data.energy=3.5; sun.data.color=(1,.95,.86); sun.rotation_euler=(math.radians(50),0,math.radians(150))
    sun.data.angle=math.radians(3)
    for o in bpy.data.objects:
        if o.type=='LIGHT' and o.name.startswith('NightLight'): o.data.energy=400 if night else 0; o.data.shadow_soft_size=.25
    for n,e in(('WinLit',9.0),('LampGlass',18.0)):
        m=bpy.data.materials.get(n)
        if m: m.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=e if night else 0
def shot(fn,loc,t,lens=28,ortho=None):
    cam.data.type='ORTHO' if ortho else 'PERSP'
    cam.location=loc
    if ortho: cam.data.ortho_scale=ortho; cam.rotation_euler=(0,0,0)
    else: cam.data.lens=lens; cam.rotation_euler=(Vector(t)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=OUT+fn; bpy.ops.render.render(write_still=True)
mode(False)
shot('거리_1_성문.png',(-92,7.5,2.4),(-55,10,6.0),26)                 # 성 밖에서 성문을 지나 들어옴
shot('거리_2_우물_엠마.png',(-30.5,3.2,1.7),(-22,15,2.6),26)          # 우물가 엠마, 뒤로 불탄 집
shot('거리_3_불탄집.png',(-23,14.5,1.7),(-23,26,2.0),28)              # 불탄 집 앞
shot('거리_4_가게앞.png',(12,12.5,1.75),(0,6,2.6),28)                 # 가게 앞면
shot('거리_5_전체.png',(-55,-28,30),(-18,12,0),30)                    # 전체(위에서 비스듬히)
mode(True)
shot('거리_6_밤_가게앞.png',(12,12.5,1.75),(0,6,2.6),28)              # 밤길 컷(같은 자리, 조명만)
shot('거리_7_밤_광장.png',(-30.5,3.2,1.7),(-22,15,2.6),26)
mode(False)
result={'ok':True}

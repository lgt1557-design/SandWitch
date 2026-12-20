# 아지트 렌더(hideout.py 다음에 exec). 카메라 쪽 벽 묶음(Side_*)은 카메라에만 안 보이게 하고(빛·그림자는 그대로) 4장을 찍는다.
import bpy, math, os
from mathutils import Vector
sc=bpy.context.scene; OUT=r"C:\SandWitch\SandWitch_Unity\Docs\Art\시안\밤아지트"
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=1600; sc.render.resolution_y=900; sc.render.film_transparent=False
sc.eevee.taa_render_samples=48
try: sc.eevee.use_raytracing=True
except Exception: pass
cam=bpy.data.objects.get('Cam') or bpy.data.objects.new('Cam',bpy.data.cameras.new('Cam'))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
sc.camera=cam; cam.data.lens=30
def side_vis(hidden):
    for k in 'NESW':
        for o in [bpy.data.objects['Side_'+k]]+list(bpy.data.objects['Side_'+k].children_recursive): o.visible_camera=(k not in hidden)
def guide(on):
    bpy.data.collections['Guide'].hide_render=not on
def shot(name,loc,target,hidden,lens=30,show_guide=False):
    cam.location=loc; cam.data.lens=lens
    d=Vector(target)-Vector(loc); cam.rotation_euler=d.to_track_quat('-Z','Y').to_euler()
    side_vis(hidden); guide(show_guide)
    for o in bpy.data.objects['CeilingBeams'].children: o.visible_camera=False
    sc.render.filepath=os.path.join(OUT,name); bpy.ops.render.render(write_still=True)
# 1 전투 시점(플레이어가 남쪽 자리, 등 뒤 3인칭 가정): 남쪽 벽 숨김
shot('4_전투시점_남.png',(0,-6.4,3.7),(0,.6,.7),'S')
# 2 같은 시점을 90도 돌림(플레이어가 동쪽 자리): 동쪽 벽 숨김
shot('5_전투시점_동.png',(6.4,0,3.7),(-.6,0,.7),'E')
# 3 위에서 본 배치(남서쪽 모서리 위): 남·서 벽 숨김, 적(빨강)·플레이어(파랑) 자리 표시
shot('6_배치_위.png',(-7.5,-7.5,8.5),(0,0,0),'SW',28,True)
# 4 벽난로 가까이
shot('7_벽난로.png',(-1.2,.6,1.6),(-2.1,4.2,.8),'',35)
result={'ok':True}
# --- 은신처 소품 가까이(hideout_props.py 뒤에만): 의뢰서 게시판, 무기 걸이, 보물 상자, 지도
if bpy.data.objects.get('JobBoard'):
    shot('10_소품_의뢰서.png',(.25,2.2,1.75),(.25,4.4,1.70),'',40)
    shot('11_소품_무기걸이.png',(2.0,-.4,1.6),(4.4,-.4,1.30),'',34)
    shot('12_소품_수배지.png',(-.47,2.9,1.72),(-.47,4.4,1.72),'',40)
    shot('13_소품_지도.png',(0,-2.6,1.75),(0,-4.4,1.75),'',40)

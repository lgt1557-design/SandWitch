# 불량배 VARCO 3D를 주인공 비율에 맞춘다: 머리(두건 포함)·손을 키우고, 질감의 자잘한 결을 부드럽게.
# 실행: blender -b --factory-startup -P t1_proportion.py -- <불량배_VARCO.glb> <저장할 .blend> <질감 폴더> [머리 배율] [손 배율] [다리 길이 배율] [굵기 배율]
import bpy, sys, os, math, numpy as np
from mathutils import Vector
A = sys.argv[sys.argv.index('--')+1:]; GLB, BLEND, TEXDIR = A[:3]; KH = float(A[3]) if len(A) > 3 else 1.4; KN = float(A[4]) if len(A) > 4 else 1.2
HEIGHT = 1.75   # 주인공(키 1.75m 임시)과 같게
os.makedirs(TEXDIR, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
bpy.ops.import_scene.gltf(filepath=GLB); o = [o for o in sc.objects if o.type == 'MESH'][0]; o.name = o.data.name = 'Char_Thug_Body'
me = o.data; n = len(me.vertices); v = np.empty(n*3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(n, 3)
# glb는 원래 높이 1 (z -0.5 ~ 0.5), 앞이 -y
ss = lambda a, b, x: np.clip((x-a)/(b-a), 0, 1)**2*(3-2*np.clip((x-a)/(b-a), 0, 1))
# 1) 머리: 목 아래(어깨 위)에서 턱 사이를 부드럽게 이어 키운다. 팔(옆으로 뻗음)은 빼려고 가로 거리로도 줄인다
P = np.array([0, .005, .315])
w = ss(.275, .345, v[:, 2]) * (1-ss(.15, .21, np.abs(v[:, 0])))
v = P + (v-P)*(1+(KH-1)*w[:, None])
# 2) 손: 손목(|x| 약 .405)부터 키운다
for sgn in (-1, 1):
    W = np.array([sgn*.405, -.005, .262]); m = ss(.385, .415, v[:, 0]*sgn)
    v = W + (v-W)*(1+(KN-1)*m[:, None])
# 2-1) 다리를 짧게: 장화 위(z -.38)에서 엉덩이(z -.06) 사이만 줄인다 (장화 모양은 그대로)
LEG = float(A[5]) if len(A) > 5 else .88; za, zb = -.38, -.06
z = v[:, 2].copy(); mid = (z > za) & (z < zb); top = z >= zb
v[mid, 2] = za+(z[mid]-za)*LEG; v[top, 2] = z[top]-(zb-za)*(1-LEG)
# 2-2) 팔다리·몸통을 조금 굵게 (장난감 같은 통통함). 몸통·다리는 가로세로, 팔은 팔 축 둘레로
TH = float(A[6]) if len(A) > 6 else 1.10; hz = v[:, 2] < .30-(zb-za)*(1-LEG)   # 머리 아래만
arm = ss(.17, .22, np.abs(v[:, 0])); k = 1+(TH-1)*hz
v[:, 0] = np.where(arm > 0, v[:, 0], v[:, 0]*k)
v[:, 1] = v[:, 1]*k
az = .262-(zb-za)*(1-LEG); v[:, 2] = np.where(arm > 0, az+(v[:, 2]-az)*(1+(TH-1)*arm), v[:, 2])
# 3) 키를 주인공과 같게, 바닥 중앙에 세움
z0 = v[:, 2].min(); s = HEIGHT/(v[:, 2].max()-z0); v = (v-np.array([0, 0, z0]))*s; v[:, :2] -= (v[:, :2].min(0)+v[:, :2].max(0))/2*np.array([1, 0])
me.vertices.foreach_set('co', v.ravel()); me.update()
# 4) 질감: 결을 부드럽게 (1/4로 줄였다 되돌린 흐린 그림 75% + 원본 25%). 주인공처럼 매끈한 장난감 느낌
mat = me.materials[0]; tex = mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].links[0].from_node; im = tex.image
S = im.size[0]; a = np.empty(S*S*4, np.float32); im.pixels.foreach_get(a)
b = im.copy(); b.scale(S//4, S//4); b.scale(S, S); c = np.empty(S*S*4, np.float32); b.pixels.foreach_get(c); bpy.data.images.remove(b)
out = c*.75 + a*.25; out[3::4] = 1
im.pixels.foreach_set(out); im.filepath_raw = os.path.join(TEXDIR, 'T_Thug_Color_Soft.png'); im.file_format = 'PNG'; im.save()
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
for x in list(sc.objects):
    if x.type != 'MESH': bpy.data.objects.remove(x)
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print('DONE heads', round(HEIGHT/((v[:, 2].max()-v[(v[:, 2] < v[:, 2].max()*.83), 2].max())+1e-6), 2))

# 게임용으로 뽑은 파일만 다시 읽어 확인한다: blender -b --factory-startup -P 이파일 -- 결과폴더 [Assets/_Project/Art 대신 읽을 폴더]
# 게임의 비버 FBX에 새 동작을 입히고, 손 소품은 Unity에서처럼 RightHand의 자식(자리 0, 회전 0)으로 둔다. 동작마다 여덟 순간을 그림 한 줄로 만든다
import bpy, sys, os, math, numpy as np; from mathutils.bvhtree import BVHTree; from mathutils import Matrix, Vector
ARG = sys.argv[sys.argv.index('--')+1:]; HG = os.path.dirname(os.path.abspath(__file__)); ART = os.path.abspath(HG+'/../../../../../Assets/_Project/Art'); NEW = os.path.abspath(ARG[1]) if len(ARG) > 1 else ART; OUT = os.path.abspath(ARG[0]); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; C = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
def load(p): b = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=p); return [o for o in bpy.data.objects if o not in b]
DIRS = [Vector(d).normalized() for d in ((1, .13, .21), (-1, .17, .11), (.12, 1, .23), (.2, -.14, 1))]
def odd(tr, p, d):      # 몸 안의 점이면 밖으로 쏜 선이 겉면을 홀수 번 지난다
    k = 0
    for _ in range(40):
        h = tr.ray_cast(p, d)[0]
        if h is None: break
        k += 1; p = h+d*1e-4
    return k % 2
def paint(o, png, slot=0): m = bpy.data.materials.new('m'); m.use_nodes = True; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(png, check_existing=True); m.node_tree.nodes.active = t; o.material_slots[slot].material = m
V = ART+'/Characters/Villagers'; L = load(V+'/Char_Guest_Beaver.fbx'); rig = next(o for o in L if o.type == 'ARMATURE'); body = next(o for o in L if o.name.startswith('Char_')); next(o for o in L if o.name.startswith('Prop_')).hide_render = True
paint(body, V+'/T_Guest_Beaver_Color_1.png'); paint(body, V+'/T_Guest_Beaver_Face_Normal.png', 1); was = set(bpy.data.actions); N = load(NEW+'/Characters/Villagers/Anim_Beaver_Work.fbx'); rn = next(o for o in N if o.type == 'ARMATURE'); acts = {a.name.split('|')[-1]: a for a in bpy.data.actions if a not in was}
print('RESULT 새 파일', [(o.name, o.type) for o in N], '뼈 차이', max((a.matrix_local-rn.data.bones[a.name].matrix_local).to_translation().length+math.degrees(a.matrix_local.to_quaternion().rotation_difference(rn.data.bones[a.name].matrix_local.to_quaternion()).angle)*.001 for a in rig.data.bones), len(rig.data.bones), len(rn.data.bones), 'scale', rig.scale[:], rn.scale[:]); rn.hide_render = True
P = NEW+'/Props/BeaverWork'; H = {}
for k in ('Hammer', 'Toolbox'):
    o = load(f'{P}/Prop_Beaver{k}_Hand.fbx')[0]; o.data.transform(C @ o.matrix_world); o.matrix_world = Matrix(); paint(o, f'{P}/T_BeaverWork_{k}_Color.png'); H[k] = o      # 파일에 적힌 점 그대로
floor = bpy.data.meshes.new('f'); floor.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)]); fo = bpy.data.objects.new('f', floor); sc.collection.objects.link(fo); fo.color = (.62, .42, .22, 1); fm = bpy.data.materials.new('f'); fm.diffuse_color = (.62, .42, .22, 1); floor.materials.append(fm)
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); sc.collection.objects.link(co); sc.camera = co; c.type = 'ORTHO'; c.ortho_scale = 1.75
sc.render.engine = 'BLENDER_WORKBENCH'; sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_object_outline = True; sh.show_shadows = False; sh.studio_light = 'Default'; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 400
LIMB = ['RightHand', 'LeftHand', 'RightFoot', 'LeftFoot', 'Head']; ad = rig.animation_data_create(); POLY = [tuple(p.vertices) for p in body.data.polygons]
for name, a in acts.items():
    ad.action = a; ad.action_slot = a.slots[0]; f0, f1 = map(int, a.frame_range); kind = 'Hammer' if name.startswith('Work') else 'Toolbox'; H['Hammer'].hide_render = kind != 'Hammer'; H['Toolbox'].hide_render = kind == 'Hammer'; T = {b: [] for b in LIMB}; low = []; front = []; tip = []; ups = []; spin = []; last = {}; me = [v.co for v in H[kind].data.vertices]
    for f in range(f0, f1+1):
        sc.frame_set(f); R = rig.matrix_world; [T[b].append(R @ rig.pose.bones[b].head) for b in LIMB]; M = R @ rig.pose.bones['RightHand'].matrix; tip.append([M @ v for v in me]); e = body.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = np.empty(len(e.data.vertices)*3, 'f'); e.data.vertices.foreach_get('co', q); q = q.reshape(-1, 3) @ np.array(e.matrix_world.to_3x3()).T + np.array(e.matrix_world.translation); low.append(float(q[:, 2].min())); front.append(float(q[:, 1].min()*-1.5)); tr = BVHTree.FromPolygons([Vector(v) for v in q], POLY); far = [v for v in tip[-1] if (v-M.to_translation()).length > .2]; ups.append((round(max([tr.find_nearest(v)[3]*1.5 for v in far if sum(odd(tr, v, d) for d in DIRS) >= 3] or [0]), 3), f))
        for b in rig.pose.bones:
            w = b.matrix_basis.to_quaternion(); spin.append((round(math.degrees(w.rotation_difference(last[b.name]).angle), 1) if b.name in last else 0, b.name, f)); last[b.name] = w
    go = {b: round(max((x-y).length for x in p for y in p)*1.5, 3) for b, p in T.items()}; end = max((T[b][0]-T[b][-1]).length for b in LIMB); hit = tip[0]; fwd = min(hit, key=lambda v: v.y); bot = min(hit, key=lambda v: v.z)
    print('RESULT', name, f0, f1, '길이', round((f1-f0)/30, 2), '움직인 거리(1.5배, m)', go, '처음과 끝', round(end, 5), '몸의 가장 낮은 곳', round(min(low), 3), round(max(low), 3), '한 장에 가장 많이 도는 뼈', max(spin), '연장의 가장 낮은 곳', round(min(v.z for q in tip for v in q)*1.5, 3), '몸에 파묻힌 깊이', max(ups), '몸이 가장 앞으로 나온 거리', round(max(front), 3), '첫 장', round(front[0], 3), '첫 장 연장 끝: 앞', [round(v*1.5, 3) for v in fwd], '아래', [round(v*1.5, 3) for v in bot])
    y = {'WorkWall': 60, 'WorkFloor': 70, 'Wave': 0}.get(name, 35); W = []
    for i in range(8):
        sc.frame_set(f0+round(i*(f1-f0)/8)); H[kind].matrix_world = rig.matrix_world @ rig.pose.bones['RightHand'].matrix; t = math.radians(y); d = Vector((math.sin(-t)*1., -math.cos(t), .85)).normalized(); co.location = Vector((0, 0, .5))+d*5; co.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); p = f'{OUT}/_{name}{i}.png'; sc.render.filepath = p; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(p); z = np.empty(400*400*4, 'f'); im.pixels.foreach_get(z); W.append(z.reshape(400, 400, 4)); os.remove(p)
    W = np.concatenate(W, 1); q = bpy.data.images.new(name, 3200, 400); q.pixels.foreach_set(W.ravel()); q.filepath_raw = f'{OUT}/{name}.png'; q.file_format = 'PNG'; q.save()
print('RESULT 끝')

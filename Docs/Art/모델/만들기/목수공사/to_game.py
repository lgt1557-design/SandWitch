# 고른 비버의 아침 장면(2026-12-31, 3번)을 게임용 파일로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P 이파일 -- 동작|소품 [Assets/_Project/Art 대신 둘 폴더]
#   동작: Characters/Villagers/Anim_Beaver_Work.fbx (뼈대와 동작 넷만. 모형 없음) / 소품: Props/BeaverWork/ 아래의 FBX, 그림, 재질
# 손에 드는 소품(Prop_BeaverHammer, Prop_BeaverToolbox)은 오른손 뼈(RightHand)의 자식으로 자리 0, 회전 0, 크기 1에 두면 맞게 구워 둔다
import bpy, sys, os, re, math, random, uuid; HG = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HG, HG+'/..']; sys.dont_write_bytecode = True
import work as wk; from poser import Body; from unity_id import fid; from mathutils import Matrix, Vector
ARG = sys.argv[sys.argv.index('--')+1:]; ART = os.path.abspath(HG+'/../../../../../Assets/_Project/Art'); TO = os.path.abspath(ARG[1]) if len(ARG) > 1 else ART
gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'beaverwork/'+n).hex; read = lambda p: open(p, encoding='utf-8').read()
def text(p, t): os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'w', encoding='utf-8', newline='\n').write(t)
CLIPS = {'WorkFloor': ('바닥', 27), 'WorkWall': ('벽', 27), 'CarryWalk': ('걷기', 12), 'Wave': ('인사', 36)}      # 이름: (자세, 장 수). 30장/초, 모두 되풀이
# 시안의 못질(work.py)은 망치가 바닥에서 0.2m 떠서 멈춘다. 더 깊이 숙이고 오른쪽 어깨를 내려 바닥에 닿게 고친 자세. 연장의 방향은 치는 순간에 정하고, 드는 동안은 손에 붙어 함께 돈다
def floor_(t): u = wk.hit(t); m = wk.mix; return dict(wk.KNEEL, hips=24-10*u, spine=56-30*u, sway=SW*(1-u), head=(16-8*u, 0, 0), armR=m((24, 10), (112, 34), u), foreR=m((10, -4), (150, 14), u), armL=(40+10*u, 18), foreL=(26, -6))
def wall_(t): u = wk.hit(t); m = wk.mix; return dict(wk.wall(t), yaw=-16*u, armR=m((84, 22), (-2, 70), u), foreR=m((90, 4), (124, 36), u))      # 들 때 망치가 머리에 닿지 않게 팔꿈치를 옆과 뒤로 뺀다
def bye(t): return dict(wk.bye(t), armR=(4, OUT_[0]), foreR=(6, OUT_[1]))      # 연장통이 다리에 파묻히지 않게 팔을 벌린다
OUT_ = (50, 34)
SW = -12; POSE = {**wk.ACT, '바닥': floor_, '벽': wall_, '인사': bye}
def aimed(r, h, f): h, f = Vector(h).normalized(), Vector(f).normalized(); return Matrix.Translation(wk.grip(r)[0]) @ Matrix((h.cross(f), f, h)).transposed().to_4x4()      # 자루가 뻗는 쪽 h, 때리는 쪽 f (앞은 -y)
def hit_floor(r): a = math.radians(22); return aimed(r, (0, -math.cos(a), -math.sin(a)), (0, math.sin(a), -math.cos(a)))
def hit_wall(r): return aimed(r, (-.55, 0, .84), (0, -1, 0))      # 자루를 바깥으로 기울여 큰 머리를 비킨다
def rig_():
    bpy.ops.wm.open_mainfile(filepath=os.path.abspath(HG+'/../../목수/Beaver.blend')); r, m = bpy.data.objects['Rig_Guest'], bpy.data.objects['Char_Guest_Beaver']; r.matrix_world = Matrix(); return r, m, Body(r, m)
def hold(r, kind): return (r.pose.bones['RightHand'].matrix.inverted() @ wk.tool(r, kind)).to_3x3()      # 손의 칸에서 본 연장의 방향
def box_(r): return Matrix.Translation((.005, 0, 0)) @ wk.tool(r, '연장통')      # 손잡이를 손바닥 가운데에 쥔다
def grips(r, body):      # 손에 붙는 자리. 망치는 바닥을 치는 순간에 맞춘다
    body.pose(POSE['바닥'](0)); h = r.pose.bones['RightHand'].matrix.inverted() @ hit_floor(r); body.pose(POSE['인사'](0)); return h, r.pose.bones['RightHand'].matrix.inverted() @ box_(r)
def wrist(r, Q): b = r.pose.bones['RightHand']; M = b.matrix.copy(); b.matrix = Matrix.Translation(M.to_translation()) @ (M.to_3x3() @ Q).to_4x4(); bpy.context.view_layer.update()
def moves():
    r, m, body = rig_(); K = grips(r, body); body.pose(wk.ACT['벽'](0)); QW = (r.pose.bones['RightHand'].matrix.inverted() @ hit_wall(r)).to_3x3() @ K[0].to_3x3().inverted(); print('RESULT 벽에서 손목', round(math.degrees(QW.to_quaternion().angle), 1))
    with bpy.data.libraries.load(os.path.abspath(HG+'/../../손님/Farmer.blend')) as (a, q): q.actions = ['Walk']
    walk = q.actions[0]; ad = r.animation_data_create(); sc = bpy.context.scene; made = []
    for name, (key, n) in CLIPS.items():
        a = bpy.data.actions.new(name); a.use_fake_user = True; made.append(a); poses = []
        for i in range(n+1):
            if name == 'CarryWalk':      # 손님의 걷기 그대로. 연장통을 든 오른팔만 바꾼다 (발의 빠르기가 같아야 strideSpeed를 함께 쓴다)
                ad.action = walk; ad.action_slot = walk.slots[0]; sc.frame_set(1+i); keep = {b.name: b.matrix_basis.copy() for b in r.pose.bones}; ad.action = None
                for b in r.pose.bones: b.rotation_mode = 'QUATERNION'; b.matrix_basis = keep[b.name]
                body.up(); d = lambda p, w: Vector((-math.sin(math.radians(w)), -math.sin(math.radians(p))*math.cos(math.radians(w)), -math.cos(math.radians(p))*math.cos(math.radians(w))))
                s = math.sin(2*math.pi*i/n); r.pose.bones['RightHand'].matrix_basis.identity(); body.aim('RightArm', 'RightForeArm', d(6+4*s, OUT_[0])); body.aim('RightForeArm', 'RightHand', d(8+4*s, OUT_[1])); wrist(r, hold(r, '연장통') @ K[1].to_3x3().inverted())
            else:
                body.pose(POSE[key](i/n))
                if name == 'WorkWall': wrist(r, QW)
                if name == 'Wave': wrist(r, hold(r, '연장통') @ K[1].to_3x3().inverted())
            poses.append({b.name: b.matrix_basis.copy() for b in r.pose.bones})
        poses[-1] = poses[0]; ad.action = a; last = {}
        for i, P in enumerate(poses):
            for b in r.pose.bones:
                b.matrix_basis = P[b.name]; w = b.rotation_quaternion.copy()
                if b.name in last and w.dot(last[b.name]) < 0: b.rotation_quaternion = w = -w      # 부호가 뒤집혀 튀지 않게
                last[b.name] = w; [b.keyframe_insert(c, frame=i+1) for c in ('location', 'rotation_quaternion', 'scale')]
        ad.action = None
    for a in list(bpy.data.actions):
        if a not in made: bpy.data.actions.remove(a)
    for b in r.pose.bones: b.matrix_basis.identity()
    bpy.ops.object.select_all(action='DESELECT'); r.select_set(True); bpy.context.view_layer.objects.active = r; out = f'{TO}/Characters/Villagers/Anim_Beaver_Work.fbx'; os.makedirs(os.path.dirname(out), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0, path_mode='STRIP')
    t = read(f'{ART}/Characters/Guests/Char_Guest_Farmer.fbx.meta'); one = re.search(r'    - serializedVersion: \d+\n      name: Walk\n.*?(?=\n    isReadable|\n    - serializedVersion)', t, re.S)[0]; L = []
    for name, (_, n) in CLIPS.items(): L.append(re.sub(r'lastFrame: \d+', f'lastFrame: {n}', re.sub(r'internalID: -?\d+', f"internalID: {fid('AnimationClip', 'Rig_Guest|'+name)}", one.replace('name: Walk', 'name: '+name).replace('Rig_Guest|Walk', 'Rig_Guest|'+name))))
    t = re.sub(r'    clipAnimations:\n.*?\n    isReadable', lambda _: '    clipAnimations:\n'+'\n'.join(L)+'\n    isReadable', t, count=1, flags=re.S); t = re.sub(r'  externalObjects:\n.*?\n  materials:', '  externalObjects: {}\n  materials:', t, count=1, flags=re.S)
    t = re.sub(r'materialImportMode: \d', 'materialImportMode: 0', re.sub(r'^guid: \w+', 'guid: '+gid('Anim_Beaver_Work'), t, count=1, flags=re.M)); text(out+'.meta', t); print('RESULT 동작', [(a.name, a.frame_range[:]) for a in made])
def props():
    r, m, body = rig_(); K = [k.copy() for k in grips(r, body)]; C = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))      # C: FBX로 갈 때 Blender의 칸이 바뀌는 모양
    import village as vg; from bar_export import export; bpy.ops.wm.read_factory_settings(use_empty=True); OUT = f'{TO}/Props/BeaverWork'; SHOP = ART+'/Env/Shop'; FBX, TEX, MAT = 'fa48200113864851b62a15dd2b44d01a', '32fe485ec7e64c2998aac3ec2341cc4d', '603d1d4845444ea99501296ac7f1b200'
    def meta(src, dst, *ab):
        t = read(SHOP+'/'+src)
        for a, b in ab: assert a in t, a; t = t.replace(a, b)
        text(OUT+'/'+dst, t)
    def out(o, n, mat):
        me = o.data; me.materials.clear(); me.materials.append(bpy.data.materials.get(mat) or bpy.data.materials.new(mat)); o.name = me.name = n; export([o], f'{OUT}/{n}.fbx'); meta('Prop_Bar.fbx.meta', n+'.fbx.meta', ('M_Shop_Bar', mat), (MAT, gid(mat)), (FBX, gid(n))); v = [q.co for q in me.vertices]; print('RESULT 소품', n, len(me.loop_triangles), [[round(f(q[i] for q in v), 3) for f in (min, max)] for i in range(3)])
    os.makedirs(OUT, exist_ok=True); r3 = random.Random(4); PLAIN = {**vg.WOOD, 'long': 0, 'short': 0, 'crack': 0}
    for n, f, size, style, grip_ in (('Hammer', wk.hammer, 512, PLAIN, K[0]), ('Toolbox', wk.toolbox, 512, PLAIN, K[1]), ('Planks', lambda b: wk.stack(b, r3, 2), 1024, vg.WOOD, None), ('Shavings', lambda b: wk.chips(b, r3), 256, PLAIN, None)):
        b = vg.V(); f(b); o, im = vg.bake(b, n, size, style); t, mat = f'T_BeaverWork_{n}_Color', 'M_BeaverWork_'+n; im.filepath_raw = f'{OUT}/{t}.png'; im.file_format = 'PNG'; im.save(); meta('T_Shop_Bar_Color.png.meta', t+'.png.meta', (TEX, gid(t)))
        meta('Materials/M_Shop_Bar.mat', f'Materials/{mat}.mat', ('M_Shop_Bar', mat), (TEX, gid(t))); meta('Materials/M_Shop_Bar.mat.meta', f'Materials/{mat}.mat.meta', (MAT, gid(mat)))
        if grip_: h = o.copy(); h.data = o.data.copy(); h.data.transform(C.inverted() @ grip_); bpy.context.scene.collection.objects.link(h); h.data.calc_loop_triangles(); out(h, f'Prop_Beaver{n}', mat)
        if n != 'Hammer': o.data.calc_loop_triangles(); out(o, 'Prop_Beaver'+n+('Floor' if n == 'Toolbox' else ''), mat)      # 바닥의 연장통도 비버와 같은 크기 칸이라 게임에서 1.5배로 놓는다
    for d in ('', '/Materials'): text(f'{OUT}{d}.meta', f'fileFormatVersion: 2\nguid: {gid("폴더"+d)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
moves() if ARG[0] == '동작' else props(); print('RESULT 끝', ARG[0])

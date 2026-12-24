# 새 마녀 4: VARCO Rig(0포인트, 손가락 포함)의 뼈대와 영향값을 게임용 모델로 옮기고 앉은 자세(sit)를 잡는다.
# 뼈 이름은 할머니처럼 Mixamo식(mixamorig:*). 실행: blender -b 마녀.blend -P m4_rig.py  →  Docs/Art/모델/마녀_뼈대.blend
import bpy, math, numpy as np
from mathutils import Matrix, Vector
ROOT = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"; BIG = 1.17; CAPE = .62; HEAD = 1.08; PUFF = .5;                  # HEAD: 뽑은 원본의 몇 배로 할지 (1.17은 확정 그림보다 머리가 커서 되돌림)
PIV = Vector((0, 0, .722))
lo = bpy.data.objects['Char_Witch']; before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=ROOT + r'\마녀_VARCO_뼈대.glb')
new = [o for o in bpy.data.objects if o not in before]; arm = next(o for o in new if o.type == 'ARMATURE'); src = next(o for o in new if o.type == 'MESH' and o.vertex_groups)
arm.name = arm.data.name = 'Rig_Witch'
if arm.animation_data: arm.animation_data_clear()
F = ['Thumb', 'Index', 'Middle', 'Ring', 'Pinky']
def nm(n):
    if n.startswith('HandLoRA'):
        s, f = n.split('_')[2:4]; f = f[6:]; n = ('Left' if s == 'L' else 'Right') + 'Hand' + F[int(f[0])] + str(int(f[1:] or 0) + 1)
    return n if n == 'Root' else 'mixamorig:' + n
for b in arm.data.bones: b.name = nm(b.name)
ss = lambda t: (lambda t: t*t*(3 - 2*t))(min(max(t, 0), 1))
def big(c):                                   # m1에서 머리를 키운 것과 같은 변형
    t = 0 if abs(c.x) > .2 and c.z < .737 else ss((c.z - .692)/.05); return c.lerp(PIV + (c - PIV)*BIG, t)
def only(*os_):
    for s in bpy.context.selected_objects: s.select_set(False)
    for o in os_: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = os_[-1]
only(arm); bpy.ops.object.mode_set(mode='EDIT')
for n in ('Neck', 'Head'):
    e = arm.data.edit_bones['mixamorig:' + n]; e.use_connect = False; e.head = big(e.head); e.tail = big(e.tail)
bpy.ops.object.mode_set(mode='OBJECT'); arm.data.pose_position = 'REST'; bpy.context.view_layer.update()
mi = src.matrix_world.inverted()
for v in src.data.vertices: v.co = mi @ big(src.matrix_world @ v.co)
lo.vertex_groups.clear(); only(lo, src)
bpy.ops.object.data_transfer(data_type='VGROUP_WEIGHTS', vert_mapping='POLYINTERP_NEAREST', layers_select_src='ALL', layers_select_dst='NAME', use_create=True)
# 영향값 다듬기 (점 x 뼈 표로)
me = lo.data; names = [g.name for g in lo.vertex_groups]; ix = {n: i for i, n in enumerate(names)}; W = np.zeros((len(me.vertices), len(names)), np.float32)
for v in me.vertices:
    for g in v.groups: W[v.index, g.group] = g.weight
co = np.array([v.co[:] for v in me.vertices]); x, y, z = co.T
im = bpy.data.images['T_Witch_Color']; H = im.size[1]; px = np.empty(H*H*4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, H, 4)[..., :3]
uv = np.empty(len(me.loops)*2, np.float32); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); li = np.array([l.vertex_index for l in me.loops])
fc = np.zeros((len(me.polygons), 3), np.float32)                     # 면 가운데의 색으로 머리카락 고르기
for p in me.polygons: u = uv[p.loop_start:p.loop_start + p.loop_total].mean(0); fc[p.index] = px[int(u[1]*H) % H, int(u[0]*H) % H]
near = lambda h: np.abs(fc - np.array([int(h[i:i+2], 16)/255 for i in (0, 2, 4)])).max(1) < .05
hair = near('F8DA9E') | near('DFBD83'); hv = np.zeros(len(co)); al = np.zeros(len(co))
for p in me.polygons:
    for i in p.vertices: hv[i] += hair[p.index]; al[i] += 1
ed = np.array([e.vertices[:] for e in me.edges]); hv = hv/np.maximum(al, 1)
isH = (hv >= .5) & (z > .66) & (abs(x) < .25) | (z > .80)            # 머리카락·모자·얼굴 위쪽은 머리 뼈만
nv = np.array([v.normal[:] for v in me.vertices]); arm_ = ((y + .0133)**2 + (z - .688)**2)**.5; rad = np.interp(abs(x), (.09, .12, .15), (.0215, .0193, .0187)); out = nv[:, 1]*(y + .0133) + nv[:, 2]*(z - .688) > 0
hd = 'mixamorig:Head'; W /= np.maximum(W.sum(1), 1e-6)[:, None]
isH &= (z > .745) | ((abs(x) <= .07) | (arm_ > rad + .0085))            # 머리카락 바로 아래의 망토는 뺀다
sleeve = (abs(x) > .07) & (abs(x) < .32) & out & (arm_ < rad + .003); W[isH] = 0; W[isH, ix[hd]] = 1
f = lambda n: W[:, ix['mixamorig:' + n]]
def smooth(sel, it):
    for _ in range(it):
        a = np.zeros_like(W); c = np.zeros(len(W)); np.add.at(a, ed[:, 0], W[ed[:, 1]]); np.add.at(a, ed[:, 1], W[ed[:, 0]]); np.add.at(c, ed.ravel(), 1); W[sel] = (.5*W + .5*a/np.maximum(c, 1)[:, None])[sel]
W /= np.maximum(W.sum(1), 1e-6)[:, None]
# 망토 뒷자락: 팔을 내리면 바깥쪽만 반쯤 따라 내려와 어깨를 덮는다 (팔을 다 따라가면 팔이 뚫고 나온다)
red = near('CB3E3C') | near('A32F31'); rv = np.zeros(len(co), bool)
for p in me.polygons:
    if red[p.index]: rv[list(p.vertices)] = True
cape = ~isH & ~sleeve & (z > .54) & (z < .74) & (((abs(x) > .07) & (abs(x) < .195) & (z > .60)) | (abs(x) <= .07) & ((y > .028) | rv))      # 소매(둥근 통)를 덮는 천 한 장 전체
t = np.clip((abs(x) - .045)/.10, 0, 1); t = CAPE*t*t*(3 - 2*t); W[cape] = 0
for s_, k in (('Left', 1), ('Right', -1)): m_ = cape & (x*k > 0); W[m_, ix[f'mixamorig:{s_}Arm']] = t[m_]
W[cape, ix['mixamorig:Spine2']] = 1 - t[cape]
smooth(cape, 3)
hw = np.clip((z - .735)/.025, 0, 1)*(abs(x) < .2); hw = (hw*hw*(3 - 2*hw))[:, None]; W *= 1 - hw; W[:, ix[hd]] += hw[:, 0]      # 턱 위의 얼굴은 머리뼈만 따라간다 (목이 섞이면 뺨이 벌어진다)
top = np.argsort(-W, 1)[:, 4:]; np.put_along_axis(W, top, 0, 1); W /= np.maximum(W.sum(1), 1e-6)[:, None]
lo.vertex_groups.clear()
for i, n in enumerate(names):
    g = lo.vertex_groups.new(name=n)
    for v in np.nonzero(W[:, i] > .002)[0]: g.add([int(v)], float(W[v, i]), 'REPLACE')
# 머리 크기와 소매 폭. 영향값을 다 정한 뒤에 바꾼다
def head_(c): t = 0 if abs(c.x) > .2 and c.z < .737 else ss((c.z - .692)/.05); return c.lerp(PIV + (c - PIV)*HEAD/BIG, t)
puff = lambda a_: 1 + PUFF*ss((a_ - .10)/.09)*ss((.322 - a_)/.035)            # 위팔 아래부터 소매 끝까지 부풀린다
for v in me.vertices:
    c = head_(v.co)
    if sleeve[v.index]: f_ = puff(abs(c.x)); c = Vector((c.x, -.0133 + (c.y + .0133)*f_, .686 + (c.z - .686)*f_))
    v.co = c
co = np.array([v.co[:] for v in me.vertices])
only(arm); bpy.ops.object.mode_set(mode='EDIT')
for n in ('Neck', 'Head'): e = arm.data.edit_bones['mixamorig:' + n]; e.head = head_(e.head); e.tail = head_(e.tail)
bpy.ops.object.mode_set(mode='OBJECT')
lo.parent = arm; a = lo.modifiers.new('뼈대', 'ARMATURE'); a.object = arm; arm.data.pose_position = 'POSE'
for o in new:
    if o is not arm: bpy.data.objects.remove(o)
B = lambda n: arm.pose.bones['mixamorig:' + n]
def aim(n, d, roll=0):
    """뼈를 d 방향(모델 기준, 앞은 -Y)으로 돌린다. roll은 뼈 축 회전(도)."""
    p = B(n); bpy.context.view_layer.update(); m = p.matrix.copy(); h = m.to_translation(); d = Vector(d).normalized(); cur = m.to_3x3() @ Vector((0, 1, 0))
    r = Matrix.Rotation(math.radians(roll), 3, d) @ cur.rotation_difference(d).to_matrix() @ m.to_3x3(); p.matrix = Matrix.Translation(h) @ r.to_4x4(); bpy.context.view_layer.update()
def palm(s, d, out):
    """손을 d 방향으로 뻗고, 새끼손가락 쪽이 out을 향하게 손목을 돌린다(반은 아래팔이 나눠 돈다)."""
    d = Vector(d).normalized(); aim(s + 'Hand', d)
    def twist():
        w = B(s + 'HandPinky1').head - B(s + 'HandIndex1').head; w = (w - d*w.dot(d)).normalized(); o = Vector(out); o = (o - d*o.dot(d)).normalized(); return math.degrees(math.atan2(w.cross(o).dot(d), w.dot(o)))
    fa = B(s + 'ForeArm'); r = twist(); aim(s + 'ForeArm', fa.tail - fa.head, r*.5); aim(s + 'Hand', d); aim(s + 'Hand', d, twist())
def curl(s, deg):                             # 손가락을 자연스럽게 굽힌다
    for f_ in F[1:]:
        for j in (1, 2, 3):
            n = f'{s}Hand{f_}{j}'
            if 'mixamorig:' + n in arm.pose.bones:
                b = B(n); d = b.tail - b.head; side = B(s + 'HandPinky1').head - B(s + 'HandIndex1').head; side.normalize(); q = Matrix.Rotation(math.radians(deg if s == 'Left' else -deg), 3, side); aim(n, q @ d)
def sit():
    """조리대 건너편에 앉아 두 손을 조리대 위에 모은 기본 자세 (확정 그림)"""
    for p in arm.pose.bones: p.matrix_basis.identity()
    aim('Spine1', (0, -.06, 1)); aim('Neck', (0, -.16, 1)); aim('Head', (0, -.22, 1))
    for s, k in (('Left', 1), ('Right', -1)):
        aim(s + 'UpLeg', (.12*k, -1, -.03)); aim(s + 'Leg', (0, -.05, -1)); aim(s + 'Foot', (.05*k, -1, -.3))
        aim(s + 'Shoulder', (k, 0, -.25)); aim(s + 'Arm', (.46*k, -.22, -1)); aim(s + 'ForeArm', (-.62*k, -1, .02 if k > 0 else .10)); palm(s, (-1*k, -.55, -.12 if k > 0 else -.16), (.45*k, -1, 0))
sit()
# 얼굴 윤곽: 앞에서 본 높이마다 얼굴 반폭을 확정 그림에서 잰 값으로 맞춘다. 턱에 붙은 원본 귀는 잘라 낸다
bpy.context.view_layer.update(); MH = arm.pose.bones[hd].matrix @ arm.data.bones[hd].matrix_local.inverted(); RH = MH.to_3x3().inverted()
FZ = [.7344, .7420, .7523, .7620, .7697, .7750, .8003, .8250, .8450, .8700]                  # 턱 끝에서 눈 위까지 (앉은 자세의 높이)
WANT = [.006, .0185, .0335, .0415, .0455, .0480, .0528, .0540, .0600, .0660]                 # 확정 그림의 얼굴 반폭
skin = near('FDE0CF') | near('F3BE9C') | near('F8CDB3'); sv = np.zeros(len(co), bool); other = np.zeros(len(co), bool)
for p in me.polygons:
    (sv if skin[p.index] else other)[list(p.vertices)] = True
pp = np.array([(MH @ v.co)[:] for v in me.vertices]); fr = sv & (pp[:, 2] > .733) & (pp[:, 2] < .87) & (abs(pp[:, 0]) < .12) & (pp[:, 1] < .02)
have = np.array([max([abs(q_[0]) for q_ in pp[fr & (abs(pp[:, 2] - h) < .0035) & (pp[:, 1] < -.050)]] or [w_]) for h, w_ in zip(FZ, WANT)]); have[5:] = np.minimum(have[5:], [.0589, .0640, .0655, .0660, .0660]); print('LOG face', have.round(4), WANT)
FX = np.array(WANT)/have; FX[0] = 1
edge = (abs(pp[:, 0]) > .040) & (abs(pp[:, 0]) < .066) & (pp[:, 2] > .762) & (pp[:, 2] < .815) & (pp[:, 1] > -.105) & (pp[:, 1] < -.055); fr |= edge      # 뺨 가장자리는 선이 섞여 색으로 못 고른다. 자리로 고른다
far = np.zeros(len(co), bool)                   # 뺨 너비 밖으로 나간 살 = 원본 귀
for i in np.nonzero(fr)[0]:
    X, Y, Z = pp[i]; t = ss((.010 - Y)/.03); lim = np.interp(Z, FZ, WANT); X2 = X*(1 + (np.interp(Z, FZ, FX) - 1)*t)
    if .752 < Z < .845 and Y > -.105:
        far[i] = abs(X2) > lim + .0015 and not edge[i]
        if not other[i] or edge[i]: X2 = math.copysign(min(abs(X2), lim), X)
    me.vertices[i].co += RH @ Vector((X2 - X, 0, 0))
co = np.array([v.co[:] for v in me.vertices]); EY = -.052                                     # 새 귀의 앞뒤 자리
ax = abs(pp[:, 0]); lump = (((ax - .064)/.026)**2 + ((pp[:, 1] - EY)/.045)**2 + ((pp[:, 2] - .788)/np.where(pp[:, 2] < .788, .058, .034))**2 < 1) & (pp[:, 1] > -.057)       # 귀 뒤에 붙은 머리카락 덩어리
seam = sv & other & (ax > .045) & (ax < .12) & (pp[:, 2] > .752) & (pp[:, 2] < .835) & (pp[:, 1] > -.105)
doom = [p.index for p in me.polygons if (skin[p.index] and far[list(p.vertices)].any()) or (not skin[p.index] and (lump[list(p.vertices)].any() or (seam[list(p.vertices)].any() and (ax[list(p.vertices)] > .066).any())))]; print('LOG ear', len(doom))
# 원본의 망토는 끝단이 소매와 녹아 붙어 있어 버리고, 앉은 몸에 맞춘 망토를 새로 만들어 입힌다
import bmesh
from mathutils.bvhtree import BVHTree
bpy.context.view_layer.update(); ev = lo.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; q = np.array([v.co[:] for v in ev.vertices])
L0 = np.linalg.norm(co[ed[:, 0]] - co[ed[:, 1]], axis=1); L1 = np.linalg.norm(q[ed[:, 0]] - q[ed[:, 1]], axis=1); nb = isH & (z < .80)
for _ in range(3): t_ = nb.copy(); t_[ed[:, 0]] |= nb[ed[:, 1]]; t_[ed[:, 1]] |= nb[ed[:, 0]]; nb = t_
br = {tuple(sorted(e)) for e in ed[nb[ed[:, 0]] & nb[ed[:, 1]] & (z[ed] < .80).all(1) & (L1 > L0*1.5 + .001)].tolist()}
dark = near('2C2B2D') | near('222123') | near('1C130E')
body_ = [tuple(p.vertices) for p in me.polygons if dark[p.index] and not any(isH[i] or cape[i] for i in p.vertices)]
bvh = BVHTree.FromPolygons([Vector(v) for v in q], body_)
NT, NZ = 180, 40; Zs = np.linspace(.722, .585, NZ); R = np.zeros((NZ, NT)); TH = np.linspace(0, 2*math.pi, NT, endpoint=False)      # TH: 앞(-Y)에서 왼쪽으로 도는 각
for i, z_ in enumerate(Zs):
    for j, th in enumerate(TH):
        d = Vector((math.sin(th), -math.cos(th), 0)); h_ = bvh.ray_cast(Vector((0, 0, z_)) + d*.4, -d, .39); R[i, j] = .4 - h_[3] if h_[0] else .03
R = np.maximum.accumulate(R, 0)                # 천은 아래로 갈수록 좁아지지 않는다
k_ = np.exp(-.5*(np.arange(-12, 13)/4.5)**2); k_ /= k_.sum(); mxr = np.max([np.roll(R, i, 1) for i in range(-3, 4)], 0); R = np.maximum(sum(w_*np.roll(mxr, i, 1) for i, w_ in zip(range(-12, 13), k_)), R)
for _ in range(3): R[1:-1] = np.maximum(R[1:-1], (R[:-2] + R[2:])/2)
def rad_(th, z_): fz = np.interp(-z_, -Zs, np.arange(NZ)); i = min(int(fz), NZ - 2); a = fz - i; ft = (th/(2*math.pi)*NT) % NT; j = int(ft); b_ = ft - j; g_ = lambda r: r[j % NT]*(1 - b_) + r[(j + 1) % NT]*b_; return g_(R[i])*(1 - a) + g_(R[i + 1])*a
NC, NR = 50, 11; outer = np.zeros((NR, NC, 3)); inner = np.zeros((NR, NC, 3))
for c_ in range(NC):
    u = c_/(NC - 1); prof = []
    for t in np.linspace(0, 1, 60):
        tm = math.radians(4 + 58*t**1.1); th = tm + u*(2*math.pi - 2*tm); bk = .5 - .5*math.cos(th)                       # bk: 앞 0, 뒤 1
        zt = .698 + .022*bk; zh = .612 - .012*bk; z_ = zt + (zh - zt)*t; r_ = rad_(th, z_) + .0022 + .024*t**1.3 + .0032*t*t*math.sin(th*11); prof.append((r_*math.sin(th), -r_*math.cos(th), z_))
    prof = np.array(prof); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(prof, axis=0), axis=1))]
    outer[:, c_] = np.stack([np.interp(np.linspace(0, L[-1], NR), L, prof[:, i]) for i in range(3)], -1)
du = np.gradient(outer, axis=1); dv = np.gradient(outer, axis=0); n_ = np.cross(du, dv); n_ /= np.linalg.norm(n_, axis=-1, keepdims=True) + 1e-9
if (n_*(outer - np.array([0, 0, .62]))).sum(-1).mean() < 0: n_ = -n_
inner = outer - n_*.0026
def flat_uv(h):                                # 질감에서 그 색으로만 된 자리
    c_ = np.array([int(h[i:i+2], 16)/255 for i in (0, 2, 4)]); m_ = (np.abs(px - c_).max(-1) < .012).reshape(H//32, 32, H//32, 32).all((1, 3)); m_ &= np.roll(m_, 1, 0) & np.roll(m_, -1, 0) & np.roll(m_, 1, 1) & np.roll(m_, -1, 1); a_, b_ = np.argwhere(m_)[0]; return Vector(((b_ + .5)*32/H, (a_ + .5)*32/H))
UB, UR = flat_uv('2C2B2D'), flat_uv('CB3E3C')
bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); ul = bm.loops.layers.uv.active; dl = bm.verts.layers.deform.active; old = [bm.verts[i] for i in np.nonzero(cape)[0]]; bm.faces.ensure_lookup_table(); doom = [bm.faces[i] for i in doom]
bmesh.ops.delete(bm, geom=doom, context='FACES'); bmesh.ops.delete(bm, geom=[f_ for f_ in bm.faces if any(tuple(sorted((e.verts[0].index, e.verts[1].index))) in br for e in f_.edges)], context='FACES')
bmesh.ops.delete(bm, geom=[v for v in old if v.is_valid], context='VERTS'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
left = set(bm.verts)
while left:                                   # 떨어져 나온 작은 조각은 버린다 (버클 고리는 192점이라 남는다)
    st = [left.pop()]; c = []
    while st:
        v = st.pop(); c.append(v)
        for e in v.link_edges:
            o_ = e.other_vert(v)
            if o_ in left: left.discard(o_); st.append(o_)
    if len(c) < 60: bmesh.ops.delete(bm, geom=c, context='VERTS')
MM = {n: arm.pose.bones[n].matrix @ arm.data.bones[n].matrix_local.inverted() for n in ('mixamorig:LeftArm', 'mixamorig:RightArm', 'mixamorig:Spine2')}
def cv(p):                                    # 앉은 자세의 자리를 원래(T자세) 자리로 되돌려 넣는다
    p = Vector(p); t = min(max((abs(p.x) - .045)/.065, 0), 1); t = .55*t*t*(3 - 2*t); a_ = 'mixamorig:LeftArm' if p.x > 0 else 'mixamorig:RightArm'; M = MM['mixamorig:Spine2']*(1 - t) + MM[a_]*t
    v = bm.verts.new(M.inverted() @ p); v[dl][ix['mixamorig:Spine2']] = 1 - t
    if t > 0: v[dl][ix[a_]] = t
    return v
vo = [[cv(outer[i, j]) for j in range(NC)] for i in range(NR)]; vi = [[cv(inner[i, j]) for j in range(NC)] for i in range(NR)]; fs = []
def quad(a_, b_, c_, d_, u): f_ = bm.faces.new((a_, b_, c_, d_)); f_.smooth = True; fs.append(f_); [setattr(l[ul], 'uv', u) for l in f_.loops]
for i in range(NR - 1):
    for j in range(NC - 1): quad(vo[i][j], vo[i][j+1], vo[i+1][j+1], vo[i+1][j], UB); quad(vi[i][j], vi[i+1][j], vi[i+1][j+1], vi[i][j+1], UR)
    quad(vo[i][0], vo[i+1][0], vi[i+1][0], vi[i][0], UB); quad(vo[i][-1], vi[i][-1], vi[i+1][-1], vo[i+1][-1], UB)
for j in range(NC - 1): quad(vo[-1][j], vo[-1][j+1], vi[-1][j+1], vi[-1][j], UB); quad(vo[0][j], vi[0][j], vi[0][j+1], vo[0][j+1], UB)
c0 = fs[NC]; c0.normal_update(); capef = list(fs); fs = []
if c0.normal.dot(c0.calc_center_median() - Vector((0, 0, .60))) < 0: bmesh.ops.reverse_faces(bm, faces=capef)
# 새 귀: 뺨보다 뒤에 납작한 타원. 아래가 턱에 닿지 않는다
UE = flat_uv('F8CDB3'); EI = MH.inverted(); NA, NB = 18, 9
for k in (1, -1):
    C_ = Vector((k*.0505, EY, .7880)); tilt = Matrix.Rotation(k*math.radians(14), 3, 'Y'); rows = []; es = len(fs)
    for i in range(1, NB):
        f_ = math.pi*i/NB; row = []
        for j in range(NA):
            q_ = 2*math.pi*j/NA; e_ = Vector((.0165*math.sin(f_)*math.cos(q_)*(1 + .28*math.sin(q_)), -.0065*math.cos(f_), .0180*math.sin(f_)*math.sin(q_)*(1.0 if math.sin(q_) > 0 else .92))); v = bm.verts.new(EI @ (C_ + tilt @ e_)); v[dl][ix[hd]] = 1; row.append(v)
        rows.append(row)
    for a_, b_ in zip(rows, rows[1:]):
        for j in range(NA): quad(a_[j], a_[(j+1) % NA], b_[(j+1) % NA], b_[j], UE)
    for row, r_ in ((rows[0], 1), (rows[-1], -1)):
        f_ = bm.faces.new(row[::-r_]); f_.smooth = True; fs.append(f_); [setattr(l[ul], 'uv', UE) for l in f_.loops]
    fe = fs[es:]; bmesh.ops.recalc_face_normals(bm, faces=fe)
# 귀를 잘라 낸 구멍 뒤에 살색 속을 받친다
US = flat_uv('FDE0CF'); rows = []; es = len(fs)
for i in range(1, 12):
    f_ = math.pi*i/12; row = []
    for j in range(24): q_ = 2*math.pi*j/24; v = bm.verts.new(EI @ Vector((.0505*math.sin(f_)*math.cos(q_), -.028 + .044*math.sin(f_)*math.sin(q_), .803 + .055*math.cos(f_)))); v[dl][ix[hd]] = 1; row.append(v)
    rows.append(row)
for a_, b_ in zip(rows, rows[1:]):
    for j in range(24): quad(a_[j], a_[(j+1) % 24], b_[(j+1) % 24], b_[j], US)
bmesh.ops.recalc_face_normals(bm, faces=fs[es:]); o_ = fs[es]; o_.normal_update()
if o_.normal.dot(o_.calc_center_median() - EI @ Vector((0, -.028, .803))) < 0: bmesh.ops.reverse_faces(bm, faces=fs[es:])
# 뺨과 귀가 만나는 선, 귓바퀴 안쪽 선. 아주 가는 관이라 게임의 외곽선과 같은 굵기로 보인다
UI = flat_uv('1C130E')
def line_(pts):
    rows = []; es = len(fs)
    for i, p_ in enumerate(pts):
        d_ = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a_ = d_.cross(Vector((0, 1, 0))).normalized(); row = []
        for j in range(3): q_ = 2*math.pi*j/3; v = bm.verts.new(EI @ (p_ + .0003*(math.cos(q_)*a_ + math.sin(q_)*d_.cross(a_)))); v[dl][ix[hd]] = 1; row.append(v)
        rows.append(row)
    for a_, b_ in zip(rows, rows[1:]):
        for j in range(3): quad(a_[j], a_[(j+1) % 3], b_[(j+1) % 3], b_[j], UI)
    bmesh.ops.recalc_face_normals(bm, faces=fs[es:])
for k in (1, -1):
    line_([Vector((k*(np.interp(h, FZ, WANT) + .0002), EY - .0075, h)) for h in np.linspace(.779, .806, 7)])
    line_([Vector((k*(.0585 + .0040*math.sin(t*math.pi*.9) - .001*t), EY - .0056, .7965 - .0125*t)) for t in np.linspace(0, 1, 7)])
earf = fs; fs = []
# 망토가 붙어 있던 위팔은 소매 안쪽에 둥근 통을 넣어 구멍을 메운다. 영향값은 가장 가까운 소매 점에서
sl = np.nonzero(sleeve)[0]; NS = 16
for k in (1, -1):
    rows = []
    for xa in np.linspace(.062, .205, 9):
        ra = np.interp(xa, (.09, .12, .15), (.0215, .0193, .0187)) - .0006; ra *= puff(xa); zc = np.interp(xa, (.09, .12, .15, .20), (.690, .6873, .6843, .6835)); row = []
        for j in range(NS):
            q_ = 2*math.pi*j/NS; c_ = np.array([k*xa, -.0133 + ra*math.cos(q_), zc + ra*math.sin(q_)]); v = bm.verts.new(c_); w_ = W[sl[np.argmin(((co[sl] - c_)**2).sum(1))]]
            for g_ in np.nonzero(w_ > .002)[0]: v[dl][int(g_)] = float(w_[g_])
            row.append(v)
        rows.append(row)
    for a_, b_ in zip(rows, rows[1:]):
        for j in range(NS): c_ = (a_[j], a_[(j+1) % NS], b_[(j+1) % NS], b_[j]); quad(*(c_ if k < 0 else c_[::-1]), UB)
f_ = fs[0]; f_.normal_update(); m_ = f_.calc_center_median()
if f_.normal.dot(Vector((0, m_.y + .0133, m_.z - .69))) < 0: bmesh.ops.reverse_faces(bm, faces=fs)
fs += capef + earf
bmesh.ops.triangulate(bm, faces=fs); print('LOG tris', sum(len(f_.verts) - 2 for f_ in bm.faces), 'cape', (NR - 1)*(NC - 1)*4)
bm.to_mesh(me); bm.free(); me.update()
log = {'bones': len(arm.data.bones), 'hair': int(isH.sum()), 'none': int((W.sum(1) < .5).sum())}; print('LOG', log)
bpy.ops.wm.save_as_mainfile(filepath=ROOT + r'\마녀_뼈대.blend', compress=True)

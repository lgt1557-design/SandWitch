# 새 마녀(다시) 3: 얼굴 둘레를 귀·앞머리까지 함께 부드럽게 좁히고(자르지 않음) 머리를 1.08배 한 뒤 면을 줄이고, 구역·원래 자리·원본 색을 굽는다.
# 실행: blender -b <임시 폴더>/n2.blend -P n3_low.py -- <임시 폴더> [면 수 배율]  →  <임시 폴더>/n3.blend, b_*.npy
import bpy, bmesh, sys, time, math, numpy as np
A = sys.argv[sys.argv.index('--') + 1:]; OUT = A[0]; MUL = float(A[1]) if len(A) > 1 else 1; t0 = time.time(); SZ = 4096
HEAD = 1.08; TRI = {'head': 17500, 'neck': 5500, 'body': 3200, 'hand': 3000, 'below': 700}      # neck: 옷깃과 단추
hi = bpy.data.objects['Char_Witch_High']; me = hi.data; n = len(me.vertices); d = np.load(OUT + '/n1.npz'); F = np.load(OUT + '/cls.npy'); P = d['P'].astype(np.float64); E = d['E']; x, y, z = P.T; R = F.argmax(1)
s3 = lambda t: (lambda t: t*t*(3 - 2*t))(np.clip(t, 0, 1))
# 얼굴 반폭: 확정 그림에서 잰 값(앉은 자세, 머리 1.08배 기준)을 원본 높이로 옮긴 것
CH = .234; FZ = CH + (np.array([.7344, .7420, .7523, .7620, .7697, .7750, .8003, .8250]) - .7344)/HEAD; WANT = np.array([.006, .0185, .0335, .0415, .0455, .0480, .0528, .0540])/HEAD
sk = (R == 2) & (y < -.045); have = np.array([np.percentile(abs(x[sk & (abs(z - h) < .0025)]), 98) for h in FZ]); r = WANT/have; print('LOG z', FZ.round(3), 'have', have.round(4), 'ratio', r.round(3))
r[:2] = 1, (1 + r[2])/2; zz = np.r_[.195, .222, FZ[1:], .335, .372]; rr = np.r_[1, 1, r[1:], (r[-1] + 1)/2*.5 + r[-1]*.5, 1]
g = np.linspace(.15, .42, 400); rg = np.interp(g, zz, rr); k = np.exp(-.5*(np.arange(-30, 31)/9)**2); k /= k.sum(); rg = np.convolve(np.pad(rg, 30, mode='edge'), k, 'valid')
np.savez(OUT + '/warp.npz', g=g, rg=rg)
q = P.copy(); q[:, 0] = x*(1 - (1 - np.interp(z, g, rg))*(1 - s3((y - .035)/.075))*(1 - s3((abs(x) - .080)/.10)))
t = s3((z - .195)/.05); t[(abs(x) > .2) & (z < .24)] = 0; PV = np.array([0, 0, .225]); q = q + (PV + (q - PV)*HEAD - q)*t[:, None]; q[:, 2] += .497
me.vertices.foreach_set('co', q.astype(np.float32).ravel()); me.update()
def attr(nm, a): at = me.color_attributes.new(nm, 'FLOAT_COLOR', 'POINT'); at.data.foreach_set('color', a.astype(np.float32).ravel())
attr('a1', F[:, :4]); attr('a2', np.c_[F[:, 4:7], np.ones(n)]); 
def avg(v): deg = np.bincount(E.ravel(), minlength=n); return (np.bincount(E[:, 0], v[E[:, 1]], n) + np.bincount(E[:, 1], v[E[:, 0]], n))/deg
Av = np.stack([avg(P[:, i]) for i in range(3)], 1); co = ((Av - P)*d['N']).sum(1); co = .5*co + .5*avg(co); wide = co.copy()
for _ in range(12): wide = avg(wide)
attr('a4', np.c_[co*1000, wide*1000, np.zeros(n), np.ones(n)])
def only(*o_):
    for s in bpy.context.selected_objects: s.select_set(False)
    for o in o_: o.hide_render = False; o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = o_[-1]
lo = bpy.data.objects.new('Char_Witch', me.copy()); bpy.context.scene.collection.objects.link(lo); lm = lo.data
while lm.uv_layers: lm.uv_layers.remove(lm.uv_layers[0])
while lm.color_attributes: lm.color_attributes.remove(lm.color_attributes[0])
hand = lambda c: abs(c.x) > .33 and c.z > .52
where = lambda c: 'below' if c.z < .50 else 'hand' if hand(c) else 'neck' if .655 < c.z < .738 and abs(c.x) < .066 and c.y < -.012 else 'head' if c.z >= .70 and abs(c.x) < .22 else 'body'
def tri(k): return sum(len(p.vertices) - 2 for p in lm.polygons if where(p.center) == k)
only(lo)
for k, N_ in TRI.items():
    for _ in range(4):
        m = tri(k)
        if m <= N_*MUL*1.03: break
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT'); bpy.ops.object.mode_set(mode='OBJECT')
        for p in lm.polygons: p.select = where(p.center) == k
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.decimate(ratio=N_*MUL/m); bpy.ops.object.mode_set(mode='OBJECT')
print('LOG low', {k: tri(k) for k in TRI}, round(time.time() - t0)); bpy.ops.object.shade_smooth()
dt = lo.modifiers.new('n', 'DATA_TRANSFER'); dt.object = hi; dt.use_loop_data = True; dt.data_types_loops = {'CUSTOM_NORMAL'}; dt.loop_mapping = 'POLYINTERP_NEAREST'; bpy.ops.object.modifier_apply(modifier='n')
lm.uv_layers.new(name='UV'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.002); bpy.ops.object.mode_set(mode='OBJECT')
# 굽기
sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 1; sc.cycles.use_denoising = False; b = sc.render.bake; b.margin = 0
def mat(o): m = bpy.data.materials.new('b'); m.use_nodes = True; m.node_tree.nodes.clear(); e = m.node_tree.nodes.new('ShaderNodeEmission'); u = m.node_tree.nodes.new('ShaderNodeOutputMaterial'); m.node_tree.links.new(e.outputs[0], u.inputs[0]); o.data.materials.clear(); o.data.materials.append(m); return m.node_tree, e
src = bpy.data.images[0]; src.colorspace_settings.name = 'Non-Color'
nl, el = mat(lo); tc = nl.nodes.new('ShaderNodeTexImage'); nl.nodes.active = tc; nh, eh = mat(hi); ti = nh.nodes.new('ShaderNodeTexImage'); ti.image = src; uvn = nh.nodes.new('ShaderNodeUVMap'); uvn.uv_map = me.uv_layers[0].name; nh.links.new(uvn.outputs[0], ti.inputs[0]); av = nh.nodes.new('ShaderNodeVertexColor')
hi.select_set(True); b.use_selected_to_active = True; b.cage_extrusion = .004; b.max_ray_distance = .012
def bake(nm): i = bpy.data.images.new(nm, SZ, SZ, alpha=True, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; i.generated_color = (0, 0, 0, 0); tc.image = i; bpy.ops.object.bake(type='EMIT'); a = np.empty(SZ*SZ*4, np.float32); i.pixels.foreach_get(a); a = a.reshape(SZ, SZ, 4)[::-1]; np.save(f'{OUT}/b_{nm}.npy', a[..., :3].astype(np.float32)); bpy.data.images.remove(i); return a
nh.links.new(ti.outputs[0], eh.inputs[0]); M = {'col': bake('col')}
for nm in ('a1', 'a2', 'a4'): av.layer_name = nm; nh.links.new(av.outputs[0], eh.inputs[0]); M[nm] = bake(nm)
b.use_selected_to_active = False; hi.select_set(False); geo = nl.nodes.new('ShaderNodeNewGeometry'); nl.links.new(geo.outputs['Position'], el.inputs[0]); a = bake('ins')
nl.links.new(geo.outputs['Normal'], el.inputs[0]); an = bake('nor')
# 원본을 못 맞힌 점은 가장 가까운 원본 점에서 가져온다 (방향이 비슷한 점만)
from mathutils.kdtree import KDTree
ins = (a[..., :3] != 0).any(-1); mis = ins & (M['a1'][..., :3].sum(-1) + M['a1'][..., 3]*0 + M['a2'][..., :3].sum(-1) + M['a4'][..., :3].any(-1) == 0); iy, ix = np.nonzero(mis); print('LOG missed', round(mis.sum()/ins.sum(), 4), len(iy))
nn = np.empty(n*3, np.float32); me.vertices.foreach_get('normal', nn); nn = nn.reshape(-1, 3); kd = KDTree(n); [kd.insert(p, i) for i, p in enumerate(q.tolist())]; kd.balance()
g4 = (iy//4)*4096 + ix//4; u_, first, inv = np.unique(g4, return_index=True, return_inverse=True); pick = np.empty(len(u_), int)      # 4x4칸마다 한 번
for j, k in enumerate(first): w = an[iy[k], ix[k], :3]; c = kd.find_n(a[iy[k], ix[k], :3].tolist(), 8); pick[j] = max(c, key=lambda t: float(nn[t[1]] @ w) - t[2]*60)[1]
vi = pick[inv]; uvv = np.zeros((n, 2)); L_ = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', L_); uu = np.empty(len(me.loops)*2, np.float32); me.uv_layers[0].data.foreach_get('uv', uu); uvv[L_] = uu.reshape(-1, 2)
sp = np.empty(src.size[0]*src.size[1]*4, np.float32); src.pixels.foreach_get(sp); sp = sp.reshape(src.size[1], src.size[0], 4); cv_ = sp[(uvv[:, 1]*src.size[1]).astype(int) % src.size[1], (uvv[:, 0]*src.size[0]).astype(int) % src.size[0], :3]
for nm, val in (('col', cv_), ('a1', F[:, :3]), ('a2', F[:, 4:7]), ('a4', np.c_[co*1000, wide*1000, np.zeros(n)])): M[nm][iy, ix, :3] = val[vi]; np.save(f'{OUT}/b_{nm}.npy', M[nm][..., :3])
np.save(OUT + '/b_a1.npy', M['a1'][..., :3])
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/n3.blend'); print('LOG sec', round(time.time() - t0))

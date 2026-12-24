# 새 마녀 3: 구운 색을 확정 색 여섯 가지로 정리하고 펜 선을 넣는다. 실행: blender -b witch_m1.blend -P m3_paint.py -- <임시 폴더> [2: 절반 크기로 빨리 보기]
# 결과: Docs/Art/모델/질감/T_Witch_Color.png, Docs/Art/모델/마녀.blend
import bpy, sys, os, time, numpy as np
from mathutils.kdtree import KDTree
A = sys.argv[sys.argv.index('--')+1:]; OUT = A[0]; Q = int(A[1]) if len(A) > 1 else 1; ROOT = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"; t0 = time.time()
C, P, N = (np.load(f'{OUT}/{n}.npy', mmap_mode='r')[::Q, ::Q].copy() for n in ('col', 'pos', 'nor')); ins = (P[..., :3] != 0).any(-1); H, W = ins.shape; c = C[..., :3]
hit = ins & (c.sum(-1) > .01); print('LOG inside', ins.mean(), 'missed', 1 - hit.sum()/ins.sum())
for _ in range(12):                           # 원본을 못 맞힌 점은 옆 점의 색으로
    for ax, s_ in ((0, 1), (0, -1), (1, 1), (1, -1)): q_ = np.roll(hit, s_, ax) & ins & ~hit; c[q_] = np.roll(c, s_, ax)[q_]; hit |= q_
hx = lambda s: np.array([int(s[i:i+2], 16) for i in (0, 2, 4)], np.float32) / 255
# 밑색, 그늘 (확정 그림에서 잰 값)
BLACK, HAIR, SKIN, RED, CREAM, GOLD = range(6)
BASE = np.stack([hx(x) for x in ('2C2B2D', 'F8DA9E', 'FDE0CF', 'CB3E3C', 'FCECD8', 'E8B53C')]); SHADE = np.stack([hx(x) for x in ('222123', 'DFBD83', 'F3BE9C', 'A32F31', 'E3CDB4', 'B9832A')]); INK = hx('1C130E')
def wide(a, s, f=8):                          # 넓게 흐리기는 1/8 크기에서 (빠르게)
    return np.repeat(np.repeat(blur(a.reshape(H//f, f, W//f, f).mean((1, 3)), s/f), f, 0), f, 1)
def blur(a, s):                               # 흐리기 (안쪽 점만)
    r = int(2.5*s) + 1; k = np.exp(-.5*(np.arange(-r, r+1)/s)**2); k /= k.sum()
    for ax in (0, 1):
        o = np.zeros_like(a)
        for i, q in zip(range(-r, r+1), k): o += q*np.roll(a, i, ax)
        a = o
    return a
r, g, b = c[..., 0], c[..., 1], c[..., 2]; mx, mn = c.max(-1), c.min(-1); sat = (mx - mn)/np.maximum(mx, .02); hue = (g - b)/np.maximum(mx - mn, .02)      # hue: 0 빨강, .4 살색, .7~ 금발
x, y, z = P[..., 0], P[..., 1], P[..., 2]; ny = N[..., 1]
K = np.full((H, W), SKIN, np.int8)
K[(sat > .30) & (hue > .60)] = HAIR; K[(sat < .30) & (hue > .60)] = CREAM; K[(sat > .55) & (hue < .35)] = RED; K[mx < .36] = BLACK; K[(mx < .62) & (sat < .3)] = BLACK
# 자리로 바로잡기: 같은 색이라도 있을 수 있는 자리가 정해져 있다
collar = (z > .655) & (z < .735) & (abs(x) < .062) & (y < -.012); cuff = (abs(x) > .320) & (abs(x) < .3415); hand = abs(x) >= .3415; leg = z < .20
hz = (z > .690) & (abs(x) < .2) & ~collar
K[(K == CREAM) & ~(collar | cuff)] = SKIN; K[(K == CREAM) & hz] = HAIR; K[hand & (K != BLACK)] = SKIN; K[cuff & (K != BLACK)] = CREAM; K[collar & (K == HAIR) & (sat < .42)] = CREAM
K[(K == HAIR) & (z < .62)] = SKIN; K[hz & (K == SKIN) & (y > .004) & (abs(x) < .30)] = HAIR                                                                 # 뒷머리의 살색 얼룩
K[hz & (K == SKIN) & (hue > .50) & (sat > .27)] = HAIR; K[(z > .895) & np.isin(K, (HAIR, SKIN, CREAM))] = RED        # 살색은 hue .32~.42, 머리의 얼룩은 .52~.6. 모자 띠의 밝은 점
K[hz & (K == SKIN) & (abs(x) > .072) & (abs(x) < .30) & (z < .748)] = HAIR
K[(z > .215) & (z < .70) & ~collar & (abs(x) < .315) & ((z < .655) | (abs(x) > .125)) & np.isin(K, (HAIR, SKIN, CREAM))] = BLACK; K[(z > .975)] = BLACK      # 옷과 모자 끝에 낀 밝은 점
cape = (z > .50) & (z < .74) & (abs(x) < .24) & (y > .0)
K[cape & (K == RED) & (ny > 0)] = BLACK; K[cape & (z < .685) & np.isin(K, (HAIR, SKIN, CREAM))] = BLACK      # 망토 겉은 검정, 안쪽만 붉게
K[(K == RED) & (z > .85) & (abs(x) < .045) & (y < -.108) & (N[..., 2] > .3)] = BLACK      # 챙 윗면에 남은 붉은 점
arm = ((y + .0133)**2 + (z - .688)**2)**.5; rad = np.interp(abs(x), (.09, .12, .15), (.0215, .0193, .0187))       # 소매는 이 통, 망토는 그 바깥의 천
K[(abs(x) > .07) & (abs(x) < .20) & (arm < rad + .0075) & (K == HAIR)] = BLACK; K[(abs(x) > .07) & (abs(x) < .32) & (arm < rad + .002) & (K == RED)] = BLACK      # 머리카락 아래 망토에 묻은 금색
btn = (abs(x - .001) < .014) & (z > .679) & (z < .703) & (y < -.045) & (K != BLACK) & (sat > .35); K[btn] = GOLD
ringc = np.array([-.0015, 0, .497 + .225 + (.4015 - .225)*1.17]); K[(((x - ringc[0])**2 + (z - ringc[2])**2)**.5 < .0262) & (((x - ringc[0])**2 + (z - ringc[2])**2)**.5 > .0128) & (y < -.082) & (hue > .5) & (sat > .5)] = GOLD
print('LOG class', np.bincount(K[ins], minlength=6) / ins.sum(), round(time.time() - t0))
# 경계를 고르게
w = ins.astype(np.float32); sc_ = np.stack([blur(w*(K == k), 4/Q) for k in range(6)], -1); K2 = np.argmax(sc_, -1).astype(np.int8)
s3 = np.stack([wide(w*(K == k), 14/Q, 2) for k in (BLACK, SKIN, CREAM)], -1); cz = collar & np.isin(K2, (BLACK, SKIN, CREAM)); K2[cz] = np.array([BLACK, SKIN, CREAM], np.int8)[np.argmax(s3, -1)][cz]     # 옷깃은 원본 색이 번져 있어 더 고르게
K = np.where(ins, K2, -1).astype(np.int8)
# 원본의 어두운 골을 그늘 한 단과 펜 선으로 (둘레 밝기보다 얼마나 어두운가)
lum = c.mean(-1); D = np.ones((H, W), np.float32)
for k in range(5):
    m = (K == k) & ins; s1 = wide(np.where(m, lum, 0), 26/Q)/np.maximum(wide(m.astype(np.float32), 26/Q), 1e-3); s2 = blur(np.where(m, lum, 0), 1.5/Q)/np.maximum(blur(m.astype(np.float32), 1.5/Q), 1e-3); D[m] = (s2/np.maximum(s1, .02))[m]
o = np.zeros((H, W, 3), np.float32); kk = np.clip(K, 0, 5); o[:] = BASE[kk]
lim = np.array([.90, .925, .93, .86, .93, 0], np.float32)[kk]; t = np.clip((lim + .015 - D)/.03, 0, 1)[..., None]
face = (abs(x) < .075) & (y < -.045) & (z > .70) & (z < .90) & (K == SKIN); face |= (abs(x + .028) < .022) & (z > .945) & (z < .985) & (y < 0) & (K == BLACK); t[face] = 0      # 모자 앞의 작은 자국, 얼굴은 표정을 얹을 자리라 깨끗하게
o = o*(1 - t) + SHADE[kk]*t
ll = np.array([.72, .74, .74, .62, .80, 0], np.float32)[kk]; t = np.clip((ll + .02 - D)/.04, 0, 1)[..., None]; t[face] = 0; o = o*(1 - t) + INK*t
# 원본의 귀는 m4에서 없애고 새로 단다. 그 자리는 깨끗한 살색으로
near_ = (K == SKIN) & (abs(x) > .045) & (abs(x) < .13) & (z > .735) & (z < .87) & (y > -.10); o[near_] = BASE[SKIN]
# 색이 만나는 자리의 선: 경계점들과의 3차원 거리로 그려 UV가 갈라진 곳에서도 이어진다
e = np.zeros((H, W), bool)
for ax in (0, 1):
    q = np.roll(K, 1, ax); pq = np.roll(P[..., :3], 1, ax); e |= ins & np.roll(ins, 1, ax) & (q != K) & (np.abs(pq - P[..., :3]).max(-1) < .002)
pts = P[..., :3][e]; pts = pts[np.unique((pts/.0005).round().astype(np.int32), axis=0, return_index=True)[1]]
kd = KDTree(len(pts)); [kd.insert(p, i) for i, p in enumerate(pts.tolist())]; kd.balance(); LW = .0008; ST = 8
gy, gx = np.mgrid[0:H:ST, 0:W:ST]; cell = np.zeros((H//ST, W//ST), bool); bi = ins.reshape(H//ST, ST, W//ST, ST).any((1, 3))
px = np.where(ins[..., None], P[..., :3], 0).reshape(H//ST, ST, W//ST, ST, 3).sum((1, 3))/np.maximum(ins.reshape(H//ST, ST, W//ST, ST).sum((1, 3)), 1)[..., None]
iy, ix = np.nonzero(bi); d = np.array([kd.find(p)[2] for p in px[iy, ix].tolist()]); near = np.zeros_like(bi); near[iy[d < .0035], ix[d < .0035]] = True
near = np.repeat(np.repeat(near, ST, 0), ST, 1) & ins; iy, ix = np.nonzero(near); print('LOG line points', len(pts), 'pixels', len(iy), round(time.time() - t0))
d = np.array([kd.find(p)[2] for p in P[iy, ix, :3].tolist()], np.float32); t = np.clip((LW + .00015 - d)/.0003, 0, 1)[:, None]; o[iy, ix] = o[iy, ix]*(1 - t) + INK*t
# UV 바깥으로 번지게
done = ins.copy()
for _ in range(14):
    for ax, s in ((0, 1), (0, -1), (1, 1), (1, -1)): q = np.roll(done, s, ax) & ~done; o[q] = np.roll(o, s, ax)[q]; done |= q
o[~done] = BASE[0]
eb = np.argwhere(~done.reshape(H//128, 128, W//128, 128).any((1, 3)))*128      # 빈자리 두 곳에 새 귀의 색(F8CDB3)과 선 색을 칠해 둔다
for (r_, c_), v_ in zip(eb, (.45*BASE[SKIN] + .55*SHADE[SKIN], INK)): o[r_:r_+128, c_:c_+128] = v_
im = bpy.data.images.new('T_Witch_Color', W, H, alpha=False); a = np.ones((H, W, 4), np.float32); a[..., :3] = o; im.pixels.foreach_set(a[::-1].ravel()); im.filepath_raw = os.path.join(ROOT, '질감', 'T_Witch_Color.png'); im.file_format = 'PNG'; im.save()
lo = bpy.data.objects['Char_Witch']; m = bpy.data.materials.new('M_Witch'); m.use_nodes = True; tc = m.node_tree.nodes.new('ShaderNodeTexImage'); tc.image = im; m.node_tree.links.new(tc.outputs[0], m.node_tree.nodes['Principled BSDF'].inputs['Base Color']); lo.data.materials.clear(); lo.data.materials.append(m)
bpy.data.objects.remove(bpy.data.objects['Char_Witch_High']); lo.hide_render = False; bpy.ops.outliner.orphans_purge(do_recursive=True)
im.pack(); bpy.ops.wm.save_as_mainfile(filepath=ROOT + r'\마녀.blend', compress=True); print('LOG paint', round(time.time() - t0))

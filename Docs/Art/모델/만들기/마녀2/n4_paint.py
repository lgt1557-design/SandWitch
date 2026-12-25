# 새 마녀(다시) 4: 색 구역을 확정 색으로 칠하고, 구역이 만나는 곳과 깊은 골에 펜 선을 넣는다. 옷깃과 단추는 정면에서 잰 윤곽을 쓴다.
# 실행: blender -b <임시 폴더>/n3.blend -P n4_paint.py -- <임시 폴더> [2: 절반 크기로 빨리]  →  질감/T_Witch_Color.png, 마녀.blend
import bpy, sys, os, time, numpy as np
from mathutils.kdtree import KDTree
A = sys.argv[sys.argv.index('--') + 1:]; OUT = A[0]; Q = int(A[1]) if len(A) > 1 else 1; ROOT = r"C:\SandWitch\SandWitch_Unity\Docs\Art\모델"; t0 = time.time()
ld = lambda k: np.load(f'{OUT}/b_{k}.npy', mmap_mode='r')[::Q, ::Q].copy()
pos = ld('ins'); ins = (pos != 0).any(-1); H, W = ins.shape; a1, a2, a4, col = (ld(k) for k in ('a1', 'a2', 'a4', 'col'))
# 원래 자리(원본 좌표): n3의 변형을 거꾸로 풀어서 얻는다. 줄인 모델의 표면이라 매끈하다
w_ = np.load(OUT + '/warp.npz'); s3 = lambda t: (lambda t: t*t*(3 - 2*t))(np.clip(t, 0, 1)); T = pos[ins].astype(np.float64); p = T - [0, 0, .497]; PV = np.array([0, 0, .225])
for _ in range(14):
    x_, y_, z_ = p.T; q = p.copy(); q[:, 0] = x_*(1 - (1 - np.interp(z_, w_['g'], w_['rg']))*(1 - s3((y_ - .035)/.075))*(1 - s3((abs(x_) - .080)/.10))); t = s3((z_ - .195)/.05); t[(abs(x_) > .2) & (z_ < .24)] = 0; q = q + (PV + (q - PV)*1.08 - q)*t[:, None]; q[:, 2] += .497; p = p - .85*(q - T)
print('LOG inverse', np.abs(q - T).max().round(6)); raw = np.zeros_like(pos); raw[ins] = p
hx = lambda s: np.array([int(s[i:i+2], 16) for i in (0, 2, 4)], np.float32)/255
BLACK, HAIR, SKIN, RED, CREAM, GOLD, EAR = range(7)
BASE = np.stack([hx(v) for v in ('2C2B2D', 'F8DA9E', 'FDE0CF', 'CB3E3C', 'FCECD8', 'E8B53C', 'F9CFB6')]); SHADE = np.stack([hx(v) for v in ('222123', 'E6C485', 'F3BE9C', 'A32F31', 'E3CDB4', 'B9832A', 'EDB192')]); INK = hx('1C130E')
FF = np.concatenate([a1, 1 - a1.sum(-1, keepdims=True) - a2.sum(-1, keepdims=True), a2], -1); K = FF.argmax(-1).astype(np.int8); del FF, a1, a2
x, y, z = raw[..., 0], raw[..., 1], raw[..., 2]; ax_ = abs(x)
# 옷깃·단추·목: 원본을 정면에서 1/10000 단위로 재어 그린 윤곽
u, v = x*1e4 + 650, 400 - (z - .205)*1e4
def poly(pts):
    p = np.array(pts, float); r = np.zeros(u.shape, bool)
    for (a, b), (c, d) in zip(p, np.roll(p, -1, 0)):
        m = (b > v) != (d > v); r ^= m & (u < (c - a)*(v - b)/((d - b) if d != b else 1e-9) + a)
    return r
zone = (u > 205) & (u < 1090) & (v > 60) & (v < 512) & (y < -.012)
CL = poly([(424, 40), (330, 60), (300, 95), (213, 205), (245, 290), (290, 380), (345, 455), (366, 494), (378, 503), (396, 499), (440, 452), (582, 326), (578, 314), (500, 270), (424, 200)]); CR = poly([(870, 40), (965, 60), (1000, 95), (1084, 200), (1042, 300), (1020, 350), (965, 430), (925, 494), (908, 503), (893, 499), (850, 442), (713, 324), (718, 312), (800, 264), (870, 200)])
V = poly([(424, 0), (424, 200), (500, 270), (580, 322), (612, 362), (646, 428), (680, 360), (716, 320), (800, 264), (870, 200), (870, 0)])
K[zone & np.isin(K, (CREAM, SKIN, HAIR)) & (ax_ < .05)] = BLACK; K[zone & (K == CREAM)] = BLACK; K[zone & V] = SKIN; K[zone & (CL | CR)] = CREAM
lit = (z > .234) & (ax_ < .06) & (y < -.05); K[lit & (K == CREAM)] = SKIN      # 턱
bt = (((u - 650)/80)**2 + ((v - 512)/70)**2 < 1) & (y < -.045); K[bt] = GOLD; K[~bt & (K == GOLD) & (z < .30)] = BLACK
K[(K == SKIN) & (z > .165) & (z < .345) & (y > -.022) & (ax_ > .0245) & (ax_ < .3)] = HAIR
# 앞머리 뒷면: 얼굴 표면보다 앞에 떠 있는 살색은 머리카락이다. 얼굴 표면 = 그 자리에서 앞을 보는 면 가운데 가장 뒤
ny = ld('nor')[..., 1]; fz = ins & (z > .290) & (z < .374) & (ax_ < .046) & (y < -.02); gi = lambda m: (((x[m] + .066)/.004).astype(int), ((z[m] - .26)/.004).astype(int)); G = np.full((34, 32), -9.); m = fz & (ny < -.3); np.maximum.at(G, gi(m), y[m])
m = fz & (K == SKIN); K[m] = np.where((y[m] < G[gi(m)] - .0045 - .3*np.clip(ax_[m] - .022, 0, 1)) | (ny[m] > .25), HAIR, SKIN)
K[(z > -.27) & (z < .150) & (ax_ < .31) & np.isin(K, (HAIR, SKIN, CREAM, GOLD))] = BLACK; m = (z > .372) & np.isin(K, (HAIR, SKIN, CREAM, EAR)); K[m] = np.where(ld('nor')[..., 2][m] < -.2, RED, BLACK); K[(K == RED) & (z > .165) & (z < .25)] = BLACK; K[(z > .216) & (z < .236) & (ax_ < .0245) & (y > -.05) & (y < .012) & np.isin(K, (HAIR, BLACK, EAR))] = SKIN      # 목 뒤 안쪽 머리카락
rg = ((x + .0015)**2 + (z - .4015)**2)**.5; K[(K == GOLD) & (z > .3) & (rg > .0222)] = RED
arm = ((y + .0133)**2 + (z - .191)**2)**.5; rad = np.interp(ax_, (.09, .12, .15), (.0215, .0193, .0187)); K[(ax_ > .07) & (ax_ < .32) & (arm < rad + .002) & np.isin(K, (RED, HAIR))] = BLACK      # 소매에 묻은 색
# 귀와 뺨이 만나는 선
el = .0562 + (z - .280)*.09; e_ = np.isin(K, (SKIN, EAR)) & (z > .258) & (z < .335) & (ax_ > .045); K[e_] = np.where((ax_ > el) & (z > .270), EAR, SKIN)[e_]
K = np.where(ins, K, -1).astype(np.int8)
def blur(a, s):
    r = int(2.5*s) + 1; k = np.exp(-.5*(np.arange(-r, r+1)/s)**2); k /= k.sum()
    for ax in (0, 1):
        o_ = np.zeros_like(a)
        for i, q in zip(range(-r, r+1), k): o_ += q*np.roll(a, i, ax)
        a = o_
    return a
kk = np.clip(K, 0, 6); o = BASE[kk].astype(np.float32)
# 그늘 한 단: 원본에 그려진 명암을 넓게 본 것. 머리카락에만
lum = col.mean(-1); hm = (K == HAIR); f = 4
def small(a): return a.reshape(H//f, f, W//f, f).mean((1, 3))
def norm(s): m = small(hm.astype(np.float32)); r = blur(small(np.where(hm, lum, 0)), s)/np.maximum(blur(m, s), 1e-3); return np.repeat(np.repeat(r, f, 0), f, 1)
s2 = norm(1.6/Q*1.5); lim = np.median(lum[hm])*.90; t = np.clip((lim + .012 - s2)/.024, 0, 1)*hm; o = o*(1 - t[..., None]) + SHADE[kk]*t[..., None]
# 깊은 골: 펜 선 (얼굴은 표정을 얹을 자리라 비운다)
cv = blur(a4[..., 0], 1.6/Q); th = np.array([.50, .44, 9, 9, .6, 9, .34], np.float32)[kk]; t = np.clip((cv - th)/.10, 0, 1)*ins; t[(K == BLACK) & (z > .345) & (z < .43) & (y < -.05)] = 0; o = o*(1 - t[..., None]) + INK*t[..., None]
# 구역이 만나는 선: 3차원 거리로 그려 UV가 갈라진 곳에서도 이어진다
e = np.zeros((H, W), bool)
for ax in (0, 1): q = np.roll(K, 1, ax); e |= ins & np.roll(ins, 1, ax) & (q != K) & (np.abs(np.roll(raw, 1, ax) - raw).max(-1) < .002)
pts = raw[e]; pts = pts[np.unique((pts/.0005).round().astype(np.int32), axis=0, return_index=True)[1]]; kd = KDTree(len(pts)); [kd.insert(p, i) for i, p in enumerate(pts.tolist())]; kd.balance(); LW = .00075; ST = 8
bi = ins.reshape(H//ST, ST, W//ST, ST); cn = bi.sum((1, 3)); px = np.where(ins[..., None], raw, 0).reshape(H//ST, ST, W//ST, ST, 3).sum((1, 3))/np.maximum(cn, 1)[..., None]; iy, ix = np.nonzero(cn); d = np.array([kd.find(p)[2] for p in px[iy, ix].tolist()]); nr = np.zeros(cn.shape, bool); nr[iy[d < .0035], ix[d < .0035]] = True
nr = np.repeat(np.repeat(nr, ST, 0), ST, 1) & ins; iy, ix = np.nonzero(nr); d = np.array([kd.find(p)[2] for p in raw[iy, ix].tolist()], np.float32); t = np.clip((LW + .00015 - d)/.0003, 0, 1)[:, None]; o[iy, ix] = o[iy, ix]*(1 - t) + INK*t
print('LOG line', len(pts), len(iy), np.bincount(K[ins], minlength=7), round(time.time() - t0))
done = ins.copy()
for _ in range(14):
    for ax, s_ in ((0, 1), (0, -1), (1, 1), (1, -1)): q = np.roll(done, s_, ax) & ~done; o[q] = np.roll(o, s_, ax)[q]; done |= q
o[~done] = BASE[0]
im = bpy.data.images.new('T_Witch_Color', W, H, alpha=False); a = np.ones((H, W, 4), np.float32); a[..., :3] = o; im.pixels.foreach_set(a[::-1].ravel()); im.filepath_raw = os.path.join(ROOT, '질감', 'T_Witch_Color.png'); im.file_format = 'PNG'; im.save()
lo = bpy.data.objects['Char_Witch']; m = bpy.data.materials.new('M_Witch'); m.use_nodes = True; tc = m.node_tree.nodes.new('ShaderNodeTexImage'); tc.image = im; m.node_tree.links.new(tc.outputs[0], m.node_tree.nodes['Principled BSDF'].inputs['Base Color']); lo.data.materials.clear(); lo.data.materials.append(m)
bpy.data.objects.remove(bpy.data.objects['Char_Witch_High']); lo.hide_render = False; bpy.ops.outliner.orphans_purge(do_recursive=True)
im.pack(); bpy.ops.wm.save_as_mainfile(filepath=ROOT + r'\마녀.blend', compress=True); print('LOG paint', round(time.time() - t0))

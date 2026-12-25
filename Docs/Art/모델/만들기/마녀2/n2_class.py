# 새 마녀(다시) 2: 색이 확실한 곳에서 시작해 모서리(골)를 만날 때까지 넓혀 색 구역을 나눈다. 번진 색은 무시된다.
# 실행: blender -b <임시 폴더>/n1_raw.blend -P n2_class.py -- <임시 폴더>
import bpy, sys, time, heapq, numpy as np
OUT = sys.argv[-1]; t0 = time.time(); d = np.load(OUT + '/n1.npz'); P, N, c, E, ang, ln, K = (d[k] for k in ('P', 'N', 'c', 'E', 'ang', 'ln', 'K')); n = len(P); x, y, z = P.T
BLACK, HAIR, SKIN, RED, CREAM, GOLD, EAR = range(7)
mx, mn = c.max(1), c.min(1); sat = (mx - mn)/np.maximum(mx, .02); hue = (c[:, 1] - c[:, 2])/np.maximum(mx - mn, .02)
ok = np.ones(n, bool)
for _ in range(2):                            # 둘레까지 같은 색인 점만 확실하다고 본다
    m = K[E[:, 0]] != K[E[:, 1]] if _ == 0 else ~ok[E[:, 0]] | ~ok[E[:, 1]]; ok[E[m].ravel()] = False
ax = abs(x); hat = z > .352; band = (z > .345) & (z < .425); collar = (z > .155) & (z < .245) & (ax < .062) & (y < .02)
L = np.where(ok, K, -1)
L[hat & np.isin(L, (HAIR, SKIN, CREAM))] = -1
L[(L == CREAM) & ~(collar | ((ax > .320) & (ax < .3415)))] = -1
L[(ax >= .345) & (L != BLACK)] = SKIN; L[(L == HAIR) & (z < .12)] = -1; L[(L == SKIN) & (z > .125) & (z < .245) & (ax > .05) & (ax < .33)] = -1
L[(L == HAIR) & collar] = -1; L[(L == SKIN) & collar & (z < .20) & (ax > .02)] = -1; L[(L == SKIN) & (sat < .17)] = -1
L[(L == RED) & (z > .10) & (z < .25) & (y < -.03)] = -1
btn = ((x - .0005)**2 + (z - .1905)**2)**.5; L[(btn < .0055) & (y < -.05)] = GOLD
rg = ((x + .0015)**2 + (z - .4015)**2)**.5; ring = (rg > .0125) & (rg < .0215) & (y < -.08) & (hue > .5) & (sat > .5); L[ring] = GOLD
L[(L == SKIN) & (ax > .0600) & (ax < .10) & (z > .262) & (z < .325)] = EAR; L[(L == SKIN) & (ax > .052) & (ax <= .0600) & (z > .262) & (z < .325) & (y > -.06)] = -1
L[(L == SKIN) & (z > .125) & (z < .262) & (ax > .049) & (ax < .33)] = -1; L[(L == SKIN) & (z > .2) & (z < .34) & (y > .012)] = -1; L[(L == SKIN) & (z > .2) & (z < .2745) & (ax > .0515) & (y > -.035)] = -1; m = (L == SKIN) & (z > .285) & (z < .352) & (ax < .036) & (abs(N[:, 0]) > .5); L[m] = HAIR; L[(L == SKIN) & (btn < .016) & (y < -.045)] = -1
L[(btn > .0098) & (btn < .02) & (z < .188) & (y < -.05) & (mx < .5)] = BLACK
def biggest(cl, sel, minn):                    # 작은 씨앗 덩어리는 믿지 않는다
    m = (L == cl) & sel; lab = np.where(m, np.arange(n), -1); e = E[m[E[:, 0]] & m[E[:, 1]]]
    while True:
        o = lab.copy(); np.maximum.at(lab, e[:, 0], lab[e[:, 1]]); np.maximum.at(lab, e[:, 1], lab[e[:, 0]])
        q = lab >= 0; lab[q] = lab[lab[q]]
        if (o == lab).all(): break
    u, k = np.unique(lab[m], return_counts=True); bad = u[k < (minn or k.max())]; L[m & np.isin(lab, bad)] = -1
biggest(EAR, x > 0, 0); biggest(EAR, x < 0, 0)
for k in (BLACK, HAIR, SKIN, RED, CREAM): biggest(k, z > -.3, 60)
# 점마다 얼마나 오목한가: 둘레 점들의 평균이 겉면 방향으로 튀어나와 있으면 골이다
deg = np.bincount(E.ravel(), minlength=n)
def avg(v): return (np.bincount(E[:, 0], v[E[:, 1]], n) + np.bincount(E[:, 1], v[E[:, 0]], n))/deg
A = np.stack([avg(P[:, i]) for i in range(3)], 1); conc = ((A - P)*N).sum(1)/np.maximum(avg(np.linalg.norm(P - A, axis=1)) + .0004, 1e-5); conc = np.clip(.5*conc + .5*avg(conc), -1, 1)
print('LOG conc', np.percentile(conc, [1, 5, 50, 95, 99]).round(2))
# 넓히기: 모서리를 넘을수록 비싸다 (안으로 꺾인 골이 가장 비싸다)
ce = (conc[E[:, 0]] + conc[E[:, 1]])/2; cost = ln*(1 + 150*np.clip(ce - .08, 0, 1) + 25*np.clip(-ce - .2, 0, 1) + 40*np.clip(np.abs(ang) - .4, 0, 1))
order = np.argsort(np.r_[E[:, 0], E[:, 1]], kind='stable'); dst = np.r_[E[:, 1], E[:, 0]][order].tolist(); cs = np.r_[cost, cost][order].tolist(); st = np.searchsorted(np.r_[E[:, 0], E[:, 1]][order], np.arange(n + 1)).tolist()
R = L.tolist(); D = [0. if v >= 0 else 1e9 for v in R]; h = [(0., i) for i in range(n) if R[i] >= 0]
while h:
    a, i = heapq.heappop(h)
    if a > D[i]: continue
    for k in range(st[i], st[i + 1]):
        j = dst[k]; q = a + cs[k]
        if q < D[j]: D[j] = q; R[j] = R[i]; heapq.heappush(h, (q, j))
R = np.array(R)
# 고르기: 평평한 곳에서는 이웃과 색을 맞추고, 골에서는 맞추지 않는다 → 경계가 골에 가서 멈춘다
F0 = np.eye(7)[R]; F = F0.copy(); w = 1/(1 + 60*np.clip(ce - .05, 0, 1) + 15*np.clip(-ce - .2, 0, 1) + 15*np.clip(np.abs(ang) - .4, 0, 1)); ws = np.bincount(E[:, 0], w, n) + np.bincount(E[:, 1], w, n)
for it in range(40):
    G = np.stack([np.bincount(E[:, 0], w*F[E[:, 1], k], n) + np.bincount(E[:, 1], w*F[E[:, 0], k], n) for k in range(7)], 1)/ws[:, None]; F = .04*F0 + .96*G
    if it % 8 == 7: F = np.eye(7)[F.argmax(1)]
R = F.argmax(1); L = R.copy()
for k in range(7): biggest(k, z > -9, 150)      # 외딴 작은 조각은 둘레의 색으로
for _ in range(200):
    if (L >= 0).all(): break
    for a, b in ((0, 1), (1, 0)): m = (L[E[:, a]] < 0) & (L[E[:, b]] >= 0); L[E[m, a]] = L[E[m, b]]
print('LOG small', int((L != R).sum())); F = np.eye(7)[L]
for _ in range(3): F = .5*F + .5*np.stack([avg(F[:, k]) for k in range(7)], 1)
F = F.astype(np.float32)
np.save(OUT + '/cls.npy', F); R = F.argmax(1); print('LOG seeds', (L >= 0).mean().round(3), np.bincount(R), round(time.time() - t0))
me = bpy.data.objects['Char_Witch_High'].data; at = me.color_attributes.new('cls', 'FLOAT_COLOR', 'POINT'); me.color_attributes.active_color = at
pal = np.array([[.05, .05, .06], [.9, .65, .3], [1, .75, .62], [.6, .05, .05], [1, .95, .85], [.9, .5, .02], [.2, .5, .9]]); at.data.foreach_set('color', np.c_[pal[R], np.ones(n)].astype(np.float32).ravel())
bpy.ops.wm.save_as_mainfile(filepath=OUT + '/n2.blend')

# 가게의 색 그림을 아트 가이드 1.1절대로 다시 그린다: 단색 바탕 + 선 옆 그늘 한 단 + 끝이 가는 검은 펜 선. 모양과 UV는 그대로 쓴다.
# 판자·돌·기둥 하나하나(이어진 면 덩어리)를 찾아, 그 물건의 긴 쪽을 결로 삼아 미터 단위로 선을 긋는다. 그래서 어느 그림에서나 선 굵기가 같다.
import bpy, math, os
import numpy as np
INK = np.array([0x1C, 0x13, 0x0E]) / 255
hexa = lambda h: np.array([int(h[k:k+2], 16) for k in (0, 2, 4)]) / 255

def parts_of(me):
    p = list(range(len(me.vertices)))
    def f(i):
        while p[i] != i: p[i] = p[p[i]]; i = p[i]
        return i
    for e in me.edges:
        a, b = f(e.vertices[0]), f(e.vertices[1])
        if a != b: p[a] = b
    return np.unique([f(i) for i in range(len(p))], return_inverse=True)[1]

def raster(me, co, size):
    '''그림의 점마다 어느 삼각형인지와 그 자리의 3D 위치'''
    me.calc_loop_triangles(); T = me.loop_triangles
    L = np.array([t.loops[:] for t in T]); V = np.array([t.vertices[:] for t in T])
    uv = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)[L] * size
    P = co[V]; N = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); A = np.linalg.norm(N, axis=1); N /= np.maximum(A, 1e-12)[:, None]
    tri = np.full((size, size), -1, np.int32); pos = np.zeros((size, size, 3), np.float32)
    for i in range(len(T)):
        a, b, c = uv[i]; lo = np.maximum(np.floor(uv[i].min(0) - .5), 0).astype(int); hi = np.minimum(np.ceil(uv[i].max(0) + .5), size).astype(int)
        if (hi <= lo).any(): continue
        d = (b[0]-a[0])*(c[1]-a[1]) - (c[0]-a[0])*(b[1]-a[1])
        if abs(d) < 1e-9: continue
        y, x = np.mgrid[lo[1]:hi[1], lo[0]:hi[0]]; x = x + .5 - a[0]; y = y + .5 - a[1]
        s = (x*(c[1]-a[1]) - (c[0]-a[0])*y) / d; t = ((b[0]-a[0])*y - x*(b[1]-a[1])) / d
        e = -.02; k = (s >= e) & (t >= e) & (s + t <= 1 - e)
        if not k.any(): continue
        yy, xx = np.nonzero(k); tri[yy+lo[1], xx+lo[0]] = i
        pos[yy+lo[1], xx+lo[0]] = P[i][0] + s[k][:, None]*(P[i][1]-P[i][0]) + t[k][:, None]*(P[i][2]-P[i][0])
    return tri, pos, V, N, A / 2

def stroke(rgb, a, c, st, col, wide, shift, px):
    for a0, c0, ln, th, bend, ph in st:
        t = (a - a0) / ln; k = (t > 0) & (t < 1)
        if not k.any(): continue
        hw = th * wide * np.sin(np.pi * t[k]) ** .7 / 2; d = np.abs(c[k] - (c0 + shift*th + bend*np.sin(t[k]*4.2 + ph)))
        cov = np.clip((hw - d) / px + .5, 0, 1) * (hw > px * .12); rgb[k] = rgb[k] * (1 - cov[:, None]) + col * cov[:, None]

def repaint(o, img, style, sort, size=None, seed=7, cache=None, glow=None, fill=False):
    '''style: long/short = 1제곱미터·1미터당 선의 양, thick = 긴 선 굵기(m), seam = 바닥 이음새 색, tone(rgb, 종류) = 바탕색 고치기'''
    kind = sort; me = o.data; co = np.array([o.matrix_world @ v.co for v in me.vertices]); part = parts_of(me); W = img.size[0]; size = size or W
    src = np.empty(W*W*4, np.float32); img.pixels.foreach_get(src); src = src.reshape(W, W, 4)[..., :3]
    if cache and os.path.exists(cache): z = np.load(cache); tri, pos, V, N, area = (z[k] for k in 'abcde')
    else:
        tri, pos, V, N, area = raster(me, co, size)
        if cache: np.savez(cache, a=tri, b=pos, c=V, d=N, e=area)
    yy, xx = np.nonzero(tri >= 0); ti = tri[yy, xx]; P = pos[yy, xx]; old = src[yy * W // size, xx * W // size]; new = np.zeros_like(old)
    # 한 덩어리 안에 나무와 종이처럼 다른 재료가 붙어 있으면 나눈다
    cnt = np.maximum(np.bincount(ti, minlength=len(V)), 1); mean = np.stack([np.bincount(ti, old[:, k], len(V)) / cnt for k in range(3)], 1); brown = (mean.max(1) - mean.min(1)) / np.maximum(mean.max(1), .01) > .34
    tp = part[V[:, 0]] * 2 + (brown if kind in ('prop', 'food') else 0); pp = tp[ti]; order = np.argsort(pp, kind='stable'); cuts = np.searchsorted(pp[order], np.arange(tp.max() + 2)); r = np.random.default_rng(seed)
    px = math.sqrt(area.sum() / max(len(yy), 1)); u = lambda a, b: a + (b - a) * r.random()
    for q in range(tp.max() + 1):
        s = order[cuts[q]:cuts[q+1]]
        if not len(s): continue
        kind = 'prop' if sort.startswith('floor') and co[np.unique(V[tp == q])][:, 2].max() > .1 else sort   # 바닥 파일에는 내놓는 선반과 문턱도 들어 있다
        base = np.median(old[s], axis=0); sat = (base.max() - base.min()) / max(base.max(), .01); what = 'wood' if sat > .25 and base[0] > base[2] * 1.25 else 'stone'
        if kind == 'floor_wood' or kind == 'wood': what = 'wood'
        if kind == 'floor_stone' and sat < .3: what = 'stone'
        base = np.clip(style['tone'](base, what, kind, r), 0, 1); rgb = np.tile(base, (len(s), 1)); dark = base * np.array([.77, .74, .72])
        c = co[np.unique(V[tp == q])]; m = c.mean(0); ax = np.linalg.svd(c - m, full_matrices=False)[2] if len(c) > 3 else np.eye(3); g = ax[0]; ext = (c - m) @ g; ln = ext.max() - ext.min(); X = P[s] - m; n = N[ti[s]]
        frame = n @ ax.T; face = np.abs(frame).argmax(1) * 2 + (frame[np.arange(len(s)), np.abs(frame).argmax(1)] > 0)
        for f in range(6):
            k = np.nonzero(face == f)[0]
            if len(k) < 60 or f // 2 == 0 and what == 'wood': continue
            across = ax[1] if f // 2 == 2 else ax[2]; along = g if f // 2 else ax[1]; a = X[k] @ along; b = X[k] @ across; a0, a1, b0, b1 = a.min(), a.max(), b.min(), b.max(); la, lb = a1 - a0, b1 - b0
            if la < .28 or lb < .035: continue
            th = style['thick'] * min(1, .55 + lb * 2.2); st = []; sh = []
            if what == 'wood':
                nl = r.poisson(style['long'] * la * min(1, lb / .12) * max(1, lb / .16)); ns = r.poisson(style['short'] * la * min(1, lb / .12) * max(1, lb / .16))
                for _ in range(nl): l = min(la * .8, u(.45, .95)); st.append((u(a0 - l*.12, a1 - l*.88), u(b0 + lb*.18, b1 - lb*.18), l, th * u(.8, 1.15), u(.002, .006), u(0, 6)))
                for _ in range(ns): l = min(la * .5, u(.12, .28)); sh.append((u(a0, a1 - l), u(b0 + lb*.15, b1 - lb*.15), l, th * u(.55, .75), u(.001, .003), u(0, 6)))
                stroke(z := rgb[k], a, b, st, dark, 2.6, 1.0, px)
            else:
                z = rgb[k]
                if kind.startswith('wall') or kind == 'sign': n_ = r.poisson(style['crack'] * .35 * la * lb)
                else: n_ = r.random() < style['crack']
                for _ in range(int(n_)):      # 금: 한쪽 가장자리에서 안으로 꺾이며 들어간다
                    side = r.integers(4); t = [0, math.pi/2, math.pi, -math.pi/2][side] + u(-.6, .6); d = np.array([math.cos(t), math.sin(t)]); e = np.array([[a0, a1][int(side == 2)] if side % 2 == 0 else u(a0+la*.25, a1-la*.25), [b0, b1][int(side == 3)] if side % 2 else u(b0+lb*.25, b1-lb*.25)]) - d*.05; w = np.array([-d[1], d[0]]); l = u(.2, .34); aa, bb = (a-e[0])*d[0]+(b-e[1])*d[1], (a-e[0])*w[0]+(b-e[1])*w[1]
                    S = [(0, 0, l, th*.8, .014, u(0, 6))]; stroke(z, aa, bb, S, dark, 2.6, 1.0, px); stroke(z, aa, bb, S, INK, 1, 0, px)
                    stroke(z, aa, bb, [(l*.45, .022, l*.38, th*.55, .004, 1)], INK, 1, 0, px)
            stroke(z, a, b, st + sh, INK, 1, 0, px); rgb[k] = z
        if kind.startswith('floor'):          # 판자와 돌의 옆면이 곧 이음새
            rgb[np.abs(n[:, 2]) < .8] = style['seam'](base)
        new[s] = rgb
    if glow:                                   # 불빛과 창: 빛나는 그림의 색을 그대로 칠한다
        w = glow.size[0]; e = np.empty(w*w*4, np.float32); glow.pixels.foreach_get(e); e = e.reshape(w, w, 4)[yy * w // size, xx * w // size, :3]; k = e.max(1) > .3; new[k] = e[k]
    out = np.zeros((size, size, 3), np.float32); has = tri >= 0; out[yy, xx] = new
    for _ in range(6):                         # 가장자리를 바깥으로 늘려, 줄여 보일 때 다른 색이 스미지 않게
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            h2 = np.roll(has, (dy, dx), (0, 1)); k = h2 & ~has; out[k] = np.roll(out, (dy, dx), (0, 1))[k]; has = has | k
    if fill: q = np.arange(size) * W // size; out[~has] = src[q][:, q][~has]     # 이 모양이 쓰지 않는 자리는 원래 그림
    im = bpy.data.images.new(img.name + '_ink', size, size); im.colorspace_settings.name = 'sRGB'; im.pixels.foreach_set(np.dstack([out, np.ones((size, size), np.float32)]).astype(np.float32).ravel()); im.update(); im.pack(); return im

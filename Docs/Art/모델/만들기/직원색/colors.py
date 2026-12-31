# 직원 토끼의 털색과 거북이의 등딱지색. 게임의 색 그림(T_Hare_Color, T_Turtle_Color와 얼굴)에서 색만 바꾼다. 모양과 펜 선은 그대로다.
# 후보를 볼 때는 view.py가 부른다. 고른 뒤 그림으로 뽑을 때만, 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/직원색/colors.py -- 결과폴더 가|나 [크기]
import bpy, os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE+'/../../../../..'); CHAR = ROOT+'/Assets/_Project/Art/Characters'
rgb = lambda h: np.array([int(h[i:i+2], 16) for i in (0, 2, 4)])/255
lin = lambda c: np.where(c <= .04045, c/12.92, ((c+.055)/1.055)**2.4); srgb = lambda c: np.where(c <= .0031308, c*12.92, 1.055*np.maximum(c, 1e-9)**(1/2.4)-.055)
ic = lambda h: srgb(np.clip(lin(rgb(h))/lin(np.array([1.13, 1.09, 1.03])), 0, 1))      # 재질의 밝은 면 색이 곱해진 뒤 이 색이 되게
dark = lambda h, k: '%02x%02x%02x' % tuple(int(round(v)) for v in rgb(h)*255*k)
# 화면에 보일 색. 토끼: 털, 배와 주둥이(없으면 털과 같음), 귀 안. 거북이: 살, 등딱지, 배
HARE = {'경주': [('f3e3cf', None, 'eabea7')],
        '가': [(h, None, 'eaa79c') for h in ('f3e8dc', 'd59a62', 'b9aea2', '8f6a50')],
        '나': [('5b5d6b', 'ded9d6', 'd99a94'), ('d59a62', 'f6e3c4', 'eaa79c'), ('b4c0cc', 'f4f3ef', 'eaa79c'), ('8a4b36', 'ecc9a4', 'e39a8c')]}
TURTLE = {'경주': [('98b468', '4a744e', 'd8cd96')],
          '가': [('8fbf5c', '44774a', 'd8cd96'), ('d8c268', '96613b', 'efe2b0'), ('8cc4bb', '41637c', 'd9e2cd'), ('c3cd84', '7c6a3c', 'e8e2b4')],
          '나': [('d6cfc2', 'a8412f', 'f3e6cf'), ('d8c268', '96613b', 'efe2b0'), ('8cc4bb', '2f5f95', 'd9e2cd'), ('c3b0c6', '6b4a80', 'e9dfe4')]}
NAMES = {('토끼', '가'): '크림 황갈 회갈 갈색', ('토끼', '나'): '먹색 황갈 하늘회색 밤색', ('거북이', '가'): '초록 밤색 파랑 올리브', ('거북이', '나'): '벽돌 밤색 파랑 자두'}
EN = {'토끼': 'Hare', '거북이': 'Turtle'}
OLD = {'토끼': 'd7d0c9 cfaea2 b59081 c49286'.split(), '거북이': '86a565 345942 406a4b 30543e bfbc91 7b7a55'.split()}      # 지금 그림의 바꿀 색
KEEP = '140f0d dddfe2 473225 1d130f 19110e 402b1f bdb7b3 ffffff c4c4ab'.split()      # 선, 눈, 발톱
def new(kind, spec):
    if kind == '토끼': fur, _, ear = spec; return [fur, ear, dark(ear, .87), dark(ear, .94)]
    skin, plate, belly = spec; return [skin, dark(plate, .82), plate, dark(plate, .77), belly, dark(belly, .66)]
def load(p):
    i = bpy.data.images.load(p, check_existing=True); a = np.empty(len(i.pixels), 'f'); i.pixels.foreach_get(a); return a.reshape(i.size[1], i.size[0], 4)[..., :3].astype('d')
def weights(a, pal):      # 색마다 "어느 두 색을 얼마씩 섞은 것인가". 펜 선의 부드러운 가장자리를 지키려고
    q = np.round(a.reshape(-1, 3)*255).astype(int); u, back = np.unique(q@[65536, 256, 1], return_inverse=True); C = np.stack([u >> 16, u >> 8 & 255, u & 255], 1)/255; best = np.full(len(C), 9.); W = np.zeros((len(C), len(pal)))
    for i in range(len(pal)):
        for j in range(i+1, len(pal)):
            d = pal[j]-pal[i]; t = np.clip((C-pal[i])@d/(d@d), 0, 1); e = np.linalg.norm(C-pal[i]-t[:, None]*d, axis=1); m = e < best-1e-6; best[m] = e[m]; W[m] = 0; W[m, i] = 1-t[m]; W[m, j] = t[m]
    return W, back.ravel(), best
PLACE = {}
def places(me, T):      # 색 그림의 칸마다 모형의 어디인지
    if T in PLACE: return PLACE[T]
    uv = np.empty(len(me.loops)*2, 'f'); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2); P = np.array([v.co for v in me.vertices]); N = np.array([v.normal for v in me.vertices]); pos = np.full((T, T, 3), 9.); nrm = np.zeros((T, T, 3))
    for f in me.polygons:
        if f.material_index: continue
        a, b, c = t = uv[f.index].astype('d')*T-.5; x0, y0 = np.maximum(np.floor(t.min(0)-1.5), 0).astype(int); x1, y1 = np.minimum(np.ceil(t.max(0)+1.5), T-1).astype(int); D = (b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(D) < 1e-9: continue
        gx, gy = np.meshgrid(np.arange(x0, x1+1), np.arange(y0, y1+1)); u = ((gx-a[0])*(c[1]-a[1])-(c[0]-a[0])*(gy-a[1]))/D; v = ((b[0]-a[0])*(gy-a[1])-(gx-a[0])*(b[1]-a[1]))/D; tol = 1.2/np.sqrt(abs(D))
        m = (u > -tol) & (v > -tol) & (u+v < 1+tol) & ((u >= 0) & (v >= 0) & (u+v <= 1) | (pos[y0:y1+1, x0:x1+1, 0] > 8)); w = np.stack([1-u-v, u, v], -1)[m]; i = list(f.vertices); pos[gy[m], gx[m]] = w@P[i]; nrm[gy[m], gx[m]] = w@N[i]
    PLACE[T] = pos, nrm; return PLACE[T]
def pale(X, Y, Z, front):      # 토끼의 밝은 자리: 주둥이, 배, 꼬리. 가장자리 한 칸만 부드럽게
    e = lambda x, z, a, b: np.clip((1-np.hypot((X-x)/a, (Z-z)/b))*40, 0, 1); tail = np.clip((1-np.sqrt((X/.066)**2+((Y-.085)/.052)**2+((Z-.215)/.066)**2))*40, 0, 1); return np.where(front, np.maximum(np.where(Z > .47, e(0, .533, .092, .055), 0), np.where(Z < .47, e(0, .30, .125, .165), 0)), tail)
def paint(kind, spec, me, T=1024):      # 몸 그림, 얼굴 그림
    n = EN[kind]; out = []; old = [rgb(h) for h in OLD[kind]+KEEP]; fresh = np.array([ic(h) for h in new(kind, spec)]+[rgb(h) for h in KEEP])
    for part in ('Color', 'Face_Normal'):
        a = load(f'{CHAR}/{n}/T_{n}_{part}.png'); s = a.shape[0]
        if part == 'Color' and s > T: k = s//T; a = a.reshape(T, k, T, k, 3).mean((1, 3)); s = T
        W, back, err = weights(a, old); W = W[back]; b = W@fresh
        if kind == '토끼' and spec[1]:
            if part == 'Color': pos, nrm = places(me, s); X, Y, Z = pos[..., 0], pos[..., 1], pos[..., 2]; front = (nrm[..., 1] < -.1) & (Y < 1)
            else: g = (np.arange(s)+.5)/s*.4; X, Z = np.meshgrid(g-.2, g+.47); Y = X; front = np.ones(X.shape, bool)
            b += (W[:, 0]*pale(X, Y, Z, front).ravel())[:, None]*(ic(spec[1])-fresh[0])
        print(f'RESULT {kind} {part} 색을 못 알아본 정도(0~1): 평균 {(err[back]).mean():.5f} 가장 큰 것 {err.max():.3f}'); out.append(np.clip(b, 0, 1).reshape(s, s, 3))
    return out
def image(a, name): h, w = a.shape[:2]; i = bpy.data.images.new(name, w, h); i.pixels.foreach_set(np.dstack([a, np.ones((h, w))]).astype('f').ravel()); i.update(); return i
if __name__ == '__main__' and '--' in sys.argv and os.path.basename(sys.argv[sys.argv.index('-P')+1]) == 'colors.py':
    A = sys.argv[sys.argv.index('--')+1:]; os.makedirs(A[0], exist_ok=True)
    for kind, L in (('토끼', HARE), ('거북이', TURTLE)):
        PLACE.clear(); n = EN[kind]
        with bpy.data.libraries.load(f'{ROOT}/Docs/Art/모델/{kind}_뼈대.blend') as (_, b): b.objects = ['Char_'+n]
        for k, spec in enumerate(L[A[1]]):
            for part, a in zip(('Color', 'Face'), paint(kind, spec, b.objects[0].data, int((A[2:]+['1024'])[0]))): i = image(a, f'T_Staff_{n}_{part}_{k}'); i.filepath_raw = os.path.abspath(f'{A[0]}/{i.name}.png'); i.file_format = 'PNG'; i.save()
    print('RESULT 끝')

# 게임 화면에서 앉은 자리(왼쪽 480x1080)를 나란히. panels.py -- 결과.png 배경 상 그림...
import bpy, sys; import numpy as np
O, BG, J, *L = sys.argv[sys.argv.index('--')+1:]
def rd(f): i = bpy.data.images.load(f); w, h = i.size; p = np.empty(w*h*4, np.float32); i.pixels.foreach_get(p); return p.reshape(h, w, 4)
over = lambda a, p: np.concatenate([a[..., :3]*(1-p[..., 3:])+p[..., :3]*p[..., 3:], np.ones_like(a[..., 3:])], 2)
b, j = rd(BG), rd(J); R = np.concatenate([over(over(b, rd(f)), j)[:, 0:480] for f in L], 1); h, w = R.shape[:2]
for k in range(1, len(L)): R[:, 480*k-3:480*k+3] = (.1, .07, .05, 1)
n = bpy.data.images.new('o', w, h); n.pixels.foreach_set(R.astype(np.float32).ravel()); n.filepath_raw = O; n.file_format = 'PNG'; n.save()

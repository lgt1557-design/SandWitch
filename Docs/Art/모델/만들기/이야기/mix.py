# 같은 크기의 그림들을 차례로 겹친다 (확인용). blender -b --factory-startup -P mix.py -- 결과.png 그림 그림 ...
import bpy, sys; import numpy as np
O, *L = sys.argv[sys.argv.index('--')+1:]; a = None
for f in L:
    i = bpy.data.images.load(f); w, h = i.size; p = np.empty(w*h*4, np.float32); i.pixels.foreach_get(p); p = p.reshape(h, w, 4); a = p.copy() if a is None else np.concatenate([a[..., :3]*(1-p[..., 3:])+p[..., :3]*p[..., 3:], np.maximum(a[..., 3:], p[..., 3:])], 2)
n = bpy.data.images.new('o', w, h, alpha=True); n.pixels.foreach_set(a.astype(np.float32).ravel()); n.filepath_raw = O; n.file_format = 'PNG'; n.save()

# 그림들을 보이는 곳만 잘라 webp로 줄이고, HTML에 넣을 json으로 묶는다. blender -b --factory-startup -P pack.py -- 결과.json 배율 이름=그림.png[@너비] ...
import bpy, sys, os, json, base64, tempfile; import numpy as np
A = sys.argv[sys.argv.index('--')+1:]; OUT = A[0]; out = json.load(open(OUT, encoding='utf8')) if os.path.exists(OUT) else {}; sc = bpy.context.scene; sc.view_settings.view_transform = 'Standard'
for a in A[1:]:
    name, path = a.split('=', 1); path, _, w_ = path.partition('@'); im = bpy.data.images.load(os.path.abspath(path)); W, H = im.size; p = np.empty(W*H*4, np.float32); im.pixels.foreach_get(p); p = p.reshape(H, W, 4)[::-1]; al = p[..., 3] > .01; ys, xs = np.nonzero(al.any(1))[0], np.nonzero(al.any(0))[0]
    if not len(ys): print('RESULT 빈 그림', name); continue
    x0, x1, y0, y1 = xs[0], xs[-1]+1, ys[0], ys[-1]+1; c = p[y0:y1, x0:x1]; h, w = c.shape[:2]; n = bpy.data.images.new(name, w, h, alpha=True); n.pixels.foreach_set(c[::-1].ravel()); k = float(w_)/W if w_ else 1
    if k != 1: n.scale(max(1, round(w*k)), max(1, round(h*k)))
    f = tempfile.mktemp('.webp'); r = sc.render.image_settings; r.file_format = 'WEBP'; r.color_mode = 'RGB' if al.all() else 'RGBA'; r.quality = 86; n.save_render(f, scene=sc); b = open(f, 'rb').read(); os.remove(f)
    out[name] = dict(x=int(x0*k), y=int(y0*k), w=int(w*k), h=int(h*k), W=int(W*k), H=int(H*k), src='data:image/webp;base64,'+base64.b64encode(b).decode()); print('RESULT', name, x0, y0, w, h, len(b)//1024, 'KB')
json.dump(out, open(OUT, 'w', encoding='utf8'))

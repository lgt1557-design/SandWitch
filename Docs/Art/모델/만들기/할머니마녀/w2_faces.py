# 할머니 마녀 표정: 얼굴 앞면만 전용 질감(T_Granny_Face_*)을 쓰게 하고, 표정 시안의 눈·눈썹·입을 옮겨 그린다.
# 게임에서는 얼굴 재질의 그림 한 장만 바꾸면 표정이 바뀐다. 몸 질감은 그대로다.
# 얼굴 그림은 정면에서 본 가로세로 0.2m(중심 x=0, z=0.78)를 그대로 담는다. w1_low.py 다음에 같은 Blender에서 실행.
import bpy, math, os
import numpy as np
from mathutils import Vector
ART = r"C:\SandWitch\SandWitch_Unity\Docs\Art"; TEX = ART + r"\모델\질감"
N = 1024; W = .2; CZ = .78
sc = bpy.context.scene; hi = bpy.data.objects['Char_Granny_High']; lo = bpy.data.objects['Char_Granny_Low']

def read(p):
    i = bpy.data.images.load(p); w, h = i.size
    a = np.array(i.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1, :, :3].copy(); bpy.data.images.remove(i); return a
def write(name, a):
    old = bpy.data.images.get(name)
    if old: bpy.data.images.remove(old)
    i = bpy.data.images.new(name, N, N, alpha=False); p = np.ones((N, N, 4), np.float32); p[..., :3] = np.clip(a, 0, 1)
    i.pixels.foreach_set(p[::-1].ravel()); i.filepath_raw = os.path.join(TEX, name + '.png'); i.file_format = 'PNG'; i.save(); return i
def blur(a, r):
    k = np.exp(-.5 * (np.arange(-3*r, 3*r+1) / r) ** 2); k /= k.sum()
    for ax in (0, 1): a = np.apply_along_axis(lambda v: np.convolve(np.pad(v, 3*r, mode='edge'), k, 'valid'), ax, a)
    return a
def poly_mask(pts, r):
    y, x = np.mgrid[0:N, 0:N] + .5; m = np.zeros((N, N), bool); q = pts[-1]
    for p in pts:
        if p[1] != q[1]: m ^= ((p[1] > y) != (q[1] > y)) & (x < (q[0]-p[0]) * (y-p[1]) / (q[1]-p[1]) + p[0])
        q = p
    return blur(m.astype(np.float32), r)

# 1) 원본에서 보통 얼굴을 정면으로 뽑는다(빛 없이 색만)
src = next(n.image for s in hi.data.materials for n in s.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image and n.image.colorspace_settings.name == 'sRGB')
flat = bpy.data.materials.new('평면_원본'); flat.use_nodes = True; nt = flat.node_tree; nt.nodes.clear()
t = nt.nodes.new('ShaderNodeTexImage'); t.image = src; e = nt.nodes.new('ShaderNodeEmission'); o = nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(t.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], o.inputs[0])
keep = [s.material for s in hi.material_slots]
for s in hi.material_slots: s.material = flat
vis = {x: x.hide_render for x in bpy.data.objects}
for x in bpy.data.objects:
    if x.type == 'MESH': x.hide_render = x is not hi
cam = sc.camera; sc.render.engine = 'BLENDER_EEVEE'; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = sc.render.resolution_y = N; cam.data.ortho_scale = W
cam.location = (0, -10, CZ); cam.rotation_euler = (math.radians(90), 0, 0)
tmp = os.path.join(bpy.app.tempdir, 'granny_face.png'); sc.render.filepath = tmp; bpy.ops.render.render(write_still=True)
for s, m in zip(hi.material_slots, keep): s.material = m
for x, v in vis.items(): x.hide_render = v
base = read(tmp)

# 2) 시안의 눈·입을 모델 자리로 옮긴다. 기준점: 두 눈과 입 (시안 px ↔ 모델 px)
AX, AY, SX, SY = 247.0, 283.75, .84 * 4, 1.048 * 4      # 시안: 얼굴 가운데 x, 눈 높이 y / 배율
MX, MY = 510.0, 450.0
sheet = read(ART + r"\시안\마녀\할머니_표정_시안.png")
def warp(ox, oy):
    y, x = np.mgrid[0:N, 0:N].astype(np.float32)
    u = AX + (x - MX) / SX + ox; v = AY + (y - MY) / SY + oy
    def cub(t): return np.stack([-.5*t+t*t-.5*t**3, 1-2.5*t*t+1.5*t**3, .5*t+2*t*t-1.5*t**3, -.5*t*t+.5*t**3], -1)
    u0 = np.floor(u).astype(int); v0 = np.floor(v).astype(int); wu = cub(u-u0); wv = cub(v-v0); r = 0
    for j in range(4):
        for i in range(4):
            r = r + sheet[np.clip(v0+j-1, 0, 1023), np.clip(u0+i-1, 0, 1023)] * (wu[..., i] * wv[..., j])[..., None]
    return np.clip(r, 0, 1)
mask = poly_mask([(330,290),(695,290),(745,350),(768,450),(757,540),(728,620),(672,705),(590,764),(430,764),(348,705),(292,620),(264,540),(252,450),(275,350)], 7)[..., None]
# 웃는 두 표정은 눈썹이 높아서 이마까지 넓게 옮긴다
mask_up = np.maximum(mask, poly_mask([(352,196),(645,196),(690,275),(735,345),(510,420),(285,345),(318,275)], 6)[..., None])
# 시안 눈썹 밖으로 남는 원래 눈썹 꼬리를 피부색으로 지운다
clean = base.copy()
for pts, sy, sx in (([(238,366),(262,322),(330,290),(330,350),(262,372)], 380, 285), ([(700,290),(748,318),(778,350),(768,368),(700,350)], 380, 740)):
    k = poly_mask(pts, 3)[..., None]; clean = clean * (1 - k) + np.median(clean[sy-6:sy+6, sx-8:sx+8].reshape(-1, 3), 0) * k
skin = np.median(base[560:620, 330:400].reshape(-1, 3), 0)
faces = {'Normal': base}
for name, ox, oy in (('Hungry', 0, 0), ('Angry', 512, 0), ('Eating', 0, 512), ('Happy', 512, 512)):
    a = warp(ox, oy); ref = np.median(warp(0, 0)[560:620, 330:400].reshape(-1, 3), 0)
    k = mask_up if oy else mask; faces[name] = clean * (1 - k) + np.clip(a * (skin / ref), 0, 1) * k
imgs = {k: write('T_Granny_Face_' + k, v) for k, v in faces.items()}

# 3) 얼굴 앞면(정면에서 보이는 면)만 두 번째 재질과 정면 UV로 바꾼다
me = lo.data; uv = me.uv_layers.active.data; n = 0
while len(me.materials) < 2: me.materials.append(None)
px = lambda c: ((c.x / W + .5) * N, (.5 - (c.z - CZ) / W) * N)
# 고칠 때 다시 실행해도 되게, 얼굴 면을 이미 나눴으면 건너뛴다
if 'face_done' not in me:
    dg = bpy.context.evaluated_depsgraph_get()
    from mathutils.bvhtree import BVHTree
    bvh = BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices[:] for p in me.polygons])
    for p in me.polygons:
        x, y = px(p.center)
        if not (225 < x < 795 and 120 < y < 790) or p.normal.y > -.15: continue
        if all((h := bvh.ray_cast(Vector((q.x, -5, q.z)), Vector((0, 1, 0))))[0] and abs(h[0].y - q.y) < .002
               for q in [me.vertices[i].co.lerp(p.center, .15) for i in p.vertices] + [p.center]):
            p.material_index = 1; n += 1
            for l in p.loop_indices:
                c = me.vertices[me.loops[l].vertex_index].co; uv[l].uv = (c.x / W + .5, (c.z - CZ) / W + .5)
    me['face_done'] = n
log = {'face_polys': me['face_done'], 'skin': [float(v) for v in skin]}

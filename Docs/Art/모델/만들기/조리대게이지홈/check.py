# 내보낸 FBX를 다시 불러와 게임 카메라에서 본 확인 그림을 만든다. 넝쿨은 vines.py가 그린 그림을 겹친다.
# 실행(저장소 맨 위): blender --background --factory-startup --python <이 파일> -- <FBX 폴더> <vine_*.png 폴더> <저장할 폴더>
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gauge import *
from counter_closed import closed

OUT, VINE, SHOT = (os.path.abspath(p) for p in sys.argv[sys.argv.index("--") + 1:][:3])
ONLY = sys.argv[sys.argv.index("--") + 4:]
sc = reset()
woods = wood()
v, n, uv, faces, slots = closed()
turn = GAME.to_3x3()
outline(put("Body", [GAME @ Vector(map(float, p)) for p in v], faces, [woods["Frame"], woods["Board"], woods["Inside"]], uv, [turn @ Vector(map(float, q)) for q in n], slots))
rows = ((1.224, .965, .082, 12, 3), (1.168, .801, .246, 11, 3), (1.057, .637, .41, 10, 3))
for r, (x, y, z, count, open_) in enumerate(rows):
    for i in range(count):
        for kind in ("Bin", "Lid"):
            if kind == "Lid" and i < open_:
                continue
            mv, mn, muv, ms = unity_mesh(INK + f"Counter_Ink_{kind}{(i + r) % 3}.asset")
            at = Vector((x - .2226 * i, y, z))
            tilt = lambda q: Vector((q[0], (q[1] - q[2]) * ROOT2, (q[1] + q[2]) * ROOT2))
            outline(put(f"{kind}{r}{i}", [GAME @ (at + tilt(tuple(map(float, q)))) for q in mv], ms[0], [woods["Tray" if kind == "Bin" else "Lid"]], muv, [turn @ tilt(tuple(map(float, q))) for q in mn]))
near = [(GAME @ Vector(map(float, p)) - CENTRE) for p in v]
print("몸통이 비스듬한 면보다 나온 높이", round(max(q.dot(W) for q in near if abs(q.dot(V)) < .32), 4), "홈의 가장 낮은 곳", round(seat(0, 0, -.05).z, 4))
before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=OUT + "/Prop_Counter_Gauge.fbx")
got = {o.name.split(".")[0]: o for o in bpy.data.objects if o not in before}
bpy.context.view_layer.update()
for k, o in got.items():
    b = [o.matrix_world @ v_.co for v_ in o.data.vertices]
    print("FBX", k, "자리", [round(c, 4) for c in o.matrix_world.translation], "크기", [round(max(q[i] for q in b) - min(q[i] for q in b), 4) for i in range(3)], [m.name for m in o.data.materials])
root = bpy.data.objects.new("Root", None)
sc.collection.objects.link(root)
root.matrix_world = home()
for o in got.values():
    o.parent = root
    o.visible_shadow = False
img = bpy.data.images.load(OUT + "/T_Counter_Gauge.png")
base = {k: o.location.copy() for k, o in got.items()}
size = got["Liquid"].scale.copy()
TALL = 0.54239                                             # gauge.py가 알려 준 100%의 높이


def pixels(path):
    im = bpy.data.images.load(path)
    w, h = im.size
    return np.array(im.pixels[:], np.float32).reshape(h, w, 4)[::-1]


game = pixels(os.path.abspath("Docs/UI/만들기/치는재미_배경.jpg"))
hold = {}
for level, mood, speed, vine in [q for q in ((0, "hungry", 1, None), (.02, "hungry", 1, None), (.1, "hungry", 1, None), (.3, "normal", 1, None), (.5, "normal", 2, None), (.67, "normal", 2, "070"), (.75, "happy", 3, "100"), (1, "happy", 3, "100")) if not ONLY or str(round(q[0] * 100)) in ONLY]:
    look = {"M_Counter_Gauge": tinted("a", img), "M_Counter_Gauge_Liquid": tinted("b", img, MOOD[mood], 1.25), "M_Counter_Gauge_Arrow": tinted("c", img, (1, .54, .29) if speed == 3 else (1, .88, .54))}
    for o in got.values():
        for s_ in o.material_slots:
            hold.setdefault((o.name, s_.slot_index), s_.material.name.split(".")[0])
            s_.material = look[hold[(o.name, s_.slot_index)]]
    got["Liquid"].scale = (size[0], size[1] * TALL * level, size[2])      # 불러온 부품의 y가 높이
    got["LiquidTop"].location = base["LiquidTop"] + Vector((0, 0, TALL * level))
    for i, t in enumerate((.35, .62, .2)):
        got[f"Bubble_{i + 1}"].location = base[f"Bubble_{i + 1}"] + Vector((0, 0, TALL * level * t))
        got[f"Bubble_{i + 1}"].hide_render = level < .13
    for i in range(3):
        got[f"Arrow_{i + 1}"].hide_render = i >= speed
    for k in ("Liquid", "LiquidTop"):
        got[k].hide_render = level == 0
    sc.render.filepath = f"{SHOT}/check_{round(level * 100):03d}.png"
    bpy.ops.render.render(write_still=True)
    a = pixels(sc.render.filepath)
    m = a[..., 3:] > .5
    out = np.where(m, a, game)
    for x0, y0, x1, y1 in ((380, 752, 655, 842), (396, 856, 690, 946), (440, 962, 735, 1052), (815, 600, 1104, 724)):
        out[y0:y1, x0:x1] = game[y0:y1, x0:x1]
    if vine:
        b = pixels(f"{VINE}/vine_{vine}.png")
        k = b[..., 3:]
        out = out * (1 - k) + b * k
    out[..., 3] = 1
    im = bpy.data.images.new("o", 1920, 1080)
    im.pixels = out[::-1].ravel()
    im.filepath_raw, im.file_format = sc.render.filepath, "PNG"
    im.save()

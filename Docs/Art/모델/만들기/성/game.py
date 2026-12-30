# castle.py의 그림에 실제 게임 화면(시안/목조건물/3D_게임화면.png)의 조리대·주문서·게이지를 얹어 "예상 화면"을 만든다
# 실행(저장소 맨 위에서): blender -b --factory-startup --python game.py -- <그림 폴더> A B C
import bpy, sys, os
import numpy as np
OUT, *KINDS = sys.argv[sys.argv.index("--") + 1:]


def load(path):
    img = bpy.data.images.load(path); w, h = img.size
    a = np.zeros(w * h * 4, np.float32); img.pixels.foreach_get(a)
    return a.reshape(h, w, 4)[::-1].copy()


def save(a, path):
    img = bpy.data.images.new("o", a.shape[1], a.shape[0]); img.pixels.foreach_set(a[::-1].astype(np.float32).ravel())
    img.filepath_raw, img.file_format = path, "PNG"; img.save()


game = load(os.getcwd().replace("\\", "/") + "/Docs/Art/시안/목조건물/3D_게임화면.png")
game[616:716, 90:400] = game[616:716, 400:710][:, ::-1]      # 조리대 위의 임시 토끼와 거북이는 지운다
yy, xx = np.mgrid[0:1080, 0:1920]


def inside(pts):
    m = np.zeros((1080, 1920), bool)
    for (x0, y0), (x1, y1) in zip(pts, pts[1:] + pts[:1]):
        if y0 != y1: m ^= ((yy < y0) != (yy < y1)) & (xx < (x1 - x0) * (yy - y0) / (y1 - y0) + x0)
    return m


mask = (yy >= 616) | (yy < 21) | (((xx - 960) / 133) ** 2 + ((yy - 636) / 33.5) ** 2 < 1)
for shape in ([(24, 30), (80, 28), (80, 6), (104, 6), (104, 28), (166, 26), (162, 94), (28, 92)],                                  # 설정
              [(723, 27), (945, 24), (945, 6), (969, 6), (969, 24), (1190, 21), (1196, 259), (1155, 272), (1090, 262), (1040, 270), (960, 262), (900, 270), (820, 262), (731, 271)],   # 주문서
              [(431, 243), (459, 243), (459, 280), (462, 308), (481, 340), (481, 555), (409, 555), (409, 340), (428, 308), (430, 280)],   # 병
              [(383, 567), (497, 564), (502, 616), (388, 616)]): mask |= inside(shape)
for x, y in ((499, 326), (499, 540)): mask |= (xx - x) ** 2 + (yy - y) ** 2 < 17.5 ** 2
for k in KINDS:
    a = load(f"{OUT}/raw_{k}.png")[:, :, :4]; a[mask] = game[mask]; a[..., 3] = 1
    save(a, f"{OUT}/game_{k}.png")

# 숲 클로즈업의 하늘 그림 (2026-12-26): 파란 하늘과 펜 선 구름. 스카이박스 대신 숲 뒤에 세우는 판 한 장이다.
# 시안 Docs/Art/시안/목조건물/지붕_뒤쪽_하늘_시안.html의 B안. 게임 화면에서 보이는 아래쪽(높이 2.75m 아래)은 카메라의 배경색 그대로다.
# 자리(ForestBuilder의 s, d): 너비 52m(s -28~24), 높이 0~13m, 카메라에서 d 26m.
# 실행: blender --background --factory-startup --python sky.py -- <T_Forest_Sky.png>
import bpy, math, random, sys
import numpy as np

OUT = sys.argv[sys.argv.index("--") + 1]
LEFT, WIDE, HIGH, W, H, FINE = -28, 52, 13, 4096, 1024, 2      # 두 배로 그린 뒤 줄여 가장자리를 다듬는다
INK, SKY, DEEP, CLOUD, SHADE = "1C130E", "9CD3E6", "86C5DF", "F7F3E6", "CFE0E2"
rnd = random.Random(31)
R = rnd.uniform
rgb = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
xx, zz = np.meshgrid(LEFT + (np.arange(W * FINE, dtype=np.float32) + 0.5) * WIDE / W / FINE, (np.arange(H * FINE, dtype=np.float32) + 0.5) * HIGH / H / FINE)
a = np.empty((H * FINE, W * FINE, 3), np.float32)
a[:] = rgb(SKY)
a[zz > 6.9 + 0.25 * np.sin(xx * 0.5)] = rgb(DEEP)


def cloud(cx, cz, s):
    """동그란 덩어리 여럿에 아래는 평평하게. 테두리는 굵기가 변하는 펜 선, 안쪽은 그늘 한 단과 짧은 선."""
    n = rnd.randint(4, 6)
    balls = [(cx + s * (i - (n - 1) / 2) * 0.62 + R(-0.1, 0.1) * s, cz + s * R(0, 0.16), s * (0.42 + 0.4 * math.sin(math.pi * (i + 0.7) / (n + 0.4))) * R(0.9, 1.1)) for i in range(n)]
    x0, x1 = (np.searchsorted(xx[0], cx + k * s * 3.2) for k in (-1, 1))
    z0, z1 = (np.searchsorted(zz[:, 0], cz + k * s) for k in (-0.6, 1.6))
    x, z, part = xx[z0:z1, x0:x1], zz[z0:z1, x0:x1], a[z0:z1, x0:x1]
    edge = np.min([np.hypot(x - bx, (z - bz) / 0.86) - r for bx, bz, r in balls], 0)
    edge = np.maximum(edge, cz - 0.1 * s - z + 0.05 * s * np.sin(x / s * 2.3 + cx))
    lit = np.min([np.hypot(x - bx + 0.12 * s, (z - bz - 0.24 * s) / 0.86) - r for bx, bz, r in balls], 0)
    part[edge < 0.02 + 0.03 * (0.5 + 0.5 * np.sin(x * 1.7 / s + cx * 3 + z))] = rgb(INK)
    part[edge < 0] = rgb(CLOUD)
    part[(edge < 0) & (lit > 0)] = rgb(SHADE)
    for bx, bz, r in balls[1:-1]:
        turn = np.arctan2(z - bz, x - bx)
        thick = 0.035 * np.sin(np.pi * np.clip(turn - 1.9, 0, 1)) ** 0.7
        part[(edge < 0) & (np.abs(np.hypot(x - bx, (z - bz) / 0.86) - r * 0.72) < thick)] = rgb(INK)


for place in ((-23, 6.4, 1.2), (-16, 5.3, 1.5), (-9.8, 6.35, 1.0), (-4.6, 5.5, 1.0), (3.4, 5.9, 1.15), (7.2, 5.0, 1.2), (12.5, 6.3, 1.3), (19, 5.4, 1.4), (-19.5, 9.6, 1.6), (-7, 9.8, 1.5), (6.5, 9.3, 1.7), (16, 9.9, 1.4)):
    cloud(*place)
a[zz < 2.75] = (0.05, 0.16, 0.15)
a = a.reshape(H, FINE, W, FINE, 3).mean((1, 3))
img = bpy.data.images.new("T_Forest_Sky", W, H)
px = np.ones((H, W, 4), np.float32)
px[..., :3] = a
img.pixels.foreach_set(px.ravel())
img.filepath_raw, img.file_format = OUT, "PNG"
img.save()
print("OK", OUT)

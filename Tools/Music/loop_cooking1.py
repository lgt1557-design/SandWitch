# Cooking 1(Chip1)을 끊김 없이 도는 파일로 자른다. 원곡의 여린 도입부와 끝을 빼고 5마디째 ~ 76마디째만 쓴다. (2026-12-24)
# 사용: python loop_cooking1.py <Chip1_x100.ogg 등 원본 5개가 있는 폴더> <내보낼 폴더>   (ffmpeg 필요. 이미 자른 파일에 다시 쓰지 않는다)
import subprocess, sys
import numpy as np

SR, BARS, FIRST, LAST = 44100, 80, 5, 76
START_LATE = 0.07    # 연주가 마디 눈금보다 조금 늦게 시작한다 (원곡 빠르기의 초)
END_SHIFT = -0.13    # 76마디째가 5마디째와 가장 닮는 자리까지의 차이. 연주가 조금씩 빨라져서 생긴다
FADE = 0.03

src, out = sys.argv[1], sys.argv[2]

def load(t):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{src}/Chip1_x{t}.ogg', '-ac', '2', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).reshape(-1, 2)

# 원곡 빠르기에서 ±8ms 안의 파형이 가장 잘 겹치는 자리로 다듬는다
x = load(100)
bar = len(x) / BARS
a = round(FIRST * bar + START_LATE * SR)
b = round(LAST * bar + (START_LATE + END_SHIFT) * SR)
w, m = int(0.15 * SR), x.mean(1)
ref = m[a - w:a + w]
fine = max(range(-int(0.008 * SR), int(0.008 * SR) + 1), key=lambda k: np.dot(ref, m[b + k - w:b + k + w]) / np.linalg.norm(m[b + k - w:b + k + w]))
b += fine
print('다듬음(표본)', fine, '겹침', np.corrcoef(ref, m[b - w:b + w])[0, 1])
print('마디', LAST - FIRST, 'BPM', (LAST - FIRST) * 4 * 60 * SR / (b - a))
start, end = a / len(x), b / len(x)

for t in (100, 110, 120, 130, 140):
    x = load(t)
    a, b = round(start * len(x)), round(end * len(x))
    y = x[a:b].copy()
    f = int(SR * FADE)
    r = np.linspace(0, 1, f)[:, None]
    y[-f:] = y[-f:] * np.cos(r * np.pi / 2) + x[a - f:a] * np.sin(r * np.pi / 2)   # 끝을 시작 바로 앞의 소리로 넘긴다
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', '-c:a', 'libvorbis', '-q:a', '6', f'{out}/Chip1_x{t}.ogg'],
                   input=np.clip(y, -1, 1).tobytes(), check=True)
    print(t, len(y) / SR, '초')

# 콤보 소리를 계산으로 만든다. 1번은 시안(Docs/UI/위기와콤보_시안.html)의 소리 그대로다.
# 쓰는 법: python combo_tones.py   → 후보/ 에 Note_번호_콤보.wav, Lost_번호.wav
import os, wave
import numpy as np

R = 44100
STEPS = 15                       # 15콤보부터는 같은 높이
SCALE = [0, 2, 4, 7, 9]          # 어느 음악과도 덜 부딪치는 다섯 음
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '후보')

def tone(f, d, v, kind='sine', end=None, at=0.0, total=None):
    n = int((d + .02) * R); t = np.arange(n) / R
    freq = f * ((end or f) / f) ** np.minimum(t / d, 1)
    ph = np.cumsum(freq) / R
    if kind == 'sine': w = np.sin(2 * np.pi * ph)
    else:                        # 세모파: 배음을 사람이 듣는 데까지만 더해 지직거리지 않게
        w = sum((-1) ** i * np.sin(2 * np.pi * (2 * i + 1) * ph) / (2 * i + 1) ** 2 * ((2 * i + 1) * f < 18000) for i in range(12)) * 8 / np.pi ** 2
    env = np.where(t < .008, v * t / .008, v * (.001 / v) ** np.clip((t - .008) / (d - .008), 0, 1))
    env *= np.clip((d + .02 - t) / .01, 0, 1)
    o = np.zeros(int(((total or at + d) + .02) * R) + 1); i = int(at * R); m = min(n, len(o) - i); o[i:i + m] += (w * env)[:m]
    return o

def mix(*parts):
    o = np.zeros(max(map(len, parts)))
    for p in parts: o[:len(p)] += p
    return o

def save(name, a, gain):
    with wave.open(os.path.join(OUT, name), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(R)
        w.writeframes((np.clip(a * gain, -1, 1) * 32767).astype('<i2').tobytes())

NOTES = {
    1: lambda f: mix(tone(f, .35, .4, 'triangle'), tone(f * 2, .2, .12)),                       # 시안 그대로
    2: lambda f: mix(tone(f, .5, .42), tone(f * 2, .25, .07)),                                 # 더 둥글고 부드럽게
    3: lambda f: mix(tone(f, .35, .34, 'triangle'), tone(f * 2, .3, .12), tone(f * 3, .12, .1)),  # 또랑또랑하게
}
LOSTS = {
    1: mix(tone(150, .35, .6, 'triangle', 60)),                                                # 시안 그대로
    2: mix(tone(300, .35, .5, 'triangle', 110)),                                               # 조금 높게: 작은 스피커에서도 들림
    3: mix(tone(392, .16, .36, 'triangle'), tone(261.6, .35, .42, 'triangle', at=.12)),        # 쌓이는 소리와 같은 음색으로 두 음 내려감
}
os.makedirs(OUT, exist_ok=True)
for k, make in NOTES.items():
    for s in range(STEPS):
        save(f'Note_{k}_{s + 1:02d}.wav', make(392 * 2 ** ((SCALE[s % 5] + 12 * (s // 5)) / 12)), 1.5)
for k, a in LOSTS.items(): save(f'Lost_{k}.wav', a, 1.3)

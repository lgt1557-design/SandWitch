# VARCO Sound가 준 긴 소리에서 한 번 젓는 부분만 셋씩 잘라 낸다. 저장소 맨 위에서 Blender의 python으로 돌린다.
# 첫 번째로 뽑은 1~5번은 버렸고(git b3b701a), 두 번째로 뽑은 것이 6~10번이다. 원본은 Docs/Sound/후보/젓기/(git에 없음), 자른 것은 Docs/Sound/젓기/에 남는다. 시안(젓기_build.py)이 자른 것을 읽는다.
import os, wave
import numpy as np
SRC, OUT, LONGEST, LOUD = 'Docs/Sound/후보/젓기/batter_whisk_%d.wav', 'Docs/Sound/젓기/', .3, .16
os.makedirs(OUT, exist_ok=True)
for k in range(1, 6):
    with wave.open(SRC % k) as w:
        rate, d = w.getframerate(), np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()).mean(1) / 32768
    f = np.fft.rfftfreq(len(d), 1 / rate)
    d = np.fft.irfft(np.fft.rfft(d) / (1 + (90 / np.maximum(f, 1)) ** 4), len(d))   # 웅 하는 낮은 소리를 뺀다
    h = int(rate * .005)
    e = np.convolve(np.sqrt((d[:len(d) // h * h].reshape(-1, h) ** 2).mean(1)), np.ones(5) / 5, 'same')
    floor, left, found = np.percentile(e, 20), e.copy(), []
    while len(found) < 3 and left.max() > floor * 2:
        top = int(left.argmax())
        a = b = top
        low = max(e[top] * .05, floor * 1.5)
        while a > 0 and top - a < 16 and e[a - 1] > low: a -= 1
        quietest = e[top]
        while b < len(e) - 1 and b - a < LONGEST / .005 and e[b + 1] > low:
            quietest = min(quietest, e[b + 1])
            if quietest < e[top] * .4 and e[b + 1] > max(quietest * 2.2, e[top] * .35): break   # 다음 젓는 소리가 시작된다
            b += 1
        left[max(0, a - 16):b + 16] = 0
        if (b - a) * .005 >= .1:
            found.append((a, b, e[top]))
    for i, (a, b, top) in enumerate(sorted(found)):
        s = d[max(0, a - 1) * h:(b + 2) * h].copy()
        n, m = int(rate * .004), min(len(s) // 2, int(rate * .05))
        s[:n] *= np.linspace(0, 1, n)
        s[-m:] *= np.linspace(1, 0, m) ** 2
        s /= abs(s).max()
        gain = min(np.linspace(1, 12, 111), key=lambda g: abs(np.sqrt((np.tanh(s * g) ** 2).mean()) * .9 - LOUD))   # 크기를 같게. 뾰족한 곳은 둥글게 누른다
        s = np.tanh(s * gain) * .9
        with wave.open(OUT + 'Stir_%d_%d.wav' % (k + 5, i + 1), 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate)
            w.writeframes((s * 32767).astype('<i2').tobytes())
        print(k + 5, i + 1, '%.2f초에서 %.2f초 동안, 잡음의 %.0f배, 크기 %.2f' % (a * .005, len(s) / rate, top / floor, np.sqrt((s ** 2).mean())))

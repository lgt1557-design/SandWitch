# 소리의 크기 변화를 글자로 본다 (한 칸 0.05초)
import wave,glob,os,numpy as np
for f in sorted(glob.glob(os.path.dirname(os.path.abspath(__file__))+'/*.wav')):
    w=wave.open(f);r=w.getframerate();a=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,w.getnchannels()).mean(1)/32768;n=int(r*.05)
    e=np.array([np.sqrt((a[i:i+n]**2).mean()) for i in range(0,len(a)-n,n)]);d=20*np.log10(e/e.max()+1e-6)
    c=np.abs(np.fft.rfft(a));fr=np.fft.rfftfreq(len(a),1/r);print(f"{os.path.basename(f)[:-4]:16}{len(a)/r:5.2f}s pk{abs(a).max():.2f} {int((c*fr).sum()/c.sum()):5}Hz |"+''.join(' .:-=+*#%@'[int(max(0,min(9,(x+36)/4)))] for x in d))

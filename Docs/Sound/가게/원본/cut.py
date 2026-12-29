# 원본에서 원하는 소리만 잘라 후보를 만든다. Blender에 든 파이썬으로 돌린다.
#   "C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" Docs/Sound/가게/원본/cut.py
# 한 후보 = 조각들 [(원본, 원본에서 시작, 길이, 놓을 때, 빠르기)]. 빠르기가 1보다 작으면 낮고 묵직해진다.
# 시작을 '순간' 하나로 맞추는 소리는 앞의 빈 시간을 저절로 없앤다(미는 소리는 제외).
import wave,os,numpy as np
H=os.path.dirname(os.path.abspath(__file__));O=os.path.join(H,'..','후보');R=48000
C={
 '동전':(.16,[[('coinB_3',1.34,.42,0,1)],[('coinB_4',2.08,.45,0,1)],[('coinA_1',1.17,.42,0,1)]]),
 '줄':(.10,[[('printer_2',2.00,.11,0,1)],[('printer_5',2.35,.11,0,1)],[('printer_3',.10,.11,0,1)]]),
 '합계':(.15,[[('register_1',.19,1.7,0,1)],[('register_4',.03,1.6,0,1)],[('register_3',.04,1.9,0,1)]]),
 '사기':(.16,[[('pouch_4',1.05,.55,0,1)],[('pouch_1',1.73,.5,0,1)],[('register_3',.20,.9,0,1)]]),
 '모자람':(.15,[[('knock_3',.02,.25,0,1),('knock_3',.02,.3,.13,.84)],[('knock_5',.05,.2,0,1),('knock_5',.82,.25,.13,.84)],[('knock_1',.05,.35,0,.7)]]),
 '판열림':(.15,[[('open_2',.56,.68,0,1)],[('open_5',.54,.58,0,1)],[('open_1',1.27,.70,0,1)]]),
 '판닫힘':(.15,[[('close_5',.84,.68,0,1)],[('close_1',.82,.66,0,1)],[('close_3',.53,.68,0,1)]]),
 '내려놓기':(.17,[[('plate_4',3.15,.38,0,1)],[('plate_3',1.83,.34,0,1)],[('plate_5',5.03,.3,0,1)]]),
 '문종':(.11,[[('bell_2',.89,1.2,0,1)],[('bell_3',2.04,1.1,0,1)],[('bell_5',5.42,.95,0,1)]]),
}
def rd(n):
    w=wave.open(os.path.join(H,n+'.wav'));assert w.getframerate()==R
    return np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,w.getnchannels()).mean(1)/32768
def piece(n,s,d,p,k):
    a=rd(n)[int(s*R):int((s+d)*R)]
    if not k.startswith('판'):
        j=np.argmax(np.abs(a)>.10*np.abs(a).max());a=a[max(0,j-int(.002*R)):]
    a=np.interp(np.arange(0,len(a)-1,p),np.arange(len(a)),a)
    F=np.fft.rfft(a,len(a)*2);f=np.fft.rfftfreq(len(a)*2,1/R);a=np.fft.irfft(F/(1+(50/np.maximum(f,1))**4))[:len(a)]   # 웅웅거리는 아주 낮은 소리만 뺀다
    if k.startswith('판'):a*=np.interp(np.arange(len(a))/R,[.35,.375],[2.5,1])   # 미끄러지는 소리가 끝의 '톡'에 묻히지 않게 키운다
    i=int((.06 if k.startswith('판') else .001)*R);m=int(min(len(a)*.45,{'합계':.9,'문종':.5}.get(k,.15)*R))
    a[:i]*=np.linspace(0,1,i);a[-m:]*=np.linspace(1,0,m)**1.5
    return a
if __name__=='__main__':
    os.makedirs(O,exist_ok=True)
    for k,(level,l) in C.items():
        for i,ps in enumerate(l,1):
            xs=[(int(at*R),piece(n,s,d,p,k)) for n,s,d,at,p in ps];a=np.zeros(max(q+len(x) for q,x in xs))
            for q,x in xs:a[q:q+len(x)]+=x
            e=int(.05*R);rms=max(np.sqrt((a[q:q+e]**2).mean()) for q in range(0,max(1,len(a)-e),e//4))
            a*=min(level/rms,.89/np.abs(a).max())
            w=wave.open(os.path.join(O,f'{k}_{i}.wav'),'wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes((a*32767).astype(np.int16).tobytes());w.close()
            pk=np.abs(a).max();r2=max(np.sqrt((a[q:q+e]**2).mean()) for q in range(0,max(1,len(a)-e),e//4))
            print(f'{k}_{i} {len(a)/R:.2f}s 앞 빈 시간 {np.argmax(np.abs(a)>.1*pk)/R*1000:.0f}ms 가장 큰 순간 {np.argmax(np.abs(a))/R:.2f}s 최대 {pk:.2f} 크기 {20*np.log10(r2):.1f}dB')

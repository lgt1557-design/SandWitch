import sys,wave,os,numpy as np
# 이야기의 다섯 소리. 쓰는 법: python cut.py <이 폴더> <나갈 폴더>
S,O=sys.argv[1:3];R=48000
def rd(f):
    w=wave.open(f);assert w.getsampwidth()==2,f
    a=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,w.getnchannels()).mean(1)/32768;r=w.getframerate()
    return a if r==R else np.interp(np.arange(0,len(a)-1,r/R),np.arange(len(a)),a)
def cut(n,s,d,fade,peak=.85,rise=.003):
    a=rd(f'{S}/{n}.wav')[int(s*R):int((s+d)*R)].copy();i=int(rise*R);m=int(fade*R);a[:i]*=np.linspace(0,1,i);a[-m:]*=np.linspace(1,0,m)**1.5;return a/np.abs(a).max()*peak
def sv(n,a):
    w=wave.open(f'{O}/{n}.wav','wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes((np.clip(a,-1,1)*32767).astype(np.int16).tobytes());w.close()
    print(n,round(len(a)/R,2),'초, 처음 소리',round(int(np.argmax(np.abs(a)>.2*np.abs(a).max()))/R,3),'평균 크기',round(float(20*np.log10(np.sqrt((a*a).mean()))),1),'dB')
for name,picks in {
 '문쾅':[('door_bang_4',.08,.6,.15),('door_bang_3',.08,.85,.25),('door_bang_5',.2,.65,.15)],
 '쿵':[('heavy_land_2',1.88,.4,.12),('heavy_land_5',.76,.75,.2),('heavy_land_1',4.56,.65,.2)],
 '부서짐':[('table_smashed_3',2.35,.9,.25),('table_smashed_2',0,1.95,.4),('table_smashed_5',.05,2.05,.3)],
 '힘':[('magic_rumble_1',0,1.6,.6),('magic_rumble_4',.05,2.1,.6),('magic_rumble_2',2.3,2.2,.6,.85,.25)],
 '화염':[('flame_burst_4',.12,2.2,.6),('flame_burst_2',.05,2.1,.6),('flame_burst_1',.55,3.1,.8)]}.items():
    for i,p in enumerate(picks,1):sv(f'{name}_{i}',cut(*p))

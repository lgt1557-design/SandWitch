import wave,os,sys,numpy as np
S,O=sys.argv[1:3];os.makedirs(O,exist_ok=True);R=48000
def rd(n):
    w=wave.open(f'{S}/{n}.wav');return np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,w.getnchannels()).mean(1)/32768
def hp(a,c=60):
    F=np.fft.rfft(a,len(a)*2);f=np.fft.rfftfreq(len(a)*2,1/R);return np.fft.irfft(F/(1+(c/np.maximum(f,1))**4))[:len(a)]
def cut(n,s,d,fade=.12,peak=.7):
    a=hp(rd(n))[int(s*R):int((s+d)*R)].copy();i=int(.003*R);m=min(int(fade*R),len(a)//2)
    a[:i]*=np.linspace(0,1,i);a[-m:]*=np.linspace(1,0,m)**1.5;return a/np.abs(a).max()*peak
def rate(a,p):return np.interp(np.arange(0,len(a)-1,p),np.arange(len(a)),a)
def mix(*xs):
    L=max(int(t*R)+len(a) for a,t in xs);o=np.zeros(L)
    for a,t in xs:o[int(t*R):int(t*R)+len(a)]+=a
    return o/max(1,np.abs(o).max()/.75)
def loop(n,s=.3,rms=.05):
    a=hp(rd(n),80)[int(s*R):-int(.3*R)];x=R;t=np.linspace(0,np.pi/2,x);b=a[:-x].copy();b[:x]=a[:x]*np.sin(t)+a[-x:]*np.cos(t)
    b*=rms/np.sqrt(np.mean(b**2));return b*min(1,.9/np.abs(b).max())
def sv(n,a):
    w=wave.open(f'{O}/{n}.wav','wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes((np.clip(a,-1,1)*32767).astype(np.int16).tobytes());w.close();print(n,round(len(a)/R,2),round(np.abs(a).max(),2))
for i,n in enumerate((2,4,5),1):sv(f'웅성거림_{i}',loop(f'diner_murmur_{n}'))
for i,n in enumerate((1,5,4),1):sv(f'마을낮_{i}',loop(f'village_square_{n}'))
for i,n in enumerate((1,2,4),1):sv(f'마을밤_{i}',loop(f'village_night_{n}'))
for i,(n,s,d) in enumerate(((2,1.42,1.2),(3,.16,1.3),(4,2.5,1.2)),1):sv(f'문_{i}',cut(f'shop_door_{n}',s,d,.25))
def steps(k,pick):
    for i,(n,on) in enumerate(pick,1):
        one=[cut(n,t-.01,.2,.08,.5) for t in on]
        for j,a in enumerate(one,1):sv(f'{k}_{i}_{j}',a)
        sv(f'{k}_{i}',mix(*[(one[q%len(one)],q*.32) for q in range(8)]))
steps('발소리나무',(('soft_steps_1',(.14,.48,1.0,2.52)),('soft_steps_3',(2.42,3.0,3.46,4.38)),('soft_steps_4',(.12,.96,2.02,3.26))))
steps('발소리돌',(('cobble_steps_1',(.9,1.3,1.88,3.3)),('cobble_steps_3',(.68,1.32,2.0,2.68)),('cobble_steps_4',(2.8,3.42,3.96,4.54))))
for i,(n,s,d) in enumerate(((4,.08,.62),(1,.03,.95),(3,.1,1.1)),1):sv(f'눕기_{i}',cut(f'soft_thump_{n}',s,d,.3))
for i,(n,s,d) in enumerate(((2,0,1.05),(4,0,1.1),(3,.2,1.1)),1):sv(f'틀림_{i}',cut(f'wrong_answer_{n}',s,d,.35))
# 스킬: 뽑은 것에는 연필 소리만 있다. 나무 음은 틀림 소리에서 한 음을 떼어 높여 두 번 올려 친다
note=cut('wrong_answer_2',0,.38,.25,.6);pen=cut('upgrade_chime_2',.9,.3,.1,.45)
up=mix((rate(note,1.7),0),(rate(note,2.27),.13))
sv('스킬_1',pen);sv('스킬_2',mix((pen,0),(up,.2)));sv('스킬_3',up)

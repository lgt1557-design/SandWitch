import sys,wave,os,numpy as np
# 발 구르기, 항아리 동전, 그리고 있는 소리로 만든 셋. 쓰는 법: python cut.py <이 폴더> <게임의 Audio 폴더> <나갈 폴더>
S,G,O=sys.argv[1:4];os.makedirs(O,exist_ok=True);R=48000
def rd(f):
    w=wave.open(f);assert w.getsampwidth()==2,f
    a=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,w.getnchannels()).mean(1)/32768;r=w.getframerate()
    return a if r==R else np.interp(np.arange(0,len(a)-1,r/R),np.arange(len(a)),a)
def cut(n,s,d,fade=.1,peak=.75):
    a=rd(f'{S}/{n}.wav')[int(s*R):int((s+d)*R)].copy();i=int(.003*R);m=min(int(fade*R),len(a)//2);a[:i]*=np.linspace(0,1,i);a[-m:]*=np.linspace(1,0,m)**1.5;return a/np.abs(a).max()*peak
def game(n,v=1):return rd(f'{G}/{n}.wav')*v
def rate(a,p):return np.interp(np.arange(0,len(a)-1,p),np.arange(len(a)),a)
def mix(*xs):
    o=np.zeros(max(int(t*R)+len(a) for a,t in xs))
    for a,t in xs:o[int(t*R):int(t*R)+len(a)]+=a
    return o*min(1,.9/np.abs(o).max())
def sv(n,a): # 있는 소리는 작아서 새 소리와 견주기 쉽게 크기를 맞춘다
    a=a*max(1,.55/np.abs(a).max())
    w=wave.open(f'{O}/{n}.wav','wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes((np.clip(a,-1,1)*32767).astype(np.int16).tobytes());w.close();print(n,round(len(a)/R,2),'초, 크기',round(float(np.abs(a).max()),2),'처음 소리',round(int(np.argmax(np.abs(a)>.2*np.abs(a).max()))/R,3))
one=cut('foot_stomp_4',.05,.28)
for i,a in enumerate((cut('foot_stomp_1',2.53,.62,.15),cut('foot_stomp_2',.09,.55,.15),mix((one,0),(rate(one,.9),.26))),1):sv(f'발구르기_{i}',a)
coin=game('Shop/Shop_Coin',.75)
for i,a in enumerate((cut('coin_clink_5',.19,.7,.35),cut('coin_clink_4',.59,.62,.25),cut('coin_clink_3',2.85,.42,.2)),1):
    sv(f'항아리_{i}',a);sv(f'항아리와돈_{i}',mix((coin,0),(.6*a,.12)))
t,k=game('Skins/Forest/Forest_ClockTick'),game('Skins/Forest/Forest_ClockTock')
sv('급함_1',mix((t,0),(k,.3)));sv('급함_2',mix((t,0),(k,.22),(t,.44),(k,.66)))
sv('열기_1',game('Skins/Forest/Forest_LidPop'));sv('마감_1',rate(game('Shop/Shop_PanelClose'),.8))
sv('창열기_1',game('Shop/Shop_PanelOpen',.7));sv('창닫기_1',game('Shop/Shop_PanelClose',.7));sv('지금화남_1',game('Talk/Talk_GuestShock',.8))

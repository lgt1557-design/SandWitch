import sys,runpy,numpy as np,os
# 1차에서 고른 것과 다시 뽑은 새소리. cut.py의 함수를 쓴다
S,O,CUT,BIRD,WRONG=sys.argv[1:6]
sys.argv=['cut',S,O];g=runpy.run_path(CUT);R=48000;rd,hp,loop,sv=(g[k] for k in('rd','hp','loop','sv'))
# 짧은 조각을 겹쳐 길게 잇는다. 끝의 조각이 처음으로 돌아가며 겹쳐서 이음매가 없다
def cloud(a,sec=32,grain=3.2,fade=1.3,rms=.05,seed=3):
    rng=np.random.default_rng(seed);a=hp(a,80)[int(.3*R):-int(.3*R)];n=int(grain*R);f=int(fade*R);hop=n-f;k=int(round(sec*R/hop));L=k*hop;o=np.zeros(L)
    w=np.ones(n);t=np.linspace(0,np.pi/2,f);w[:f]=np.sin(t);w[-f:]=np.cos(t);last=-R*9
    for i in range(k):
        while True:
            s=rng.integers(0,len(a)-n)
            if abs(s-last)>.7*R:break
        last=s;p=a[s:s+n]/np.sqrt(np.mean(a[s:s+n]**2));o[(np.arange(n)+i*hop)%L]+=p*w
    o*=rms/np.sqrt(np.mean(o**2));return o*min(1,.9/np.abs(o).max())
m=cloud(rd("diner_murmur_4"));q=int(.7*R);cs=np.cumsum(np.concatenate([[0],m[-q:]**2,m**2,m[:q]**2]));lv=np.sqrt((cs[np.arange(len(m))+q+q//2]-cs[np.arange(len(m))+q-q//2])/q);m=m*(lv/lv.mean())**-.7;sv('웅성거림_고름',m)
h=int(.25*R);e=np.array([np.sqrt(np.mean(m[i:i+h]**2)) for i in range(0,len(m)-h,h)]);print('크기의 흔들림(dB)',round(20*np.log10(e.max()/e.min()),1),'| 이음매 앞뒤 차이',round(abs(m[0]-m[-1]),4),'평소 이웃 차이',round(np.abs(np.diff(m)).max(),4))
rdg=rd.__globals__;rdg['S']=BIRD
for i,n in enumerate((5,2,4),1):sv(f'새소리_{i}',loop(f'birdsong_{n}',rms=.045))
# 틀린 키 소리(Feel_Wrong)를 길게: 1 두 번째가 낮아지는 툭-투웅, 2 한 번을 느리게, 3 세 번 내려감
import wave
w=wave.open(WRONG);ch=w.getnchannels();x=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,ch).mean(1)/32768;assert w.getframerate()==R
rate=g['rate'];mix=g['mix']
def tail(a,keep=.06,slow=1.9): # 앞의 '툭'은 그대로 두고 뒤쪽만 잘게 겹쳐 늘인다
    k=int(keep*R);b=a[k:];n=int(.03*R);h=n//2;win=np.hanning(n);L=int(len(b)*slow);o=np.zeros(L+n);c=np.zeros(L+n)
    for p in range(0,L,h):
        s=min(int(p/slow),len(b)-n); best=s
        o[p:p+n]+=b[best:best+n]*win;c[p:p+n]+=win
    o=o[:L]/np.maximum(c[:L],.2);r=np.concatenate([a[:k],o]);f=int(.12*R);r[-f:]*=np.linspace(1,0,f);return r
def nm(a,p=.8):return a/np.abs(a).max()*p
sv('틀림길게_1',nm(mix((x,0),(.95*tail(rate(x,.84)),.15))));sv('틀림길게_2',nm(tail(rate(x,.9),slow=2.2)));sv('틀림길게_3',nm(mix((x,0),(rate(x,.89),.13),(tail(rate(x,.79)),.26))));sv('틀린키_원래',nm(x))

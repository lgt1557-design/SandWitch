# 원본에서 쓸 곳만 잘라 후보를 만든다. (원본, 시작, 길이, 빠르기: 1보다 작으면 낮고 묵직해진다)
import wave,os,numpy as np
H=os.path.dirname(os.path.abspath(__file__));O=os.path.join(H,'..','후보')
C={'토끼':[('animal_gasp_1',0,1.5,1),('animal_gasp_3',0,1.5,1),('animal_gasp_4',0,1.5,1),('animal_gasp_5',0,1.3,1),('animal_gasp_5',0,1.3,1.25)],
 '빵':[('bread_thump_1',0,.45,.62),('bread_thump_2',0,.5,.62),('bread_thump_3',0,.5,.62),('bread_thump_4',0,.45,.55),('bread_thump_2',2.13,.45,.7)],
 '소스':[('squeeze_mayo_1',5.4,.95,1),('squeeze_mayo_2',.25,.85,1),('squeeze_mayo_3',1.95,.9,1),('squeeze_mayo_4',2.5,.85,1),('squeeze_mayo_5',0,.85,1)],
 '꿀꺽':[('gulp_swallow_1',0,1.1,.9),('gulp_swallow_2',.05,1.1,.9),('gulp_swallow_3',.35,.85,1),('gulp_swallow_4',.05,1.1,1),('gulp_swallow_5',.35,.75,.85)]}
def rd(n):
    w=wave.open(os.path.join(H,n+'.wav'));r=w.getframerate();return np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,w.getnchannels()).mean(1)/32768,r
for k,l in C.items():
    for i,(n,s,d,p) in enumerate(l,1):
        a,r=rd(n);a=a[int(s*r):int((s+d)*r)]
        if k in('빵','꿀꺽'):   # 앞의 빈 곳을 없애 화면과 딱 맞춘다
            j=np.argmax(np.abs(a)>.12*np.abs(a).max());a=a[max(0,j-int(.004*r)):]
        a=np.interp(np.arange(0,len(a)-1,p),np.arange(len(a)),a)
        if k=='빵':   # 부딪히는 높은 소리를 줄이고 낮은 울림을 더한다
            F=np.fft.rfft(a,len(a)*2);f=np.fft.rfftfreq(len(a)*2,1/r);F*=(1+1.2*np.exp(-(f/160)**2))/(1+(f/2600)**2);a=np.fft.irfft(F)[:len(a)]
            t=np.arange(len(a))/r;a=a/np.abs(a).max()+.55*np.sin(2*np.pi*(62*t+9*(1-np.exp(-t*28))/28*6))*np.exp(-t*15)*(1-np.exp(-t*600))
        n_=int(.004*r);m=min(len(a)//3,int(.12*r));a[:n_]*=np.linspace(0,1,n_);a[-m:]*=np.linspace(1,0,m)**1.5
        e=int(.05*r);rms=max(np.sqrt((a[q:q+e]**2).mean()) for q in range(0,len(a)-e,e));a*=min({'토끼':.17,'빵':.30,'소스':.13,'꿀꺽':.22}[k]/rms,.93/np.abs(a).max())
        w=wave.open(os.path.join(O,f'{k}_{i}.wav'),'wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(r);w.writeframes((a*32767).astype(np.int16).tobytes());w.close();print(k,i,round(len(a)/r,2),'s peak',round(np.abs(a).max(),2))

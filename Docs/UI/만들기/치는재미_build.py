# 치는 재미 시안을 만든다: 소리를 자르고, 그림·소리·글꼴을 한 파일에 담는다. (저장소 맨 위에서 실행)
import wave,numpy as np,base64,json,sys
O='Docs/Sound/손맛/원본/';C='Docs/Sound/손맛/후보/';A='Assets/_Project/'
def load(f):
    w=wave.open(f);r=w.getframerate();c=w.getnchannels()
    return (np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768).reshape(-1,c).mean(1),r
def save(n,a,r=48000):
    w=wave.open(C+n+'.wav','wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(r);w.writeframes((np.clip(a,-1,1)*32767).astype('<i2').tobytes());w.close()
def cut(n,src,t,sec,fin,fout,peak):
    a,r=load(O+src+'.wav');a=a[int(t*r):int((t+sec)*r)].copy()
    i=int(fin*r);o=int(fout*r);a[:i]*=np.linspace(0,1,i);a[-o:]*=np.linspace(1,0,o)**2;save(n,a*peak/np.abs(a).max(),r)
cut('save1','save_heal_1',1.45,2.6,.03,1.6,.6);cut('save2','save_heal_3',.1,2.4,.02,1.4,.6);cut('save3','save_wind_4',.3,1.7,.03,1.0,.6)
def glass(n,src,near,sec,fout):   # 유리 깨지는 소리: near초 뒤에서 처음 부딪히는 곳부터. 들리는 크기(처음 0.3초)를 서로 같게
    a,r=load(O+src+'.wav');i=int(near*r);s=np.abs(a[i:]);i+=int(np.argmax(s>s[:int(.2*r)].max()*.15))-int(.002*r);a=a[max(0,i):max(0,i)+int(sec*r)].copy()
    q=int(.001*r);o=min(int(fout*r),len(a));a[:q]*=np.linspace(0,1,q);a[-o:]*=np.linspace(1,0,o)**2
    a*=.07/np.sqrt((a[:int(.3*r)]**2).mean());a*=min(1,.7/np.abs(a).max());save(n,a,r)
glass('lost1','glass_shatter_2',0,.6,.35);glass('lost2','glass_shatter_4',0,.9,.5);glass('lost3','glass_crack_5',.2,.55,.3);glass('lost4','crystal_shatter_5',.03,.85,.4);glass('lost5','glass_crack_3',1.42,.25,.12)
cut('wrong1','wrong_buzz_5',.05,.32,.004,.15,.5);cut('wrong2','wrong_splat_5',2.0,.22,.003,.1,.6)
cut('undo1','undo_cork_1',.065,.16,.002,.08,.6);cut('undo2','undo_cork_3',3.205,.16,.002,.08,.6)
r=48000;n=int(.26*r);t=np.arange(n)/n;x=np.random.default_rng(3).normal(size=n);y=np.zeros(n);l=b=0.   # 아주 빠를 때의 휙: 잡음을 좁은 띠로 걸러 위로 쓸어 올림
for i in range(n):
    f=2*np.sin(np.pi*(700+3600*t[i])/r);l+=f*b;h=x[i]-l-.7*b;b+=f*h;y[i]=b
y*=np.sin(np.pi*t**.7)**2;save('whoosh',y*.5/np.abs(y).max())
b64=lambda p:base64.b64encode(open(p,'rb').read()).decode()
S={k:C+k+'.wav' for k in 'save1 save2 save3 lost1 lost2 lost3 lost4 lost5 wrong1 wrong2 undo1 undo2 whoosh'.split()}
K=A+'Audio/Skins/'   # 2026-12-28 서로 바꿈: 숲은 나무 소리, 목조 방은 숲 소리
S|={'forest_key':K+'Wood/Wood_Key.wav','forest_wrong':K+'Wood/Wood_Wrong.wav','forest_enter':K+'Wood/Wood_Confirm.wav','wood_wrong':K+'Forest/Forest_Wrong.wav','wood_enter':K+'Forest/Forest_Confirm.wav','undo0':K+'Forest/Forest_Backspace.wav','heart':A+'Audio/Alert/Alert_Heartbeat.wav','music':A+'Audio/Music/Bossa/Bossa1_x110.ogg'}
S|={f'wood_key{i}':K+f'Forest/Forest_Key_{i}.wav' for i in range(1,7)}
I={n:b64(A+f'Art/UI/Icons/Ingredients/Icon_{n}.png') for n in 'Ham Turkey Tuna American Cheddar EggMayo Bacon Pepperoni Salami'.split()}
T=open('Docs/UI/만들기/치는재미_tpl.html',encoding='utf-8').read()
for k,v in {'FONT':b64(A+'Art/Fonts/Jua-Regular.ttf'),'PAPER':b64(A+'Art/UI/Paper/UI_PaperTorn.png'),'BG':b64('Docs/UI/만들기/치는재미_배경.jpg'),'SOUNDS':json.dumps({k:b64(v) for k,v in S.items()}),'ICONS':json.dumps(I),'FAST':'[3,5]'}.items(): T=T.replace('%%'+k+'%%',v)
open('Docs/UI/치는재미_시안.html','w',encoding='utf-8').write(T);print(len(T)//1024,'KB')

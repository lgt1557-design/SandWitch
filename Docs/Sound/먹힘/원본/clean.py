# 녹음한 꿀꺽에서 마이크 잡음만 뺀다. 소리가 없는 앞뒤에서 잡음의 크기를 읽어 그만큼 줄인다. 높낮이와 빠르기는 그대로.
import wave,numpy as np
w=wave.open('녹음_꿀꺽_원본.wav');r=w.getframerate();a=np.frombuffer(w.readframes(-1),np.int16)/32768
N=1024;H=128;W=np.hanning(N+1)[:-1];p=np.pad(a,(N,N));idx=range(0,len(p)-N,H)
X=np.array([np.fft.rfft(p[i:i+N]*W) for i in idx]);t=(np.array(idx)+N/2-N)/r;M=np.abs(X)
noise=np.maximum(np.sqrt((M[(t>.03)&(t<.27)]**2).mean(0)),np.sqrt((M[(t>.82)&(t<1.08)]**2).mean(0)))
G=np.sqrt(np.clip(1-(2.0*noise/(M+1e-9))**2,0,1))
k=np.ones(3)/3;G=np.apply_along_axis(lambda v:np.convolve(v,k,'same'),0,G);G=np.apply_along_axis(lambda v:np.convolve(v,k,'same'),1,G)   # 지글거리는 소리가 남지 않게 고르게
G=np.maximum(G,.02);f=np.fft.rfftfreq(N,1/r);G=G*(1/(1+(60/(f+1))**4))
y=np.zeros(len(p));n=np.zeros(len(p))
for i,x,g in zip(idx,X,G): y[i:i+N]+=np.fft.irfft(x*g)*W;n[i:i+N]+=W*W
y=(y/np.maximum(n,1e-3))[N:-N][:len(a)]
db=lambda v:20*np.log10(np.sqrt((v**2).mean())+1e-9)
for nm,v in(('전',a),('후',y)): print(nm,'잡음',round(db(v[int(.05*r):int(.25*r)]),1),round(db(v[int(.85*r):int(1.05*r)]),1),'꿀꺽',round(db(v[int(.30*r):int(.72*r)]),1))
def save(name,v):
    s=v[int(.285*r):int(.80*r)].copy();m=int(.006*r);q=int(.09*r);s[:m]*=np.linspace(0,1,m);s[-q:]*=np.linspace(1,0,q)
    e=int(.05*r);rms=max(np.sqrt((s[i:i+e]**2).mean()) for i in range(0,len(s)-e,e//2));s*=min(.24/rms,.93/abs(s).max())
    o=wave.open(name,'wb');o.setnchannels(1);o.setsampwidth(2);o.setframerate(r);o.writeframes((s*32767).astype(np.int16).tobytes());o.close();print(name,round(len(s)/r,2),'peak',round(abs(s).max(),2))
save('../최종/꿀꺽.wav',y);save('../후보/꿀꺽_잡음있음.wav',a)

import sys,wave,numpy as np
# 사용자가 고른 소리를 게임 파일로 만든다 (2027-01-01). 쓰는 법: python final.py <자른 소리 폴더> <게임의 Audio/Tale 폴더>
S,O=sys.argv[1:3];R=48000
def rd(n):
    w=wave.open(f'{S}/{n}.wav');return np.frombuffer(w.readframes(w.getnframes()),np.int16)/32768
def lead(a,keep=.005): # 앞의 빈 곳을 덜어 화면과 맞춘다
    i=max(0,int(np.argmax(np.abs(a)>.05*np.abs(a).max()))-int(keep*R));a=a[i:].copy();m=int(.003*R);a[:m]*=np.linspace(0,1,m);return a
def sv(n,a):
    a=a*min(1,.85/np.abs(a).max())
    w=wave.open(f'{O}/Tale_{n}.wav','wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes((a*32767).astype(np.int16).tobytes());w.close();print(n,round(len(a)/R,2),'초, 처음 소리',round(int(np.argmax(np.abs(a)>.2*np.abs(a).max()))/R,3))
sv('Knock',lead(rd('문쾅_1')));sv('Crash',lead(rd('부서짐_1')));sv('Glow',lead(rd('힘_3')));sv('Fire',lead(rd('화염_1')))
# 영주의 쿵: 문 2번의 울림이 잦아들 때 부서짐 2번이 이어진다
a,b=lead(rd('문쾅_2')),lead(rd('부서짐_2'));at=len(a)-int(.12*R);o=np.zeros(at+len(b));o[:len(a)]+=a;o[at:]+=b;sv('Land',o)

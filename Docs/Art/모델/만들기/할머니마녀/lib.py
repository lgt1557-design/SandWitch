# w5_*.py가 함께 쓰는 도구: PNG 읽고 쓰기, 흐리기 (Blender의 Python에 PIL이 없어서)
import numpy as np, zlib, struct
D="C:/Users/503-18/AppData/Local/Temp/claude/s/808387512650/scratchpad/"; G="C:/SandWitch/SandWitch_Unity/Docs/Art/모델/질감/"  # D: 대응표와 결과가 놓이는 임시 폴더, G: 다시 칠하기 전의 원본 질감
def readpng(p):
    b=open(p,'rb').read(); i=8; dat=b''
    while i<len(b):
        n,=struct.unpack('>I',b[i:i+4]); t=b[i+4:i+8]; c=b[i+8:i+8+n]; i+=12+n
        if t==b'IHDR': w,h,bd,ct,_,_,il=struct.unpack('>IIBBBBB',c)
        if t==b'IDAT': dat+=c
    assert bd in(8,16) and il==0,(bd,ct,il)
    ch={0:1,2:3,4:2,6:4}[ct]; bp=ch*bd//8; raw=np.frombuffer(zlib.decompress(dat),np.uint8).reshape(h,w*bp+1); out=np.zeros((h,w*bp),np.uint8); prev=np.zeros(w*bp,np.uint8)
    for y in range(h):
        f=raw[y,0]; l=raw[y,1:].copy()
        if f==2: l=l+prev
        elif f==1: l=np.add.accumulate(l.reshape(w,bp),axis=0,dtype=np.uint8).ravel()
        elif f in(3,4):
            L=l.tolist(); P=prev.tolist()
            if f==3:
                for x in range(len(L)): L[x]=(L[x]+(((L[x-bp] if x>=bp else 0)+P[x])>>1))&255
            else:
                for x in range(len(L)):
                    a=L[x-bp] if x>=bp else 0; q=P[x]; c=P[x-bp] if x>=bp else 0; e=a+q-c; pa=abs(e-a); pb=abs(e-q); pc=abs(e-c)
                    L[x]=(L[x]+(a if pa<=pb and pa<=pc else q if pb<=pc else c))&255
            l=np.array(L,np.uint8)
        out[y]=l; prev=l
    a=out.reshape(h,w,bp)[...,::bd//8]
    return a[...,:3].astype(np.float32)/255 if ch>=3 else np.repeat(a[...,:1],3,2)/255.
def writepng(p,a):
    a=(np.clip(a,0,1)*255+.5).astype(np.uint8); h,w=a.shape[:2]; r=np.zeros((h,w*3+1),np.uint8); r[:,1:]=a.reshape(h,-1)
    c=lambda t,d: struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(p,'wb').write(b'\x89PNG\r\n\x1a\n'+c(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+c(b'IDAT',zlib.compress(r.tobytes(),4))+c(b'IEND',b''))
def samp(img,u,v):  # u,v 0..1, v=0 아래. img는 위가 0행
    h,w=img.shape[:2]; x=np.clip(u*w-.5,0,w-1.001); y=np.clip((1-v)*h-.5,0,h-1.001); x0=x.astype(int); y0=y.astype(int); fx=(x-x0)[...,None]; fy=(y-y0)[...,None]
    return (img[y0,x0]*(1-fx)+img[y0,x0+1]*fx)*(1-fy)+(img[y0+1,x0]*(1-fx)+img[y0+1,x0+1]*fx)*fy
def blur(a,s):
    r=int(3*s)+1; k=np.exp(-.5*(np.arange(-r,r+1)/s)**2); k/=k.sum()
    for ax in(0,1):
        p=[(0,0)]*a.ndim; p[ax]=(r,r); q=np.pad(a,p,mode='edge'); o=0
        for i,kk in enumerate(k): o=o+kk*q.take(np.arange(i,i+a.shape[ax]),ax)
        a=o.astype(np.float32)
    return a

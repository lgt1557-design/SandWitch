# Unity가 FBX 안의 조각에 붙이는 번호(fileID)를 셈한다 (fileIdsGeneration 2: XXH64("Type:종류->이름0")). 있는 에셋의 값 셋으로 맞춰 봤다. Unity 없이 .meta와 에셋을 이을 때 쓴다
M=(1<<64)-1;P=[0x9E3779B185EBCA87,0xC2B2AE3D27D4EB4F,0x165667B19E3779F9,0x85EBCA77C2B2AE63,0x27D4EB2F165667C5]
rl=lambda x,r:((x<<r)|(x>>(64-r)))&M
def rnd(a,i): return rl((a+i*P[1])&M,31)*P[0]&M
def xxh(b,seed=0):
    n=len(b);i=0
    if n>=32:
        v=[(seed+P[0]+P[1])&M,(seed+P[1])&M,seed,(seed-P[0])&M]
        while i+32<=n:
            for k in range(4): v[k]=rnd(v[k],int.from_bytes(b[i:i+8],'little')); i+=8
        h=(rl(v[0],1)+rl(v[1],7)+rl(v[2],12)+rl(v[3],18))&M
        for x in v: h=((h^rnd(0,x))*P[0]+P[3])&M
    else: h=(seed+P[4])&M
    h=(h+n)&M
    while i+8<=n: h=(rl(h^rnd(0,int.from_bytes(b[i:i+8],'little')),27)*P[0]+P[3])&M; i+=8
    if i+4<=n: h=(rl(h^(int.from_bytes(b[i:i+4],'little')*P[0]&M),23)*P[1]+P[2])&M; i+=4
    while i<n: h=rl(h^(b[i]*P[4]&M),11)*P[0]&M; i+=1
    h^=h>>33;h=h*P[1]&M;h^=h>>29;h=h*P[2]&M;h^=h>>32
    return h-(1<<64) if h>>63 else h
fid=lambda t,n,k=0: xxh(f'Type:{t}->{n}{k}'.encode())

# 확정한 자세 (2026-12-25 사용자): 다리를 뻗고 털썩 앉아 마녀를 바라보고, 먹을 때는 마녀 쪽으로 몸을 돌려 두 손으로 들고 먹는다
# 마녀는 둘 사이의 뒤쪽 위에 있다. 토끼는 왼쪽(+), 거북이는 오른쪽(-)으로 돌아야 마녀를 본다
K={'토끼':dict(
     stand=dict(thigh=(2,5),shin=(-2,4),arm=(4,32),fore=(24,14)),
     bend=dict(hips=26,spine=22,head=(6,0,0),thigh=(58,12),shin=(-34,6),arm=(-24,40),fore=(6,24),y=.05),
     drop=dict(hips=4,spine=14,head=(8,0,0),thigh=(92,24),shin=(30,16),foot=-20,arm=(64,44),fore=(84,24),y=.10),
     kick=dict(hips=-16,spine=-8,head=(-8,16,0),yaw=14,thigh=(104,28),shin=(100,22),foot=-92,arm=(58,46),fore=(80,24),y=.10),
     sit=dict(hips=-6,spine=4,head=(-20,36,0),yaw=36,thigh=(84,26),shin=(82,20),foot=-70,arm=(30,30),fore=(50,6),y=.10),
     eat=dict(hips=-4,spine=2,head=(-20,42,0),yaw=44,thigh=(84,26),shin=(82,20),foot=-70,arm=(60,24),fore=(88,-26),fold=22,y=.10),
     bite=dict(hips=-2,spine=8,head=(8,44,0),yaw=44,thigh=(84,26),shin=(82,20),foot=-70,arm=(70,24),fore=(112,-28),fold=22,y=.10)),
   '거북이':dict(
     stand=dict(thigh=(2,5),shin=(-2,4),arm=(4,36),fore=(24,16)),
     bend=dict(hips=22,spine=18,head=(4,0,0),thigh=(56,12),shin=(-32,6),arm=(-10,46),fore=(10,26),y=.05),
     drop=dict(hips=4,spine=10,head=(6,0,0),thigh=(90,24),shin=(30,16),foot=-20,arm=(64,48),fore=(84,26),y=.10),
     kick=dict(hips=-12,spine=-6,head=(-6,-6,0),thigh=(102,30),shin=(98,24),foot=-90,arm=(58,50),fore=(80,26),y=.10),
     sit=dict(hips=-4,spine=6,head=(-20,-22,0),yaw=-12,thigh=(84,28),shin=(80,22),foot=-70,arm=(34,34),fore=(55,8),y=.10),
     eat=dict(hips=-2,spine=4,head=(-20,-36,0),yaw=-44,thigh=(84,28),shin=(80,22),foot=-70,arm=(56,24),fore=(82,-26),fold=22,y=.10),
     bite=dict(hips=0,spine=8,head=(14,-42,0),yaw=-44,thigh=(84,28),shin=(80,22),foot=-70,arm=(64,24),fore=(102,-28),fold=22,y=.10))}
def add(p,**d):
    '''자세 p에 조금씩 더한다'''
    q=dict(p)
    for k,v in d.items(): a=q.get(k,(0,0,0) if isinstance(v,tuple) else 0); q[k]=tuple(x+y for x,y in zip(a,v)) if isinstance(v,tuple) else a+v
    return q
def between(a,b,w):
    from poser import BASE
    a,b={**BASE,**a},{**BASE,**b}; return {k:tuple(x+(y-x)*w for x,y in zip(a[k],b[k])) if isinstance(a[k],tuple) else a[k]+(b[k]-a[k])*w for k in a}

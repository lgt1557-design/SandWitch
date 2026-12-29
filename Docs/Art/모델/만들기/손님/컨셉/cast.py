# 손님 배역. small=토끼 몸(2.5등신), tall=주인공 몸(4.5등신). 이웃은 정해진 외형을 따르고, 루시의 머리색과 행상인의 모습은 임시
from kit import *
SC=1.25
def shirt(g,h,sleeve=.19,z0=.20,drape=0,off=.012):
    if g.kind=='small': g.wear(h,off,z0=z0,z1=.462,x1=sleeve,drape=drape)
    else: g.paint2(g.shirt,h)
def pants(g,h,shoe=None,z0=.06):
    if g.kind=='small':
        g.wear(h,.010,z0=z0,z1=.235)
        if shoe: g.wear(shoe,.012,z1=.066)
    else: g.paint2(g.pants,h); g.paint2(g.shoes,shoe or '6B4630')
def paint2(s,o,h): 
    for m in[m for m in o.modifiers if m.type=='SOLIDIFY']: o.modifiers.remove(m)
    s.paint(o,h)
Guest.paint2=paint2
def Z(g,z): return z if g.kind=='small' else {.235:.93,.462:1.36,.14:.55,.08:.30}.get(z,z)
# ---- 동물 (확정 그림 둘 + 기본 손님 셋) ----
def squirrel(**k):
    g=Guest('small','E0802F',SC); g.ears('E0802F','F6E3C6',(.62,.05,.95),(.24,.15,.52),(0,12)); g.face(nose='B5603A',**k)
    g.ell((.06,.12,.90),(.80,.80,.30),'2F63B8',head=True,rot=(0,8,0)); g.tube([(.06,.12,1.12),(.10,.12,1.34)],.05,'2F63B8',head=True)
    shirt(g,'F6EBD3',.18,z0=.17,drape=.12)
    for x,z,c in((.055,.37,'3B78C8'),(.062,.325,'D8452F'),(.055,.28,'EDBE35')): g.ell((x,-.172 if z<.33 else -.158,z),(.016,.012,.016),c,'Spine1')
    T=[(0,.06,.20),(-.03,.17,.22),(-.08,.25,.36),(-.12,.27,.55),(-.13,.25,.74),(-.11,.23,.90)]; g.tube(T,[.03,.055,.085,.10,.105,.085],'E0802F','Hips'); g.tube([(-.13,.25,.76),(-.12,.235,.87),(-.09,.215,.98),(-.06,.20,1.06)],[.110,.098,.055,.004],'3F97D6','Hips')
    g.hold(lambda p:(g.tube([p+Vector((-.01,-.05,-.07)),p+Vector((-.01,-.06,.11))],.011,'5A3A25','RightHand'),g.ell(p+Vector((-.01,-.06,.135)),(.020,.020,.036),'3F97D6','RightHand')),STAND); return g
def mole(**k):
    c='7B7389'; g=Guest('small',c,SC,hands='F2A9A6',feet='F2A9A6'); g.face(eye=.10,x=.36,mouth=True,**k); g.ell((0,-1.10,-.30),(.17,.22,.15),'F2A9A6',head=True)
    for d in(1,-1): g.ring((d*.37,-1.06,-.08),.27,.035,'231A17',rot=d*20)
    g.tube([(-.10,-1.13,-.06),(.10,-1.13,-.06)],.03,'231A17',head=True)
    g.lathe([(1.22,.36),(1.25,.41),(1.05,.52),(1.0,.62),(.93,.84),(.70,1.05),(.35,1.16),(0,1.19)],(0,.10,0),'EADFC6',head=True,rot=(-14,0,0)); g.lathe([(1.075,.50),(1.075,.64),(1.0,.66)],(0,.10,0),'E3B23A',head=True,rot=(-14,0,0))
    g.wear('EDBE35',.014,z0=.20,z1=.455,x1=.135,front=.055)
    def net(p):
        x,y=p.x-.02,p.y-.05; g.tube([(x,y,.02),(x,y,.80)],.012,'8A5A38','RightHand'); g.tube([(x+.11*math.cos(i*math.pi/10),y,.90+.11*math.sin(i*math.pi/10)) for i in range(21)],.012,'8A5A38','RightHand'); g.ell((x,y+.05,.90),(.10,.13,.10),'F7F4EC','RightHand')
    g.hold(net,STAND); return g
def bear(**k):
    c='8A5A38'; g=Guest('small',c,SC*1.06); g.ears(c,'C79468',(.68,.05,.80),(.27,.16,.27),(0,0)); g.face(nose=None,**k); g.ell((0,-.93,-.36),(.36,.26,.27),'D9B083',head=True); g.ell((0,-1.20,-.24),(.13,.09,.09),'2B1A12',head=True)
    g.wear('3F7D4E',.014,z0=.06,z1=.34); 
    for d in(1,-1): g.tube([(d*.07,-.165,.33),(d*.085,-.12,.42),(d*.08,-.05,.462),(d*.07,.05,.40),(d*.06,.075,.33)],.014,'3F7D4E','Spine2')
    return g
def cat(**k):
    c='4B4A57'; g=Guest('small',c,SC*.97)
    for d in(1,-1): g.lathe([(.34,0),(.22,.30),(.03,.62)],(d*.56,.05,.72),c,head=True,rot=(0,d*16,0),flat=.55); g.lathe([(.20,0),(.12,.2),(.02,.40)],(d*.55,-.10,.74),'F0B7A8',head=True,rot=(0,d*16,0),flat=.4)
    g.face(iris='C9A227',nose='F0A9A0',**k); g.ell((0,-.90,-.40),(.30,.18,.20),'F4EEE4',head=True)
    g.lathe([(.12,.425),(.155,.44),(.155,.475),(.12,.49)],(0,-.055,0),'D2423A','Spine2'); g.wear('D2423A',.02,z0=.30,z1=.44,x1=.045,front=0) if 0 else None
    g.ell((.06,-.19,.39),(.035,.02,.07),'D2423A','Spine2'); g.tube([(0,.05,.2),(.05,.15,.18),(.13,.21,.26),(.15,.22,.42),(.10,.22,.52)],[.028,.03,.03,.03,.022],c,'Hips'); return g
def sheep(**k):
    c='3E3632'; w='F7F0E2'; g=Guest('small',c,SC); g.ears(c,'C98F84',(1.05,.05,.12),(.34,.12,.15),(0,24)); g.face(nose='C98F84',brow='F7F0E2',**k)
    import random; r=random.Random(4)
    for x,y,z,q in((0,.05,.86,.62),(.45,0,.74,.42),(-.45,0,.74,.42),(0,-.45,.80,.40),(.3,.5,.62,.5),(-.3,.5,.62,.5),(0,.78,.25,.5),(.55,.55,.1,.42),(-.55,.55,.1,.42)): g.ell((x,y,z),(q,q,q*.8),w,head=True)
    g.wear(w,.034,z0=.13,z1=.45,x1=.135)
    return g
# ---- 사람 ----
SK='F7CFAE'; TAN='E9B187'
def tall_or_small(kind,skin,sc=1,wide=1): return Guest(kind,skin,SC*sc if kind=='small' else sc,wide)
def apron(g,h):
    if g.kind=='small':
        a=g.wear(h,.030,z0=.085,z1=.40,x1=.115); bm=bmesh.new(); bm.from_mesh(a.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.calc_center_median().y>-.05],context='FACES'); bm.to_mesh(a.data); bm.free()
    else:
        bm=bmesh.new(); P=[]
        for i in range(13):
            z=1.24-.72*i/12; hw=.12 if i<4 else .215; P.append([bm.verts.new((hw*math.sin(t*1.25),-.045-(.175+.045*i/12)*math.cos(t*1.1),z)) for t in[j/5-1 for j in range(11)]])
        for a,b in zip(P,P[1:]):
            for i in range(10): bm.faces.new((a[i],a[i+1],b[i+1],b[i]))
        def w(v): t=max(0,min(1,(.92-v.z)*3)); l=max(0,min(1,.5+v.x*2.5)); return {'Spine1':1-t,'LeftUpLeg':t*l,'RightUpLeg':t*(1-l)}
        g.mesh(bm,h,w)
def cape(g,h,length=.17,trim=None):
    t=g.kind=='tall'; c=(0,g.H[1],0); z=.475 if not t else 1.405; k=1 if not t else 1.0; r=(.10,.17,.215,.235) if not t else (.10,.24,.33,.36); L=length if not t else length*2
    g.lathe([(r[0],z),(r[1],z-L*.18),(r[2],z-L*.55),(r[3],z-L)],c,h,'Spine2',flat=.95 if not t else .72)
    if trim: g.lathe([(r[3]+.004,z-L),(r[3]+.004,z-L+.025)],c,trim,'Spine2',flat=.95 if not t else .72)
def bottoms_skirt(g,h,shoe):
    if g.kind=='small': g.skirt(h,.27,.075,.115,.205); g.wear(shoe,.012,z1=.066)
    else: g.skirt(h,.96,.24,.165,.31); g.paint2(g.pants,h); g.paint2(g.shoes,shoe)
def farmer(kind,shirt_c='5E8F6A',hat='E8C66A',**k):
    g=tall_or_small(kind,TAN); g.face(**k); g.hair('6B4226',back=.25,fringe=.5); shirt(g,shirt_c); pants(g,'6A5746','5A3A25')
    g.lathe([(1.42,.38),(1.46,.43),(1.12,.54),(1.04,.62),(.95,.95),(.6,1.05),(0,1.07)],(0,.12,0),hat,head=True,rot=(-18,0,0)); g.lathe([(1.13,.53),(1.07,.70)],(0,.12,0),'B5452F',head=True,rot=(-18,0,0)); return g
def lady(kind,dress='B5574C',scarf='F2E3C2',**k):
    g=tall_or_small(kind,SK,.97,1 if kind=='small' else .86); g.face(**k); g.hair('A8622E',back=.2,fringe=.40); shirt(g,dress,.15); bottoms_skirt(g,dress,'5A3A25'); apron(g,'F6EBD3')
    g.ell((0,.10,.18),(1.14,1.10,1.05),scarf,head=True,cut=((0,-.62,-.78),.12)); g.ell((0,.95,-.45),(.30,.22,.22),scarf,head=True); return g
def oldman(kind,coat='4E6E9C',cap='6E5B4C',**k):
    g=tall_or_small(kind,SK,.96,1); g.face(brow='F1EDE6',mouth=False,**k); g.hair('F1EDE6',back=.35,fringe=.75)
    for d in(1,-1): g.ell((d*.20,-.96,-.42),(.26,.14,.13),'F1EDE6',head=True,rot=(0,d*18,0))
    shirt(g,coat,.21,z0=.13,drape=.1); pants(g,'57493F','3B2A20'); g.ell((0,.03,.62),(1.14,1.16,.52),cap,head=True); g.ell((0,-.98,.52),(.62,.45,.08),cap,head=True,rot=(12,0,0)); return g
# ---- 이웃 ----
def sally(kind,**k):
    g=tall_or_small(kind,SK,.98,1 if kind=='small' else .84); g.face(iris='6B4020',eye=.105,**k); h='6E3F28'; g.hair(h,back=.25,fringe=.48); g.ell((0,.25,1.22),(.46,.46,.40),h,head=True)
    for d in(1,-1): g.ring((d*.39,-1.03,-.08),.24,.026,'4A3626',rot=d*20); g.tube([(d*.86,-.45,.35),(d*.95,-.35,-.15),(d*.86,-.38,-.55)],[.09,.08,.02],h,head=True)
    g.tube([(-.14,-1.09,-.05),(.14,-1.09,-.05)],.022,'4A3626',head=True); shirt(g,'8FB4D6',.17); bottoms_skirt(g,'5B4338','8A4F2D'); apron(g,'D99A22'); return g
def emma(kind,**k):
    g=tall_or_small(kind,TAN,.90,1 if kind=='small' else .86); g.face(brow='4A1F18',iris='3B2418',**k); h='8E3A30'; g.hair(h,back=.45,fringe=.45)
    for x,y,z,a,b in((.95,.1,-.1,.24,.5),(-.95,.1,-.1,.24,.5),(.75,.65,-.25,.3,.5),(-.75,.65,-.25,.3,.5),(0,.95,-.3,.35,.5),(.35,-.85,.55,.3,.2),(-.35,-.85,.60,.3,.2),(.5,.2,.95,.34,.3),(-.4,.35,1.0,.34,.3)): g.ell((x,y,z),(a,a,b),h,head=True,rot=(0,x*14,0))
    shirt(g,'E8D8B5',.19,z0=.15,drape=.15); pants(g,'6A4B38','6B3F30',z0=.09); cape(g,'66733E',.15); g.lathe([(.14,.0),(.20,.045),(.13,.075)],(0,g.H[1]+.03,.455 if kind=='small' else 1.36),'59663A','Spine2'); return g
def lucy(kind,**k):
    g=tall_or_small(kind,SK,.95,1 if kind=='small' else .84); g.face(iris='3E6FA0',brow='5A3A22',**k); h='C08A45'; g.hair(h,back=.35,fringe=.45); g.tube([(0,.95,.25),(0,1.45,.05),(0,1.45,-.65),(0,1.25,-1.1)],[.22,.30,.24,.03],h,head=True)
    shirt(g,'E9E4D8',.21); pants(g,'34435E','3A2A22'); cape(g,'2F5E8E',.18,'E3B23A'); g.lathe([(1.09,.44),(1.09,.60),(1.20,.86),(1.12,.98),(0,1.03)],(0,.08,0),'2F5E8E',head=True,rot=(-10,0,0)); g.ell((0,-.98,.55),(.66,.42,.07),'26405F',head=True,rot=(10,0,0)); g.ell((0,-1.12,.80),(.13,.06,.14),'E3B23A',head=True); return g
def merchant(kind,**k):
    g=tall_or_small(kind,TAN,1.0,1); g.face(mouth=False,**k); h='3B2A20'; g.hair(h,back=.3,fringe=.6); g.ell((0,-.80,-.60),(.55,.34,.34),h,head=True); shirt(g,'7D4E86',.21,z0=.12,drape=.15); pants(g,'59503F','4A3022')
    g.lathe([(1.22,.42),(1.25,.47),(1.06,.58),(1.0,.76),(.62,1.18),(.2,1.40),(0,1.43)],(0,.12,0),'A8542F',head=True,rot=(-16,0,0)); g.lathe([(1.08,.57),(1.04,.74)],(0,.12,0),'E3B23A',head=True,rot=(-16,0,0))
    t=kind=='tall'; z,y,q=((.33,.16,1) if not t else (1.12,.26,1.75)); g.ell((0,y,z),(.15*q,.10*q,.15*q),'B98A55','Spine2'); g.tube([(-.17*q,y,z+.17*q),(.17*q,y,z+.17*q)],.045*q,'5E8F6A','Spine2')
    for d in(1,-1): g.ell((d*.15*q,y,z-.04*q),(.045*q,.06*q,.07*q),'8A5A38','Spine2')
    return g

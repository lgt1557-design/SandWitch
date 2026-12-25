# 벌레 그림(시트)만으로 주문서 위에서 오고, 가리고, 달아나는 모습을 보여 준다. bug()가 게임에 옮길 움직임이다
# blender -b -P preview_bug.py -- 시트폴더 배경.png 결과폴더 첫장면 끝장면      또는  -- 시트폴더 check
import bpy, sys, math, numpy as np
COME,GO=.40,.40; STEP=.06    # 오는 시간, 가는 시간, 두 마리일 때 한 마리마다 늦게 오는 시간
# 칸의 넓이(모형), 몸 가운데(칸 가운데에서 위로)
SPAN={'무당벌레':2.9,'나비':2.0,'장수풍뎅이':3.0}; MID={'무당벌레':-.10,'나비':.0,'장수풍뎅이':.04}
# 가리는 법: (벌레, 자리들 (가운데 x, y, 앉은 각도), 모형 1이 화면에서 몇 픽셀인가). 개수는 끝의 두 자리를 덮는다. 밑에 진짜 재료는 하나이거나 둘이다
R1,R2=148,227; A,B=(972,1032,1092,1152),(979,1034,1089)      # 줄의 높이, 재료가 놓이는 자리 (주문서 그림에서 잰 값)
PLAN=[('무당벌레',[(919,R1,-6)],62),('나비',[((A[2]+A[3])/2+8,R1+(0),-4)],86),('장수풍뎅이',[((B[1]+B[2])/2,R2,86)],84),('무당벌레',[(A[1],R1,7),(A[2],R1,-9)],66)]
ease=lambda t:(lambda t:1-(1-t)**3)(min(1,max(0,t)))
def bug(t,gone,i,n,rest):
    '''t 온 뒤 지난 시간, gone 내쫓긴 뒤 지난 시간(아니면 음수), i 몇 번째, rest 앉은 각도 -> 칸, 밀린 거리(오른쪽, 위), 각도, 진하기'''
    if gone>=0:
        a=math.radians(38 if n==1 else 80-45*i/(n-1)); go=380*gone+1500*gone*gone; f=int(gone*30); w=min(1,gone/.12)
        return (26+f if f<4 else 16+f%4),(math.cos(a)*go,math.sin(a)*go),rest+(math.degrees(a)-90-rest)*w,1-min(1,max(0,(gone-.26)/.14))
    t-=i*STEP
    if t<0: return None
    if t<COME: k=1-ease(t/(COME*.8)); f=int((t-COME/2)*30); return (16+int(t*30)%4 if t<COME/2 else 20+min(5,f)),(300*k,70*k+26*math.sin(math.pi*k)),rest+(80-rest)*min(1,k*2.2),min(1,t/.06)
    return int((t-COME)*15+i*5)%16,(0,0),rest,1
def sheet(path):
    im=bpy.data.images.load(path); w,h=im.size; a=np.empty(w*h*4,'f'); im.pixels.foreach_get(a); return im,a.reshape(h,w,4)
def cover(A,plan,t,gone,X,Y):
    '''화면의 점(X,Y)이 벌레에 가려졌나'''
    out=np.zeros(X.shape); kind,s,UNIT=plan; span,mid=SPAN[kind],MID[kind]
    for i,(x,y,r) in enumerate(s):
        b=bug(t,gone,i,len(s),r)
        if b is None: continue
        c,(dx,dy),ang,al=b; q=math.radians(ang); u=(X-x-dx)/UNIT; v=-(Y-y+dy)/UNIT; lx=u*math.cos(q)+v*math.sin(q); ly=-u*math.sin(q)+v*math.cos(q)+mid
        px=((lx/span+.5)*256).astype(int); py=((ly/span+.5)*256).astype(int); ok=(px>=0)&(px<256)&(py>=0)&(py<256); a=np.zeros(X.shape); a[ok]=A[(4-c//6)*256+py[ok],(c%6)*256+px[ok],3]; out=np.maximum(out,a*al)
    return out
if __name__=='__main__':
    arg=sys.argv[sys.argv.index('--')+1:]; bpy.ops.wm.read_factory_settings(use_empty=True); IM={k:sheet(f'{arg[0]}/{k}.png') for k in SPAN}
    if arg[1]=='check':
        for k,(_,T) in IM.items():
            for r in range(5):
                for c in range(6): q=T[r*256:r*256+256,c*256:c*256+256,3]; e=max(q[0].max(),q[-1].max(),q[:,0].max(),q[:,-1].max()); (e>.02) and print('칸 끝에 닿음',k,(4-r)*6+c,round(float(e),2))
        box=lambda x,y,w=21,h=22: np.meshgrid(np.arange(int(x-w),int(x+w)),np.arange(int(y-h),int(y+h)))
        def test(name,plan,x,y,w=21,h=22):
            X,Y=box(x,y,w,h); T=IM[plan[0]][1]; idle=min(float((cover(T,plan,1.2+f/15,-1,X,Y)>.5).mean()) for f in range(16)); g=[(cover(T,plan,2,t/60,X,Y)>.5).mean() for t in range(30)]
            print('검사',plan[0],name,'가려짐 최소 %.1f%%'%(idle*100),'' if idle<.5 else '내쫓고 90%% 드러남 %.2f초'%(next((i for i in range(30) if g[i]<.1),99)/60))
        test('키 칸',PLAN[0],919,R1); test('셋째 자리',PLAN[1],A[2],R1); test('넷째 자리',PLAN[1],A[3],R1); test('안 가릴 둘째 자리',PLAN[1],A[1],R1); test('윗줄 이름(빈 곳)',PLAN[1],A[3],R1-66,21,8)
        test('둘째 자리',PLAN[2],B[1],R2); test('셋째 자리',PLAN[2],B[2],R2); test('안 가릴 첫째 자리',PLAN[2],B[0],R2); test('윗줄 셋째 재료',PLAN[2],A[2],R1)
        test('둘째 자리',PLAN[3],A[1],R1); test('셋째 자리',PLAN[3],A[2],R1); test('안 가릴 첫째 자리',PLAN[3],A[0],R1)
        for k,u in(('나비',52),('나비',60),('장수풍뎅이',62)): p=(k,[(919,R1+(3 if k=='나비' else 0),-6)],u); test(f'키 칸 {u}',p,919,R1); test(f'키 글자 {u}',p,919,R1,11,13); test(f'키 옆 첫 재료 {u}',p,A[0],R1)
        sys.exit()
    bg,out,f0,f1=arg[1:]; sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.eevee.taa_render_samples=8; sc.render.resolution_x,sc.render.resolution_y=1350,530
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=675; cam.location=(725+337.5,-142.5,100); cam.data.clip_end=1000
    def quad(name,img,w,h,color=None):
        me=bpy.data.meshes.new(name); me.from_pydata([(-w/2,-h/2,0),(w/2,-h/2,0),(w/2,h/2,0),(-w/2,h/2,0)],[],[(0,1,2,3)]); me.uv_layers.new(); o=bpy.data.objects.new(name,me); sc.collection.objects.link(o); m=bpy.data.materials.new(name); m.use_nodes=True; m.surface_render_method='BLENDED'; t=m.node_tree; t.nodes.clear(); N=t.nodes.new; u=N('ShaderNodeOutputMaterial'); e=N('ShaderNodeEmission'); 
        if img: x=N('ShaderNodeTexImage'); x.image=img; x.extension='CLIP'; t.links.new(x.outputs[0],e.inputs[0])
        else: e.inputs[0].default_value=(*color,1)
        tr=N('ShaderNodeBsdfTransparent'); mx=N('ShaderNodeMixShader'); mu=N('ShaderNodeMath'); mu.operation='MULTIPLY'; mu.inputs[0].default_value=mu.inputs[1].default_value=1
        if img: t.links.new(x.outputs[1],mu.inputs[0])
        t.links.new(mu.outputs[0],mx.inputs[0]); t.links.new(tr.outputs[0],mx.inputs[1]); t.links.new(e.outputs[0],mx.inputs[2]); t.links.new(mx.outputs[0],u.inputs[0]); me.materials.append(m); return o,mu
    b,_=quad('배경',bpy.data.images.load(bg),675,265); b.location=cam.location*1; b.location.z=0; [setattr(l,'uv',q) for l,q in zip(b.data.uv_layers[0].data,((0,0),(1,0),(1,1),(0,1)))]
    pool=[quad(f'벌레{i}{k}',IM[k][0],1,1) for k in SPAN for i in range(2)]
    # 내쫓는 키 [ (미리보기용 임시 버튼)
    def button():
        a,_=quad('b1',None,50,50,(.02,.012,.006)); c,_=quad('b2',None,44,44,(.95,.62,.06)); t=bpy.data.curves.new('t','FONT'); t.body='['; t.size=38; t.align_x='CENTER'; t.align_y='CENTER'; x=bpy.data.objects.new('t',t); sc.collection.objects.link(x); m=bpy.data.materials.new('t'); m.use_nodes=True; n=m.node_tree; n.nodes.clear(); e=n.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=(.02,.012,.006,1); u=n.nodes.new('ShaderNodeOutputMaterial'); n.links.new(e.outputs[0],u.inputs[0]); t.materials.append(m); return [a,c,x]
    B=button(); SHOW=[(p,.3+2.6*i,2.1+2.6*i) for i,p in enumerate(PLAN)]; KN=list(SPAN)
    for f in range(int(f0),int(f1)):
        t=f/30; [setattr(o,'hide_render',True) for o,_ in pool]; [setattr(o,'hide_render',True) for o in B]
        for (kind,s,UNIT),a,z in SHOW:
            if not a<=t<z+GO: continue
            for i,(x,y,r) in enumerate(s):
                q=bug(t-a,t-z,i,len(s),r)
                if q is None: continue
                c,(dx,dy),ang,al=q; o,mu=pool[KN.index(kind)*2+i]; o.scale=(UNIT*SPAN[kind],)*3; m=MID[kind]; o.hide_render=False; rad=math.radians(ang); up=(-math.sin(rad)*-m*UNIT,math.cos(rad)*-m*UNIT); o.location=(x+dx+up[0],-y+dy+up[1],10+i); o.rotation_euler=(0,0,rad); mu.inputs[1].default_value=al
                u0,v0=(c%6)/6,(4-c//6)/5; [setattr(l,'uv',(u0+p/6,v0+w/5)) for l,(p,w) in zip(o.data.uv_layers[0].data,((0,0),(1,0),(1,1),(0,1)))]
            press=t>=z; [(setattr(o,'hide_render',t>z+.2),setattr(o,'location',(1228,-(s[0][1])-(4 if press or int(t*3)%2 else 0),30+j)),setattr(o,'scale',(.9 if press else 1,)*3)) for j,o in enumerate(B)]
        sc.render.filepath=f'{out}/v{f:04d}.png'; bpy.ops.render.render(write_still=True)

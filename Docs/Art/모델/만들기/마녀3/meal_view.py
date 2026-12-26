# 미리보기: blender -b q/done.blend -P q/meal_view.py -- 나눔 전체 이름 [시간,시간…]
src0=open('q/act_view.py',encoding='utf8').read(); src0=src0[:src0.index("if MODE=='test'")]
exec(src0); A=sys.argv[sys.argv.index('--')+1:]
from meal import SHOW,SIZE,turn,FPS
for q in bun: q.hide_render=True
have=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=S+'/q/food.fbx'); new=[o_ for o_ in bpy.data.objects if o_ not in have]; src={o_.name:o_ for o_ in new}
CUTS=[]
def cutmat(tex,crumb,ink=False):     # 게임 셰이더와 같은 방식: 입 모양 안쪽을 버리고, 뒷면은 속살 색, 자른 가장자리는 펜 선
    m=bpy.data.materials.new('cut'); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N=t.nodes.new; J=t.links.new
    at_=N('ShaderNodeAttribute'); at_.attribute_name='sp'; v=N('ShaderNodeSeparateXYZ'); J(at_.outputs['Vector'],v.inputs[0]); cx=N('ShaderNodeValue'); cx.name='cx'; half=N('ShaderNodeValue'); half.name='half'; CUTS.append(m)
    def M(op,a,b=None):
        n=N('ShaderNodeMath'); n.operation=op
        for i,x in enumerate((a,b)):
            if x is None: continue
            if isinstance(x,(int,float)): n.inputs[i].default_value=x
            else: J(x,n.inputs[i])
        return n.outputs[0]
    # 입은 -x쪽. 얕은 U자 + 이 자국 물결
    zz=v.outputs[1]; u=M('DIVIDE',zz,.102)      # 위에서 볼 때 U자. 윗빵을 더 베어 물어 속이 보인다
    bow=M('MULTIPLY',M('SQRT',M('MAXIMUM',M('SUBTRACT',1,M('MULTIPLY',u,u)),0)),.15); teeth=M('MULTIPLY',M('ABSOLUTE',M('SINE',M('MULTIPLY',zz,52))),.014)
    edge=M('ADD',cx.outputs[0],M('ADD',M('ADD',bow,teeth),M('MULTIPLY',M('SUBTRACT',v.outputs[2],.09),1.45))); f=M('SUBTRACT',v.outputs[0],edge); keep=M('GREATER_THAN',f,0)
    keep=M('MULTIPLY',keep,M('GREATER_THAN',M('MULTIPLY',half.outputs[0],M('SUBTRACT',v.outputs[0],M('ABSOLUTE',M('MULTIPLY',half.outputs[0],10)))),-99))
    if ink: col=N('ShaderNodeRGB'); col.outputs[0].default_value=(.011,.007,.004,1); c=col.outputs[0]
    else:
        ti_=N('ShaderNodeTexImage'); ti_.image=bpy.data.images.load(tex,check_existing=True); g=N('ShaderNodeNewGeometry'); d=N('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; d.inputs[1].default_value=L; J(g.outputs['Normal'],d.inputs[0])
        def mix(fac,a,b,mode='MIX'):
            n=N('ShaderNodeMix'); n.data_type='RGBA'; n.blend_type=mode
            for i,x in ((0,fac),(6,a),(7,b)):
                if isinstance(x,(int,float,tuple)): n.inputs[i].default_value=x
                else: J(x,n.inputs[i])
            return n.outputs[2]
        lit=N('ShaderNodeMapRange'); J(d.outputs['Value'],lit.inputs[0]); lit.inputs[1].default_value=-.1; lit.inputs[2].default_value=.7
        sh=mix(1.0,ti_.outputs[0],(.72,.60,.62,1),'MULTIPLY'); c=mix(lit.outputs[0],sh,ti_.outputs[0]); inside=crumb and tuple(float(x) for x in LIN(hx(crumb)))+(1,) or mix(1.0,ti_.outputs[0],(.85,.75,.75,1),'MULTIPLY')
        c=mix(g.outputs['Backfacing'],c,inside); c=mix(M('MULTIPLY',M('LESS_THAN',f,.0045),M('GREATER_THAN',cx.outputs[0],-.5)),c,(.011,.007,.004,1))
    e=N('ShaderNodeEmission'); J(c,e.inputs[0]); tr=N('ShaderNodeBsdfTransparent'); ms=N('ShaderNodeMixShader'); J(keep,ms.inputs[0]); J(tr.outputs[0],ms.inputs[1]); J(e.outputs[0],ms.inputs[2]); u_=N('ShaderNodeOutputMaterial'); J(ms.outputs[0],u_.inputs[0]); m.surface_render_method='DITHERED'; m.use_backface_culling=ink; return m
raw=S+'/q/Food_Basic.png'; toast=S+'/q/Food_Basic_Toasted.png'
MB=cutmat(toast,'FBE7BE'); MF=cutmat(raw,None); MI=cutmat(None,None,True)
def build():
    from mathutils import Euler
    root=bpy.data.objects.new('sw',None); sc.collection.objects.link(root); T=Matrix.Translation; Rx=lambda a:Matrix.Rotation(math.radians(a),4,'X'); Rz=lambda a:Matrix.Rotation(math.radians(a),4,'Z')
    parts=[('BreadBottom_White',T((0,0,.054)),MB),('BreadTop_White',T((0,0,.108))@Rx(180+5),MB)]
    for i,x in enumerate((-.17,0,.17)): parts+=[('One_Ham',T((x,0,.056)),MF),('One_Tomato',T((x+.02,-.012,.080)),MF)]
    for x in (-.2,-.07,.07,.2): parts.append(('One_Lettuce',T((x,-.004,.088)),MF))
    for x in (-.13,.14): parts.append(('One_Cheddar',T((x,-.02,.076)),MF))
    for n,mx,mt in parts:
        me_=src[n].data.copy(); me_.transform(mx@src[n].matrix_world); a=me_.attributes.new('sp','FLOAT_VECTOR','POINT'); a.data.foreach_set('vector',np.array([v.co for v in me_.vertices],np.float32).ravel())
        me_.materials.clear(); me_.materials.append(mt); me_.materials.append(MI); q=bpy.data.objects.new('p',me_); sc.collection.objects.link(q); q.parent=root; d=q.modifiers.new('o','SOLIDIFY'); d.thickness=.0045; d.offset=1; d.use_flip_normals=True; d.use_rim=False; d.material_offset=1
    return root
SW=[build(),build()]
for x in new: x.hide_render=True
def put(root,s):
    vis=s is not None
    for c in root.children: c.hide_render=not vis
    if not vis: return
    p,ax,cut=s[:3]; k_=SIZE; x0=-.31+.62*cut/4; mid=(x0+.31)/2; Rm=ax; g=s[3] if len(s)>3 else 0
    if g: k_*=.72
    root.matrix_world=Matrix.Translation(p)@Rm.to_4x4()@Matrix.Diagonal((k_,k_,k_,1))@Matrix.Translation((-mid,0,-.085))
    for m in CUTS: m.node_tree.nodes['cx'].outputs[0].default_value=x0-.10 if cut else -9
_,fn=SHOW[MODE]; Lt=_; FR=round(Lt*FPS)
sc.eevee.taa_render_samples=16
def frame_(t,out):
    kw,f,s=fn(t); s=s if isinstance(s,list) else [s,None]; act.set(**kw); setface(f); [put(r_,x) for r_,x in zip(SW,s)]; shoot(out)
if len(A)>3:
    for j,x in enumerate(A[3].split(',')): frame_(float(x),f'{S}/q/an/s_{MODE}_{j}.png')
else:
    for i in range(FR):
        if i%NP==PART: frame_(i/FPS,f'{S}/q/an/{MODE}_{i:04d}.png')

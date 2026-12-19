# 밤 옷 질감: 줄인 옷 5개(_Low)의 UV를 2K 한 장에 펴고, 고해상도 옷에서 색·법선을 굽고, 그늘(AO)을 곱한다.
# 낮 옷(c6_texture.py)과 같은 순서. 사용자 요청(2026-12-19): 고무 같지 않게, 그림처럼 천으로 보이게.
#   - 모든 천: 무광 + 천 결(가는 가로·세로 줄) + 굵은 얼룩
#   - 윗옷: 누빈 마름모 무늬(그림 13번), 박음선은 들어가고 사이는 볼록
#   - 장화·팔목 보호대: 가죽 오톨도톨
# 단계별로 실행: ns['uv']() → ns['fabric']() → ns['bake']('DIFFUSE') → ns['bake']('NORMAL') → ns['bake']('AO') → ns['finish']()
import bpy,math,numpy as np
src=open('C:/SandWitch/SandWitch_Unity/Docs/Art/모델/만들기/주인공낮옷/c6_texture.py',encoding='utf8').read()
src=src.replace("cage_extrusion=0.015,max_ray_distance=0.05","cage_extrusion=0.03,max_ray_distance=0.08").replace("M_Hero_DayCloth","M_Hero_NightCloth").replace("T_Hero_DayCloth","T_Hero_NightCloth").replace("질감/주인공_낮옷/","질감/주인공_밤옷/")
_ns={};exec(src,_ns)
LOWS=['Cloth_Night_Jacket_Low','Cloth_Night_Pants_Low','Cloth_Night_Boots_Low','Cloth_Night_Gloves_Low','Cloth_Night_Hood_Low']
_ns['LOWS']=LOWS
bake=_ns['bake'];finish=_ns['finish']
def uv():
    """만들 때의 UV는 장갑(위에서 내려 비춤)·장화·복면에서 앞뒤가 겹친다 → 줄인 판은 Smart UV로 새로 펴고 한 장에 배치"""
    objs=[bpy.data.objects[n] for n in LOWS];_ns['select'](objs,objs[0])
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=0.003,area_weight=0.0,correct_aspect=True,scale_to_bounds=False)
    bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(rotate=True,margin=0.003)
    bpy.ops.object.mode_set(mode='OBJECT')
    return {'overlap_px':_ns['overlap'](objs),'fill':_ns['fill'](objs)}

QUILT=0.055   # 누빈 마름모 크기(m)
CLOTH=['M_Night_Jacket','M_Night_Pants','M_Night_Gloves','M_Night_Hood']
LEATHER=['M_Night_Boots','M_Night_Sole','M_Night_Bracer']
def _n(nt,t,name,**kw):
    x=nt.nodes.new(t);x.name='fab_'+name
    for k,v in kw.items(): setattr(x,k,v)
    return x
def _math(nt,name,op,a,b=None,val=None):
    m=_n(nt,name,'ShaderNodeMath') if False else nt.nodes.new('ShaderNodeMath');m.name='fab_'+name;m.operation=op
    nt.links.new(a,m.inputs[0])
    if b is not None: nt.links.new(b,m.inputs[1])
    elif val is not None: m.inputs[1].default_value=val
    return m.outputs[0]
def _quilt(nt):
    """UV(미터 단위, 만들 때 계산)에서 마름모 박음선. 0=박음선, 1=볼록한 가운데"""
    uvn=nt.nodes.new('ShaderNodeUVMap');uvn.name='fab_uv'
    sp=nt.nodes.new('ShaderNodeSeparateXYZ');sp.name='fab_sp';nt.links.new(uvn.outputs[0],sp.inputs[0])
    out=None
    for k,op in enumerate(('ADD','SUBTRACT')):
        s=_math(nt,f'q{k}a',op,sp.outputs[0],sp.outputs[1])
        s=_math(nt,f'q{k}b','MULTIPLY',s,val=math.pi/QUILT)
        s=_math(nt,f'q{k}c','SINE',s);s=_math(nt,f'q{k}d','ABSOLUTE',s)
        s=_math(nt,f'q{k}e','POWER',s,val=0.35)   # 넓게 볼록, 박음선만 좁게 들어감
        out=s if out is None else _math(nt,'qm','MULTIPLY',out,s)
    return out
def fabric():
    for n in CLOTH+LEATHER:
        m=bpy.data.materials[n];nt=m.node_tree;bs=nt.nodes['Principled BSDF']
        for x in [x for x in nt.nodes if x.name.startswith('fab_')]: nt.nodes.remove(x)
        base=tuple(m.diffuse_color);leather=n in LEATHER
        tc=nt.nodes.new('ShaderNodeTexCoord');tc.name='fab_tc'
        rgb=nt.nodes.new('ShaderNodeRGB');rgb.name='fab_rgb';rgb.outputs[0].default_value=base
        # 굵은 얼룩(바랜 곳)
        nz=nt.nodes.new('ShaderNodeTexNoise');nz.name='fab_blot';nz.inputs['Scale'].default_value=14;nz.inputs['Detail'].default_value=4
        nt.links.new(tc.outputs['Object'],nz.inputs['Vector'])
        mr=nt.nodes.new('ShaderNodeMapRange');mr.name='fab_blotr';mr.inputs['From Min'].default_value=0.3;mr.inputs['From Max'].default_value=0.7
        mr.inputs['To Min'].default_value=0.80;mr.inputs['To Max'].default_value=1.30;nt.links.new(nz.outputs['Fac'],mr.inputs['Value'])
        # 결: 천은 가는 가로·세로 줄(짠 천), 가죽은 오톨도톨
        if leather:
            g=nt.nodes.new('ShaderNodeTexNoise');g.name='fab_grain';g.inputs['Scale'].default_value=350;g.inputs['Detail'].default_value=2
            nt.links.new(tc.outputs['Object'],g.inputs['Vector']);grain=g.outputs['Fac']
        else:
            w1=nt.nodes.new('ShaderNodeTexWave');w1.name='fab_w1';w1.wave_type='BANDS';w1.bands_direction='X';w1.inputs['Scale'].default_value=260;w1.inputs['Distortion'].default_value=0.3
            w2=nt.nodes.new('ShaderNodeTexWave');w2.name='fab_w2';w2.wave_type='BANDS';w2.bands_direction='Z';w2.inputs['Scale'].default_value=260;w2.inputs['Distortion'].default_value=0.3
            for w in (w1,w2): nt.links.new(tc.outputs['Object'],w.inputs['Vector'])
            grain=_math(nt,'wv','MULTIPLY',w1.outputs['Fac'],w2.outputs['Fac'])
        gr=nt.nodes.new('ShaderNodeMapRange');gr.name='fab_grainr';gr.inputs['To Min'].default_value=0.94;gr.inputs['To Max'].default_value=1.03
        nt.links.new(grain,gr.inputs['Value'])
        col=_math(nt,'c1','MULTIPLY',mr.outputs['Result'],gr.outputs['Result'])
        height=grain
        if n=='M_Night_Jacket':
            q=_quilt(nt)
            qr=nt.nodes.new('ShaderNodeMapRange');qr.name='fab_qr';qr.inputs['To Min'].default_value=0.55;qr.inputs['To Max'].default_value=1.05
            nt.links.new(q,qr.inputs['Value'])
            col=_math(nt,'c2','MULTIPLY',col,qr.outputs['Result'])
            height=_math(nt,'h2','ADD',_math(nt,'h1','MULTIPLY',q,val=6.0),grain)
        mx=nt.nodes.new('ShaderNodeMix');mx.name='fab_mix';mx.data_type='RGBA';mx.blend_type='MULTIPLY';mx.inputs['Factor'].default_value=1
        nt.links.new(rgb.outputs[0],mx.inputs[6]);nt.links.new(col,mx.inputs[7]);nt.links.new(mx.outputs[2],bs.inputs['Base Color'])
        bp=nt.nodes.new('ShaderNodeBump');bp.name='fab_bump';bp.inputs['Strength'].default_value=0.5 if leather else 0.22;bp.inputs['Distance'].default_value=0.0015
        nt.links.new(height,bp.inputs['Height']);nt.links.new(bp.outputs['Normal'],bs.inputs['Normal'])
        bs.inputs['Roughness'].default_value=0.75 if leather else 1.0
        bs.inputs['Specular IOR Level'].default_value=0.25 if leather else 0.1
    return {'ok':len(CLOTH+LEATHER)}

def low_material():
    m=_ns['low_material']()
    bs=m.node_tree.nodes['Principled BSDF']
    bs.inputs['Roughness'].default_value=0.95;bs.inputs['Specular IOR Level'].default_value=0.12
    bs.inputs['Sheen Weight'].default_value=0.4;bs.inputs['Sheen Tint'].default_value=(0.35,0.37,0.45,1)  # 천의 솜털 빛
    m.roughness=1.0;m.specular_intensity=0.0
    return m

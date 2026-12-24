import bpy, sys, math
from mathutils import Vector
out=sys.argv[-1]; sc=bpy.context.scene; o=bpy.data.objects['Char_Witch']; img=bpy.data.images['T_Witch_Color']
m=bpy.data.materials.new('toon'); m.use_nodes=True; n=m.node_tree; n.nodes.clear(); L=n.links.new; N=n.nodes.new
tx=N('ShaderNodeTexImage'); tx.image=img; d=N('ShaderNodeBsdfDiffuse'); s2=N('ShaderNodeShaderToRGB'); r=N('ShaderNodeValToRGB'); r.color_ramp.interpolation='CONSTANT'
r.color_ramp.elements[0].color=(.56,.52,.60,1); r.color_ramp.elements[1].position=.10; r.color_ramp.elements[1].color=(1.0,1.0,1.0,1)
mx=N('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1
g=N('ShaderNodeBrightContrast'); hs=N('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value=1; hs.inputs['Value'].default_value=1
e=N('ShaderNodeEmission'); u=N('ShaderNodeOutputMaterial')
L(d.outputs[0],s2.inputs[0]); L(s2.outputs[0],r.inputs[0]); L(tx.outputs[0],hs.inputs['Color']); L(hs.outputs[0],mx.inputs[6]); L(r.outputs[0],mx.inputs[7]); L(mx.outputs[2],e.inputs[0]); L(e.outputs[0],u.inputs[0])
k=bpy.data.materials.new('ink'); k.use_nodes=True; q=k.node_tree; q.nodes.clear(); e2=q.nodes.new('ShaderNodeEmission'); e2.inputs[0].default_value=(.011,.007,.004,1); u2=q.nodes.new('ShaderNodeOutputMaterial'); q.links.new(e2.outputs[0],u2.inputs[0]); k.use_backface_culling=True
o.data.materials.clear(); o.data.materials.append(m); o.data.materials.append(k)
for p in o.data.polygons: p.use_smooth=True
md=o.modifiers.new('ol','SOLIDIFY'); md.thickness=.0017; md.offset=1; md.use_flip_normals=True; md.use_rim=False; md.material_offset=1
su=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); su.data.energy=3; su.rotation_euler=(math.radians(68),0,math.radians(-14)); su.data.use_shadow=False; sc.collection.objects.link(su)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0,0,0,1)
ids=[i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'; sc.render.film_transparent=True; sc.render.image_settings.color_mode='RGBA'
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=.56; sc.render.resolution_x=sc.render.resolution_y=1000
import numpy as np
from mathutils import Matrix
arm=bpy.data.objects['Rig_Witch']
F=['Thumb','Index','Middle','Ring','Pinky']
B = lambda n: arm.pose.bones['mixamorig:' + n]
def aim(n, d, roll=0):
    """뼈를 d 방향(모델 기준, 앞은 -Y)으로 돌린다. roll은 뼈 축 회전(도)."""
    p = B(n); bpy.context.view_layer.update(); m = p.matrix.copy(); h = m.to_translation(); d = Vector(d).normalized(); cur = m.to_3x3() @ Vector((0, 1, 0))
    r = Matrix.Rotation(math.radians(roll), 3, d) @ cur.rotation_difference(d).to_matrix() @ m.to_3x3(); p.matrix = Matrix.Translation(h) @ r.to_4x4(); bpy.context.view_layer.update()
def palm(s, d, out):
    """손을 d 방향으로 뻗고, 새끼손가락 쪽이 out을 향하게 손목을 돌린다(반은 아래팔이 나눠 돈다)."""
    d = Vector(d).normalized(); aim(s + 'Hand', d)
    def twist():
        w = B(s + 'HandPinky1').head - B(s + 'HandIndex1').head; w = (w - d*w.dot(d)).normalized(); o = Vector(out); o = (o - d*o.dot(d)).normalized(); return math.degrees(math.atan2(w.cross(o).dot(d), w.dot(o)))
    fa = B(s + 'ForeArm'); r = twist(); aim(s + 'ForeArm', fa.tail - fa.head, r*.5); aim(s + 'Hand', d); aim(s + 'Hand', d, twist())
def curl(s, deg):                             # 손가락을 자연스럽게 굽힌다
    for f_ in F[1:]:
        for j in (1, 2, 3):
            n = f'{s}Hand{f_}{j}'
            if 'mixamorig:' + n in arm.pose.bones:
                b = B(n); d = b.tail - b.head; side = B(s + 'HandPinky1').head - B(s + 'HandIndex1').head; side.normalize(); q = Matrix.Rotation(math.radians(deg if s == 'Left' else -deg), 3, side); aim(n, q @ d)
def sit():
    """조리대 건너편에 앉아 두 손을 조리대 위에 모은 기본 자세 (확정 그림)"""
    for p in arm.pose.bones: p.matrix_basis.identity()
    aim('Spine1', (0, -.06, 1)); aim('Neck', (0, -.16, 1)); aim('Head', (0, -.22, 1))
    for s, k in (('Left', 1), ('Right', -1)):
        aim(s + 'UpLeg', (.12*k, -1, -.03)); aim(s + 'Leg', (0, -.05, -1)); aim(s + 'Foot', (.05*k, -1, -.3))
        aim(s + 'Shoulder', (k, 0, -.25)); aim(s + 'Arm', (.40*k, -.22, -1)); aim(s + 'ForeArm', (-.62*k, -1, .02 if k > 0 else .10)); palm(s, (-1*k, -.55, -.12 if k > 0 else -.16), (.45*k, -1, 0))
def nap(): sit(); aim('Spine2',(.05,-.25,1)); aim('Neck',(.12,-.45,1)); aim('Head',(.28,-.62,1))
def look(): sit(); p=B('Head'); m=p.matrix.copy(); p.matrix=Matrix.Translation(m.to_translation())@Matrix.Rotation(math.radians(38),4,'Z')@m.to_3x3().to_4x4(); bpy.context.view_layer.update()
def eat():
    sit()
    for s,k in (('Left',1),('Right',-1)): aim(s+'Arm',(.45*k,-.55,-.8)); aim(s+'ForeArm',(-.45*k,-.45,1)); palm(s,(-.35*k,-.1,1),(k*.6,-1,0))
for nm,ps,a,u,C,z in (('q1',nap,0,5,(0,-.05,.74),.62),('q2',nap,50,5,(0,-.05,.74),.62),('q3',look,0,5,(0,-.03,.76),.62),('q4',look,140,5,(0,-.03,.76),.62),('q5',eat,0,5,(0,-.03,.76),.62),('q6',eat,-50,5,(0,-.03,.76),.62),('q7',eat,140,5,(0,-.03,.72),.5),('q8',sit,150,5,(0,0,.66),.35)):
    ps(); bpy.context.view_layer.update()
    a,u=math.radians(a),math.radians(u); dd=Vector((math.sin(a)*math.cos(u),-math.cos(a)*math.cos(u),math.sin(u))); cam.data.ortho_scale=z; cam.location=Vector(C)+dd*5; cam.rotation_euler=(-dd).to_track_quat('-Z','Y').to_euler(); su.rotation_euler=(math.radians(68),0,a+math.radians(-14)); sc.render.filepath=f'{out}/{nm}.png'; bpy.ops.render.render(write_still=True)

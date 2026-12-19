# 밤 옷 면 수 줄인 판(_Low)을 만들고 주인공 뼈대(Rig_Hero)에 입힌다.
# 무게는 Mixamo에서 받은 몸(Hero_WeightSource)의 가장 가까운 면에서 섞어 옮김(낮 옷과 같은 방법, 만들기/주인공/s10_rig.py)
import bpy,bmesh,numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

TARGET={  # 이름: (삼각형 목표, 두께 유지)
    'Cloth_Night_Jacket':(3800,False),
    'Cloth_Night_Pants':(1500,False),   # 거의 다 웃옷·장화에 가려짐
    'Cloth_Night_Boots':(2400,False),
    'Cloth_Night_Gloves':(2600,False),
    'Cloth_Night_Hood':(2600,False),
    # 어깨 망토(Cloth_Night_Cape)는 뺌: 몸에 붙는 일체복 느낌(사용자 2026-12-19). 고해상도는 파일에 숨겨 둠
}
if 'Cloth_Night_Cape_Low' in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects['Cloth_Night_Cape_Low'])
col=bpy.data.collections.get('밤옷_Low') or bpy.data.collections.new('밤옷_Low')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
dg=bpy.context.evaluated_depsgraph_get();out={}
for name,(tgt,thick) in TARGET.items():
    src=bpy.data.objects[name];ln=name+'_Low'
    if ln in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[ln])
    for m in src.modifiers:
        if m.type=='SOLIDIFY': m.show_viewport=thick;m.show_render=thick;m.use_rim=False
    dg.update()
    me=bpy.data.meshes.new_from_object(src.evaluated_get(dg))
    for m in src.modifiers:
        if m.type=='SOLIDIFY': m.show_viewport=True;m.show_render=True;m.use_rim=True
    o=bpy.data.objects.new(ln,me);col.objects.link(o)
    if not thick:
        bm=bmesh.new();bm.from_mesh(me);seen=set()
        for f in bm.faces:
            if f in seen: continue
            comp=[];st=[f]
            while st:
                x=st.pop()
                if x in seen: continue
                seen.add(x);comp.append(x);st+=[g for e in x.edges for g in e.link_faces]
            if all(e.is_manifold for x in comp for e in x.edges): bmesh.ops.recalc_face_normals(bm,faces=comp)
        bm.to_mesh(me);bm.free()
    me.calc_loop_triangles();n0=len(me.loop_triangles)
    d=o.modifiers.new('줄이기','DECIMATE');d.decimate_type='COLLAPSE';d.ratio=min(1,tgt/n0);d.use_symmetry=True;d.symmetry_axis='X'
    bpy.context.view_layer.objects.active=o
    for s in bpy.context.selected_objects: s.select_set(False)
    o.select_set(True);bpy.ops.object.modifier_apply(modifier=d.name)
    for p in o.data.polygons: p.use_smooth=True
    o.data.calc_loop_triangles();out[ln]=(n0,len(o.data.loop_triangles))

# ---------- 뼈대에 입히기 ----------
arm=bpy.data.objects['Rig_Hero'];src=bpy.data.objects['Hero_WeightSource']
names=[g.name for g in src.vertex_groups]
W=[{names[g.group]:g.weight for g in v.groups if g.weight>1e-4} for v in src.data.vertices]
verts=[src.matrix_world@v.co for v in src.data.vertices]
polys=[list(p.vertices) for p in src.data.polygons]
bvh=BVHTree.FromPolygons(verts,polys)
def weights_at(p):
    loc,_,fi,_=bvh.find_nearest(p);acc,tot={},0.0
    for vi in polys[fi]:
        w=1.0/max((verts[vi]-loc).length,1e-5);tot+=w
        for k,val in W[vi].items(): acc[k]=acc.get(k,0)+val*w
    return {k:v/tot for k,v in acc.items()}
for ln in out:
    o=bpy.data.objects[ln];o.vertex_groups.clear();groups={}
    for v in o.data.vertices:
        top=sorted(weights_at(o.matrix_world@v.co).items(),key=lambda kv:-kv[1])[:4];s=sum(w for _,w in top) or 1
        for k,w in top:
            g=groups.get(k) or groups.setdefault(k,o.vertex_groups.new(name=k))
            g.add([v.index],w/s,'REPLACE')
    mw=o.matrix_world.copy();o.parent=arm;o.matrix_world=mw
    o.modifiers.new('Armature','ARMATURE').object=arm
out['합계']=sum(v[1] for k,v in out.items())
result=out

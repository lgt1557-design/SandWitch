# 옷 면 수 줄이기: 고해상도 옷(Cloth_Hero_*)은 그대로 두고(나중에 법선 그림을 구울 원본) _Low 복사본을 만든다.
# 주인공 전체 예산 삼각형 3만(사용자 결정 2026-12-18) 중 옷 몫 약 1.5만.
# 셔츠·바지는 안쪽이 몸에 가려지고 가장자리는 단(tube)이 막으므로 두께(안쪽 면)를 뺀다. 앞치마와 두건(늘어진 자락)은 뒷면이 보여 두께를 남긴다.
import bpy,bmesh

TARGET={  # 이름: (삼각형 목표, 두께 유지)
    'Cloth_Hero_Shirt':(3500,False),
    'Cloth_Hero_Pants':(3000,False),
    'Cloth_Hero_Apron':(3800,True),
    'Cloth_Hero_Shoes':(2200,False),
    'Cloth_Hero_Bandana':(2200,True),
}
col=bpy.data.collections.get('Low') or bpy.data.collections.new('Low')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
dg=bpy.context.evaluated_depsgraph_get();out={}
for name,(tgt,thick) in TARGET.items():
    src=bpy.data.objects[name];ln=name+'_Low'
    if ln in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[ln])
    for m in src.modifiers:
        if m.type=='SOLIDIFY': m.show_viewport=thick;m.show_render=thick;m.use_rim=False  # 옆면(rim)이 없어야 앞·뒷면 UV가 따로 떨어진 섬이 됨. 가장자리는 단(tube)이 가림
    dg.update()
    me=bpy.data.meshes.new_from_object(src.evaluated_get(dg))
    for m in src.modifiers:
        if m.type=='SOLIDIFY': m.show_viewport=True;m.show_render=True;m.use_rim=True
    o=bpy.data.objects.new(ln,me);col.objects.link(o)
    if not thick:
        # 관(단·깃)은 면이 안쪽을 보게 만들어져 있다(고해상도는 두께를 주면서 바로잡힘). 두께를 뺀 판은 닫힌 조각만 바깥으로 돌린다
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
out['합계']=sum(v[1] for v in out.values())
result=out

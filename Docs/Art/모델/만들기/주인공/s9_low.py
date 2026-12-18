# 머리·몸 면 수 줄이기: 원본(Char_Hero_Head/Body)은 그대로 두고 Low 컬렉션에 _Low 복사본을 만든다.
# 주인공 전체 예산 삼각형 3만(사용자 결정 2026-12-18) - 옷 약 1.47만 = 머리+몸 약 1.5만.
# 목 이음새(머리와 몸이 맞물리는 열린 경계)와 그 이웃은 줄이지 않아 틈이 생기지 않게 한다.
# 질감(UV·4K 그림)은 원본 것을 그대로 쓴다.
import bpy,collections

TARGET={'Char_Hero_Head':8000,'Char_Hero_Body':7000}
col=bpy.data.collections.get('Low') or bpy.data.collections.new('Low')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
out={}
for name,tgt in TARGET.items():
    src=bpy.data.objects[name];ln=name+'_Low'
    if ln in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[ln])
    me=src.data.copy();me.name=ln;o=bpy.data.objects.new(ln,me);col.objects.link(o);o.matrix_world=src.matrix_world
    # 경계 꼭짓점 + 한 칸 이웃을 '지킴' 그룹에
    cnt=collections.Counter()
    for p in me.polygons:
        for k in p.edge_keys: cnt[k]+=1
    keep=set(v for k,c in cnt.items() if c==1 for v in k)
    nb=collections.defaultdict(set)
    for e in me.edges: a,b=e.vertices;nb[a].add(b);nb[b].add(a)
    keep|=set(x for v in list(keep) for x in nb[v])
    g=o.vertex_groups.new(name='지킴');g.add(list(keep),1.0,'REPLACE')
    me.calc_loop_triangles();n0=len(me.loop_triangles)
    d=o.modifiers.new('줄이기','DECIMATE');d.decimate_type='COLLAPSE';d.ratio=min(1,tgt/n0)
    d.vertex_group='지킴';d.invert_vertex_group=True;d.vertex_group_factor=100;d.use_symmetry=True;d.symmetry_axis='X'
    bpy.context.view_layer.objects.active=o
    for s in bpy.context.selected_objects: s.select_set(False)
    o.select_set(True);bpy.ops.object.modifier_apply(modifier=d.name)
    o.vertex_groups.remove(o.vertex_groups['지킴'])
    o.data.calc_loop_triangles();out[ln]=(n0,len(o.data.loop_triangles))
result=out

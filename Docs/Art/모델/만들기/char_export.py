# 뼈대 캐릭터(뼈대 + 몸 + 뼈에 붙은 소품 + 동작)를 Unity용 FBX 하나로 내보낸다. 원본 .blend는 저장하지 않는다.
# 실행: blender -b --factory-startup -P char_export.py -- 원본.blend 뼈대이름 물체1,물체2,... 동작접두어 결과.fbx [이름바꾸기 옛=새,...]
#  예) 불량배: ... 불량배.blend Rig_Thug Char_Thug_Body_Rigged,Prop_Thug_Shield,... Thug_ Assets/.../Char_Thug.fbx
# 그림(이미지 질감)은 결과 FBX 옆에 PNG로 저장한다. 동작은 '동작접두어'로 시작하는 액션만, 이름에서 접두어를 뗀 클립으로 들어간다.
import bpy, sys, os
a = sys.argv[sys.argv.index('--')+1:]
src, rig_name, names, prefix, dst = a[:5]
rename = dict(p.split('=') for p in a[5].split(',')) if len(a) > 5 and a[5] else {}
bpy.ops.wm.open_mainfile(filepath=src)
sc = bpy.context.scene
rig = bpy.data.objects[rig_name]
objs = [bpy.data.objects[n] for n in names.split(',')]
out = os.path.dirname(dst); os.makedirs(out, exist_ok=True)
def show(lc):   # 숨기거나 뺀 컬렉션 안의 물체는 선택되지 않아 내보내지지 않는다
    lc.exclude = False; lc.hide_viewport = False; lc.collection.hide_viewport = False
    for c in lc.children: show(c)
show(bpy.context.view_layer.layer_collection)

# 이미지 질감을 결과 폴더에 저장 (Unity가 FBX 옆에서 찾는다)
for o in objs:
    for s in o.material_slots:
        if not s.material or not s.material.use_nodes: continue
        for n in s.material.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                n.image.pixels[0]   # 그림을 읽어 들인다 (안 읽힌 그림은 저장되지 않는다)
                n.image.filepath_raw = os.path.join(out, n.image.name + '.png'); n.image.file_format = 'PNG'; n.image.save()

# 내보낼 동작만 남기고 이름을 줄인다 (Thug_Idle -> Idle). NLA는 쓰지 않는다
acts = [x for x in bpy.data.actions if x.name.startswith(prefix)]
for x in list(bpy.data.actions):
    if x not in acts: bpy.data.actions.remove(x)
for x in acts: x.name = x.name[len(prefix):]; x.use_fake_user = True
for o in sc.objects:
    if o.animation_data: o.animation_data.action = None
rig.animation_data_create()
for o in objs:
    if o.name in rename:
        old = bpy.data.objects.get(rename[o.name])
        if old and old not in objs: old.name += '_unused'   # 같은 이름이 있으면 그쪽을 비킨다
        o.name = rename[o.name]
for o in sc.objects: o.hide_set(False); o.hide_viewport = False
bpy.ops.object.select_all(action='DESELECT')
for o in [rig] + objs: o.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=False, mesh_smooth_type='FACE', add_leaf_bones=False,
                         use_armature_deform_only=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.5, path_mode='STRIP', use_custom_props=False)
print('RESULT', dst, 'clips', [x.name for x in acts], 'objects', [o.name for o in objs])

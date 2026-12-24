# 새 마녀 2: 원본의 색을 새 UV로 굽고, 칠할 때 쓸 자리표(위치·방향)도 함께 굽는다. 실행: blender -b witch_m1.blend -P m2_bake.py -- <임시 폴더>
import bpy, sys, time, numpy as np
OUT = sys.argv[-1]; SZ = 4096; t0 = time.time(); sc = bpy.context.scene
hi, lo = bpy.data.objects['Char_Witch_High'], bpy.data.objects['Char_Witch']
sc.render.engine = 'CYCLES'; sc.cycles.samples = 1; sc.cycles.use_denoising = False
m = bpy.data.materials.new('M_Bake'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
tc = nt.nodes.new('ShaderNodeTexImage'); geo = nt.nodes.new('ShaderNodeNewGeometry'); em = nt.nodes.new('ShaderNodeEmission'); o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(em.outputs[0], o.inputs[0]); nt.nodes.active = tc
lo.data.materials.clear(); lo.data.materials.append(m)
for x in bpy.context.selected_objects: x.select_set(False)
def img(n, z): i = bpy.data.images.new(n, z, z, alpha=True, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; i.generated_color = (0, 0, 0, 0); tc.image = i; return i
def save(i, n): a = np.empty(i.size[0]*i.size[1]*4, np.float32); i.pixels.foreach_get(a); np.save(OUT + '/' + n, a.reshape(i.size[1], i.size[0], 4)[::-1])
b = sc.render.bake; b.margin = 0; lo.hide_render = hi.hide_render = False
bpy.context.view_layer.objects.active = lo; lo.select_set(True)
for n, k in (('pos', 'Position'), ('nor', 'Normal')):
    nt.links.new(geo.outputs[k], em.inputs[0]); b.use_selected_to_active = False; i = img(n, SZ); bpy.ops.object.bake(type='EMIT'); save(i, n + '.npy')
for l in list(em.inputs[0].links): nt.links.remove(l)
hm = hi.data.materials[0].node_tree; ti = next(n for n in hm.nodes if n.type == 'TEX_IMAGE'); ti.image.colorspace_settings.name = 'Non-Color'
e2 = hm.nodes.new('ShaderNodeEmission'); hm.links.new(ti.outputs[0], e2.inputs[0]); hm.links.new(e2.outputs[0], next(n for n in hm.nodes if n.type == 'OUTPUT_MATERIAL').inputs[0])
hi.select_set(True); b.use_selected_to_active = True; b.cage_extrusion = .004; b.max_ray_distance = .012; i = img('col', SZ); bpy.ops.object.bake(type='EMIT'); save(i, 'col.npy')
print('LOG bake', round(time.time() - t0))

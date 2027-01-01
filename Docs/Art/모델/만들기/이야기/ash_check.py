# 게임에 넣은 재만 남은 가게(Assets/_Project/Art/Env/AshShop)를 다시 읽어 확인한다. 저장소 맨 위에서: blender -b --factory-startup -P ash_check.py -- <그림 폴더>
# 빛은 Lunch 씬의 Directional Light의 방향이다. 연기의 진하기는 재질의 값에 맞춘 어림이다 (흔들림과 위쪽이 옅어지는 것은 Unity에서만 보인다)
import sys, os; HERE_ = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.abspath(sys.argv[sys.argv.index('--')+1]).replace('\\', '/'); exec(open(HERE_+'/kit.py', encoding='utf8').read())
SHOP = ((0, -11.9, 15), (0, math.cos(math.radians(55)), -math.sin(math.radians(55))), 35, 0); EA = ROOT+'Assets/_Project/Art/Env/AshShop/'; W_ = []; span = lambda a: [round(float(q), 2) for q in a]
SUN.x, SUN.y, SUN.z = -.1445, -.3971, .9063
for o in fbx(EA+'Env_AshShop.fbx'):
    if o.type != 'MESH': continue
    k = o.data.materials[0].name.split('.')[0][len('M_AshShop_'):]; v, n, uv, _ = tris(o); w = np.c_[14-v[:, 0], 18.3-v[:, 1], v[:, 2]-.04]; n = n*(-1, -1, 1); bad = ((np.cross(w[1::3]-w[::3], w[2::3]-w[::3])*n[::3]).sum(1) < 0).sum(); print('RESULT', o.name, '삼각형', len(v)//3, '뒤집힌 면', int(bad), 'Unity의 자리', span((-v[:, 0]).min(keepdims=True)), span((-v[:, 0]).max(keepdims=True)), '높이', span((v[:, 2].min(), v[:, 2].max())), 'z', span(((-v[:, 1]).min(), (-v[:, 1]).max())))
    if k == 'Smoke':
        m = bpy.data.materials.new('smoke'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); e, tr, mx, out = (t.nodes.new('ShaderNode'+q) for q in ('Emission', 'BsdfTransparent', 'MixShader', 'OutputMaterial')); e.inputs[0].default_value = (*lin(hx('F1EDE6')), 1); mx.inputs[0].default_value = .30; t.links.new(tr.outputs[0], mx.inputs[1]); t.links.new(e.outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], out.inputs[0]); m.surface_render_method = 'BLENDED'; W_.append(soup(o.name+'_', w, n, None, m, False).name)
    else: W_.append(soup(o.name+'_', w, n, uv, toon('A'+k, EA+f'T_AshShop_{k}.png', shade=SHADE), o.name in ('Ash_Frame', 'Ash_Heaps', 'Ash_Bits'), 1.1 if k in ('Frame', 'Bits') else 0).name)
    clear_(o)
VI = ART+'Characters/Villagers/'; P_ = shopper('Witch', .30, 3.20, .01, 1.5, turn=-14, face='Normal', home=GA)+shopper('Beaver', -2.60, .25, .01, 1.5, turn=38, home=VI); snap('게임용_재만남은가게', W_+P_, clear=False, view=SHOP)

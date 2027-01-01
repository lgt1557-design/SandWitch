# 뽑은 Char_Gusto_Big.fbx를 다시 읽어 확인한다. 저장소 맨 위에서: blender -b --factory-startup -P big_check.py -- 뼈|동작|점프|점프화면|점프재기 <그림 폴더> [Art 폴더]
#   뼈와 동작은 지금 구스토의 gusto_check.py와 같은 검사다
import sys, os; H_ = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); A_ = sys.argv[sys.argv.index('--')+1:]; J_ = A_[0]; C_ = open(H_+'/../구스토/gusto_check.py', encoding='utf8').read().replace("'Char_Gusto.fbx'", "'Char_Gusto_Big.fbx'").replace("GA_+'T_Gusto", "ROOT+'Assets/_Project/Art/Characters/Gusto/T_Gusto").replace("GA_+f'T_Gusto", "ROOT+f'Assets/_Project/Art/Characters/Gusto/T_Gusto")
if J_.startswith('점프'): sys.argv = ['x', '--', '동작', *A_[1:]]; C_ = C_[:C_.index("if MODE == '의자':\n    for tag")]
exec(compile(C_, 'gusto_check.py', 'exec'))
if J_.startswith('점프'):
    JA = next(a for a in bpy.data.actions if a.name.split('|')[-1].startswith('Jump')); print('RESULT 동작', JA.name, tuple(JA.frame_range)); F0 = int(JA.frame_range[0])
    def at_(f): GR.animation_data.action = JA; GR.animation_data.action_slot = JA.slots[0]; sc.frame_set(F0+f); bpy.context.view_layer.update()
if J_ == '점프재기':      # 처음과 끝이 앉은 자세와 같은지, 장마다 엉덩이 높이, 의자 아래로 꺼지는지
    def low():
        e = BODY_.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = [e.matrix_world @ v.co for v in e.data.vertices]; return round(min(v.z for v in q), 3), '가장 앞', round(-min(v.y for v in q), 3)
    P = lambda: {b.name: GR.matrix_world @ b.matrix for b in GR.pose.bones}
    act('Sit', 1); S0_ = P(); dif = lambda p, q: max(max(abs(x-y) for a, b in zip(p[n], q[n]) for x, y in zip(a, b)) for n in p)
    for f in (0, 72): at_(f); print('RESULT 앉은 자세와의 차이', f, round(dif(P(), S0_), 5))
    for f in range(0, 73, 3): at_(f); print('RESULT 장', f, '엉덩이', round(GR.pose.bones[MX+'Hips'].head.z-S0_[MX+'Hips'].translation.z, 3), '가장 낮은 점', *low())
if J_ == '점프':
    wd.node_tree.nodes['Background'].inputs[0].default_value = (*lin(hx('B9A98E')), 1); N = []; L = (0, 9, 16, 20, 26, 38, 41, 43, 46, 55, 72)
    for i, f in enumerate(L): at_(f); N += put(f'j{i}', 'Normal' if f in (0, 72) else 'Wake' if 43 <= f < 50 else 'Joy', 1.5, (-6.5+1.3*i, 0, 0), math.radians(-12))
    only(N); shoot(SHOTS+'/jump.png', ((0, -16, 1.75), (0, 16, 0), 2*math.degrees(math.atan(1.55/16)), 0), size=(2400, 520))
if J_ == '점프화면':
    for f in (16, 20, 26, 38, 41, 46): at_(f); only(put(f'g{f}', 'Joy', 2.75, (-1.97, 4.5, -.39675))); shoot(f'{SHOTS}/g{f}.png', GAME)
print('RESULT 끝', J_)

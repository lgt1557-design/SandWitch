# 고른 큰 구스토(2027-01-01, B)를 게임용 파일로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P big_export.py -- [Assets/_Project/Art 대신 둘 폴더]
#   Characters/Gusto/Char_Gusto_Big.fbx: 마녀의 뼈대 그대로에 큰 몸(Char_Gusto), 방울(Bubble), 동작 하나(Jump). 얼굴 그림, 색판, 재질은 지금 구스토의 것을 쓴다
#   지금 구스토를 뽑는 gusto_export.py를 그대로 읽어, 살의 자리만 big_gusto.py의 'G'로 바꾼다. 얼굴 그림의 자리(UV)는 부풀리기 전의 것이라 표정이 살과 함께 늘어난다
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); R_ = sys.argv[sys.argv.index('--')+1:]; sys.argv = ['x', '--', '모형', *R_]; __file__ = os.path.abspath(ME+'/../구스토/gusto_export.py'); E_ = open(__file__, encoding='utf8').read(); E_ = E_[:E_.index("if __name__ == '__main__'")]
def sub(a, b):
    global E_; assert E_.count(a) == 1, (E_.count(a), a); E_ = E_.replace(a, b)
sub("s = make_H(K, '보통'); cols", "s = swell(make_H(K, '보통')); cols"); sub("V += [w(q) for q in v]", "V += [w(q) for q in p['big']]"); sub("TO+'/Char_Gusto.fbx', use_selection", "TO+'/Char_Gusto_Big.fbx', use_selection")
sub("bake_anim=False", "bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0")
sub("    bpy.context.view_layer.update(); bpy.ops.object.select_all(action='DESELECT')", "    jump(); bpy.ops.object.select_all(action='DESELECT')")
i = E_.index("    C, D = (np.zeros("); E_ = E_[:i]+"    return cols\n"      # 색판과 재질은 다시 쓰지 않는다
exec(compile(E_, 'gusto_export.py', 'exec')); B_ = open(ME+'/big_gusto.py', encoding='utf8').read(); exec(compile(B_[B_.index('BIG = {'):B_.index('def lord(')], 'big_gusto.py', 'exec'))
def swell(s):
    old = [p['v'].copy() for p in s.parts]; fatten(s, 'G')
    for i, p in enumerate(s.parts):
        p['big'] = p['v'].copy()
        if i < len(old): p['v'] = old[i]
    return s
# ---------- 점프: 앉은 자세에서 웅크렸다가 화면 위로 솟고, 떨어져 앉으며 쿵 ----------
HIT, END, UP = 43, 72, .95      # 바닥(의자)에 닿는 장, 마지막 장, 솟는 높이 (1배. 게임에서는 2.75배라 2.6m)
ease = lambda u: (lambda k: k*k*(3-2*k))(max(0, min(1, u)))
def height(f):
    if f <= 13: return 0
    if f <= 25: return UP*(1-(1-(f-13)/12)**2)
    if f <= 34: return UP
    if f <= HIT: return UP*(1-((f-34)/(HIT-34))**2)
    for a, b, h in ((HIT, 52, .045), (52, 58, .012)):
        if f <= b: u = (f-a)/(b-a); return 4*h*u*(1-u)
    return 0
def jump():
    PB = ARM.pose.bones
    for b in PB: b.rotation_mode = 'QUATERNION'
    take = lambda: {b.name: (b.location.copy(), b.rotation_quaternion.copy(), b.scale.copy()) for b in PB}
    def give(P):
        for b in PB: b.location, b.rotation_quaternion, b.scale = P[b.name]
        bpy.context.view_layer.update()
    sit = take(); ARMS = ('Shoulder', 'Arm', 'ForeArm', 'Hand')
    def pose(arm=None, fore=0, spine=0, head=0, leg=None, knee=(0, 0), kick=0):
        give(sit)
        if arm is not None:
            for L in ('Left', 'Right'):
                for n in ARMS: PB[MX+L+n].matrix_basis = Matrix()
        if leg:
            for L in ('Left', 'Right'):
                for n in ('UpLeg', 'Leg', 'Foot'): PB[MX+L+n].matrix_basis = Matrix()
        bpy.context.view_layer.update()
        if spine: turn_bone('Spine', spine, 'X')
        if head: turn_bone('Head', head, 'X')
        for i, (L, d) in enumerate((('Left', 1), ('Right', -1))):
            if arm is not None: turn_bone(L+'Arm', -d*arm, 'Y'); turn_bone(L+'ForeArm', -d*fore, 'Y')
            if leg: turn_bone(L+'UpLeg', leg[i], 'X'); turn_bone(L+'UpLeg', -d*9, 'Y'); turn_bone(L+'Leg', knee[i], 'X')
            if kick: turn_bone(L+'Leg', -kick, 'X')
        return take()
    crouch = pose(-48, -8, 15, 8); up = pose(56, 16, -7, -8, (-24, -8), (34, 14)); fall = pose(38, 24, 4, 6, kick=8); squash = pose(-6, 30, 19, 13, kick=26); wobble = pose(-30, 4, 5, 0, kick=6)
    KEY = [(0, sit), (9, crouch), (13, crouch), (19, up), (34, up), (40, fall), (HIT, fall), (HIT+3, squash), (HIT+6, squash), (55, wobble), (END, sit)]
    a = bpy.data.actions.new('Jump'); ARM.animation_data_create().action = a; sc.render.fps = 30; sc.frame_start, sc.frame_end = 0, END; rise = [(b, ARM.data.bones[b.name].matrix_local.to_3x3().inverted() @ Vector((0, 0, 1))) for b in PB if b.name in (MX+'Hips', 'Food') or b.name.startswith('Drop')]      # 땀방울과 샌드위치 자리도 함께 오른다
    for f in range(END+1):
        k = max(i for i in range(len(KEY)) if KEY[i][0] <= f); (f0, A), (f1, B) = KEY[k], KEY[min(k+1, len(KEY)-1)]; u = ease((f-f0)/(f1-f0)) if f1 > f0 else 0
        for b in PB:
            (l0, q0, s0), (l1, q1, s1) = A[b.name], B[b.name]; b.location = l0.lerp(l1, u); b.rotation_quaternion = q0.slerp(q1 if q0.dot(q1) >= 0 else -q1, u); b.scale = s0.lerp(s1, u)
        for b, up_ in rise: b.location = b.location+up_*height(f)
        for b in PB: [b.keyframe_insert(c, frame=f) for c in ('location', 'rotation_quaternion', 'scale')]
    sc.name = 'Rig_Witch|Jump'; sc.frame_set(0); bpy.context.view_layer.update(); print('RESULT 점프', END, '장, 닿는 장', HIT)
cols = model(); PAL = bpy.data.images.load(ART+'Characters/Gusto/T_Gusto_Color.png'); w_ = PAL.size[0]; px = np.array(PAL.pixels[:]).reshape(w_, w_, -1); bad = [c for (c, d), i in cols.items() if max(abs(px[i//8*32+16, i % 8*32+16, :3]-np.array(hx(c)))) > .01]; print('RESULT 지금 색판과 다른 색', bad); assert not bad
t = read(ART+'Characters/Gusto/Char_Gusto.fbx.meta'); w = read(W_+'Char_Witch.fbx.meta'); c = re.search(r'    - serializedVersion: 16\n      name: Reach\n.*?(?=    - serializedVersion: 16\n)', w, re.S)[0]
c = re.sub(r'internalID: \S+', 'internalID: 4811730265519302177', c.replace('Reach', 'Jump')).replace('lastFrame: 14', f'lastFrame: {END}'); t = t.replace('    clipAnimations: []\n', '    clipAnimations:\n'+c).replace('importAnimation: 0', 'importAnimation: 1'); text(TO+'/Char_Gusto_Big.fbx.meta', re.sub(r'^guid: \w+', 'guid: '+gid('Char_Gusto_Big'), t, count=1, flags=re.M)); print('RESULT 끝')

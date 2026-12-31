# 직원 색 후보를 게임의 가게 안에 놓고 찍는다. 저장소 맨 위에서:
#   blender -b --factory-startup -P Docs/Art/모델/만들기/직원색/view.py -- 결과폴더 할일
# 할일: 줄:토끼 | 줄:거북이 | 가게:지금 | 가게:가 | 가게:나 | 방법
import sys, os; ME = os.path.dirname(os.path.abspath(__file__)); PR = os.path.abspath(ME+'/../손질'); sys.path[:0] = [ME, PR]; sys.dont_write_bytecode = True
JOB_ = sys.argv[-1].split(':'); __file__ = PR+'/props_view.py'; T1 = open(__file__, encoding='utf-8').read(); exec(compile(T1[:T1.index("if JOB[0] == '그릇'")], '손질 도구', 'exec'))      # 무대, 카메라, 글자를 그대로 쓴다
import colors as cs
N_ = [0]; LIT = tuple(float(v) for v in cs.lin(np.array([1.13, 1.09, 1.03])))      # 재질의 밝은 면 색. 게임은 이 값을 선형으로 바꿔 곱한다
def staff(kind, spec, x, z, turn=0, act='StandIdle', frame=1, tint=None, size=1.5):      # 게임과 같은 크기(1.5배)와 외곽선
    n = cs.EN[kind]; N_[0] += 1
    with bpy.data.libraries.load(f'{cs.ROOT}/Docs/Art/모델/{kind}_뼈대.blend') as (a, b): b.objects = [f'Rig_{n}', f'Char_{n}']; b.actions = [act]
    rig, m = b.objects; [sc.collection.objects.link(o) for o in b.objects]; cs.PLACE.clear()
    pics = [cs.load(f'{cs.CHAR}/{n}/T_{n}_{p}.png') for p in ('Color', 'Face_Normal')] if spec is None else cs.paint(kind, spec, m.data)
    for i, p in enumerate(pics): im = cs.image(p, f'직원{N_[0]}_{i}'); m.data.materials[i] = emit(im.name, tuple(tint) if tint is not None else LIT, None); t = m.data.materials[i].node_tree; q = t.nodes.new('ShaderNodeTexImage'); q.image = im; y = next(k for k in t.nodes if k.type == 'MIX' and tuple(round(v, 3) for v in k.inputs[7].default_value[:3]) == tuple(round(v, 3) for v in (tint if tint is not None else LIT))); t.links.new(q.outputs[0], y.inputs[6])
    outline(m, .0115); d = rig.animation_data_create(); d.action = b.actions[0]; d.action_slot = b.actions[0].slots[0]; sc.frame_set(frame); B = {k.name: k.matrix_basis.copy() for k in rig.pose.bones}; rig.animation_data_clear()
    for k in rig.pose.bones: k.matrix_basis = B[k.name]
    rig.rotation_mode = 'XYZ'; rig.location = U(x, .02, z); rig.rotation_euler = (0, 0, math.radians(turn)); rig.scale = (size,)*3; return rig
def folk(who, x, z, t=0, color=1): r, m = guest(who, act='Idle', frame=1, color=color, face='Normal', w=.0115); r.location = U(x, .02, z); r.rotation_euler = (0, 0, math.radians(t)); r.scale = r.scale*1.5
def snip(name, x0, y0, w, h):      # 화면에서 잘라낸 것. 크기를 바꾸지 않는다
    i = bpy.data.images.load(f'{OUTD}/{name}.png', check_existing=False); a = np.empty(len(i.pixels), 'f'); i.pixels.foreach_get(a); a = a.reshape(1080, 1920, 4)[1080-y0-h:1080-y0, x0:x0+w]; q = bpy.data.images.new('잘라낸 화면', w, h); q.pixels.foreach_set(a.ravel()); q.update(); q.filepath_raw = f'{OUTD}/{name}_실제크기.png'; q.file_format = 'PNG'; q.save(); MADE.add(f'{name}_실제크기.png')
L_ = lambda kind: cs.HARE if kind == '토끼' else cs.TURTLE
if JOB_[0] == '줄':      # 윗줄 가, 아랫줄 나. 칸마다 앞과 뒤. 맨 왼쪽은 경주에 나오는 원래 모습
    k = JOB_[1]; ground('B98A54'); crop(1920, 960); X = lambda i: 4.35-2.18*i; ACT = ('Walk', 9)
    text('경주의 '+k, X(0), -.63, .22); staff(k, None, -X(0)-.45, 1.25, 180, *ACT); staff(k, None, -X(0)+.45, 1.25, 0, *ACT)
    for j, plan in enumerate('가나'):
        for i, spec in enumerate(L_(k)[plan]):
            x, y = X(i+1), -1.25+2.6*j; staff(k, spec, -x-.45, -y, 180, *ACT); staff(k, spec, -x+.45, -y, 0, *ACT); text(f'{plan} {i+1} {cs.NAMES[k, plan].split()[i]}', x, y+.62, .22)
    near(-.12, .1, .6, 5.9); shot(f'{OUTD}/줄_{k}.png')
elif JOB_[0] == '방법':      # 같은 색을 색 그림으로 낸 것과 재질의 색(곱하기)으로 낸 것
    ground('B98A54'); crop(1600, 760); ACT = ('Walk', 9); a = cs.HARE['나'][0]; b = cs.TURTLE['나'][0]; mul = lambda want, now: cs.lin(cs.rgb(want))/cs.lin(cs.rgb(now))
    for i, (n, f) in enumerate((('색 그림을 따로', lambda x: (staff('토끼', a, x-.7, 0, 180, *ACT), staff('거북이', b, x+.35, 0, 180, *ACT), staff('거북이', b, x+1.45, 0, 0, *ACT))), ('재질의 색만 바꿈', lambda x: (staff('토끼', None, x-.7, 0, 180, *ACT, tint=mul(a[0], 'd7d0c9')), staff('거북이', None, x+.35, 0, 180, *ACT, tint=mul(b[1], '406a4b')), staff('거북이', None, x+1.45, 0, 0, *ACT, tint=mul(b[1], '406a4b')))))): x = 2.1-3.8*i; text(n, x-.35, .72, .24); f(-x)
    near(0, .05, .55, 3.6); shot(f'{OUTD}/방법.png')
else:      # 게임의 홀 화면. 토끼 넷은 바 앞과 탁자 사이, 거북이 넷은 바 안쪽. 게임에서는 하는 일마다 많아야 둘이다
    plan = JOB_[1]; game('Env_Shop', -14, -18.3, skip=('Wall_Front', 'Signs', 'Lamps')); game('Prop_Bar', -13.7, -16.31)
    for x in (-11.2, -14.2, -17.2): [game('Prop_GuestTable', x, z) for z in (-20.5, -23.9)]
    H = [None]*4 if plan == '지금' else cs.HARE[plan]; T_ = [None]*4 if plan == '지금' else cs.TURTLE[plan]
    for i in range(4): staff('토끼', H[i], (-9.9, -11.2, -12.7, -15.7)[i], (-18.2, -18.2, -18.9, -21.9)[i], (180, 180, 180, 0)[i], *(('Run', 5) if i > 1 else ()))
    for i in range(4): staff('거북이', T_[i], (-9.7, -11.3, -12.9, -14.5)[i], -15.1, (180, 180, 180, 0)[i])
    folk('Squirrel', -14.4, -18.3, 180); folk('Mole', -16.0, -18.3, 180); folk('Farmer', -17.6, -18.3, 180); folk('Lady', -17.9, -21.9, 180)
    cam((-14, 15, -30.2), 55, 0, 35); shot(f'{OUTD}/가게_{plan}.png'); snip('가게_'+plan, 520, 100, 900, 660)
for f in os.listdir(OUTD):
    if f in MADE: i = bpy.data.images.load(f'{OUTD}/{f}'); i.pixels[0]; i.file_format = 'JPEG'; i.filepath_raw = f'{OUTD}/{f[:-4]}.jpg'; i.save(quality=92); os.remove(f'{OUTD}/{f}')
print('RESULT 끝', ':'.join(JOB_))

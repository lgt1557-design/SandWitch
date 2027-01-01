# 강도단의 fbx와 그림을 Assets에 넣고 .meta, 재질, 동작 표, 프리팹 아홉을 기본 손님과 구스토의 것에서 만든다. 저장소 맨 위에서: python -X utf8 bandit_install.py <bandit.sh가 모은 폴더>
import sys, re, os, shutil, uuid; HERE = os.path.dirname(os.path.abspath(__file__)); exec(open(HERE+'/../unity_id.py', encoding='utf8').read())
SRC = sys.argv[1]; CH = 'Assets/_Project/Art/Characters/'; GU, GS, TO = CH+'Guests/', CH+'Gusto/', CH+'Bandit'; O = 'Guest_OldMan'; FACES = ('Normal', 'Happy', 'Angry', 'Eat'); LOOK = 'ABCACBAC'      # 부하 1~8의 몸 모형: A 콧수염, B 수염, C 염소수염
CLIPS = dict(Idle=90, Walk=22, SitDown=32, SitIdle=90, SitEat=42, StandUp=54, Angry=36); STRIDE = 2.4; read = lambda p: open(p, encoding='utf8').read(); gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'bandit/'+n).hex; cid = lambda n: fid('AnimationClip', 'Rig_BanditBoss|'+n); g_ = lambda p: re.search(r'^guid: (\w+)', read(p), re.M)[1]
def text(p, t): os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'w', encoding='utf8', newline='\n').write(t)
def meta(name, like, t=None): text(f'{TO}/{name}.meta', re.sub(r'^guid: \w+', 'guid: '+gid(name.split('/')[-1].rsplit('.', 1)[0]), t or read(like), count=1, flags=re.M))
def put(a, b, t): assert a in t, a; return t.replace(a, b)
def pic(n, like): shutil.copy(f'{SRC}/{n}.png', TO); meta(n+'.png', like)
def material(name, like, tex): t = read(like+'.mat'); t = put(like.split('/')[-1], name, t); [t := put(a, b, t) for a, b in tex]; text(f'{TO}/Materials/{name}.mat', t); meta(f'Materials/{name}.mat', like+'.mat.meta')
def model(n, body, face, anim):
    shutil.copy(f'{SRC}/{n}.fbx', TO); t = read(GU+'Char_Guest_Farmer.fbx.meta')
    for q, m in (('Body', body), ('Face', face)): old = g_(GU+f'Materials/M_Guest_Farmer_{q}'+('_1' if q == 'Body' else '')+'.mat.meta'); t = put(old, gid(m), put(f'name: M_Guest_Farmer_{q}\n', f'name: M_{n[5:]}_{q}\n', t))
    if anim:
        one = re.search(r'    - serializedVersion: 16\n      name: Walk\n.*?(?=    - serializedVersion: 16\n|    isReadable)', t, re.S)[0]; c_ = ''.join(re.sub(r'loopTime: \d', f'loopTime: {int(c not in ("SitDown", "StandUp"))}', re.sub(r'lastFrame: \d+', f'lastFrame: {k}', re.sub(r'internalID: \S+', f'internalID: {cid(c)}', one.replace('name: Walk', 'name: '+c).replace('Rig_Guest|Walk', 'Rig_BanditBoss|'+c)))) for c, k in CLIPS.items())
    t = re.sub(r'    clipAnimations:\n.*?(?=    isReadable)', lambda _: '    clipAnimations:\n'+c_ if anim else '    clipAnimations: []\n', t, count=1, flags=re.S); meta(n+'.fbx', None, t if anim else t.replace('importAnimation: 1', 'importAnimation: 0'))
def prefab(name, fbx, body, face, size, ac=None, stride=None, wear=False):
    p = read(GU+O+'.prefab')
    for i in (2, 3): p = re.sub(r'  - \{fileID: 2100000, guid: '+g_(GU+f'Materials/M_{O}_Body_{i}.mat.meta')+r', type: 2\}\n', '', p)
    p = put(g_(GU+f'Char_{O}.fbx.meta'), gid(fbx), p); p = put(g_(GU+f'Materials/M_{O}_Body_1.mat.meta'), gid(body), p)
    for f in FACES: p = put(g_(GU+f'T_{O}_Face_{f}.png.meta'), gid(f'T_{name}_Face_{f}'), p)
    smr = lambda k: str(fid('SkinnedMeshRenderer', f'//RootNode/root/{k}/SkinnedMeshRenderer')); p = put('value: '+O, 'value: '+name, put(smr('Char_'+O), smr(fbx), p)); p = re.sub(r'(m_LocalScale\.[xyz]\n\s+value: )\S+', lambda m: m[1]+str(size), p)
    if ac: p = put(g_(GU+'AC_Guest.controller.meta'), gid(ac), p)
    if stride: p = re.sub(r'strideSpeed: \S+', f'strideSpeed: {stride}', p)
    if wear: p = put('    m_RemovedComponents', ''.join(f"    - target: {{fileID: {smr(fbx)}, guid: {gid(fbx)}, type: 3}}\n      propertyPath: 'm_Materials.Array.data[{i}]'\n      value: \n      objectReference: {{fileID: 2100000, guid: {gid(m)}, type: 2}}\n" for i, m in enumerate((body, face)))+'    m_RemovedComponents', p)      # 같은 몸에 다른 색을 입힌다
    text(f'{TO}/{name}.prefab', p); meta(name+'.prefab', GU+O+'.prefab.meta')
os.makedirs(TO, exist_ok=True); mg = lambda n: GU+f'Materials/M_{O}_{n}'
for i in range(1, 9):
    n = f'Bandit_Thug{i}'; pic(f'T_{n}_Color', GU+f'T_{O}_Color_1.png.meta'); [pic(f'T_{n}_Face_{f}', GU+f'T_{O}_Face_{f}.png.meta') for f in FACES]; material(f'M_{n}_Body', mg('Body_1'), [(g_(GU+f'T_{O}_Color_1.png.meta'), gid(f'T_{n}_Color'))]); material(f'M_{n}_Face', mg('Face'), [(g_(GU+f'T_{O}_Face_Normal.png.meta'), gid(f'T_{n}_Face_Normal'))]); prefab(n, 'Char_Bandit_Thug_'+LOOK[i-1], f'M_{n}_Body', f'M_{n}_Face', 1.5, wear=True)
for k in 'ABC': w = f'M_Bandit_Thug{LOOK.index(k)+1}_'; model('Char_Bandit_Thug_'+k, w+'Body', w+'Face', False)
n = 'Bandit_Boss'; [pic(f'T_{n}_{q}', GS+f'T_Gusto_{q}.png.meta') for q in ('Color', 'Shade')]; [pic(f'T_{n}_Face_{f}', GS+'T_Gusto_Face_Normal.png.meta') for f in FACES]
material(f'M_{n}_Body', GS+'Materials/M_Gusto_Body', [(g_(GS+f'T_Gusto_{q}.png.meta'), gid(f'T_{n}_{q}')) for q in ('Color', 'Shade')]); material(f'M_{n}_Face', GS+'Materials/M_Gusto_Face', [(g_(GS+'T_Gusto_Face_Normal.png.meta'), gid(f'T_{n}_Face_Normal'))])
srgb = lambda q: q*12.92 if q <= .0031308 else 1.055*q**(1/2.4)-.055; lin = lambda q: q/12.92 if q <= .04045 else ((q+.055)/1.055)**2.4; rat = [srgb(lin(int('B47A57'[i:i+2], 16)/255)/lin(int('DDA67F'[i:i+2], 16)/255)) for i in (0, 2, 4)]; f_ = f'{TO}/Materials/M_{n}_Face.mat'; text(f_, re.sub(r'_ShadeColor: \{.*?\}', '_ShadeColor: {r: %.4f, g: %.4f, b: %.4f, a: 1}' % tuple(rat), read(f_)))      # 얼굴의 그늘을 이 사람의 살색에 맞춘다
model('Char_Bandit_Boss', f'M_{n}_Body', f'M_{n}_Face', True); prefab(n, 'Char_Bandit_Boss', f'M_{n}_Body', f'M_{n}_Face', 1.75, 'AC_BanditBoss', STRIDE)
c = put('m_Name: AC_Guest\n', 'm_Name: AC_BanditBoss\n', read(GU+'AC_Guest.controller')); k = 0      # 동작 표: 손님의 것에서 클립만 바꾼다
def motion(m): global k; k += 1; return f'{m[1]}{{fileID: {cid(m[2])}, guid: {gid("Char_Bandit_Boss")}, type: 3}}'
c = re.sub(r'(  m_Name: (\w+)\n  m_Speed: (?:(?!^--- ).*\n)*?  m_Motion: )\{.*?\}', motion, c, flags=re.M); assert k == len(CLIPS), k; text(TO+'/AC_BanditBoss.controller', c); meta('AC_BanditBoss.controller', GU+'AC_Guest.controller.meta')
for d, q in ((TO, '폴더'), (TO+'/Materials', '재질폴더')): text(d+'.meta', re.sub(r'^guid: \w+', 'guid: '+gid(q), read(GU+'Materials.meta'), count=1, flags=re.M))
print('넣음', len(os.listdir(TO)))

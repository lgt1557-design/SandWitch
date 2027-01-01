# 가게용 경비대의 fbx와 그림을 Assets에 넣고 .meta, 재질, 동작 표, 프리팹을 기본 손님의 것에서 만든다. 저장소 맨 위에서: python -X utf8 shop_guard_install.py <fbx와 그림이 있는 폴더>
import sys, re, os, shutil, uuid; HERE = os.path.dirname(os.path.abspath(__file__)); exec(open(HERE+'/../unity_id.py', encoding='utf8').read())
SRC = sys.argv[1]; CH = 'Assets/_Project/Art/Characters/'; GU = CH+'Guests/'; TO = CH+'Guard/Shop'; WHO = dict(Captain=1.6, Soldier1=1.5, Soldier2=1.5); STRIDE = 1.324      # 1배일 때 발이 안 미끄러지는 빠르기 (shop_guard_acts.py가 잰 값)
CLIPS = (('Idle', 72, 1), ('Walk', 12, 1), ('Point', 36, 0)); read = lambda p: open(p, encoding='utf8').read(); gid = lambda n: uuid.uuid5(uuid.NAMESPACE_URL, 'shopguard/'+n).hex; cid = lambda n: fid('AnimationClip', 'Rig_ShopGuard|'+n)
def text(p, t): os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'w', encoding='utf8', newline='\n').write(t)
def meta(name, like): text(f'{TO}/{name}.meta', re.sub(r'^guid: \w+', 'guid: '+gid(name.split('/')[-1].rsplit('.', 1)[0] if '.' in name else name), read(like), count=1, flags=re.M))
g_ = lambda p: re.search(r'^guid: (\w+)', read(p), re.M)[1]; FACES = ('Normal', 'Happy', 'Angry', 'Eat'); O = 'Guest_OldMan'
F_ = read(GU+'Char_Guest_Farmer.fbx.meta'); one = re.search(r'    - serializedVersion: 16\n      name: Walk\n.*?(?=    - serializedVersion: 16\n|    isReadable)', F_, re.S)[0]
clips = ''.join(re.sub(r'loopTime: \d', f'loopTime: {loop}', re.sub(r'lastFrame: \d+', f'lastFrame: {n}', re.sub(r'internalID: \S+', f'internalID: {cid(c)}', one.replace('name: Walk', 'name: '+c).replace('Rig_Guest|Walk', 'Rig_ShopGuard|'+c)))) for c, n, loop in CLIPS)
for w, size in WHO.items():
    os.makedirs(TO, exist_ok=True); n = 'ShopGuard_'+w; shutil.copy(f'{SRC}/Char_{n}.fbx', TO); t = F_
    for q in ('Body', 'Face'):
        old = g_(GU+f'Materials/M_Guest_Farmer_{q}'+('_1' if q == 'Body' else '')+'.mat.meta'); assert old in t; t = t.replace(f'M_Guest_Farmer_{q}', f'M_{n}_{q}').replace(old, gid(f'M_{n}_{q}'))
    t = re.sub(r'    clipAnimations:\n.*?(?=    isReadable)', lambda _: '    clipAnimations:\n'+clips if w == 'Captain' else '    clipAnimations: []\n', t, count=1, flags=re.S); t = t if w == 'Captain' else t.replace('importAnimation: 1', 'importAnimation: 0'); text(f'{TO}/Char_{n}.fbx.meta', re.sub(r'^guid: \w+', 'guid: '+gid('Char_'+n), t, count=1, flags=re.M))
    for q in ('Color_1', *('Face_'+f for f in FACES)): shutil.copy(f'{SRC}/T_{n}_{q}.png', TO); meta(f'T_{n}_{q}.png', GU+f'T_{O}_{q}.png.meta')
    for q, like, tx in (('Body', 'Body_1', 'Color_1'), ('Face', 'Face', 'Face_Normal')):
        m = read(GU+f'Materials/M_{O}_{like}.mat'); old = g_(GU+f'T_{O}_{tx}.png.meta'); assert old in m; text(f'{TO}/Materials/M_{n}_{q}.mat', m.replace(f'M_{O}_{like}', f'M_{n}_{q}').replace(old, gid(f'T_{n}_{tx}'))); meta(f'Materials/M_{n}_{q}.mat', GU+f'Materials/M_{O}_{like}.mat.meta')
    p = read(GU+O+'.prefab'); swap = {g_(GU+f'Char_{O}.fbx.meta'): gid('Char_'+n), g_(GU+'AC_Guest.controller.meta'): gid('AC_ShopGuard'), g_(GU+f'Materials/M_{O}_Body_1.mat.meta'): gid(f'M_{n}_Body'), **{g_(GU+f'T_{O}_Face_{f}.png.meta'): gid(f'T_{n}_Face_{f}') for f in FACES}}
    for i in (2, 3): p = re.sub(r'  - \{fileID: 2100000, guid: '+g_(GU+f'Materials/M_{O}_Body_{i}.mat.meta')+r', type: 2\}\n', '', p)
    for a, b in swap.items(): assert a in p, a; p = p.replace(a, b)
    smr = lambda k: str(fid('SkinnedMeshRenderer', f'//RootNode/root/{k}/SkinnedMeshRenderer')); assert smr('Char_'+O) in p; p = p.replace(smr('Char_'+O), smr('Char_'+n)).replace('value: '+O, 'value: '+n); p = re.sub(r'(m_LocalScale\.[xyz]\n\s+value: )\S+', lambda m: m[1]+str(size), p); p = re.sub(r'strideSpeed: \S+', f'strideSpeed: {round(STRIDE*size, 2)}', p); text(f'{TO}/{n}.prefab', p); meta(n+'.prefab', GU+O+'.prefab.meta')
# 동작 표: 별장용 경비대의 것에서 상태 셋만 남긴다
docs = re.split(r'(?=^--- !u!)', read(CH+'Guard/Guard.controller'), flags=re.M); st = [d for d in docs if '\nAnimatorState:' in d]; keep = []
for d, (c, _, _) in zip(st, CLIPS): keep.append(re.sub(r'm_Motion: \{.*?\}', f'm_Motion: {{fileID: {cid(c)}, guid: {gid("Char_ShopGuard_Captain")}, type: 3}}', re.sub(r'  m_Name: \w+', '  m_Name: '+c, d, count=1)))
rest = ''.join(d for d in docs[1:] if d not in st); gone = [re.search(r'&(-?\d+)', d)[1] for d in st[len(CLIPS):]]
for k in gone: rest = re.sub(r'  - serializedVersion: 1\n    m_State: \{fileID: '+k+r'\}\n    m_Position: .*\n', '', rest)
text(TO+'/AC_ShopGuard.controller', docs[0]+''.join(keep)+rest.replace('m_Name: Guard\n', 'm_Name: AC_ShopGuard\n')); meta('AC_ShopGuard.controller', GU+'AC_Guest.controller.meta')
for d, k in ((TO, 'Shop'), (TO+'/Materials', 'Shop/Materials')): text(d+'.meta', re.sub(r'^guid: \w+', 'guid: '+gid(k), read(GU+'Materials.meta'), count=1, flags=re.M))
print('넣음', len(os.listdir(TO)))

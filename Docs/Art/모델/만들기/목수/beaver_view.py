# 비버 목수를 이웃과 나란히 그린다. blender -b --factory-startup -P beaver_view.py -- Beaver가있는폴더 결과.png 나란히|돌려보기|앉기|표정|초상
import sys, os; ME_ = os.path.dirname(os.path.abspath(__file__)); CP_ = os.path.join(ME_, '..', '이웃', 'compare.py'); __file__ = CP_
exec(compile(open(CP_, encoding='utf-8').read().split("N4=[")[0], '이웃_찍기', 'exec')); import view; MINE = src; NB = os.path.abspath(ME_+'/../../이웃'); GU = os.path.abspath(ME_+'/../../손님')
def who_(n, *a, **k):
    global src; src = view.src = MINE if n == 'Beaver' else NB if n in ('Bruno', 'Lily', 'Pip', 'Marta') else GU; guest(n, *a, **k)
if kind == '나란히':
    for i, n in enumerate(('Bruno', 'Lily', 'Beaver', 'Pip', 'Marta', 'Squirrel', 'Witch')): who_(n, i*1.2, 0, 14)
    snap(2600, 1.75, (3.6, 0, .72), 12, 8.8)
if kind == '돌려보기':
    for i, (t, a, f, e) in enumerate(((14, 'Idle', 1, 'Normal'), (-90, 'Idle', 30, 'Normal'), (180, 'Idle', 1, 'Normal'), (90, 'Idle', 1, 'Normal'), (30, 'Walk', 4, 'Happy'), (-40, 'Walk', 10, 'Normal'))): who_('Beaver', i*1.2, 0, t, e, a, f)
    snap(2600, 1.55, (3.0, 0, .68), 12, 7.4)
if kind == '앉기':
    for i, (t, a, f) in enumerate(((20, 'SitIdle', 1), (-90, 'SitIdle', 19), (180, 'SitIdle', 1), (20, 'SitEat', 8), (20, 'Angry', 6))): who_('Beaver', i*1.2, 0, t, 'Eat' if a == 'SitEat' else 'Angry' if a == 'Angry' else 'Normal', a, f)
    snap(2200, 1.55, (2.4, 0, .68), 12, 6.2)
if kind == '표정':
    for i, e in enumerate(('Normal', 'Happy', 'Angry', 'Eat')): who_('Beaver', i*1.0, 0, 10, e)
    snap(2200, .95, (1.5, 0, .80), 8, 4.1)
if kind == '초상':      # 결과 이름의 {}에 표정이 들어간다. 자리와 크기는 이웃 넷의 초상화와 같다
    for f in ('Normal', 'Happy'):
        r.resolution_x = r.resolution_y = 1024; who_('Beaver', 0, 0, 18, f); look(c, (0, 0, .735), 5, 180, 1.13); shot(os.path.abspath(out.replace('{}', f)))
        for o in [o for o in bpy.data.objects if o.type in ('MESH', 'ARMATURE')]: bpy.data.objects.remove(o)

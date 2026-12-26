import sys; WHAT=sys.argv[sys.argv.index('--')+1]
exec(open('base.py',encoding='utf8').read())
import os,random; O=os.getcwd().replace('\\','/')+'/'; S=(960,540)
if WHAT!='sky':
    with bpy.data.libraries.load(O+'extra.blend') as (a,b): b.objects=a.objects
    obs=[o for o in b.objects if o]
    for o in obs: sc.collection.objects.link(o)
    bpy.context.view_layer.update(); TAG={}
    for o in obs:
        k=len(ROOM); add_room([o]); TAG.setdefault(o['tag'],[]).extend(ROOM[k:])
    for o in obs: bpy.data.objects.remove(o)
    base=[n for n in ROOM if not any(n in v for v in TAG.values())]
    def use(*t):
        ROOM[:]=base+[n for k in t for n in TAG[k]]
        for k,v in TAG.items():
            for n in v: bpy.data.objects[n].hide_render=k not in t
    BACKV=((1.6,6.9,1.75),(-.18,-1,.13),62,0)
    FAINT=((.25,0,2.55),(.05,.9461,-.30),29,-9)
    if WHAT=='w': 
        for w in('w1','w2'): use('common',w,'r1'); shoot(O+f'c_{w}.png',((.6,5.6,1.6),(-.12,-1,-.02),58,0),witch=False,size=S)
        use('common','w1','r2'); shoot(O+'c_game_r2.png',GAME,size=S); shoot(O+'c_faint.png',FAINT,size=S)
    else:
        use('common','w1',WHAT); shoot(O+f'c_{WHAT}_back.png',BACKV,witch=False,size=S); shoot(O+f'c_{WHAT}_wake.png',WAKE,size=S); shoot(O+f'c_{WHAT}_close.png',CLOSE,size=S); shoot(O+f'c_{WHAT}_up.png',((-1.97,2.6,1.4),(.1,1,.42),50,0),size=S)

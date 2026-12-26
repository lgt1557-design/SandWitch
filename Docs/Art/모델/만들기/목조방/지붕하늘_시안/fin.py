import sys; K=sys.argv[-1]
exec(open('base2.py',encoding='utf8').read())
import os; O=os.getcwd().replace('\\','/')+'/'; S=(1280,720)
if K=='1': shoot(O+'f_wake.png',WAKE,size=S); shoot(O+'f_game.png',GAME,size=S); shoot(O+'f_mid.png',between(.5),size=S)
if K=='2': shoot(O+'f_close.png',CLOSE,size=S); shoot(O+'f_up.png',((-1.97,2.6,1.4),(.1,1,.42),50,0),size=S); shoot(O+'f_back.png',((1.6,6.9,1.75),(-.18,-1,.13),62,0),witch=False,size=S)

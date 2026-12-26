exec(open('base.py',encoding='utf8').read())
import os; O=os.getcwd().replace('\\','/')+'/'; S=(960,540)
shoot(O+'now_wake.png',WAKE,size=S); shoot(O+'now_game.png',GAME,size=S); shoot(O+'now_close_f.png',CLOSE,room=False,size=S); shoot(O+'now_game_f.png',GAME,room=False,size=S)

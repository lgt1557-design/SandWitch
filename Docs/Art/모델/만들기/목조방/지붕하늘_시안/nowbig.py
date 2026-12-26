exec(open('base.py',encoding='utf8').read())
import os; O=os.getcwd().replace('\\','/')+'/'; S=(1280,720)
shoot(O+'n_wake.png',WAKE,size=S); shoot(O+'n_game.png',GAME,size=S); shoot(O+'n_close_f.png',CLOSE,room=False,size=S); shoot(O+'n_game_f.png',GAME,room=False,size=S)

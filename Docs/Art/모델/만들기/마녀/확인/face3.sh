ffmpeg -v error -y -f lavfi -i color=0xa4a4a4:s=1000x1000 -i new/p1.png -filter_complex "[0][1]overlay" -frames:v 1 new/s1.png
"/c/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe" -X utf8 - $1 $2 <<'E'
import sys; SS,TY=sys.argv[1:3]
s=open('tface.py',encoding='utf-8').read()
s=s.replace("rd(D+'새마녀_T자세_1.png',1024,1024)","rd('new/s1.png',1000,1000)").replace("S=.52","S="+SS).replace("tx,ty=505,228","tx,ty=500,"+TY).replace("['tface.png']","['new/sitface.png']")
i=s.index("put(part(498,360,580,386),"); s=s[:i]+"put(part(500,362,574,380),500,362)\n"+s[s.index("ff(t,"):]
exec(s)
E
ffmpeg -v error -y -i new/sitface.png -i new/p1.png -filter_complex "[1]alphaextract[a];[0]format=rgba[c];[c][a]alphamerge" -frames:v 1 new/sitrgba.png
ffmpeg -v error -y -i w_none.png -i new/sitrgba.png -filter_complex "[1]scale=700:700,crop=700:582:0:0[w2];[0][w2]overlay=-142:44" -frames:v 1 new/game.png
ffmpeg -v error -y -i "C:/SandWitch/SandWitch_Unity/Docs/Art/시안/마녀/확정_금발붉은띠.png" -i new/sitface.png -filter_complex "[0]crop=640:640:145:230,scale=800:800[a];[1]crop=400:400:300:290,scale=800:800[b];[a][b]hstack" -frames:v 1 new/zoom.png

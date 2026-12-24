S="C:/Users/user/AppData/Local/Temp/claude/s/292480830081/scratchpad"
"/c/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b Docs/Art/모델/마녀_뼈대.blend -P "$S/toon5.py" -- "$S/new" 2>&1 | grep -E "Error|Traceback|line [0-9]"
cd "$S/new"; ffmpeg -v error -y -f lavfi -i color=0xa4a4a4:s=3000x2000 -i k1.png -i k2.png -i k3.png -i g1.png -i g2.png -i g3.png -filter_complex "[1][2][3]hstack=3[a];[4][5][6]hstack=3[b];[a][b]vstack[c];[0][c]overlay,scale=1800:-1" -frames:v 1 earv.png

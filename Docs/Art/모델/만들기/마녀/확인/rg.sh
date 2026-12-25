S="C:/Users/user/AppData/Local/Temp/claude/s/292480830081/scratchpad"; B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"
"$B" -b Docs/Art/모델/마녀.blend -P Docs/Art/모델/만들기/마녀2/n5_rig.py 2>&1 | grep -E "^LOG|Error|Traceback|line "
"$B" -b Docs/Art/모델/마녀_뼈대.blend -P "$S/toon3.py" -- "$S/new" 2>&1 | grep -E "Error|Traceback|line "
cd "$S/new"; ffmpeg -v error -y -f lavfi -i color=0xa4a4a4:s=4000x2000 -i p1.png -i p2.png -i p3.png -i p4.png -i p5.png -i p6.png -i p7.png -i p8.png -filter_complex "[1][2][3][4]hstack=4[a];[5][6][7][8]hstack=4[b];[a][b]vstack[c];[0][c]overlay,scale=2000:-1" -frames:v 1 rig.png

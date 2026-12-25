S="C:/Users/user/AppData/Local/Temp/claude/s/292480830081/scratchpad"
"/c/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b "$1" -P "$S/close.py" -- "$S/raw" $2 $3 $4 $5 2>&1 | grep -E "Error|line "
cd "$S/raw"; ffmpeg -v error -y -i ${2}0.png -i ${2}1.png -i ${2}2.png -i ${2}3.png -i ${2}4.png -i ${2}5.png -i ${2}6.png -i ${2}7.png -filter_complex "[0][1][2][3]hstack=4[a];[4][5][6][7]hstack=4[b];[a][b]vstack,scale=2000:-1" -frames:v 1 ${2}_all.png

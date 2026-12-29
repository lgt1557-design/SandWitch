# 후보 셋을 한꺼번에 찍는다: draw.sh 결과폴더
for n in A B C; do timeout 100 "/c/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b --factory-startup -P "$(dirname "$0")/bed_view.py" -- "$1" $n 2>&1 | grep -E 'Error|line [0-9]' & done; wait

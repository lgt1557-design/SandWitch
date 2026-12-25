# 한 동작을 둘로 나눠 동시에 그린다: bash q/clip2.sh 이름
B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; rm -f q/an/$1_*.png
for i in 0 1; do "$B" -b q/done.blend -P q/act_view.py -- $i 2 $1 > q/log_$1$i.txt 2>&1 & done; wait
grep -a -A6 "Error\|Traceback" q/log_$1?.txt | head; ffmpeg -nostdin -v error -y -framerate 24 -i q/an/$1_%04d.png -c:v libx264 -crf 18 -pix_fmt yuv420p q/an/$1.mp4; echo "$1 $(ls q/an/$1_*.png | wc -l)"

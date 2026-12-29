# 손님 3명을 처음부터 다시 만든다 (저장소 맨 위에서): bash Docs/Art/모델/만들기/손님/all.sh 표정시트.png
# 표정시트는 faces.html을 2048x1536으로 찍은 그림. 동작은 농부 파일에서 만들고 나머지는 그것을 가져온다
B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; D=Docs/Art/모델/만들기/손님; O=Docs/Art/모델/손님; L=$(mktemp -d); F="$1"
for w in Farmer Lady OldMan; do "$B" -b --factory-startup -P $D/model.py -- $w $O/$w.blend "$F" "$(pwd -W)/$O/질감" > $L/$w.log 2>&1 & done; wait
acts(){ "$B" -b --factory-startup $O/$1.blend -P $D/acts.py -- $O/$1.blend $O/Char_Guest_$1.fbx $2 >> $L/$1.log 2>&1; }
acts Farmer; acts Lady 동작없이 & acts OldMan 동작없이 & wait; grep -h 'RESULT\|꼬리\|Error\|line ' $L/*.log

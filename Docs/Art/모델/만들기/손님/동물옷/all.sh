# 옷 후보와 비교 그림을 처음부터 다시 만든다 (저장소 맨 위에서): bash Docs/Art/모델/만들기/손님/동물옷/all.sh 결과폴더
# 결과폴더에 .blend, 색 그림, 비교 그림이 나온다. 원본 Docs/Art/모델/손님은 읽어서 복사만 한다
B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; T=$(mkdir -p "$1/질감" && cd "$1" && pwd -W); D=Docs/Art/모델/만들기/손님; O=Docs/Art/모델/손님
cp $O/{Farmer,Lady,OldMan,Squirrel,Mole}.blend "$T/"; cp $O/질감/*.png "$T/질감/"
for w in Squirrel_Now Squirrel_Vest Squirrel_Apron Squirrel_Knit Mole_Now Mole_Miner Mole_Garden Mole_Coat; do
 ( "$B" -b --factory-startup -P $D/동물옷/outfits.py -- $w "$T/$w.blend" $O/질감 "$T/질감" && "$B" -b --factory-startup "$T/$w.blend" -P $D/acts.py -- "$T/$w.blend" "$T/$w.fbx" 동작없이 ) > "$T/$w.log" 2>&1 & done; wait
for k in Squirrel Mole; do for m in front turn seat shop; do "$B" -b --factory-startup -P $D/동물옷/compare.py -- "$T" Docs/Art/시안/손님/3D컨셉/가게_배경.jpg "$T/${k}_$m.png" $m $k > "$T/${k}_$m.log" 2>&1 & done; done; wait
grep -H 'RESULT .*삼각형\|Error\|line ' "$T"/*.log | sed 's/^.*\///'

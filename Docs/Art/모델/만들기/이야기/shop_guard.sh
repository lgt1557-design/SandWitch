# 가게용 경비대 셋을 처음부터 다시 만들어 Assets에 넣는다 (저장소 맨 위에서): bash Docs/Art/모델/만들기/이야기/shop_guard.sh 표정시트.png
# 표정시트는 shop_faces.html을 2048x1536으로 찍은 그림
B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; PY="/c/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe"; D=Docs/Art/모델/만들기/이야기; L=$(cygpath -m "$(mktemp -d)"); mkdir -p "$L/fbx"
run(){ "$B" -b --factory-startup "$@" 2>&1 | grep -E "RESULT|Error|line [0-9]"; }
one(){ run -P $D/shop_guard.py -- $1 "$L/$1.blend" "$F" "$L/질감"; run "$L/$1.blend" -P $D/shop_guard_acts.py -- "$L/fbx/Char_ShopGuard_$1.fbx" $2; }
F="$1"; mkdir -p "$L/질감"; one Captain & one Soldier1 동작없이 & one Soldier2 동작없이 & wait
[ "$(ls "$L"/fbx/*.fbx | wc -l)" = 3 ] || { echo "fbx가 셋이 아님: 넣지 않았다"; exit 1; }
for f in "$L"/질감/*.png; do cp "$f" "$L/fbx/$(basename "$f" | sed 's/T_Guest_/T_ShopGuard_/')"; done
"$PY" -X utf8 $D/shop_guard_install.py "$L/fbx"

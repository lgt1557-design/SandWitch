# 강도단 아홉을 처음부터 다시 만들어 Assets/_Project/Art/Characters/Bandit에 넣는다 (저장소 맨 위에서): bash Docs/Art/모델/만들기/이야기/bandit.sh 표정시트.png
# 표정시트는 shop_bandit_faces.html을 2048x4608로 찍은 그림
B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; PY="/c/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe"; D=Docs/Art/모델/만들기/이야기; L=$(cygpath -m "$(mktemp -d)"); F="$1"; mkdir -p "$L/질감" "$L/out"; export B D L F
run(){ "$B" -b --factory-startup "$@" 2>&1 | grep -E "RESULT|Error|line [0-9]" | cut -c1-300; }; export -f run
one(){ [ $1 = Boss ] && { run -P $D/boss_export.py -- "$L/out"; return; }
  run -P $D/shop_bandit.py -- Thug$1 "$L/$1.blend" "$F" "$L/질감"; [ $1 -lt 3 ] || return; K=$(echo ABC | cut -c$(($1+1)))      # 몸 모형은 셋. 나머지 다섯은 색 그림만 쓴다
  run "$L/$1.blend" --python-expr "import bpy; o=bpy.data.objects['Char_Guest_Thug$1']; o.name=o.data.name='Char_Bandit_Thug_$K'; [setattr(m,'name',m.name.replace('M_Guest_Thug$1','M_Bandit_Thug_$K')) for m in o.data.materials]" -P Docs/Art/모델/만들기/이웃/export.py -- "$L/out/Char_Bandit_Thug_$K.fbx"; }; export -f one
printf '%s\n' Boss 0 1 2 3 4 5 6 7 | xargs -P 4 -I{} bash -c 'one {}'
for i in 0 1 2 3 4 5 6 7; do for f in "$L"/질감/T_Guest_Thug${i}_*.png; do n=$(basename "$f"); n=${n/T_Guest_Thug$i/T_Bandit_Thug$((i+1))}; cp "$f" "$L/out/${n/Color_1/Color}"; done; done
[ "$(ls "$L"/out/*.fbx | wc -l)" = 4 ] && [ "$(ls "$L"/out/*.png | wc -l)" = 46 ] || { echo "파일의 수가 다름: 넣지 않았다 ($L)"; exit 1; }
"$PY" -X utf8 $D/bandit_install.py "$L/out"

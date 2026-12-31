# 비교 그림을 모두 다시 찍는다(셋씩 함께, 1분쯤). 저장소 맨 위에서: bash Docs/Art/모델/만들기/손질/props_all.sh [결과폴더] [할일...]
B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.1/blender.exe}"; O="${1:-Docs/Art/시안/손질소품}"; shift; mkdir -p "$O"
[ $# -gt 0 ] || set -- 그릇 병 덩어리:고기 덩어리:야채 줄기 나란히 주방:지금:지금:지금:Ham:Tomato 주방:A:A:A:Ham:Tomato 주방:B:B:B:Ham:Tomato 주방:B:B:C:Ham:Tomato 주방:C:C:C:Ham:Tomato 따르기:지금:지금:SweetChilli 따르기:A:A:SweetChilli 따르기:B:B:SweetChilli 따르기:C:C:SweetChilli 섞기:지금:EggMayo 섞기:A:EggMayo 섞기:B:EggMayo 섞기:C:EggMayo
printf '%s\n' "$@" | xargs -P 3 -I{} sh -c '"$0" -b --factory-startup -P Docs/Art/모델/만들기/손질/props_view.py -- "$1" "{}" 2>&1 | grep -E "Error|line [0-9]|삼각형|RESULT 끝"' "$B" "$O"

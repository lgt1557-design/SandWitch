# 직원 색 그림을 모두 다시 찍는다(셋씩 함께). 저장소 맨 위에서: bash Docs/Art/모델/만들기/직원색/all.sh [결과폴더] [할일...]
B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.1/blender.exe}"; O="${1:-Docs/Art/시안/직원색}"; shift; mkdir -p "$O"
[ $# -gt 0 ] || set -- 줄:토끼 줄:거북이 가게:지금 가게:가 가게:나 방법
printf '%s\n' "$@" | xargs -P 3 -I{} sh -c '"$0" -b --factory-startup -P Docs/Art/모델/만들기/직원색/view.py -- "$1" "{}" 2>&1 | grep -E "Error|line [0-9]|RESULT"' "$B" "$O"

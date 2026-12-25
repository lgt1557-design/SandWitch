# 게임용 표정: 투명한 바탕에 살색을 깐다. 사용: bash q/svgflat.sh 들어갈.png 나갈.png
ffmpeg -nostdin -v error -y -f lavfi -i color=0xFDE0CF:s=2048x2048,format=rgba -i "$1" -filter_complex "[0][1]overlay=format=rgb,format=rgba" -frames:v 1 -update 1 "$2"

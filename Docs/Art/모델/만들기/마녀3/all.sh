B="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; G="LOG|Error|line [0-9]"
for k in $1; do ("$B" -b -P q/s3$k.py 2>&1 | grep -E "LOG lines|Error|line [0-9]") & done; wait
"$B" -b -P q/rig.py 2>&1 | grep -E "$G" ; "$B" -b q/rigged.blend -P q/fin.py 2>&1 | grep -E "$G"; "$B" -b q/fin.blend -P q/paint.py 2>&1 | grep -E "$G"; "$B" -b q/done.blend -P q/toon.py -- $2 "$PWD/q/face_alpha.png" 2>&1 | grep -E "$G"

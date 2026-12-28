# 홈 후보를 게임 카메라에서 그린다. 실행(저장소 맨 위): blender --background --factory-startup --python <이 파일> -- <그림 폴더> [후보...]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from groove import *

OUT = sys.argv[sys.argv.index("--") + 1]
WHICH = sys.argv[sys.argv.index("--") + 2:] or ["A", "B", "C"]
LEVELS = (("full", 0.97, "happy", 3), ("half", 0.5, "normal", 1), ("low", 0.10, "hungry", 1))
for kind in WHICH:
    for name, level, mood, speed in LEVELS:
        sc = reset()
        woods = wood()
        counter(woods)
        mats = paints(woods, mood)
        part, arrow = {"A": candidate_a, "B": candidate_b, "C": candidate_c}[kind]()
        part.build("Groove", mats)
        if hasattr(part, "inside"):
            part.inside.build("Inside", mats)
        liquid(kind, level).build("Liquid", mats)
        top = getattr(part, "front", Part3())
        for i in range(speed):
            chevron(top, arrow["at"][0], arrow["at"][1] - (i - (speed - 1) / 2) * arrow["step"], arrow["size"], 0.040 if arrow.get("inside") else 0.008, "Arrow")
        top.build("Front", mats)
        sc.render.filepath = f"{OUT}/{kind}_{name}.png"
        bpy.ops.render.render(write_still=True)

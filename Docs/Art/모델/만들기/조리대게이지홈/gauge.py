# 사용자가 고른 A "깎은 홈"의 최종본 (2026-12-28): 홈, 액체, 물결, 거품, 눈금, 화살표를 따로 된 부품으로 뽑는다.
# 실행(저장소 맨 위): blender --background --factory-startup --python <이 파일> -- <저장할 폴더>
# 부품의 축: Unity에서 y = 비스듬한 면의 위쪽, z = 앞으로 나온 쪽, x = 화면 왼쪽. 원점은 홈의 한가운데.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import groove
from groove import *

LOW, HIGH, HALF = -0.286, 0.262, 0.070                    # 0%와 100%의 v, 액체의 반폭 (파낸 깊이에서의 값)
DEPTH = -0.022
SWATCH = {"Wall": "6B3A20", "Dark": "3A2015", "Darker": "28140D", "Cut": "DDA069", "Ink": "1C130E", "Shine": "F6F3E6", "Foam": "FFF9E8",
          "Light": "FFFFFF", "Fill": "E7E7E7", "FillShade": "C0C0C0"}     # 뒤의 셋은 액체·화살표의 색에 곱해진다 (밝은 줄, 몸, 그늘)
NAMES = list(SWATCH)


def seat(u, v, w, near=0.0):
    """카메라에서 본 자리는 그대로, 깊이만 납작하게. 나란한 면끼리 옮기는 것이라 액체의 높이가 곧은 비율로 남는다"""
    p = CENTRE + U * u + V * v + W * w
    r = p - EYE
    goal = LIFT + (w - LIFT) * SQUEEZE + near
    q = EYE + r * ((CENTRE + W * goal - EYE).dot(W) / r.dot(W)) - CENTRE
    return Vector((q.dot(U), q.dot(V), q.dot(W)))


def add(name, part, mats, pivot=(0, 0, 0), stretch=1.0):
    """part를 부품 하나로. pivot은 납작하게 한 뒤의 자리. stretch로 y를 나눠 1 = 100%가 되게 한다"""
    pts = []
    for p in part.v:
        q = seat(*p, part.near) - Vector(pivot)
        pts.append((q.x, -q.z, q.y / stretch))
    faces = []
    for f in part.f:
        a, b, c = (Vector(pts[i]) for i in f[:3])
        faces.append(f if (b - a).cross(c - a).y < 0 else f[::-1])
    uv = [((NAMES.index(m) + .5) / len(NAMES), .5) for m in part.mat]
    slot = {"Foam": 1} if name == "LiquidTop" else {}
    me = bpy.data.meshes.new(name)
    me.from_pydata(pts, [], faces)
    layer = me.uv_layers.new(name="UVMap")
    for f, t in zip(me.polygons, uv):
        for i in f.loop_indices:
            layer.data[i].uv = t
    for m in mats:
        me.materials.append(m)
    me.polygons.foreach_set("material_index", [slot.get(m, 0) for m in part.mat])
    me.polygons.foreach_set("use_smooth", [True] * len(faces))
    me.normals_split_custom_set_from_vertices([(0, -1, 0)] * len(pts))
    ob = bpy.data.objects.new(name, me)
    ob.location = (pivot[0], -pivot[2], pivot[1])
    bpy.context.scene.collection.objects.link(ob)
    return ob


def palette(folder):
    im = bpy.data.images.new("T_Counter_Gauge", len(NAMES) * 16, 16)
    px = np.ones((16, len(NAMES) * 16, 4), np.float32)
    for i, h in enumerate(SWATCH.values()):
        px[:, i * 16:i * 16 + 16, :3] = [int(h[k:k + 2], 16) / 255 for k in (0, 2, 4)]
    im.pixels = px.ravel()
    im.filepath_raw, im.file_format = folder + "/T_Counter_Gauge.png", "PNG"
    im.save()
    return im


def tinted(name, image, colour=(1, 1, 1), lit=1.0):
    """게임의 재질 흉내: 그림 x _BaseColor x _LitColor"""
    m = flat(name, (1, 1, 1))
    t = m.node_tree
    tex, mul = t.nodes.new("ShaderNodeTexImage"), t.nodes.new("ShaderNodeMix")
    tex.image, mul.data_type, mul.blend_type, mul.inputs[0].default_value = image, "RGBA", "MULTIPLY", 1
    lin = lambda c: ((c + .055) / 1.055) ** 2.4 if c > .04 else c / 12.92
    mul.inputs[7].default_value = (*[lin(c) * lit for c in colour], 1)
    t.links.new(tex.outputs[0], mul.inputs[6])
    t.links.new(mul.outputs[2], next(n for n in t.nodes if n.type == "EMISSION").inputs[0])
    return m


def parts(mats):
    """mats = (홈, 액체, 화살표) 재질"""
    wood_, water, arrow = mats
    hw, hh = 0.074, 0.300
    slot = wobble(pill(hw, hh, 0.072), 0.0012, 3)
    k = 1 - 0.006 / hw
    low = [(u * k, v * (1 - 0.006 / hh)) for u, v in slot]
    big = [(u * (1 + 0.017 / hw), v * (1 + 0.017 / hh)) for u, v in slot]
    floor, wall, rim = Part3(0.0), Part3(0.014), Part3(0.024)
    floor.plate(low, -0.05, "Dark")
    cast(floor, low, -0.046 + 0.012, "Darker")
    wall.band(slot, 0, low, -0.05, "Wall")
    rim.band(big, 0.0, slot, -0.010, "Cut")
    ring_ink(rim, big, 0.012, 0.0055)
    ring_ink(rim, slot, 0.012, 0.0040)
    for u0, v0, u1, v1, w in ((0.1, .20, .102, .10, .005), (0.098, -.12, .101, -.2, .004), (-.099, -.03, -.101, -.13, .005)):
        rim.stroke(line_path(u0, v0, u1, v1, .002), w, 0.012, "Ink")
    obs = [add("Groove", floor, [wood_]), add("Groove_Wall", wall, [wood_]), add("Groove_Rim", rim, [wood_])]
    near = 0.007
    zero, full = seat(0, LOW, DEPTH, near), seat(0, HIGH, DEPTH, near)
    tall = full.y - zero.y
    body = Part3(near)
    for a, b, m, dw in ((-1, 1, "Fill", 0), (0.60, 1, "FillShade", .016), (-0.70, -0.54, "Light", .016)):
        body.add([(HALF * a, LOW, DEPTH + dw), (HALF * b, LOW, DEPTH + dw), (HALF * b, HIGH, DEPTH + dw), (HALF * a, HIGH, DEPTH + dw)], [(0, 1, 2, 3)], m)
        low_ = [max(-.74, min(.74, k)) for k in (a, b)]    # 둥근 바닥까지 내려오는 아래 끝. 홈의 벽과 테두리 뒤로 숨는다
        body.add([(HALF * low_[0], LOW - .011, DEPTH + dw), (HALF * low_[1], LOW - .011, DEPTH + dw), (HALF * b, LOW, DEPTH + dw), (HALF * a, LOW, DEPTH + dw)], [(0, 1, 2, 3)], m)
    obs.append(add("Liquid", body, [water], zero, tall))
    crest, n, wide = Part3(near + .004), 24, HALF + 0.004      # 좌우로 조금 흔들어도 끝이 보이지 않게 넓다
    line = [(-wide + 2 * wide * i / n, LOW + 0.0045 * math.sin(i / n * math.tau * 1.5)) for i in range(n + 1)]
    for lo_, hi_, m, dw in ((None, .006, "Fill", 0), (.001, .009, "Foam", .008)):
        crest.add([(u, LOW - .004 if lo_ is None else v + lo_, DEPTH + dw) for u, v in line] + [(u, v + hi_, DEPTH + dw) for u, v in line],
                  [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)], m)
    obs.append(add("LiquidTop", crest, [water, wood_], zero))
    for i, (u, r) in enumerate(((-.018, .0065), (.012, .0045), (.022, .0045))):
        b = Part3(near + .005)
        b.plate([(u + r * math.cos(j * .785), LOW + r * math.sin(j * .785)) for j in range(8)], DEPTH, "Light")
        obs.append(add(f"Bubble_{i + 1}", b, [water], seat(u, LOW, DEPTH, near + .005)))
    for m in MARKS:
        b, v = Part3(0.026), LOW + (HIGH - LOW) * m
        # 눈금은 파낸 깊이의 액체와 같은 높이에 보여야 한다: 액체 자리를 테두리 높이로 옮긴다
        v = seat(0, v, DEPTH).y / seat(0, 1, 0.012).y + (0 - seat(0, 0, 0.012).y)
        notch(b, hw - 0.006, hw + 0.026, v, 0.012)
        notch(b, -hw - 0.026, -hw + 0.006, v, 0.012)
        obs.append(add(f"Mark_{round(m * 100)}", b, [wood_], seat(0, v, 0.012, 0.026)))
    for i in range(3):
        b, v = Part3(0.008), -0.015 - (i - 1) * 0.040
        chevron(b, -0.132, v, 0.027, 0.012, "Light")
        obs.append(add(f"Arrow_{i + 1}", b, [arrow], seat(-0.132, v, 0.012, 0.008)))
    return obs, zero, tall


def home():
    """부품들을 게임 자리로 옮기는 행렬 (Blender 좌표: x = u, y = -w, z = v)"""
    return Matrix.Translation(CENTRE) @ Matrix((U, -W, V)).transposed().to_4x4()


if __name__ == "__main__":
    OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    img = palette(OUT)
    mats = [tinted("M_Counter_Gauge", img), tinted("M_Counter_Gauge_Liquid", img, MOOD["normal"], 1.25), tinted("M_Counter_Gauge_Arrow", img, (1, .88, .54))]
    obs, zero, tall = parts(mats)
    bpy.context.view_layer.update()
    for o in obs:
        o.data.calc_loop_triangles()
        x, y, z = o.location
        print("PART", o.name, len(o.data.loop_triangles), "Unity 자리", [round(c, 4) for c in (-x, z, -y)])
    c = CENTRE
    print("ROOT", [round(q, 4) for q in (-c.x - 19.9, c.z, -c.y - 12.75)], "X회전", round(math.degrees(math.atan2(-V.y, V.z)), 3))
    print("LIQUID 100%", round(tall, 5), "0% 화면", [round(q, 1) for q in pixel(home() @ Vector((zero.x, -zero.z, zero.y)))], "100% 화면", [round(q, 1) for q in pixel(home() @ Vector((zero.x, -zero.z, zero.y + tall)))])
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=OUT + "/조리대_게이지홈.blend")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=OUT + "/Prop_Counter_Gauge.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False)

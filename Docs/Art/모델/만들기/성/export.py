# 고른 배경 A(붉은 연회장)와 금빛 의자를 게임용 FBX와 질감으로 뽑고, 그 FBX를 다시 읽어 게임 카메라로 찍는다. (2026-12-30 사용자가 A로 정함)
# 방은 Env_Room(목조 방)과 같은 자리·크기로 놓으면 맞는다. 벽돌은 한 장씩 떨어진 물건이고 이름은 RoomBoards의 규칙(Wall, Post, Floor)을 따른다.
# 실행(저장소 맨 위에서): blender -b --factory-startup --python export.py -- <FBX 폴더> <그림 폴더>
import sys, os
FBX, SHOTS = (os.path.abspath(p).replace("\\", "/") for p in sys.argv[sys.argv.index("--") + 1:][:2])      # 상대 자리를 그대로 주면 Blender가 그림을 C:/ 밑에 저장한다
sys.argv = ["--", "A", SHOTS]
HERE = os.getcwd().replace("\\", "/") + "/Docs/Art/모델/만들기/성/"
code = open(HERE + "castle.py", encoding="utf8").read()
exec(code[:code.index('exec(src[src.index("# ---- 마녀 (앉은 모습)')])

# ---------- 질감: 줄이 있는 것은 한 줄씩, 색뿐인 것은 한 줄에 둘씩 담아 2048x2048로 ----------
LINED, PLAIN = ["wall0", "wall1", "wall2", "pillar", "floor", "floorB"], ["cloth", "seat", "frame", "gold", "sky", "cloud", "iron", "fire", "flame", "ink", "wax"]
old = np.zeros(N * TALL * ROWS * 4, np.float32); bpy.data.images["T_Castle_A.png"].pixels.foreach_get(old); old = old.reshape(-1, N, 4)
new = np.ones((N, N, 4), np.float32); cell = lambda name: old[NAMES.index(name) * TALL:(NAMES.index(name) + 1) * TALL]
for i, name in enumerate(LINED): new[i * TALL:(i + 1) * TALL] = cell(name)
for i, name in enumerate(PLAIN): r, u = 6 + i // 2, i % 2 * N // 2; new[r * TALL:(r + 1) * TALL, u:u + N // 2] = cell(name)[:, :N // 2]
new[12 * TALL:] = cell("wall0")[0, 0]
img = bpy.data.images.new("T_Castle_Color", N, N); img.pixels.foreach_set(new.ravel())
img.filepath_raw, img.file_format = FBX + "/T_Castle_Color.png", "PNG"; img.save()


def move_uv(uv):
    out = np.array(uv, float); rows = np.floor(out[:, 1] * ROWS).astype(int)
    for r in set(rows):
        name, m = NAMES[r], rows == r
        if name in LINED: out[m, 1] = (LINED.index(name) + out[m, 1] * ROWS - r) / 16
        else: i = PLAIN.index(name); out[m] = (.25 + .5 * (i % 2), (6.5 + i // 2) / 16)
    return out


# ---------- 물건 만들기 ----------
SLOTS = {key: bpy.data.materials.new("M_Castle_" + key) for key in ("Wall", "Trim", "Chair", "Glow")}
slot_of = lambda outline, glow: "Glow" if glow else {0: "Wall", 1.3: "Trim", 1.6: "Chair"}[outline]


def make(name, parts, pivot=(0, 0, 0)):
    """parts = [(꼭짓점, 법선, uv, 재질)]. 재질이 다른 것도 물건 하나로 묶어, 무너질 때 깃발과 금테가 따로 놀지 않는다"""
    v, n, uv = (np.concatenate([p[i] for p in parts]) for i in range(3))
    # 넓이가 없는 삼각형은 버린다
    t = v.reshape(-1, 3, 3); keep = np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1) > 1e-9
    keys = list(dict.fromkeys(p[3] for p in parts)); which = np.concatenate([[keys.index(p[3])] * (len(p[0]) // 3) for p in parts])[keep]
    v, n, uv = (a.reshape(len(keep), 3, -1)[keep].reshape(-1, a.shape[1]) for a in (v, n, uv))
    ob = soup(name, v - np.array(pivot), n, uv, SLOTS[keys[0]], True, 0)
    for key in keys[1:]: ob.data.materials.append(SLOTS[key])
    ob.data.polygons.foreach_set("material_index", which.astype(np.int32)); ob.location = pivot
    return ob


for ob in list(bpy.data.objects): bpy.data.objects.remove(ob)
HULLS.clear()
LEAN[0] = -math.inf
items, chairs, count = [], [], {}
HANG = []                      # 벽에 걸린 것이 차지하는 (x0, x1, z0, z1). 그 뒤의 돌은 하나씩 떨어지지 않는다
FIRST = {"Glass": "Window", "Banner": "Banner", "Candle": "Candle", "Pillar": "PostPillar", "Skirting": "Skirting", "Cornice": "Cornice", "Floor": "Floor", "Carpet": "FloorCarpet"}
for name, v, n, uv, outline, shadow, glow, where in PARTS:
    if name.startswith("Wall"): continue
    piece = (v, n, move_uv(uv), slot_of(outline, glow))
    if where is not None: chairs.append(piece); continue
    if name in FIRST:
        unit = FIRST[name]; count[unit] = count.get(unit, 0) + 1
        items.append((f"Env_Castle_{unit}" + (str(count[unit]) if unit in ("Window", "Banner", "Candle", "PostPillar") else ""), []))
    items[-1][1].append(piece)
for name, parts in items:
    allv = np.concatenate([p[0] for p in parts]); lo, hi = allv.min(0), allv.max(0)
    if "Window" in name or "Banner" in name: HANG.append((lo[0], hi[0], lo[2], hi[2]))
    make(name, parts, (0, 0, 0) if "Floor" in name else ((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]))

THICK = .12
for i, (wall, place, a0, a1, z0, z1, g, row, shift, normal) in enumerate(STONES):
    p, normal, side = Part(), Vector(normal), Vector((0, 1, 0)) if normal[0] else Vector((1, 0, 0))
    lo, hi, s, e, out = z0 + g, z1 - g, a0 + g, a1 - g, g + .003
    uv = [uv_at(row, s + shift, 0), uv_at(row, e + shift, 0), uv_at(row, e + shift, 1), uv_at(row, s + shift, 1)]
    for deep, way in ((0, 1), (THICK, -1)): p.quad([place(s, lo, deep), place(e, lo, deep), place(e, hi, deep), place(s, hi, deep)], uv, normal * way)
    for at, way in ((lo, -1), (hi, 1)): p.quad([place(s, at, 0), place(e, at, 0), place(e, at, THICK), place(s, at, THICK)], uv, Vector((0, 0, way)))
    for at, way in ((s, -1), (e, 1)): p.quad([place(at, lo, 0), place(at, hi, 0), place(at, hi, THICK), place(at, lo, THICK)], [uv_at(row, shift, .3), uv_at(row, shift, .7), uv_at(row, shift + .1, .7), uv_at(row, shift + .1, .3)], side * way)
    for deep, way in ((.012, 1), (THICK - .012, -1)):      # 돌보다 조금 큰 검은 판: 이음 선이 되고, 떨어지면 테두리가 된다
        p.quad([place(s - out, lo - out, deep), place(e + out, lo - out, deep), place(e + out, hi + out, deep), place(s - out, hi + out, deep)], [uv_at("ink", 0, .5)] * 4, normal * way)
    v, n, uvs = [], [], []
    for f in p.f:
        for k in range(1, len(f) - 1):
            for q in (f[0], f[k], f[k + 1]): v.append(upright(p.v[q])); n.append(p.n[q]); uvs.append(p.uv[q])
    held = wall == "WallBack" and any(a1 > h[0] and a0 < h[1] and z1 > h[2] and z0 < h[3] for h in HANG)
    make(f"Env_Castle_{'StoneHeld' if held else wall}_{i:03d}", [(np.array(v), np.array(n), move_uv(uvs), "Wall")], upright(Vector(place((a0 + a1) / 2, (z0 + z1) / 2, 0))))


def save(path, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objects: ob.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False)


room_obs = [o for o in bpy.data.objects]
seat = make("Prop_LordChair", chairs)
where = next(p[-1] for p in PARTS if p[-1] is not None)
save(FBX + "/Env_Castle.fbx", room_obs); save(FBX + "/Prop_LordChair.fbx", [seat])
tri = lambda obs: sum(len(o.data.polygons) for o in obs)
print("ROOM", len(room_obs), "개, 삼각형", tri(room_obs), "| CHAIR 삼각형", tri([seat]), seat.dimensions[:], "자리", where)
print("NAMES", sorted({o.name.rstrip("0123456789") for o in room_obs}), "HELD", sum("Held" in o.name for o in room_obs))

# ---------- 확인: 저장한 파일을 다시 읽어 게임처럼 그린다 ----------
for ob in list(bpy.data.objects): bpy.data.objects.remove(ob)
ROOM.clear(); PNG = FBX + "/T_Castle_Color.png"
LOOK = {"Wall": (toon("vWall", PNG), 0), "Trim": (toon("vTrim", PNG), 1.3), "Chair": (toon("vChair", PNG), 1.6), "Glow": (toon("vGlow", PNG, shadow=0, shade=(1, 1, 1)), 0)}
SHADOW = ("Candle",)      # 시안처럼 방에서는 촛대만 그림자를 드리운다
for file, chair_ in (("Env_Castle", False), ("Prop_LordChair", True)):
    for ob in fbx(f"{FBX}/{file}.fbx"):
        v, n, uv, mi = tris(ob); mats = [m.name.split(".")[0][9:] for m in ob.data.materials]; name = ob.name
        if chair_:
            c, s = math.cos(where[3]), math.sin(where[3]); M = np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]]); v, n = v @ M.T + np.array(where[:3]), n @ M.T
        else: v = v * .93 + np.array([0, 0, .1925])
        for k, key in enumerate(mats):
            m = mi == k
            if m.any(): ROOM.append(soup(f"V_{name}_{key}", v[m], n[m], uv[m], LOOK[key][0], chair_ or any(q in name for q in SHADOW), LOOK[key][1]).name)
        bpy.data.objects.remove(ob)
exec(src[src.index("# ---- 마녀 (앉은 모습) ----"):])
shoot(f"{SHOTS}/raw_A.png", GAME)
for i, t in enumerate((.35, .7, 1)): shoot(f"{SHOTS}/move_{i}.png", between(t), size=(960, 540))
shoot(f"{SHOTS}/chair_A.png", ((-1.75, .9, 1.9), (-.06, .985, -.1), 30, 0), size=(960, 960))
print("DONE EXPORT")

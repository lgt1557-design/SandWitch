using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static SetupLink;

// 성의 연회장, 금빛 의자, 영주 구스토를 씬 PlaytestMaking에 넣고 잇는다(메뉴 Sandwich > 성의 연회장과 구스토를 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/이어하기/성연회장_넘겨주기.md)
// 이미 있는 것은 다시 만들지 않고 재질과 연결만 고친다. 씬에서 옮긴 자리와 고친 재질의 값은 그대로 둔다. 여러 번 눌러도 결과가 같다.
// 빠진 것이 하나라도 있으면 이름을 모두 알리고 아무것도 바꾸지 않는다.
public static class CastleHallSetup
{
    private const string UndoName = "성의 연회장";
    private const string Art = "Assets/_Project/Art/Env/Castle/";
    private const string RoomArt = "Assets/_Project/Art/Env/Room/";
    private const string LordArt = "Assets/_Project/Art/Characters/Gusto/";
    private const string BubbleArt = "Assets/_Project/Art/Characters/Witch/Materials/M_Witch_";
    private const float SameBone = 0.001f;   // 뼈의 자리가 이보다 다르면 몸이 뒤틀린다

    // 자리는 Docs/이어하기/성배경_넘겨주기.md
    private static readonly Vector3 HallSpot = new Vector3(-19.9f, 0.1925f, -12.75f);
    private const float HallSize = 0.93f;
    private static readonly Vector3 ChairSpot = new Vector3(-17.73f, 0.1925f, -17.87f);
    private const float ChairTurn = -15f;

    // LordBody의 칸과 그림 이름의 끝
    private static readonly (string field, string picture)[] Faces =
    {
        ("hungry", "Hungry"), ("normal", "Normal"), ("happy", "Happy"), ("sleep", "Sleep"), ("wake", "Wake"), ("yuck", "Yuck"),
        ("blink", "Blink"), ("bite", "Bite"), ("chew", "Chew1"), ("chewOther", "Chew2"), ("joy", "Joy"), ("greed", "Greed")
    };

    [MenuItem("Sandwich/성의 연회장과 구스토를 씬에 넣기")]
    private static void AddToScene()
    {
        var place = Object.FindFirstObjectByType<StagePlace>(FindObjectsInactive.Include);
        var view = Object.FindFirstObjectByType<WitchView>(FindObjectsInactive.Include);
        if (place == null || view == null)
        {
            Debug.LogError("[성의 연회장] PlaytestMaking 씬을 먼저 열어 주세요.");
            return;
        }

        var missing = new List<string>();
        T Need<T>(T found, string name) where T : Object
        {
            if (found == null)
                missing.Add(name);
            return found;
        }
        T Asset<T>(string path) where T : Object => Need(AssetDatabase.LoadAssetAtPath<T>(path), path);

        var hallModel = Asset<GameObject>(Art + "Env_Castle.fbx");
        var chairModel = Asset<GameObject>(Art + "Prop_LordChair.fbx");
        var color = Asset<Texture2D>(Art + "T_Castle_Color.png");
        var wall = Asset<Material>(RoomArt + "M_Room_Wall.mat");
        var trim = Asset<Material>(RoomArt + "M_Room_Trim.mat");
        var lordModel = Asset<GameObject>(LordArt + "Char_Gusto.fbx");
        var lordSkin = Asset<Material>(LordArt + "Materials/M_Gusto_Body.mat");
        var lordFace = Asset<Material>(LordArt + "Materials/M_Gusto_Face.mat");
        var bubble = Asset<Material>(BubbleArt + "Bubble.mat");
        var bubbleShine = Asset<Material>(BubbleArt + "BubbleShine.mat");
        var faces = Faces.Select(face => (face.field, (Object)Asset<Texture2D>($"{LordArt}T_Gusto_Face_{face.picture}.png"))).ToArray();

        var room = Need(Field<RoomBoards>(place, "room"), "StagePlace의 room (목조 방)");
        var witchBody = Need(Field<Renderer>(view, "model") as SkinnedMeshRenderer, "WitchView의 model (마녀의 몸)");
        var witch = Need(witchBody != null ? witchBody.GetComponentInParent<Animator>(true) : null, "마녀 모델의 Animator");
        var witchBubble = Need(witch != null ? Skin(witch.transform, "Bubble") : null, "마녀 모델의 Bubble");
        var lordBodySource = Need(lordModel != null ? Skin(lordModel.transform, "Char_Gusto") : null, "Char_Gusto.fbx의 Char_Gusto");
        var lordBubbleSource = Need(lordModel != null ? Skin(lordModel.transform, "Bubble") : null, "Char_Gusto.fbx의 Bubble");
        Dictionary<string, Transform> bones = witch != null ? BonesOf(witch.transform) : null;
        if (bones != null && lordBodySource != null && lordBubbleSource != null && witchBody != null)
        {
            foreach (string bone in lordBodySource.bones.Concat(lordBubbleSource.bones).Select(bone => bone.name).Distinct())
                Need(bones.TryGetValue(bone, out Transform found) ? found : null, "마녀의 뼈 " + bone);
            foreach (string bone in Misplaced(witchBody, lordBodySource))
                missing.Add($"뼈 {bone}의 자리가 마녀와 구스토에서 다릅니다");
        }
        if (missing.Count > 0)
        {
            Debug.LogError("[성의 연회장] 찾지 못한 것이 있어 아무것도 바꾸지 않았습니다:\n- " + string.Join("\n- ", missing));
            return;
        }

        var paints = new Dictionary<string, Material>
        {
            ["M_Castle_Wall"] = Paint("M_Castle_Wall", wall, color),
            ["M_Castle_Trim"] = Paint("M_Castle_Trim", trim, color),
            ["M_Castle_Chair"] = Paint("M_Castle_Chair", trim, color, paint => paint.SetFloat("_OutlineWidth", 1.6f)),
            ["M_Castle_Glow"] = Paint("M_Castle_Glow", wall, color, paint =>   // 창밖과 촛불은 그늘지지 않는다
            {
                paint.SetColor("_ShadeColor", Color.white);
                paint.SetFloat("_ShadowStrength", 0f);
            })
        };

        var castle = Field<GameObject>(place, "castle");
        if (castle == null)
        {
            castle = new GameObject("Castle");
            Undo.RegisterCreatedObjectUndo(castle, UndoName);
            castle.SetActive(false);   // StagePlace가 성일 때만 켠다
        }
        GameObject hall = Put(castle.transform, "Hall", hallModel, HallSpot, 0f, HallSize);
        GameObject chair = Put(castle.transform, "LordChair", chairModel, ChairSpot, ChairTurn, 1f);
        // 기둥까지 그림자를 드리우면 벽에 시안에 없는 그늘이 진다
        var unpainted = new HashSet<string>();
        foreach (Renderer part in hall.GetComponentsInChildren<Renderer>(true))
            Dress(part, paints, part.name.Contains("Candle"), unpainted);
        foreach (Renderer part in chair.GetComponentsInChildren<Renderer>(true))
            Dress(part, paints, true, unpainted);

        var boards = hall.GetComponent<RoomBoards>();
        if (boards == null)
        {
            boards = Undo.AddComponent<RoomBoards>(hall);
            EditorUtility.CopySerialized(room, boards);   // 무너지는 빠르기와 먼지는 목조 방과 같다
            using var edit = new SerializedObject(boards);
            edit.FindProperty("landChipCount").intValue = 0;   // 돌에서 나뭇조각이 튀지 않게
            edit.ApplyModifiedProperties();
        }

        LordBody lord = SeatLord(witch.transform);
        SkinnedMeshRenderer lordBody = Wear(lord.transform, lordBodySource, witchBody, bones, lordSkin, lordFace);
        Wear(lord.transform, lordBubbleSource, witchBubble, bones, bubble, bubbleShine);
        Link(lord, faces);
        Link(lord, ("body", lordBody));
        using (var edit = new SerializedObject(lord))
        {
            SerializedProperty parts = edit.FindProperty("witchParts");
            parts.arraySize = 2;
            parts.GetArrayElementAtIndex(0).objectReferenceValue = witchBody;
            parts.GetArrayElementAtIndex(1).objectReferenceValue = witchBubble;
            edit.ApplyModifiedProperties();
        }

        Link(place, ("castle", castle), ("hall", boards));
        Link(view, ("lord", lord));
        EditorSceneManager.MarkSceneDirty(place.gameObject.scene);
        if (unpainted.Count > 0)
            Debug.LogWarning("[성의 연회장] 재질을 잇지 못한 이름: " + string.Join(", ", unpainted));
        Debug.Log($"[성의 연회장] 씬에 넣었습니다(방 {hall.transform.childCount}조각). 씬을 저장하세요.");
    }

    private static T Field<T>(Object owner, string field) where T : Object
    {
        using var read = new SerializedObject(owner);
        return read.FindProperty(field).objectReferenceValue as T;
    }

    // 없을 때만 만든다. 색 그림은 늘 다시 잇는다
    private static Material Paint(string name, Material source, Texture2D color, System.Action<Material> adjust = null)
    {
        string path = $"{Art}{name}.mat";
        var paint = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (paint == null)
        {
            paint = new Material(source);
            adjust?.Invoke(paint);
            AssetDatabase.CreateAsset(paint, path);
        }
        paint.SetTexture("_BaseMap", color);
        EditorUtility.SetDirty(paint);
        AssetDatabase.SaveAssetIfDirty(paint);
        return paint;
    }

    private static GameObject Put(Transform parent, string name, GameObject model, Vector3 spot, float turn, float size)
    {
        Transform found = parent.Find(name);
        if (found != null)
            return found.gameObject;
        var made = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        Undo.RegisterCreatedObjectUndo(made, UndoName);
        made.name = name;
        made.transform.localPosition = spot;
        made.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        made.transform.localScale = Vector3.one * size;
        return made;
    }

    // FBX 안의 재질을 이름이 같은 우리 재질로 바꾼다. 이미 바꾼 것도 이름이 같아 그대로 맞는다
    private static void Dress(Renderer part, Dictionary<string, Material> paints, bool castsShadow, HashSet<string> unpainted)
    {
        Material[] slots = part.sharedMaterials;
        for (int i = 0; i < slots.Length; i++)
        {
            string name = slots[i] != null ? slots[i].name : "(빈 칸)";
            if (paints.TryGetValue(name, out Material paint))
                slots[i] = paint;
            else
                unpainted.Add($"{part.name}의 {name}");
        }
        Undo.RecordObject(part, UndoName);
        part.sharedMaterials = slots;
        part.shadowCastingMode = castsShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        PrefabUtility.RecordPrefabInstancePropertyModifications(part);
    }

    private static LordBody SeatLord(Transform witch)
    {
        var lord = witch.GetComponentInChildren<LordBody>(true);
        if (lord != null)
            return lord;
        var made = new GameObject("Gusto");
        Undo.RegisterCreatedObjectUndo(made, UndoName);
        made.transform.SetParent(witch, false);
        made.layer = witch.gameObject.layer;
        made.SetActive(false);   // WitchView가 성일 때만 켠다
        return made.AddComponent<LordBody>();
    }

    // 구스토의 살(메시)을 마녀의 뼈에 입힌다. like: 같은 자리에 있는 마녀의 것
    private static SkinnedMeshRenderer Wear(Transform lord, SkinnedMeshRenderer source, SkinnedMeshRenderer like, Dictionary<string, Transform> bones, params Material[] paints)
    {
        Transform found = lord.Find(source.name);
        SkinnedMeshRenderer skin;
        if (found != null)
            skin = found.GetComponent<SkinnedMeshRenderer>();
        else
        {
            var made = new GameObject(source.name);
            Undo.RegisterCreatedObjectUndo(made, UndoName);
            made.transform.SetParent(lord, false);
            made.layer = like.gameObject.layer;
            skin = made.AddComponent<SkinnedMeshRenderer>();
        }
        Undo.RecordObject(skin, UndoName);
        skin.transform.localPosition = like.transform.localPosition;
        skin.transform.localRotation = like.transform.localRotation;
        skin.transform.localScale = like.transform.localScale;
        skin.sharedMesh = source.sharedMesh;
        skin.bones = source.bones.Select(bone => bones[bone.name]).ToArray();
        skin.rootBone = source.rootBone != null && bones.TryGetValue(source.rootBone.name, out Transform root) ? root : like.rootBone;
        skin.localBounds = source.localBounds;
        skin.sharedMaterials = paints;
        skin.shadowCastingMode = like.shadowCastingMode;
        skin.receiveShadows = like.receiveShadows;
        skin.quality = like.quality;
        skin.updateWhenOffscreen = like.updateWhenOffscreen;
        EditorUtility.SetDirty(skin);
        return skin;
    }

    private static SkinnedMeshRenderer Skin(Transform model, string name)
    {
        Transform part = model.Find(name);
        return part != null ? part.GetComponent<SkinnedMeshRenderer>() : null;
    }

    // 몸과 이름이 같은 뼈(Bubble)가 있어서 뼈대 아래만 본다
    private static Dictionary<string, Transform> BonesOf(Transform model)
    {
        var bones = new Dictionary<string, Transform>();
        Transform rig = model.Find("Rig_Witch");
        if (rig != null)
            foreach (Transform bone in rig.GetComponentsInChildren<Transform>(true))
                bones[bone.name] = bone;
        return bones;
    }

    // 두 몸이 함께 쓰는 뼈 가운데, 몸을 묶은 자리가 다른 것
    private static IEnumerable<string> Misplaced(SkinnedMeshRenderer witch, SkinnedMeshRenderer lord)
    {
        Matrix4x4[] witchBinds = witch.sharedMesh.bindposes, lordBinds = lord.sharedMesh.bindposes;
        var home = new Dictionary<string, Matrix4x4>();
        for (int i = 0; i < witch.bones.Length; i++)
            home[witch.bones[i].name] = witchBinds[i];
        for (int i = 0; i < lord.bones.Length; i++)
            if (home.TryGetValue(lord.bones[i].name, out Matrix4x4 bind) && Enumerable.Range(0, 16).Any(cell => Mathf.Abs(bind[cell] - lordBinds[i][cell]) > SameBone))
                yield return lord.bones[i].name;
    }
}

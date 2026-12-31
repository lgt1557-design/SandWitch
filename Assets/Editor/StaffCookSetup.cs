using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// 조리 직원(거북이) 둘의 자리를 씬 Lunch에 넣고 잇는다(메뉴 Sandwich > 조리 직원을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/직원_계획.md 조각 4)
// 둘은 마녀의 양옆에 하나씩 선다. 올라서는 발판과 샌드위치가 쌓이는 도마를 놓고, 왼쪽은 맨 왼쪽 빵 칸을 덮어 상판으로 쓴다. 바 위의 팁 항아리와 완성한 샌드위치의 자리도 비켜 놓는다. (Docs/이어하기/거북이동작_넘겨주기.md)
// 이미 있는 것은 다시 만들지 않고 연결만 고친다. 전에 이 메뉴가 놓았던 자리에 그대로 있으면 새 자리로 옮긴다. 씬에서 따로 옮긴 자리와 바꾼 크기는 그대로 두고 알려 준다. 여러 번 눌러도 결과가 같다.
public static class StaffCookSetup
{
    private const string UndoName = "조리 직원";
    private const string Art = "Assets/_Project/Art/Characters/Turtle/";
    private const string FacePath = "Assets/_Project/Art/UI/Staff/Staff_Turtle_0.png";
    private const string BodyName = "Staff_Turtle";
    private const float BodyScale = 1.5f;   // TODO(임시): 서빙 토끼(Staff_Hare)와 같은 배율

    private const string ShopArt = "Assets/_Project/Art/Env/Shop/";
    private const string StoolPath = ShopArt + "Prop_CookStool.fbx", StoolPicturePath = ShopArt + "T_Shop_CookStool_Color.png";
    private const string StoolPaintPath = ShopArt + "Materials/M_Shop_CookStool.mat", SourcePaintPath = ShopArt + "Materials/M_Shop_MeatPrep.mat";   // 빛과 외곽선은 손질대와 같다
    private const string StoolName = "CookStool";

    private const string BarName = "Prop_CounterBar", LoafName = "Bread_0";   // Bread_0은 화면에서 맨 왼쪽 빵 칸의 빵
    private const string LookPath = "Assets/_Project/Data/SandwichLook.asset", RecipePath = "Assets/Recipe/HamSandWich.asset";
    private const string BoardPaintPath = ShopArt + "Materials/M_Shop_CookBoard.mat", BlockPaintPath = ShopArt + "Materials/M_Shop_CookBlock.mat";
    private static readonly Color BoardColor = new Color32(0xE8, 0xCD, 0x97, 255), BlockColor = new Color32(0xD2, 0xAE, 0x72, 255);   // 바에 있는 도마와 상판의 색 (조리대바/bar2.py)

    // 손님 쪽(-z)을 보고 선다. 높이는 발판의 윗면(0.30)이다: 캐릭터가 바닥에 설 때의 0.05보다 0.25 높다
    // 오른쪽은 평평한 상판의 뒤(바의 뒤 모서리 z -16.321), 왼쪽은 빵 칸의 뒤(z -15.70)다. 둘 다 모서리에서 0.27 떨어져야 몸이 바에 닿지 않는다
    // x는 가운데의 주문서(너비 460)에 가리지 않는 곳이다. 카메라의 가운데(x -14)에서 거의 같은 거리다
    // start: 동작을 몇 초 지난 데서 시작하나. 둘이 똑같이 움직이지 않게 한다. 한 바퀴는 1.6초쯤이다
    private static readonly (string name, Vector3 at, float start, bool onBread, Vector3[] before)[] Spots =   // TODO(임시)
    {
        ("StaffCook", new Vector3(-10.15f, 0.3f, -16.05f), 0f, false, new[] { new Vector3(-10.6f, 0.05f, -14.95f), new Vector3(-10.6f, 0.05f, -15.7f), new Vector3(-11f, 0.3f, -16.05f) }),
        ("StaffCook_2", new Vector3(-17.61f, 0.3f, -15.43f), 0.6f, true, new[] { new Vector3(-9.1f, 0.05f, -14.95f), new Vector3(-9.1f, 0.05f, -15.7f), new Vector3(-9.6f, 0.3f, -16.05f) }),
    };

    // 거북이의 발에서 잰 도마와, 빵 칸을 덮는 상판의 가운데와 크기. 앞이 +z. 상판의 윗면은 바와 같은 1.137, 도마의 윗면은 1.18
    private static readonly Vector3 BoardAt = new Vector3(0f, 0.8575f, 0.73f), BoardSize = new Vector3(0.82f, 0.045f, 0.36f);         // TODO(임시)
    private static readonly Vector3 BlockAt = new Vector3(0.02f, 0.6185f, 0.7425f), BlockSize = new Vector3(1.02f, 0.437f, 0.945f);
    private const float StackScale = 1.12f;   // 쟁반 위의 샌드위치와 같은 크기 (SandwichTraySetup)

    // 팁 항아리와, 완성한 샌드위치를 놓는 기준점과 거기서 각 자리까지. 마녀와 오른쪽 거북이 사이에 바를 가로질러 놓는다
    private static readonly Vector3 JarAt = new Vector3(-9.5f, 1.14f, -16.8f), TopAt = new Vector3(-11.95f, 1.15f, -16.67f);   // TODO(임시)
    private static readonly Vector3[] JarBefore = { new Vector3(-9.5f, 1.14f, -16.66f), new Vector3(-10.3f, 1.14f, -16.8f) };
    private static readonly Vector3[] TopBefore = { new Vector3(-11.75f, 1.15f, -16.67f), new Vector3(-11.95f, 1.15f, -16.86f) };
    private static readonly Vector3[] TraySpots = { Vector3.zero, new Vector3(0.45f, 0f, 0f), new Vector3(0.9f, 0f, 0f) };     // TODO(임시)

    [MenuItem("Sandwich/조리 직원을 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var day = Object.FindFirstObjectByType<ShopDay>();
        var counter = Object.FindFirstObjectByType<CounterSpot>();
        var shadows = Object.FindFirstObjectByType<FootShadowsView>(FindObjectsInactive.Include);
        var hiring = Object.FindFirstObjectByType<HiringBoardView>(FindObjectsInactive.Include);
        var signs = Object.FindFirstObjectByType<GuestSignView>(FindObjectsInactive.Include);
        var jar = Object.FindFirstObjectByType<TipJarView>(FindObjectsInactive.Include);
        var sandwiches = Object.FindFirstObjectByType<SandwichesView>(FindObjectsInactive.Include);
        if (run == null || day == null || counter == null || shadows == null || hiring == null || signs == null || jar == null || sandwiches == null)
        {
            Debug.LogError("[조리 직원] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        Transform shop = counter.transform.parent, loaf = shop.Find($"{BarName}/{LoafName}");
        if (loaf == null)
        {
            Debug.LogError($"[조리 직원] 바에서 맨 왼쪽 빵을 찾지 못했습니다: {shop.name}/{BarName}/{LoafName}");
            return;
        }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Char_Turtle.fbx");
        var moves = AssetDatabase.LoadAssetAtPath<AnimatorController>(Art + "TurtleSitting.controller");
        var face = AssetDatabase.LoadAssetAtPath<Sprite>(FacePath);
        var stool = AssetDatabase.LoadAssetAtPath<GameObject>(StoolPath);
        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(StoolPicturePath);
        var source = AssetDatabase.LoadAssetAtPath<Material>(SourcePaintPath);
        var look = AssetDatabase.LoadAssetAtPath<SandwichLook>(LookPath);
        var recipe = AssetDatabase.LoadAssetAtPath<SandwichRecipe>(RecipePath);
        if (model == null || moves == null || face == null || stool == null || picture == null || source == null || look == null || recipe == null)   // 반만 넣은 씬을 남기지 않는다
        {
            Debug.LogError($"[조리 직원] 거북이 모형, 동작, 얼굴, 발판, 재질, 샌드위치 가운데 없는 것이 있습니다: {Art}, {FacePath}, {StoolPath}, {StoolPicturePath}, {SourcePaintPath}, {LookPath}, {RecipePath}");
            return;
        }
        if (!HasMove(moves, "Cook") || !HasMove(moves, "CookRest"))
        {
            Debug.LogError($"[조리 직원] {moves.name}의 Cook이나 CookRest에 동작이 이어져 있지 않습니다. Char_Turtle.fbx에 두 동작이 보이는지 봐 주세요.");
            return;
        }
        Material paint = PaintOf(StoolPaintPath, source, picture, Color.white);
        Material boardPaint = PaintOf(BoardPaintPath, source, null, BoardColor), blockPaint = PaintOf(BlockPaintPath, source, null, BlockColor);
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        using var from = new SerializedObject(day);
        Object rules = from.FindProperty("staffRules").objectReferenceValue;
        var cooks = new Object[Spots.Length];
        for (int i = 0; i < Spots.Length; i++)
        {
            StaffCook cook = Place(shop, Spots[i].name, Spots[i].at, Spots[i].before, model, moves);
            Transform spot = cook.transform;
            GameObject step = PlaceStool(spot, stool, paint);
            GameObject board = PlaceBox(spot, "CookBoard", BoardAt, BoardSize, boardPaint);
            Object[] gear = { step, board }, putAway = { };
            if (Spots[i].onBread)
            {
                gear = new Object[] { step, board, PlaceBox(spot, "CookBlock", BlockAt, BlockSize, blockPaint) };
                putAway = new Object[] { loaf.gameObject };
            }
            Link(cook, ("run", run), ("rules", rules), ("board", PlaceTop(spot)));
            LinkAll(cook, "gear", gear);
            LinkAll(cook, "putAway", putAway);
            using (var edit = new SerializedObject(cook))
            {
                edit.FindProperty("startSeconds").floatValue = Spots[i].start;
                edit.ApplyModifiedProperties();
            }
            if (!spot.TryGetComponent(out StaffStackView stack))
                stack = Undo.AddComponent<StaffStackView>(spot.gameObject);
            Link(stack, ("cook", cook), ("look", look), ("recipe", recipe));
            cooks[i] = cook;
        }
        LinkAll(day, "cooks", cooks);
        LinkAll(shadows, "cooks", cooks);
        LinkAll(signs, "cooks", cooks);
        Object[] faces = AllOf(hiring, "cookFaces");
        if (faces.Length == 0)   // 등딱지의 색마다 얼굴을 넣은 뒤에는 건드리지 않는다
            LinkAll(hiring, "cookFaces", faces = new Object[] { face });
        LinkAll(signs, "cookFaces", faces);   // 손님의 표시도 채용창과 같은 얼굴

        Move(jar.transform, JarAt, jar.transform.rotation, JarBefore);
        LinkAll(sandwiches, "cooks", cooks);
        using (var edit = new SerializedObject(sandwiches))
        {
            Move((Transform)edit.FindProperty("counterTop").objectReferenceValue, TopAt, Quaternion.Euler(0f, 90f, 0f), TopBefore);
            SerializedProperty trays = edit.FindProperty("counterSpots");
            trays.arraySize = TraySpots.Length;
            for (int i = 0; i < TraySpots.Length; i++)
                trays.GetArrayElementAtIndex(i).vector3Value = TraySpots[i];
            edit.ApplyModifiedProperties();
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[조리 직원] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static bool HasMove(AnimatorController moves, string name) =>
        moves.layers[0].stateMachine.states.Any(each => each.state.name == name && each.state.motion != null);

    // 전에 놓았던 자리에 그대로 있을 때만 옮긴다
    private static void Move(Transform thing, Vector3 to, Quaternion facing, Vector3[] before)
    {
        if (Vector3.Distance(thing.position, to) < 0.01f)
            return;
        if (!before.Any(old => Vector3.Distance(thing.position, old) < 0.01f))
        {
            Debug.LogWarning($"[조리 직원] {thing.name}은(는) 씬에서 따로 옮긴 자리 {thing.position}에 그대로 두었습니다. 정한 자리는 {to}입니다.", thing);
            return;
        }
        Undo.RecordObject(thing, UndoName);
        thing.SetPositionAndRotation(to, facing);
    }

    // 그림이 없으면 한 가지 색이다
    private static Material PaintOf(string path, Material source, Texture2D picture, Color color)
    {
        var paint = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (paint == null)
            AssetDatabase.CreateAsset(paint = new Material(source), path);
        paint.SetTexture("_BaseMap", picture);
        paint.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(paint);
        AssetDatabase.SaveAssetIfDirty(paint);
        return paint;
    }

    // 발판은 바닥에 놓이고(원점이 바닥 가운데) 모형의 앞이 바 쪽(-z)이다
    private static GameObject PlaceStool(Transform spot, GameObject model, Material paint)
    {
        Transform stool = spot.Find(StoolName);
        if (stool == null)
        {
            stool = ((GameObject)PrefabUtility.InstantiatePrefab(model, spot)).transform;
            Undo.RegisterCreatedObjectUndo(stool.gameObject, UndoName);
            stool.name = StoolName;
            stool.SetPositionAndRotation(new Vector3(spot.position.x, 0f, spot.position.z), model.transform.rotation);
            stool.gameObject.SetActive(false);   // 거북이와 함께 StaffCook이 켠다
        }
        foreach (MeshRenderer part in stool.GetComponentsInChildren<MeshRenderer>(true))
        {
            Undo.RecordObject(part, UndoName);
            part.sharedMaterial = paint;
            PrefabUtility.RecordPrefabInstancePropertyModifications(part);
        }
        return stool.gameObject;
    }

    // 판 하나. 충돌체는 없다. 자리와 크기는 누를 때마다 위의 숫자로 맞춘다
    private static GameObject PlaceBox(Transform spot, string name, Vector3 at, Vector3 size, Material paint)
    {
        Transform box = spot.Find(name);
        if (box == null)
        {
            box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            Undo.RegisterCreatedObjectUndo(box.gameObject, UndoName);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.name = name;
            box.SetParent(spot, false);
            box.gameObject.SetActive(false);   // 거북이와 함께 StaffCook이 켠다
        }
        Undo.RecordObject(box, UndoName);
        box.localPosition = at;
        box.localScale = size;
        var part = box.GetComponent<MeshRenderer>();
        Undo.RecordObject(part, UndoName);
        part.sharedMaterial = paint;
        return box.gameObject;
    }

    // 도마의 윗면. 샌드위치의 앞(+z)이 손님 쪽, 곧 카메라 쪽이다
    private static Transform PlaceTop(Transform spot)
    {
        const string name = "CookBoardTop";
        Transform top = spot.Find(name);
        if (top == null)
        {
            top = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(top.gameObject, UndoName);
            top.SetParent(spot, false);
        }
        Undo.RecordObject(top, UndoName);
        top.localPosition = BoardAt + Vector3.up * (BoardSize.y / 2f);
        top.localScale = Vector3.one * StackScale;
        return top;
    }

    private static StaffCook Place(Transform shop, string name, Vector3 at, Vector3[] before, GameObject model, AnimatorController moves)
    {
        Transform spot = shop.Find(name);
        if (spot == null)
        {
            spot = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(spot.gameObject, UndoName);
            spot.SetParent(shop, false);
            spot.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f));
        }
        Move(spot, at, spot.rotation, before);
        if (!spot.TryGetComponent(out StaffCook cook))
            cook = Undo.AddComponent<StaffCook>(spot.gameObject);

        Transform body = spot.Find(BodyName);
        if (body == null)
        {
            body = ((GameObject)PrefabUtility.InstantiatePrefab(model, spot)).transform;
            Undo.RegisterCreatedObjectUndo(body.gameObject, UndoName);
            body.name = BodyName;
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
            body.localScale = Vector3.one * BodyScale;
            body.gameObject.SetActive(false);   // 일하는 직원이 있을 때만 ShopDay가 켠다
        }
        if (!body.TryGetComponent(out Animator animator))
            animator = Undo.AddComponent<Animator>(body.gameObject);
        Undo.RecordObject(animator, UndoName);
        animator.runtimeAnimatorController = moves;
        animator.applyRootMotion = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

        Link(cook, ("body", animator));
        return cook;
    }

    private static void Link(Object target, params (string field, Object value)[] links)
    {
        using var edit = new SerializedObject(target);
        foreach ((string field, Object value) in links)
            edit.FindProperty(field).objectReferenceValue = value;
        edit.ApplyModifiedProperties();
    }

    private static Object[] AllOf(Object target, string field)
    {
        using var read = new SerializedObject(target);
        SerializedProperty list = read.FindProperty(field);
        return Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
    }

    private static void LinkAll(Object target, string field, params Object[] values)
    {
        using var edit = new SerializedObject(target);
        SerializedProperty list = edit.FindProperty(field);
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        edit.ApplyModifiedProperties();
    }
}

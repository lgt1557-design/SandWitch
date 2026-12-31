using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// 조리 직원(거북이) 둘의 자리를 씬 Lunch에 넣고 잇는다(메뉴 Sandwich > 조리 직원을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/직원_계획.md 조각 4)
// 거북이가 올라서는 발판을 놓고, 거북이의 손이 닿지 않게 바 위의 팁 항아리와 완성한 샌드위치의 자리도 비켜 놓는다. (자리의 값은 Docs/이어하기/거북이동작_넘겨주기.md의 "가")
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

    // 바 안쪽, 주인공이 서는 자리의 오른쪽. 손님 쪽(-z)을 본다. 높이는 발판의 윗면(0.30)이다: 캐릭터가 바닥에 설 때의 0.05보다 0.25 높다. 몸이 바에 닿지 않는 한계는 z -16.063
    // start: 동작을 몇 초 지난 데서 시작하나. 둘이 똑같이 움직이지 않게 한다. 한 바퀴는 1.6초쯤이다
    private static readonly (string name, Vector3 at, float start, Vector3[] before)[] Spots =   // TODO(임시)
    {
        ("StaffCook", new Vector3(-11f, 0.3f, -16.05f), 0f, new[] { new Vector3(-10.6f, 0.05f, -14.95f), new Vector3(-10.6f, 0.05f, -15.7f) }),
        ("StaffCook_2", new Vector3(-9.6f, 0.3f, -16.05f), 0.6f, new[] { new Vector3(-9.1f, 0.05f, -14.95f), new Vector3(-9.1f, 0.05f, -15.7f) }),
    };

    // 팁 항아리와, 완성한 샌드위치를 놓는 기준점(거기서 각 자리까지는 SandwichesView의 counterSpots). 쟁반은 바를 따라 눕는다
    private static readonly Vector3 JarBefore = new Vector3(-9.5f, 1.14f, -16.66f), JarAt = new Vector3(-10.3f, 1.14f, -16.8f);     // TODO(임시)
    private static readonly Vector3 TopBefore = new Vector3(-11.75f, 1.15f, -16.67f), TopAt = new Vector3(-11.95f, 1.15f, -16.86f);   // TODO(임시)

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
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Char_Turtle.fbx");
        var moves = AssetDatabase.LoadAssetAtPath<AnimatorController>(Art + "TurtleSitting.controller");
        var face = AssetDatabase.LoadAssetAtPath<Sprite>(FacePath);
        var stool = AssetDatabase.LoadAssetAtPath<GameObject>(StoolPath);
        var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(StoolPicturePath);
        var source = AssetDatabase.LoadAssetAtPath<Material>(SourcePaintPath);
        if (model == null || moves == null || face == null || stool == null || picture == null || source == null)   // 반만 넣은 씬을 남기지 않는다
        {
            Debug.LogError($"[조리 직원] 거북이 모형, 동작, 얼굴, 발판, 재질 가운데 없는 것이 있습니다: {Art}, {FacePath}, {StoolPath}, {StoolPicturePath}, {SourcePaintPath}");
            return;
        }
        if (!HasMove(moves, "Cook") || !HasMove(moves, "CookRest"))
        {
            Debug.LogError($"[조리 직원] {moves.name}의 Cook이나 CookRest에 동작이 이어져 있지 않습니다. Char_Turtle.fbx에 두 동작이 보이는지 봐 주세요.");
            return;
        }
        Material paint = PaintOf(picture, source);
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        using var from = new SerializedObject(day);
        Object rules = from.FindProperty("staffRules").objectReferenceValue;
        Object[] cooks = Spots.Select(spot => (Object)Place(counter.transform.parent, spot, model, moves, stool, paint, run, rules)).ToArray();
        LinkAll(day, "cooks", cooks);
        LinkAll(shadows, "cooks", cooks);
        LinkAll(signs, "cooks", cooks);
        Object[] faces = AllOf(hiring, "cookFaces");
        if (faces.Length == 0)   // 등딱지의 색마다 얼굴을 넣은 뒤에는 건드리지 않는다
            LinkAll(hiring, "cookFaces", faces = new Object[] { face });
        LinkAll(signs, "cookFaces", faces);   // 손님의 표시도 채용창과 같은 얼굴

        Move(jar.transform, JarAt, jar.transform.rotation, JarBefore);
        using (var read = new SerializedObject(sandwiches))
            Move((Transform)read.FindProperty("counterTop").objectReferenceValue, TopAt, Quaternion.identity, TopBefore);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[조리 직원] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static bool HasMove(AnimatorController moves, string name) =>
        moves.layers[0].stateMachine.states.Any(each => each.state.name == name && each.state.motion != null);

    // 전에 놓았던 자리에 그대로 있을 때만 옮긴다
    private static void Move(Transform thing, Vector3 to, Quaternion facing, params Vector3[] before)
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

    private static Material PaintOf(Texture2D picture, Material source)
    {
        var paint = AssetDatabase.LoadAssetAtPath<Material>(StoolPaintPath);
        if (paint == null)
            AssetDatabase.CreateAsset(paint = new Material(source), StoolPaintPath);
        paint.SetTexture("_BaseMap", picture);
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

    private static StaffCook Place(Transform shop, (string name, Vector3 at, float start, Vector3[] before) place, GameObject model, AnimatorController moves, GameObject stool, Material paint, LunchRun run, Object rules)
    {
        Transform spot = shop.Find(place.name);
        if (spot == null)
        {
            spot = new GameObject(place.name).transform;
            Undo.RegisterCreatedObjectUndo(spot.gameObject, UndoName);
            spot.SetParent(shop, false);
            spot.SetPositionAndRotation(place.at, Quaternion.Euler(0f, 180f, 0f));
        }
        Move(spot, place.at, spot.rotation, place.before);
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

        using var edit = new SerializedObject(cook);
        edit.FindProperty("run").objectReferenceValue = run;
        edit.FindProperty("rules").objectReferenceValue = rules;
        edit.FindProperty("body").objectReferenceValue = animator;
        edit.FindProperty("stool").objectReferenceValue = PlaceStool(spot, stool, paint);
        edit.FindProperty("startSeconds").floatValue = place.start;
        edit.ApplyModifiedProperties();
        return cook;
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

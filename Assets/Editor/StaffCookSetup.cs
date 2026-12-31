using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// 조리 직원(거북이) 둘의 자리를 씬 Lunch에 넣고 잇는다(메뉴 Sandwich > 조리 직원을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/직원_계획.md 조각 4)
// 이미 있는 자리는 다시 만들지 않고 연결만 고친다. 씬에서 옮긴 자리와 바꾼 크기는 그대로 둔다. 여러 번 눌러도 결과가 같다.
public static class StaffCookSetup
{
    private const string UndoName = "조리 직원";
    private const string Art = "Assets/_Project/Art/Characters/Turtle/";
    private const string FacePath = "Assets/_Project/Art/UI/Staff/Staff_Turtle_0.png";
    private const string BodyName = "Staff_Turtle";
    private const float BodyScale = 1.5f;   // TODO(임시): 서빙 토끼(Staff_Hare)와 같은 배율

    // 바 안쪽, 주인공이 서는 자리의 오른쪽. 손님 쪽(-z)을 본다. 자리는 Docs/UI/가게확장_시안.html과 같다
    private static readonly (string name, Vector3 at)[] Spots =   // TODO(임시)
    {
        ("StaffCook", new Vector3(-10.6f, 0.05f, -14.95f)), ("StaffCook_2", new Vector3(-9.1f, 0.05f, -14.95f)),
    };

    [MenuItem("Sandwich/조리 직원을 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var day = Object.FindFirstObjectByType<ShopDay>();
        var counter = Object.FindFirstObjectByType<CounterSpot>();
        var shadows = Object.FindFirstObjectByType<FootShadowsView>(FindObjectsInactive.Include);
        var hiring = Object.FindFirstObjectByType<HiringBoardView>(FindObjectsInactive.Include);
        if (run == null || day == null || counter == null || shadows == null || hiring == null)
        {
            Debug.LogError("[조리 직원] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Char_Turtle.fbx");
        var moves = AssetDatabase.LoadAssetAtPath<AnimatorController>(Art + "TurtleSitting.controller");
        var face = AssetDatabase.LoadAssetAtPath<Sprite>(FacePath);
        if (model == null || moves == null || face == null)   // 반만 넣은 씬을 남기지 않는다
        {
            Debug.LogError($"[조리 직원] 거북이 모형, 동작, 얼굴 가운데 없는 것이 있습니다: {Art}, {FacePath}");
            return;
        }
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(UndoName);
        int group = Undo.GetCurrentGroup();

        using var from = new SerializedObject(day);
        Object rules = from.FindProperty("staffRules").objectReferenceValue;
        Object[] cooks = Spots.Select(spot => (Object)Place(counter.transform.parent, spot.name, spot.at, model, moves, run, rules)).ToArray();
        LinkAll(day, "cooks", cooks);
        LinkAll(shadows, "cooks", cooks);
        using (var edit = new SerializedObject(hiring))
            if (edit.FindProperty("cookFaces").arraySize == 0)   // 등딱지의 색마다 얼굴을 넣은 뒤에는 건드리지 않는다
                LinkAll(hiring, "cookFaces", face);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[조리 직원] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static StaffCook Place(Transform shop, string name, Vector3 at, GameObject model, AnimatorController moves, LunchRun run, Object rules)
    {
        Transform spot = shop.Find(name);
        if (spot == null)
        {
            spot = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(spot.gameObject, UndoName);
            spot.SetParent(shop, false);
            spot.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f));
        }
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
        edit.ApplyModifiedProperties();
        return cook;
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

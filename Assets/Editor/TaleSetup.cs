using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 이야기 장면(TaleStage, TaleView)을 씬 Lunch에 넣고, 이야기의 표(TaleRules)를 만든다(메뉴 Sandwich > 이야기 장면을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/이어하기/이야기틀_넘겨주기.md)
// 이미 있으면 연결만 고치고, 표와 Inspector에서 바꾼 값은 그대로 둔다. 표에 없는 사람만 더한다. 여러 번 눌러도 결과가 같다.
public static class TaleSetup
{
    public const string RulesPath = "Assets/_Project/Data/Lunch/TaleRules.asset";
    private const string UndoName = "이야기 장면";
    private const string People = "Assets/_Project/Art/Characters/";

    [MenuItem("Sandwich/이야기 장면을 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Find<LunchRun>();
        var day = Find<ShopDay>();
        var guests = Find<LunchGuestsView>();
        var shadows = Find<FootShadowsView>();
        var sandwiches = Find<SandwichesView>();
        var counter = Find<CounterSpot>();
        var tripView = Find<VillageTripView>();
        // 가게의 화면은 모두 덮고, 안내(ShopGuide)와 게임을 끌지 묻는 화면에는 덮이게 그 바로 앞에 둔다
        Component above = (Component)Find<ShopGuide>() ?? Find<ShopPauseView>();
        if (run == null || day == null || guests == null || shadows == null || sandwiches == null || counter == null || tripView == null || above == null)
        {
            Debug.LogError("[이야기] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        var toby = AssetDatabase.LoadAssetAtPath<GameObject>(People + "Villagers/Villager_Beaver.prefab");   // Char_Guest_Beaver에 동작과 표정을 단 것
        var hare = AssetDatabase.LoadAssetAtPath<GameObject>(People + "Hare/Staff_Hare.prefab");
        if (toby == null || hare == null)
        {
            Debug.LogError($"[이야기] 모형을 찾지 못했습니다: 토비 {toby != null}, 토끼 {hare != null}. 씬은 바꾸지 않았습니다.");
            return;
        }
        TaleRules rules = RulesOf(("toby", toby), ("hare", hare));

        var stage = Find<TaleStage>();
        if (stage == null)
        {
            var made = new GameObject("TaleStage");
            Undo.RegisterCreatedObjectUndo(made, UndoName);
            made.transform.SetParent(shadows.transform.parent, false);
            stage = made.AddComponent<TaleStage>();
        }
        using (var way = new SerializedObject(guests))
        {
            SerializedProperty wayIn = way.FindProperty("wayIn");
            Link(stage, ("door", wayIn.GetArrayElementAtIndex(0).objectReferenceValue), ("aisle", wayIn.GetArrayElementAtIndex(wayIn.arraySize - 1).objectReferenceValue));
        }
        Link(stage, ("run", run), ("day", day), ("pause", Find<ShopPause>()), ("player", Find<PlayerMover>()), ("bed", Find<ShopBed>()), ("trip", Find<VillageTrip>()),
             ("seats", Find<GuestSeats>()), ("witchSpot", counter.transform), ("sandwich", Read(sandwiches, "prefab")), ("shadowShape", Read(shadows, "shape")));

        var view = Find<TaleView>();
        if (view == null)
        {
            var made = new GameObject("TaleView", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(made, UndoName);
            var rect = (RectTransform)made.transform;
            rect.SetParent(above.transform.parent, false);
            rect.SetSiblingIndex(above.transform.GetSiblingIndex());
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            view = made.AddComponent<TaleView>();
        }
        Link(view, ("stage", stage), ("font", Read(tripView, "font")), ("art", Read(tripView, "art")));
        Link(day, ("tales", rules));

        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[이야기] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static TaleRules RulesOf(params (string who, GameObject prefab)[] people)
    {
        var rules = AssetDatabase.LoadAssetAtPath<TaleRules>(RulesPath);
        if (rules == null)
        {
            rules = ScriptableObject.CreateInstance<TaleRules>();
            AssetDatabase.CreateAsset(rules, RulesPath);
        }
        using (var edit = new SerializedObject(rules))
        {
            SerializedProperty cast = edit.FindProperty("cast");
            foreach ((string who, GameObject prefab) in people.Where(each => rules.CastOf(each.who) == null))
            {
                SerializedProperty row = cast.GetArrayElementAtIndex(cast.arraySize++);
                row.FindPropertyRelative("who").stringValue = who;
                row.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                row.FindPropertyRelative("height").floatValue = 2.6f;     // TODO(임시): 빈 칸에는 TaleCast의 처음 값이 들어오지 않는다
                row.FindPropertyRelative("moveRate").floatValue = 1.6f;   // TODO(임시)
                row.FindPropertyRelative("portrait").objectReferenceValue = null;
                row.FindPropertyRelative("happyPortrait").objectReferenceValue = null;
            }
            edit.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssetIfDirty(rules);
        return rules;
    }

    private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    private static Object Read(Object from, string field)
    {
        using var read = new SerializedObject(from);
        return read.FindProperty(field).objectReferenceValue;
    }
}

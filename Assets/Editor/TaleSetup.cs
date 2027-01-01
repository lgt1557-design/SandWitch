using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 이야기 장면(TaleStage, TaleView)을 씬 Lunch에 넣고, 이야기의 표(TaleRules)를 만든다(메뉴 Sandwich > 이야기 장면을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/이어하기/이야기틀_넘겨주기.md)
// 이미 있으면 연결만 고치고, 표와 Inspector에서 바꾼 값은 그대로 둔다. 표에 없는 사람만 더하고, 초상화와 소리는 폴더에 있는 파일로 채운다. 여러 번 눌러도 결과가 같다.
public static class TaleSetup
{
    public const string RulesPath = "Assets/_Project/Data/Lunch/TaleRules.asset";
    private const string VillaPath = "Assets/_Project/Data/Lunch/VillaRules.asset";
    private const string UndoName = "이야기 장면";
    private const string People = "Assets/_Project/Art/Characters/";
    private const string Portraits = "Assets/_Project/Art/UI/Portraits/Tale/";   // UI_Tale_이름_표정.png. 표정은 Normal, Happy, Angry, Sad, Surprised
    private const string Sounds = "Assets/_Project/Audio/Tale/";                 // Tale_소리이름.wav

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
        var guard = AssetDatabase.LoadAssetAtPath<GameObject>(People + "Guard/Shop/ShopGuard_Captain.prefab");
        var soldier1 = AssetDatabase.LoadAssetAtPath<GameObject>(People + "Guard/Shop/ShopGuard_Soldier1.prefab");
        var soldier2 = AssetDatabase.LoadAssetAtPath<GameObject>(People + "Guard/Shop/ShopGuard_Soldier2.prefab");
        var villa = AssetDatabase.LoadAssetAtPath<VillaRules>(VillaPath);
        if (toby == null || hare == null || guard == null || soldier1 == null || soldier2 == null || villa == null)
        {
            Debug.LogError($"[이야기] 에셋을 찾지 못했습니다: 토비 {toby != null}, 토끼 {hare != null}, 경비대장 {guard != null}, 병사 {soldier1 != null && soldier2 != null}, 별장의 규칙 {villa != null}. 씬은 바꾸지 않았습니다.");
            return;
        }
        TaleRules rules = RulesOf(("morae", null), ("toby", toby), ("hare", hare), ("guard", guard), ("soldier1", soldier1), ("soldier2", soldier2));   // 모래는 플레이어라서 모형이 없다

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
        Link(day, ("tales", rules), ("villa", villa));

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
                row.FindPropertyRelative("faces").ClearArray();
            }
            for (int i = 0; i < cast.arraySize; i++)
                LinkPortraits(cast.GetArrayElementAtIndex(i));
            SerializedProperty sounds = edit.FindProperty("sounds");
            for (int i = 0; i < sounds.arraySize; i++)
            {
                SerializedProperty sound = sounds.GetArrayElementAtIndex(i);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sounds}Tale_{Capital(sound.FindPropertyRelative("name").stringValue)}.wav");
                if (clip != null)
                    sound.FindPropertyRelative("clip").objectReferenceValue = clip;
            }
            edit.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssetIfDirty(rules);
        return rules;
    }

    // 폴더에 있는 초상화를 잇는다. 없는 것은 그대로 둔다
    private static void LinkPortraits(SerializedProperty row)
    {
        string who = Capital(row.FindPropertyRelative("who").stringValue);
        if (PortraitAt(who, "Normal") is Sprite normal)
            row.FindPropertyRelative("portrait").objectReferenceValue = normal;
        List<(string mood, Sprite portrait)> made = TaleLine.Faces.Select(mood => (mood, PortraitAt(who, Capital(mood)))).Where(face => face.Item2 != null).ToList();
        if (made.Count == 0)
            return;
        SerializedProperty faces = row.FindPropertyRelative("faces");
        faces.arraySize = made.Count;
        for (int i = 0; i < made.Count; i++)
        {
            faces.GetArrayElementAtIndex(i).FindPropertyRelative("mood").stringValue = made[i].mood;
            faces.GetArrayElementAtIndex(i).FindPropertyRelative("portrait").objectReferenceValue = made[i].portrait;
        }
    }

    private static Sprite PortraitAt(string who, string face)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Portraits}UI_Tale_{who}_{face}.png");
        return sprite != null ? sprite : null;   // Unity의 가짜 null을 진짜 null로 바꿔야 is로 거를 수 있다
    }

    private static string Capital(string word) => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word.Substring(1);

    private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    private static Object Read(Object from, string field)
    {
        using var read = new SerializedObject(from);
        return read.FindProperty(field).objectReferenceValue;
    }
}

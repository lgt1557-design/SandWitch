using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;
using Object = UnityEngine.Object;

// 강도단 먹이기(BanditRun, BanditCrew, BanditView, 주문서의 벌레)를 씬 Lunch에 넣는 메뉴, 시험 메뉴, 검사. 게임 중에는 쓰이지 않는다. (Docs/이어하기/강도단_넘겨주기.md)
// 이미 있으면 연결만 고치고, 옮긴 자리와 Inspector에서 바꾼 값은 그대로 둔다. 여러 번 눌러도 결과가 같다.
public static class BanditSetup
{
    private const string RulesPath = "Assets/_Project/Data/Lunch/BanditRules.asset";
    private const string Guests = "Assets/_Project/Art/Characters/Guests/Guest_";
    private const string Bugs = "Assets/_Project/Art/UI/Bugs/UI_";
    private const string UndoName = "강도단";
    private const string BeginMenu = "Sandwich/강도단: 바로 먹이기 (시험)", WinMenu = "Sandwich/강도단: 이번 판 이기기 (시험)", LoseMenu = "Sandwich/강도단: 이번 판 지기 (시험)", CheckMenu = "Sandwich/강도단 검사";

    // TODO(임시): 손님 모형과 자리. 강도의 모형과 상이 생기면 바꾼다
    private const string BossLook = "OldMan";
    private static readonly string[] MinionLooks = { "Mole", "Mole_Coat", "Mole_Miner" };
    private const float BossHeight = 2.6f, MinionHeight = 2.6f;
    // 가운데(화면의 614~1306픽셀)는 조리대와 주문서가 덮으므로 양옆에 둘씩 앉는다. 첫째 줄 탁자의 바 쪽이다
    private static readonly float[] SeatX = { -18.87f, -17.1f, -10.9f, -9.13f }, BackX = { -19.4f, -17.95f, -11.6f, -10f, -8.7f };
    private const float SeatZ = -18.6f, BackZ = -17.5f, FloorY = 0.05f;

    [MenuItem("Sandwich/강도단을 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Find<LunchRun>();
        var stage = Find<TaleStage>();
        var screen = Find<TaleView>();
        var ticket = Find<TicketView>();
        var camera = Find<AreaCamera>();
        var controller = Find<MakingController>();
        var typing = Find<TypingInput>();
        if (run == null || stage == null || screen == null || ticket == null || camera == null || controller == null || typing == null)
        {
            Debug.LogError("[강도단] Lunch 씬을 먼저 열어 주세요. 이야기 장면(Sandwich > 이야기 장면을 씬에 넣기)이 있어야 합니다.");
            return;
        }
        GameObject boss = Look(BossLook);
        GameObject[] minions = MinionLooks.Select(Look).ToArray();
        Texture2D[] sheets = new[] { "Ladybug", "Butterfly", "Beetle", "Wind" }.Select(each => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Bugs}{each}_Sheet.png")).ToArray();
        if (boss == null || minions.Contains(null) || sheets.Contains(null))
        {
            Debug.LogError("[강도단] 손님의 모형이나 벌레 그림을 찾지 못했습니다. 씬은 바꾸지 않았습니다.");
            return;
        }

        var bandits = Find<BanditRun>();
        if (bandits == null)
        {
            var made = new GameObject("Bandits");
            Undo.RegisterCreatedObjectUndo(made, UndoName);
            made.transform.SetParent(stage.transform.parent, false);
            bandits = made.AddComponent<BanditRun>();
        }
        Link(bandits, ("rules", Rules()), ("run", run), ("controller", controller), ("typingInput", typing), ("areaCamera", camera));
        Link(stage, ("bandits", bandits));

        var crew = bandits.GetComponent<BanditCrew>();
        if (crew == null)
        {
            crew = Undo.AddComponent<BanditCrew>(bandits.gameObject);
            using var looks = new SerializedObject(crew);
            Fill(looks.FindProperty("boss"), "boss", boss, BossHeight);
            SerializedProperty list = looks.FindProperty("minions");
            list.arraySize = minions.Length;
            for (int i = 0; i < minions.Length; i++)
                Fill(list.GetArrayElementAtIndex(i), "minion", minions[i], MinionHeight);
            looks.ApplyModifiedProperties();
        }
        Link(crew, ("run", bandits));
        LinkAll(crew, "seats", SeatX.Select((x, i) => Spot(bandits.transform, $"Seat_{i}", new Vector3(x, FloorY, SeatZ))).ToArray());
        LinkAll(crew, "back", BackX.Select((x, i) => Spot(bandits.transform, $"Back_{i}", new Vector3(x, FloorY, BackZ))).ToArray());

        var view = Find<BanditView>();
        if (view == null)
        {
            view = Layer<BanditView>("BanditView", screen.transform.parent);
            view.transform.SetSiblingIndex(screen.transform.GetSiblingIndex());   // 이야기의 검은 화면에는 덮인다
        }
        Link(view, ("run", bandits), ("crew", crew), ("view", camera.GetComponent<Camera>()), ("font", Read(screen, "font")), ("art", Read(screen, "art")));

        var bugs = Find<TicketBugView>();
        if (bugs == null)
        {
            bugs = Layer<TicketBugView>("TicketBugView", ticket.transform.parent);
            bugs.transform.SetSiblingIndex(ticket.transform.GetSiblingIndex() + 1);   // 주문서와 함께 내려오고, 그 위에 앉는다
        }
        Link(bugs, ("bandits", bandits), ("ticket", ticket), ("windSheet", sheets[3]));
        using (var looks = new SerializedObject(bugs))
        {
            for (int i = 0; i < 3; i++)
                looks.FindProperty("looks").GetArrayElementAtIndex(i).FindPropertyRelative("sheet").objectReferenceValue = sheets[i];
            looks.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[강도단] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static BanditRules Rules()
    {
        var rules = AssetDatabase.LoadAssetAtPath<BanditRules>(RulesPath);
        if (rules != null)
            return rules;
        rules = ScriptableObject.CreateInstance<BanditRules>();
        AssetDatabase.CreateAsset(rules, RulesPath);
        return rules;
    }

    private static GameObject Look(string guest) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Guests}{guest}.prefab");

    private static void Fill(SerializedProperty cast, string who, GameObject prefab, float height)
    {
        cast.FindPropertyRelative("who").stringValue = who;
        cast.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        cast.FindPropertyRelative("height").floatValue = height;
        cast.FindPropertyRelative("moveRate").floatValue = 1.6f;   // 빈 칸에는 TaleCast의 처음 값이 들어오지 않는다
    }

    // 이미 있는 자리는 옮기지 않는다. 얼굴이 보이게 카메라 쪽을 본다
    private static Transform Spot(Transform parent, string spotName, Vector3 at)
    {
        Transform spot = parent.Find(spotName);
        if (spot != null)
            return spot;
        spot = new GameObject(spotName).transform;
        Undo.RegisterCreatedObjectUndo(spot.gameObject, UndoName);
        spot.SetParent(parent, false);
        spot.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f));
        return spot;
    }

    private static void LinkAll(Object target, string field, Transform[] spots)
    {
        using var edit = new SerializedObject(target);
        SerializedProperty list = edit.FindProperty(field);
        list.arraySize = spots.Length;
        for (int i = 0; i < spots.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
        edit.ApplyModifiedProperties();
    }

    // 부모를 가득 채우는 화면 한 겹
    private static T Layer<T>(string layerName, Transform parent) where T : Component
    {
        var made = new GameObject(layerName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(made, UndoName);
        var rect = (RectTransform)made.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return made.AddComponent<T>();
    }

    private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    private static Object Read(Object from, string field)
    {
        using var read = new SerializedObject(from);
        return read.FindProperty(field).objectReferenceValue;
    }

    // ---------- 시험 ----------

    // 이야기 없이 바로 먹인다. 끝나면 하던 아침이나 저녁으로 돌아간다. 저장에는 아무것도 남지 않는다
    [MenuItem(BeginMenu)]
    private static void Begin()
    {
        var bandits = Find<BanditRun>();
        var run = Find<LunchRun>();
        var counter = Find<CounterSpot>();
        var player = Find<PlayerMover>();
        var stage = Find<TaleStage>();
        if (bandits == null || run == null || !(run.IsPreparing || run.IsEvening) || stage.IsPlaying)
        {
            Debug.LogWarning("[강도단] Lunch 씬에서, 문을 열기 전이나 영업을 마친 뒤에만 시작할 수 있습니다.");
            return;
        }
        run.StartTale();
        player.StandAt(counter.transform);
        bandits.Begin();
        EditorApplication.update += Watch;

        void Watch()
        {
            if (EditorApplication.isPlaying && bandits != null && bandits.IsPlaying)
                return;
            EditorApplication.update -= Watch;
            if (EditorApplication.isPlaying && run != null)
                run.EndTale();
        }
    }

    [MenuItem(WinMenu)]
    private static void Win() => End(FeastResult.Won);

    [MenuItem(LoseMenu)]
    private static void Lose() => End(FeastResult.Starved);

    private static void End(FeastResult result)
    {
        var bandits = Find<BanditRun>();
        if (bandits != null && bandits.IsPlaying && !bandits.IsOver)
            bandits.Feast.End(result);
        else
            Debug.LogWarning("[강도단] 먹이는 중에만 끝낼 수 있습니다.");
    }

    [MenuItem(BeginMenu, true), MenuItem(WinMenu, true), MenuItem(LoseMenu, true)]
    private static bool IsPlaying() => Application.isPlaying;

    [MenuItem(CheckMenu)]
    private static void Check()
    {
        int failed = 0;
        void Expect(bool right, string rule)
        {
            if (right)
                return;
            failed++;
            Debug.LogError($"[강도단 검사] 틀림: {rule}");
        }
        var rules = AssetDatabase.LoadAssetAtPath<BanditRules>(RulesPath);
        Expect(rules != null, "BanditRules 에셋이 있다 (메뉴 Sandwich > 강도단을 씬에 넣기)");
        BanditFeastCheck.Run(rules != null ? rules.Numbers : new BanditNumbers(), Expect);
        foreach (string key in new[] { "feast.result.won", "feast.result.starved", "feast.result.time", "feast.left", "feast.only_boss", "feast.time_left", "hint.continue", "hint.retry" })
            Expect(GameText.Has(key), $"{key}의 글이 있다");
        Debug.Log($"[강도단 검사] 틀림 {failed}개");
    }
}

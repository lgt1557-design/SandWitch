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
    private const string Looks = "Assets/_Project/Art/Characters/Bandit/Bandit_";
    private const string Bugs = "Assets/_Project/Art/UI/Bugs/UI_";
    private const string Bites = "Assets/_Project/Audio/Skins/Forest/Forest_Bite_";   // 숲에서 마녀가 베어 무는 소리를 다시 쓴다
    private const string UndoName = "강도단";
    private const string BeginMenu = "Sandwich/강도단: 바로 먹이기 (시험)", WinMenu = "Sandwich/강도단: 이번 판 이기기 (시험)", LoseMenu = "Sandwich/강도단: 이번 판 지기 (시험)", CheckMenu = "Sandwich/강도단 검사";

    private const string BossLook = "Boss";
    private static readonly string[] MinionLooks = Enumerable.Range(1, 8).Select(number => $"Thug{number}").ToArray();
    private const float BossHeight = 2.6f, MinionHeight = 2.6f;   // TODO(임시)
    // 바 뒤에서 문 쪽을 마주 보므로 x가 큰 쪽이 화면의 왼쪽이다. 가운데는 조리대와 주문서가 덮으므로 양옆에 둘씩, 첫째 줄 탁자의 문 쪽 의자에 앉는다
    private static readonly float[] SeatX = { -11.28f, -12.7f, -15.3f, -16.72f }, BackX = { -11.8f, -13.3f, -14f, -14.7f, -16.2f };
    private const float SeatZ = -20.52f, BackZ = -22f, FloorY = 0.05f;
    // 긴 상: 손님 탁자를 첫째 줄의 자리에 빈틈없이 이어 놓는다. 의자가 길어서 어디에나 앉을 수 있다
    private const string TablePath = "Assets/_Project/Art/Env/Shop/Prop_GuestTable.fbx", TableName = "FeastTable";
    private const int FrontTables = 3, TablePieces = 7;
    // 먹이는 동안 그릴 높은 방(가게를 처음 만들 때의 벽)과, 그때 그리지 않을 낮은 벽. 모두 Shop 아래에 있다
    private static readonly string[] TallRoom = new[] { "Floor_Hall", "Wall_Front", "Wall_Left", "Wall_Right", "Lamps" }.Select(each => "ShopBuilding/Env_Shop/" + each).ToArray(), LowRoom = { "Prop_ShopWalls", "ShopSizes", "ShopEntry" };
    private const float TableWidth = 1.6f;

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
        var guests = Find<GuestSeats>();
        if (run == null || stage == null || screen == null || ticket == null || camera == null || controller == null || typing == null || guests == null)
        {
            Debug.LogError("[강도단] Lunch 씬을 먼저 열어 주세요. 이야기 장면(Sandwich > 이야기 장면을 씬에 넣기)이 있어야 합니다.");
            return;
        }
        GameObject boss = Look(BossLook);
        GameObject[] minions = MinionLooks.Select(Look).ToArray();
        Texture2D[] sheets = new[] { "Ladybug", "Butterfly", "Beetle", "Wind" }.Select(each => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Bugs}{each}_Sheet.png")).ToArray();
        if (boss == null || minions.Contains(null) || sheets.Contains(null))
        {
            Debug.LogError("[강도단] 강도의 모형이나 벌레 그림을 찾지 못했습니다. 씬은 바꾸지 않았습니다.");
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

        var sounds = bandits.GetComponent<BanditSounds>();
        if (sounds == null)
            sounds = Undo.AddComponent<BanditSounds>(bandits.gameObject);
        Link(sounds, ("run", bandits));
        LinkAll(sounds, "bites", Enumerable.Range(1, 3).Select(number => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Bites}{number}.wav")).ToArray());

        var room = bandits.GetComponent<BanditRoom>();
        if (room == null)
            room = Undo.AddComponent<BanditRoom>(bandits.gameObject);
        Transform[] guestTables = Enumerable.Range(0, FrontTables).SelectMany(table => guests.At(table).furniture).Select(each => each.transform).ToArray();
        Link(room, ("run", bandits), ("table", Table(bandits.transform, guestTables)));
        LinkAll(room, "shown", TallRoom.Select(each => guests.transform.parent.Find(each)).Where(each => each != null).Select(each => each.GetComponent<Renderer>()).ToArray());
        LinkAll(room, "hidden", LowRoom.Select(each => guests.transform.parent.Find(each)).Where(each => each != null).Append(Find<PlayerMover>().transform).Concat(guestTables).ToArray());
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

    private static GameObject Look(string who) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Looks}{who}.prefab");

    private static void Fill(SerializedProperty cast, string who, GameObject prefab, float height)
    {
        cast.FindPropertyRelative("who").stringValue = who;
        cast.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        cast.FindPropertyRelative("height").floatValue = height;
        cast.FindPropertyRelative("moveRate").floatValue = 1.6f;   // 빈 칸에는 TaleCast의 처음 값이 들어오지 않는다
    }

    // 이미 있는 자리는 옮기지 않는다. 얼굴이 보이게 바 쪽을 본다
    private static Transform Spot(Transform parent, string spotName, Vector3 at)
    {
        Transform spot = parent.Find(spotName);
        if (spot != null)
            return spot;
        spot = new GameObject(spotName).transform;
        Undo.RegisterCreatedObjectUndo(spot.gameObject, UndoName);
        spot.SetParent(parent, false);
        spot.position = at;
        return spot;
    }

    // 강도단이 앉는 긴 상. 손님 탁자의 재질을 그대로 쓴다. 게임에서는 BanditRoom이 켠다
    private static GameObject Table(Transform parent, Transform[] guestTables)
    {
        Transform made = parent.Find(TableName);
        if (made != null)
            return made.gameObject;
        made = new GameObject(TableName).transform;
        Undo.RegisterCreatedObjectUndo(made.gameObject, UndoName);
        made.SetParent(parent, false);
        Renderer like = guestTables.First(each => each.name.StartsWith("GuestTable")).GetComponent<Renderer>();
        var shape = AssetDatabase.LoadAssetAtPath<GameObject>(TablePath);
        made.position = new Vector3((SeatX[0] + SeatX[SeatX.Length - 1]) / 2f, like.transform.position.y, like.transform.position.z);
        for (int i = 0; i < TablePieces; i++)
        {
            var piece = (GameObject)PrefabUtility.InstantiatePrefab(shape, made);
            piece.transform.localPosition = Vector3.right * ((i - (TablePieces - 1) / 2f) * TableWidth);
            piece.GetComponentInChildren<Renderer>().sharedMaterials = like.sharedMaterials;
        }
        made.gameObject.SetActive(false);
        return made.gameObject;
    }

    private static void LinkAll(Object target, string field, Object[] spots)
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

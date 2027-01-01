using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;
using Object = UnityEngine.Object;

// 축제의 점수 대결을 씬에 넣는 메뉴, 시험 메뉴, 검사. 게임 중에는 쓰이지 않는다. (Docs/이어하기/축제대결_넘겨주기.md)
// PlaytestMaking에는 무대(FairStage)와 막대(FairView)를, Lunch에는 평균을 재는 것(FairPaceRecorder)을 넣는다. 열린 씬을 보고 알아서 고른다.
// 이미 있으면 연결만 고치고, 옮긴 자리와 Inspector에서 바꾼 값과 꽂은 모형은 그대로 둔다. 여러 번 눌러도 결과가 같다.
public static class FairSetup
{
    private const string RulesPath = "Assets/_Project/Data/Lunch/FairRules.asset", LunchPath = "Assets/_Project/Data/Lunch/LunchRules.asset";
    private const string MarketPath = "Assets/_Project/Art/Env/Market/Market.prefab", CounterPath = "Assets/_Project/Art/Env/Market/Prop_RivalCounter.fbx",
        ChefPath = "Assets/_Project/Art/Characters/Fair/Fair_Staccato.prefab", RivalPath = "Assets/_Project/Art/Characters/Fair/Fair_Forte.prefab";   // 아직 없으면 칸을 비워 둔다
    private const string UndoName = "축제 대결";
    private const string AddMenu = "Sandwich/축제를 씬에 넣기", BeginMenu = "Sandwich/축제: 바로 시작 (시험)", WinMenu = "Sandwich/축제: 이번 판 이기기 (시험)", LoseMenu = "Sandwich/축제: 이번 판 지기 (시험)", CheckMenu = "Sandwich/축제 검사";
    private const string FairScene = "PlaytestMaking";
    private const int TestReputation = 4800;   // 초대장이 오는 평판
    private const int NoSlot = -1;             // 시험으로 떠난 쪽지의 세이브 칸: 어느 칸도 아니라서, 이기고 가게로 돌아가도 저장을 바꾸지 않는다

    // 무대의 원점은 숲 카메라 바로 아래의 땅이다 (시장의 모형도 그렇게 만들었다: Docs/Art/모델/만들기/이야기/market.py). 카메라는 -z를 보고, 화면 오른쪽이 -x다.
    // 나머지는 거기서 잰 자리. 영주 구스토는 마녀의 자리에 그대로 앉는다. 모형에 맞춘 값이다 (축제아트_넘겨주기.md)
    private static readonly Vector3 StageAt = new Vector3(-19.9f, 0f, -12.75f), ChefAt = new Vector3(0f, 0f, -5.55f), CounterAt = new Vector3(0f, 0f, -5.1133f), SandwichAt = new Vector3(0f, 0.9633f, -4.9677f), RivalAt = new Vector3(-2.35f, 0f, -7.6f);

    private const float SandwichSize = 0.7364f, SandwichTilt = 14f;   // 내 도마와 같은 기울기: 위에 쌓인 재료가 보인다
    private const string RecipeFolder = "Assets/_Project/Data/Playtest/Recipes/Stage1";
    private static readonly string[] RivalMenu = { "ChickenSandwich", "VeggieSandwich", "TurkeySandwich", "BaconSandwich" };   // 상대가 차례로 만드는 메뉴

    // 시장이 있으면 숨길 것. 시장의 모형에는 땅과 하늘도 있다
    private static readonly string[] HiddenByMarket = { "Forest", "ForestSky" };

    [MenuItem(AddMenu)]
    private static void AddToScene()
    {
        var run = Find<PlaytestRun>();
        var shop = Find<LunchRun>();
        if (run != null)
            AddStage(run);
        else if (shop != null)
            AddRecorder(shop);
        else
            Debug.LogError("[축제] PlaytestMaking이나 Lunch 씬을 먼저 열어 주세요. 두 씬에서 한 번씩 누릅니다.");
    }

    [MenuItem(AddMenu, true)]
    private static bool IsStopped() => !Application.isPlaying;

    private static void AddStage(PlaytestRun run)
    {
        var talk = Find<WitchTalkView>();
        var race = Find<TurtleRaceView>();
        if (talk == null || race == null)
        {
            Debug.LogError("[축제] 대화창(WitchTalkView)이나 TurtleRaceView를 찾지 못했습니다. 씬은 바꾸지 않았습니다.");
            return;
        }
        var stage = Find<FairStage>();
        if (stage == null)
        {
            var made = new GameObject("FairStage");
            Undo.RegisterCreatedObjectUndo(made, UndoName);
            made.transform.position = StageAt;
            stage = made.AddComponent<FairStage>();
            using var look = new SerializedObject(stage);
            look.FindProperty("chef").FindPropertyRelative("who").stringValue = "chef";
            look.FindProperty("rival").FindPropertyRelative("who").stringValue = "rival";
            SerializedProperty hidden = look.FindProperty("hiddenByMarket");
            foreach (GameObject thing in run.gameObject.scene.GetRootGameObjects().Where(root => HiddenByMarket.Contains(root.name)))
                hidden.GetArrayElementAtIndex(hidden.arraySize++).objectReferenceValue = thing;
            look.ApplyModifiedProperties();
        }
        Link(stage, ("run", run), ("lord", Read(talk, "witchModel")), ("chefSpot", Spot(stage.transform, "ChefSpot", ChefAt)),
             ("rivalSpot", Spot(stage.transform, "RivalSpot", RivalAt)), ("counterSpot", Spot(stage.transform, "CounterSpot", CounterAt)));
        AddSandwich(stage.transform, run);
        Fill(stage, "market", MarketPath);
        Fill(stage, "counter", CounterPath);
        Fill(stage, "chef.prefab", ChefPath);
        Fill(stage, "rival.prefab", RivalPath);
        Link(talk, ("fair", stage));

        var view = Find<FairView>();
        if (view == null)
        {
            var made = new GameObject("FairView", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(made, UndoName);
            var rect = (RectTransform)made.transform;
            rect.SetParent(race.transform.parent, false);
            rect.SetSiblingIndex(race.transform.GetSiblingIndex() + 1);   // 안내와 대화창에는 덮인다
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            view = made.AddComponent<FairView>();
        }
        Link(view, ("run", run), ("font", Read(talk, "font")));
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[축제] PlaytestMaking에 무대와 막대를 넣었습니다. 씬을 저장하세요. Lunch 씬에서도 한 번 눌러야 평균을 잽니다.");
    }

    // 상대의 샌드위치. 모습과 재질은 내 도마의 것을 쓴다
    private static void AddSandwich(Transform stage, PlaytestRun run)
    {
        bool isNew = stage.Find("SandwichSpot") == null;
        Transform spot = Spot(stage, "SandwichSpot", SandwichAt);
        if (isNew)
        {
            spot.localScale = Vector3.one * SandwichSize;
            spot.localRotation = Quaternion.Euler(SandwichTilt, 0f, 0f);
        }
        if (!spot.TryGetComponent(out RivalSandwichView view))
            view = Undo.AddComponent<RivalSandwichView>(spot.gameObject);
        Link(view, ("run", run), ("look", Read(Find<SandwichBoard>(), "look")));
        using var edit = new SerializedObject(view);
        SerializedProperty menu = edit.FindProperty("menu");
        if (menu.arraySize > 0)
            return;
        foreach (string dish in RivalMenu)
            menu.GetArrayElementAtIndex(menu.arraySize++).objectReferenceValue = AssetDatabase.LoadAssetAtPath<SandwichRecipe>($"{RecipeFolder}/{dish}.asset");
        edit.ApplyModifiedProperties();
    }

    private static void AddRecorder(LunchRun run)
    {
        var day = Find<ShopDay>();
        var controller = Find<MakingController>();
        if (day == null || controller == null)
        {
            Debug.LogError("[축제] ShopDay나 MakingController를 찾지 못했습니다. 씬은 바꾸지 않았습니다.");
            return;
        }
        var recorder = Find<FairPaceRecorder>();
        if (recorder == null)
        {
            var made = new GameObject("FairPaceRecorder");
            Undo.RegisterCreatedObjectUndo(made, UndoName);
            recorder = made.AddComponent<FairPaceRecorder>();
        }
        Link(recorder, ("run", run), ("day", day), ("controller", controller));
        bool linked = LinkRules(day);
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log($"[축제] Lunch에 평균을 재는 것을 넣었습니다. 씬을 저장하세요. {(linked ? "ShopDay에 규칙표도 이었습니다." : "ShopDay에는 아직 fair 칸이 없어 규칙표를 잇지 않았습니다 (넘겨주기 문서).")}");
    }

    // 초대장에서 떠나는 코드가 들어오면 ShopDay에 fair 칸이 생긴다
    private static bool LinkRules(ShopDay day)
    {
        using var edit = new SerializedObject(day);
        SerializedProperty field = edit.FindProperty("fair");
        if (field == null)
            return false;
        field.objectReferenceValue = AssetDatabase.LoadAssetAtPath<FairRules>(RulesPath);
        edit.ApplyModifiedProperties();
        return true;
    }

    // 이미 있는 자리는 옮기지 않는다. 얼굴이 보이게 카메라 쪽(+z)을 본다
    private static Transform Spot(Transform parent, string spotName, Vector3 at)
    {
        Transform spot = parent.Find(spotName);
        if (spot != null)
            return spot;
        spot = new GameObject(spotName).transform;
        Undo.RegisterCreatedObjectUndo(spot.gameObject, UndoName);
        spot.SetParent(parent, false);
        spot.localPosition = at;
        return spot;
    }

    // 비어 있는 칸에만 꽂는다. 에셋이 아직 없으면 그대로 둔다
    private static void Fill(FairStage stage, string field, string path)
    {
        var made = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (made != null && Read(stage, field) == null)
            Link(stage, (field, made));
    }

    private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    private static Object Read(Object from, string field)
    {
        using var read = new SerializedObject(from);
        return read.FindProperty(field).objectReferenceValue;
    }

    // ---------- 시험 ----------

    // 이야기 없이 바로 축제로 간다. 가게에서 누르면 그 가게의 평균을, 숲에서 누르면 기록이 없을 때의 값을 쓴다
    [MenuItem(BeginMenu)]
    private static void Begin()
    {
        var fair = AssetDatabase.LoadAssetAtPath<FairRules>(RulesPath);
        var shop = AssetDatabase.LoadAssetAtPath<LunchRules>(LunchPath);
        if (fair == null || shop == null)
        {
            Debug.LogError($"[축제] 에셋을 찾지 못했습니다: {(fair == null ? RulesPath : LunchPath)}");
            return;
        }
        var day = Find<ShopDay>();
        PaceRecord pace = day != null ? day.Progress.Pace : new PaceRecord();
        var known = ((PlaytestGuide[])Enum.GetValues(typeof(PlaytestGuide))).Select(guide => guide.ToString());   // 안내는 모두 배운 것으로 친다
        VillaVisit visit = VillaVisit.LeaveForFair(NoSlot, "", shop.GoodsAt(TestReputation), shop.Orders.Bins, fair, pace, known, new LunchLedger());
        Debug.Log($"[축제] 시험으로 떠납니다. 내 평균: {(visit.Pace > 0f ? $"초당 {visit.Pace:F1}점 ({pace.Seconds:F0}초의 기록)" : $"기록이 모자라 초당 {fair.Numbers.DefaultPace:F1}점으로 칩니다")}");
        SceneCurtain.Go(FairScene, 0f);
    }

    [MenuItem(WinMenu)]
    private static void Win() => End(FairResult.Won);

    [MenuItem(LoseMenu)]
    private static void Lose() => End(FairResult.Lost);

    // 다음 Update에서 PlaytestRun이 보통 때와 같은 길로 끝낸다
    private static void End(FairResult result)
    {
        var run = Find<PlaytestRun>();
        if (run != null && run.Duel != null && run.State == PlaytestState.Playing && !run.IsPaused)
            run.Duel.End(result);
        else
            Debug.LogWarning("[축제] 겨루는 중에만 끝낼 수 있습니다.");
    }

    [MenuItem(BeginMenu, true), MenuItem(WinMenu, true), MenuItem(LoseMenu, true)]
    private static bool IsPlaying() => Application.isPlaying;

    // ---------- 검사 ----------

    [MenuItem(CheckMenu, true)]
    private static bool CanCheck() => !Application.isPlaying;   // 하고 있는 대결의 쪽지를 지우지 않게

    [MenuItem(CheckMenu)]
    private static void Check()
    {
        int failed = 0;
        void Expect(bool right, string rule)
        {
            if (right)
                return;
            failed++;
            Debug.LogError($"[축제 검사] 틀림: {rule}");
        }
        var rules = AssetDatabase.LoadAssetAtPath<FairRules>(RulesPath);
        Expect(rules != null, "FairRules 에셋이 있다");
        if (rules != null)
        {
            FairCheck.Run(rules.Numbers, Expect);
            CheckVisit(rules, Expect);
        }
        CheckSave(Expect);
        CheckTexts(Expect);
        Debug.Log($"[축제 검사] 틀림 {failed}개");
    }

    private static void CheckVisit(FairRules rules, Action<bool, string> expect)
    {
        var pace = new PaceRecord(6000f, 200f);
        VillaVisit visit = VillaVisit.LeaveForFair(1, "invite", null, 0, rules, pace, new[] { "Basics" }, new LunchLedger());
        expect(VillaVisit.AtFair && !VillaVisit.AtVilla && VillaVisit.IsUnderway && visit.Pace == 30f, "떠나면 축제이고 별장이 아니며, 떠날 때의 평균이 적힌다");
        pace.Add(9000f, 100f, 600f);
        expect(visit.Pace == 30f, "떠난 뒤에는 평균이 바뀌지 않는다");
        visit.Win();
        expect(!VillaVisit.AtFair && VillaVisit.Now == visit, "이기면 축제가 끝나고, 가게가 읽을 때까지 쪽지가 남는다");
        VillaVisit.Leave(1, "guards", null, 0, null, new string[0], new LunchLedger());
        expect(VillaVisit.AtVilla && !VillaVisit.AtFair, "별장은 축제가 아니다");
        VillaVisit.Discard();
        expect(rules.Rounds.Count == 1 && !rules.Rounds[0].Bugs && !rules.Rounds[0].Race && !rules.Rounds[0].Guests && rules.Rounds[0].BackspacePenalty == 0, "한 판이고, 벌레와 경주와 벌칙이 없다");
    }

    private static void CheckSave(Action<bool, string> expect)
    {
        var progress = new ShopProgress(0);
        progress.Pace.Add(900f, 30f, 600f);
        var again = new ShopProgress(JsonUtility.FromJson<ShopSaveData>(JsonUtility.ToJson(progress.ToSaveData())));
        expect(again.Pace.Points == 900f && again.Pace.Seconds == 30f, "평균의 기록이 저장된다");
        var old = new ShopProgress(JsonUtility.FromJson<ShopSaveData>("{\"version\":16,\"day\":3}"));
        expect(old.Pace.Average(0f) == 0f, "버전 16의 저장은 기록이 없는 채로 읽힌다");
    }

    private static void CheckTexts(Action<bool, string> expect)
    {
        foreach ((string scene, int lines) in new[] { ("open", 9), ("win", 7), ("lose", 2) })
        {
            int found = GameText.KeysUnder($"story.fair_{scene}.").Count();
            expect(found == lines, $"축제의 대화 {scene}은 {lines}줄이다: {found}줄");
            if (found == 0)
                continue;
            var talk = new WitchTalk($"story.fair_{scene}.", 1f, 1f, 1f, 0.01f);   // 모르는 사람이 말하면 여기서 오류가 난다
            expect(!talk.IsEmpty, $"축제의 대화 {scene}을 읽을 수 있다");
        }
        foreach (string key in new[] { "fair.result.won", "fair.result.lost", "fair.result.scores", "fair.quit", "story.name.rival", "story.name.chef", "talk.name.lord", "result.try", "result.sandwiches", "result.speed", "hint.continue", "hint.retry" })
            expect(GameText.Has(key), $"{key}의 글이 있다");
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 첫날 안내(할 일, 쪽지, 푯말)를 씬 Lunch에 넣는다(메뉴 Sandwich > 첫날 안내를 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 이미 있는 것은 다시 만들지 않고 연결만 고친다. "마을을 씬에 넣기"를 한 씬이어야 한다.
public static class TodoSetup
{
    private const string UndoName = "첫날 안내";

    [MenuItem("Sandwich/첫날 안내를 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var day = Object.FindFirstObjectByType<ShopDay>();
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        var hud = Object.FindFirstObjectByType<LunchHudView>();
        var waiter = Object.FindFirstObjectByType<Waiter>();
        if (run == null || day == null || trip == null || hud == null || waiter == null)
        {
            Debug.LogError("[첫날 안내] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        var board = Object.FindFirstObjectByType<CuttingBoard>();
        var market = Object.FindFirstObjectByType<IngredientMarket>();
        var player = Object.FindFirstObjectByType<PlayerMover>();
        using var look = new SerializedObject(hud);
        using var road = new SerializedObject(trip);
        using var hands = new SerializedObject(waiter);
        Object font = look.FindProperty("font").objectReferenceValue, art = look.FindProperty("art").objectReferenceValue;

        var todo = Object.FindFirstObjectByType<ShopTodo>();
        if (todo == null)
        {
            var go = new GameObject("ShopTodo");
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            todo = go.AddComponent<ShopTodo>();
        }
        Link(todo, ("run", run), ("day", day), ("board", board), ("market", market));

        // 시각 화면의 바로 뒤에 그린다: 정산, 검은 화면, 설정 종이가 쪽지와 푯말을 덮는다. 푯말은 쪽지 위로 지나간다
        Link(View<TodoNoteView>(hud.transform), ("todo", todo), ("trip", trip), ("player", player.transform), ("font", font), ("art", art));
        var sign = View<TodoSignView>(hud.transform);
        Link(sign, ("todo", todo), ("run", run), ("trip", trip), ("player", player), ("controller", Object.FindFirstObjectByType<MakingController>()),
             ("waiter", waiter), ("seats", Object.FindFirstObjectByType<GuestSeats>()), ("board", board), ("market", market),
             ("bed", Object.FindFirstObjectByType<ShopBed>()), ("stockPanel", Object.FindFirstObjectByType<StockDeskView>()),
             ("doorButton", Object.FindFirstObjectByType<ShopDoorButton>()), ("font", font), ("art", art),
             ("counter", Object.FindFirstObjectByType<CounterSpot>().transform), ("bar", hands.FindProperty("bar").objectReferenceValue),
             ("villageDoor", road.FindProperty("villageDoor").objectReferenceValue));
        using (var edit = new SerializedObject(sign))
        {
            edit.CopyFromSerializedProperty(road.FindProperty("shopDoors"));   // 이름과 모양이 같은 칸이다
            edit.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[첫날 안내] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 화면 전체를 덮는 빈 자리
    private static T View<T>(Transform hud) where T : Component
    {
        var found = Object.FindFirstObjectByType<T>();
        if (found != null)
            return found;
        var go = new GameObject(typeof(T).Name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        var rect = (RectTransform)go.transform;
        rect.SetParent(hud.parent, false);
        rect.SetSiblingIndex(hud.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return go.AddComponent<T>();
    }

    private static void Link(Object target, params (string field, Object value)[] links)
    {
        using var edit = new SerializedObject(target);
        foreach ((string field, Object value) in links)
        {
            if (value == null)
                Debug.LogError($"[첫날 안내] {target.name}의 {field}에 넣을 것을 찾지 못했습니다.");
            edit.FindProperty(field).objectReferenceValue = value;
        }
        edit.ApplyModifiedProperties();
    }
}

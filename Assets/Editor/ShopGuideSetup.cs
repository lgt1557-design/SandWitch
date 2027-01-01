using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 가게의 가이드(ShopGuide, ShopGuideView)를 씬 Lunch에 넣는다(메뉴 Sandwich > 가이드를 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 이미 있으면 연결만 고치고 Inspector에서 바꾼 값은 그대로 둔다. 여러 번 눌러도 결과가 같다.
public static class ShopGuideSetup
{
    [MenuItem("Sandwich/가이드를 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Find<LunchRun>();
        var todo = Find<ShopTodo>();
        var todoSign = Find<TodoSignView>();
        var pauseView = Find<ShopPauseView>();
        var signs = Find<GuestSignView>();
        ItemShop carpenter = Object.FindObjectsByType<ItemShop>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(shop => shop.name == "CarpenterShop");
        if (run == null || todo == null || todoSign == null || pauseView == null || signs == null || carpenter == null)
        {
            Debug.LogError("[가이드] Lunch 씬을 먼저 열어 주세요. 열려 있으면 할 일이나 목수(CarpenterShop)가 씬에 없습니다.");
            return;
        }

        var guide = Find<ShopGuide>();
        if (guide == null)
        {
            // 가게의 화면은 모두 덮고, 게임을 끌지 묻는 화면(ShopPauseView)에는 덮이게 그 바로 앞에 둔다
            var made = new GameObject("ShopGuide", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(made, "ShopGuide");
            var rect = (RectTransform)made.transform;
            rect.SetParent(pauseView.transform.parent, false);
            rect.SetSiblingIndex(pauseView.transform.GetSiblingIndex());
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            guide = made.AddComponent<ShopGuide>();
            made.AddComponent<ShopGuideView>();
        }

        var pause = Find<ShopPause>();
        var trip = Find<VillageTrip>();
        var player = Find<PlayerMover>();
        var stockPanel = Find<StockDeskView>();
        Link(guide, ("run", run), ("day", Find<ShopDay>()), ("pause", pause), ("player", player), ("trip", trip),
             ("controller", Find<MakingController>()), ("market", Find<IngredientMarket>()), ("stockPanel", stockPanel), ("bed", Find<ShopBed>()),
             ("todo", todo), ("skillBook", Find<ShopSkillBook>()), ("carpenter", carpenter), ("areas", Find<AreaCamera>()));
        Link(guide.GetComponent<ShopGuideView>(), ("guide", guide), ("pause", pause), ("todo", todo), ("trip", trip), ("player", player.transform),
             ("ticket", Find<TicketView>()), ("guests", Find<LunchGuestsView>()), ("todoNote", Find<TodoNoteView>()), ("todoSign", todoSign),
             ("stockPanel", stockPanel), ("reputation", Find<ReputationView>()),
             ("bag", Read(signs, "bag")), ("font", Read(signs, "font")), ("art", Read(signs, "art")));
        Link(todo, ("carpenter", carpenter));
        Link(todoSign, ("carpenter", carpenter), ("hiring", Find<HiringBoard>()));
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[가이드] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    private static Object Read(Object from, string field)
    {
        using var read = new SerializedObject(from);
        return read.FindProperty(field).objectReferenceValue;
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 손님과 화면의 새 부품을 씬 Lunch에 넣는다(메뉴 Sandwich > 손님과 화면을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/이어하기/손님과화면_넘겨주기.md)
// 이미 있으면 연결만 고치고 Inspector에서 바꾼 값은 그대로 둔다. 여러 번 눌러도 결과가 같다.
public static class GuestScreenSetup
{
    private const string WrongSound = "Assets/_Project/Audio/Shop/Shop_Refuse.wav";
    private const string SkillRules = "Assets/_Project/Data/Lunch/ShopSkillRules.asset";

    [MenuItem("Sandwich/손님과 화면을 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var signs = Object.FindFirstObjectByType<GuestSignView>(FindObjectsInactive.Include);
        var ticket = Object.FindFirstObjectByType<TicketView>(FindObjectsInactive.Include);
        var hud = Object.FindFirstObjectByType<LunchHudView>(FindObjectsInactive.Include);
        var sounds = Object.FindFirstObjectByType<LunchSounds>();
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        var door = Object.FindFirstObjectByType<ShopDoorButton>(FindObjectsInactive.Include);
        var day = Object.FindFirstObjectByType<ShopDay>();
        var pause = Object.FindFirstObjectByType<ShopPause>();
        var pauseView = Object.FindFirstObjectByType<ShopPauseView>(FindObjectsInactive.Include);
        var reputation = Object.FindFirstObjectByType<ReputationView>(FindObjectsInactive.Include);
        if (run == null || signs == null || ticket == null || hud == null || sounds == null || trip == null || door == null || day == null || pause == null || pauseView == null || reputation == null)
        {
            Debug.LogError("[손님과 화면] Lunch 씬을 먼저 열어 주세요.");
            return;
        }

        AddWrongEnter(run, signs, ticket, hud);
        AddChats(run, signs, hud);
        ShopSkillBook book = AddSkillBook(run, day, pause, pauseView, signs, hud);
        Link(reputation, ("skillBook", book));
        Link(sounds, ("trip", trip), ("skillBook", book));
        Link(door, ("art", Read(signs, "art")));
        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[손님과 화면] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 틀린 채 Enter를 쳤을 때의 쪽지. 주문서와 같은 물건에 붙인다
    private static void AddWrongEnter(LunchRun run, GuestSignView signs, TicketView ticket, LunchHudView hud)
    {
        if (!ticket.TryGetComponent(out WrongEnterView wrong))
            wrong = Undo.AddComponent<WrongEnterView>(ticket.gameObject);
        Link(wrong, ("controller", Read(run, "controller")), ("ticket", ticket), ("look", Read(signs, "foodLook")), ("art", Read(signs, "art")), ("font", Read(hud, "font")));
        LinkIfEmpty(wrong, "sound", AssetDatabase.LoadAssetAtPath<AudioClip>(WrongSound));
    }

    // 손님의 일상 대화. 머리 위 표시의 바로 뒤에 그려지게 그 앞에 둔다
    private static void AddChats(LunchRun run, GuestSignView signs, LunchHudView hud)
    {
        var chats = Object.FindFirstObjectByType<GuestChatView>(FindObjectsInactive.Include);
        if (chats == null)
        {
            var made = new GameObject("GuestChats", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(made, "GuestChats");
            made.transform.SetParent(signs.transform.parent, false);
            made.transform.SetSiblingIndex(signs.transform.GetSiblingIndex());
            chats = made.AddComponent<GuestChatView>();
        }
        Link(chats, ("run", run), ("guests", Read(signs, "guests")), ("view", Read(signs, "view")), ("panel", Read(signs, "panel")), ("font", Read(hud, "font")));
    }

    // 스킬 수첩. 가게의 화면은 모두 덮고, 게임을 끌지 묻는 화면(ShopPauseView)에는 덮이게 그 바로 앞에 둔다
    private static ShopSkillBook AddSkillBook(LunchRun run, ShopDay day, ShopPause pause, ShopPauseView pauseView, GuestSignView signs, LunchHudView hud)
    {
        var book = Object.FindFirstObjectByType<ShopSkillBook>(FindObjectsInactive.Include);
        if (book == null)
        {
            var made = new GameObject("SkillBook", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(made, "SkillBook");
            made.transform.SetParent(pauseView.transform.parent, false);
            made.transform.SetSiblingIndex(pauseView.transform.GetSiblingIndex());
            book = made.AddComponent<ShopSkillBook>();
            made.AddComponent<ShopSkillBookView>();
        }
        LinkIfEmpty(day, "skillRules", AssetDatabase.LoadAssetAtPath<ShopSkillRules>(SkillRules));
        Link(book, ("run", run), ("day", day), ("player", Object.FindFirstObjectByType<PlayerMover>()), ("pause", pause));
        Link(book.GetComponent<ShopSkillBookView>(), ("book", book), ("day", day), ("font", Read(hud, "font")), ("art", Read(signs, "art")));
        return book;
    }

    private static Object Read(Object from, string field)
    {
        using var read = new SerializedObject(from);
        return read.FindProperty(field).objectReferenceValue;
    }

    // 사람이 고른 것이 있으면 바꾸지 않는다
    private static void LinkIfEmpty(Object target, string field, Object value)
    {
        if (value == null)
            Debug.LogWarning($"[손님과 화면] {field}에 넣을 파일을 찾지 못했습니다.");
        else if (Read(target, field) == null)
            Link(target, (field, value));
    }
}

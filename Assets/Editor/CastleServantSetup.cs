using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 영주의 하인, 초대장, 성의 영수증을 씬 Lunch에 넣고 잇는다(메뉴 Sandwich > 성의 하인을 씬에 넣기). 게임 중에는 쓰이지 않는다. (Docs/가게_초안.md 9장 "성의 규칙")
// 이미 있는 것은 다시 만들지 않고 연결만 고친다. 씬에서 옮긴 자리는 그대로 둔다. 여러 번 눌러도 결과가 같다.
public static class CastleServantSetup
{
    private const string UndoName = "성의 하인";
    private const string RulesPath = "Assets/_Project/Data/Castle/CastleRules.asset";
    private const string BodyPath = "Assets/_Project/Art/Characters/Guests/Guest_OldMan.prefab";   // TODO(임시): 하인의 모습은 아직 정하지 않았다. 있는 손님을 세운다
    private const string Pictures = "Assets/_Project/Art/UI/Pictures/UI_Picture_";

    // 홀의 왼쪽 앞. 가게가 가장 작을 때에도 벽 안이고, 문과 직원과 테이블에서 떨어져 있다
    private static readonly Vector3 Spot = new Vector3(-19.2f, 0.05f, -19.8f);   // TODO(임시)
    private const float Turn = 150f;   // 문 쪽(180)에서 가게 가운데로 조금 돌아선다

    [MenuItem("Sandwich/성의 하인을 씬에 넣기")]
    private static void AddToScene()
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var day = Object.FindFirstObjectByType<ShopDay>();
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        var player = Object.FindFirstObjectByType<PlayerMover>();
        var hud = Object.FindFirstObjectByType<LunchHudView>();
        var receipt = Object.FindFirstObjectByType<ReceiptView>();
        var tripView = Object.FindFirstObjectByType<VillageTripView>();
        var shadows = Object.FindFirstObjectByType<FootShadowsView>();
        if (run == null || day == null || trip == null || player == null || hud == null || receipt == null || tripView == null || shadows == null)
        {
            Debug.LogError("[성의 하인] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        var rules = AssetDatabase.LoadAssetAtPath<CastleRules>(RulesPath);
        var bodyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BodyPath);
        var castle = AssetDatabase.LoadAssetAtPath<Sprite>(Pictures + "Castle.png");
        var house = AssetDatabase.LoadAssetAtPath<Sprite>(Pictures + "House.png");
        if (rules == null || bodyPrefab == null || castle == null || house == null)
        {
            Debug.LogError($"[성의 하인] 에셋을 찾지 못했습니다: 규칙 {rules != null}, 몸 {bodyPrefab != null}, 성 그림 {castle != null}, 집 그림 {house != null}");
            return;
        }

        var servant = Object.FindFirstObjectByType<CastleServant>();
        if (servant == null)
        {
            var go = new GameObject("CastleServant");
            Undo.RegisterCreatedObjectUndo(go, UndoName);
            go.transform.SetParent(shadows.transform.parent, false);
            go.transform.SetPositionAndRotation(Spot, Quaternion.Euler(0f, Turn, 0f));
            servant = go.AddComponent<CastleServant>();
        }
        var body = servant.GetComponentInChildren<GuestFigure>(true);
        if (body == null)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(bodyPrefab, servant.transform);
            Undo.RegisterCreatedObjectUndo(model, UndoName);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            body = model.GetComponentInChildren<GuestFigure>(true);
        }
        Link(servant, ("run", run), ("day", day), ("player", player), ("trip", trip), ("body", body));
        Link(day, ("castle", rules));
        Link(tripView, ("servant", servant));
        Link(shadows, ("servant", servant));

        using var look = new SerializedObject(hud);
        Object font = look.FindProperty("font").objectReferenceValue, art = look.FindProperty("art").objectReferenceValue;
        // 정산의 영수증 바로 위에 그린다: 시각과 평판을 덮고, 검은 화면과 설정 종이보다는 뒤다
        Link(View<CastleReceiptView>(receipt.transform), ("day", day), ("font", font), ("art", art), ("castlePicture", castle));
        Link(View<CastleInviteView>(receipt.transform), ("servant", servant), ("day", day), ("font", font), ("art", art), ("castlePicture", castle), ("housePicture", house));

        EditorSceneManager.MarkSceneDirty(run.gameObject.scene);
        Debug.Log("[성의 하인] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    // 화면 전체를 덮는 빈 자리
    private static T View<T>(Transform after) where T : Component
    {
        var found = Object.FindFirstObjectByType<T>();
        if (found != null)
            return found;
        var go = new GameObject(typeof(T).Name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, UndoName);
        var rect = (RectTransform)go.transform;
        rect.SetParent(after.parent, false);
        rect.SetSiblingIndex(after.GetSiblingIndex() + 1);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return go.AddComponent<T>();
    }
}

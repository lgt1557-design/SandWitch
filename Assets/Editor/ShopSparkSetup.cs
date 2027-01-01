using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static SetupLink;

// 가게의 작은 이펙트(ShopSparkView)를 씬 Lunch에 넣는다(메뉴 Sandwich > 이펙트를 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 이미 있으면 연결만 고친다. 여러 번 눌러도 결과가 같다.
public static class ShopSparkSetup
{
    [MenuItem("Sandwich/이펙트를 씬에 넣기")]
    private static void AddToScene()
    {
        var reputation = Find<ReputationView>();
        var angry = Find<AngryLeaveView>();
        var litter = Find<ShopLitter>();
        if (reputation == null || angry == null || litter == null)
        {
            Debug.LogError("[이펙트] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        var view = Find<ShopSparkView>();
        if (view == null)
        {
            var made = new GameObject("ShopSparkView", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(made, "ShopSparkView");
            made.transform.SetParent(reputation.transform.parent, false);
            made.transform.SetSiblingIndex(reputation.transform.GetSiblingIndex() + 1);   // 별 위, 영수증과 어둠 아래
            view = made.AddComponent<ShopSparkView>();
        }
        Link(view, ("reputation", reputation), ("litter", litter), ("bed", Find<ShopBed>()), ("trip", Find<VillageTrip>()),
             ("art", Read(reputation, "art")), ("font", Read(reputation, "font")), ("puff", Read(angry, "puff")));
        EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log("[이펙트] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    private static Object Read(Object from, string field)
    {
        using var read = new SerializedObject(from);
        return read.FindProperty(field).objectReferenceValue;
    }
}

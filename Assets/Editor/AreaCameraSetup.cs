using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 구역을 따라 옮겨 가는 카메라를 씬 Lunch의 가게 카메라에 붙인다(메뉴 Sandwich > 구역 카메라를 씬에 넣기). 게임 중에는 쓰이지 않는다.
// 이미 붙어 있으면 연결만 고치고, Inspector에서 바꾼 값은 그대로 둔다. "마을을 씬에 넣기"와 "첫날 안내를 씬에 넣기"를 한 씬이어야 한다.
public static class AreaCameraSetup
{
    [MenuItem("Sandwich/구역 카메라를 씬에 넣기")]
    internal static void AddToScene()   // "뒤쪽 구역을 씬에 넣기"도 부른다
    {
        var run = Object.FindFirstObjectByType<LunchRun>();
        var trip = Object.FindFirstObjectByType<VillageTrip>();
        var player = Object.FindFirstObjectByType<PlayerMover>();
        var tripView = Object.FindFirstObjectByType<VillageTripView>();
        var sign = Object.FindFirstObjectByType<TodoSignView>();
        if (run == null || trip == null || player == null || tripView == null || sign == null)
        {
            Debug.LogError("[구역 카메라] Lunch 씬을 먼저 열어 주세요.");
            return;
        }
        using var road = new SerializedObject(trip);
        var view = (Camera)road.FindProperty("shopCamera").objectReferenceValue;
        if (!view.TryGetComponent(out AreaCamera areas))
            areas = Undo.AddComponent<AreaCamera>(view.gameObject);
        Link(areas, ("player", player.transform), ("run", run), ("trip", trip));
        Link(tripView, ("areas", areas));
        Link(sign, ("areas", areas));
        EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
        Debug.Log("[구역 카메라] 씬에 넣었습니다. 씬을 저장하세요.");
    }

    private static void Link(Object target, params (string field, Object value)[] links)
    {
        using var edit = new SerializedObject(target);
        foreach ((string field, Object value) in links)
            edit.FindProperty(field).objectReferenceValue = value;
        edit.ApplyModifiedProperties();
    }
}
